using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Application.Options;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Core.Utilities;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Repositories;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.Application.Services.Auth;

public class AuthService : IAuthService
{
    private static readonly string[] DefaultAvatars =
        ["/icon/avata_boy_1.avif", "/icon/avata_boy_2.jpg", "/icon/avata_girl_1.jpg", "/icon/avata_girl_2.avif"];

    private readonly IUnitOfWork _unitOfWork;
    private readonly JwtSettings _jwtSettings;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IPasswordResetService _passwordResetService;
    private readonly Dictionary<string, IExternalAuthProvider> _externalProviders;
    private readonly IPhoneBookingLinker? _phoneBookingLinker;

    public AuthService(
        IUnitOfWork unitOfWork, IOptions<JwtSettings> jwtOptions,
        IJwtTokenService jwtTokenService, IPasswordResetService passwordResetService,
        IEnumerable<IExternalAuthProvider> externalProviders,
        IPhoneBookingLinker? phoneBookingLinker = null)
    {
        _unitOfWork = unitOfWork;
        _jwtSettings = jwtOptions.Value;
        _jwtTokenService = jwtTokenService;
        _passwordResetService = passwordResetService;
        _phoneBookingLinker = phoneBookingLinker;
        _externalProviders = new Dictionary<string, IExternalAuthProvider>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in externalProviders)
        {
            if (!string.IsNullOrWhiteSpace(provider.ProviderName))
                _externalProviders[provider.ProviderName] = provider;
        }
    }

    public async Task<AuthResultDto> LoginAsync(LoginDto loginDto)
    {
        if (loginDto == null || string.IsNullOrWhiteSpace(loginDto.UsernameOrEmail) || string.IsNullOrEmpty(loginDto.Password))
            throw new BadRequestException("Invalid username/email or password.", ErrorCodes.AuthInvalidCredentials);

        var user = await VerifyPasswordCredentialsAsync(loginDto.UsernameOrEmail, loginDto.Password, isAdminLogin: false);
        AuthUserGuard.EnsureActive(user);
        return await IssueAuthTokensAsync(user);
    }

    public async Task<AuthResultDto> AdminLoginAsync(LoginDto loginDto)
    {
        if (loginDto == null || string.IsNullOrWhiteSpace(loginDto.UsernameOrEmail) || string.IsNullOrEmpty(loginDto.Password))
            throw new BadRequestException("Tài khoản hoặc mật khẩu không đúng.", ErrorCodes.AuthInvalidCredentials);

        var user = await VerifyPasswordCredentialsAsync(loginDto.UsernameOrEmail, loginDto.Password, isAdminLogin: true);
        AuthUserGuard.EnsureActive(user);

        var userRoles = (await _unitOfWork.Repository<UserRole>().FindAsync(ur => ur.UserId == user.Id)).ToList();
        var roleIds = userRoles.Select(ur => ur.RoleId).ToHashSet();
        var roles = roleIds.Count > 0 ? await _unitOfWork.Repository<Role>().FindAsync(r => roleIds.Contains(r.Id)) : [];
        if (!roles.Any(r => r.RoleName == AppRoles.Admin))
            throw new BadRequestException("Bạn không có quyền truy cập trang quản trị.", ErrorCodes.AuthAdminForbidden);

        return await IssueAuthTokensAsync(user);
    }

    public async Task<AuthResultDto> RegisterAsync(RegisterDto registerDto)
    {
        ArgumentNullException.ThrowIfNull(registerDto);
        if (string.IsNullOrWhiteSpace(registerDto.Username))
            throw new BadRequestException("Username, Email hoặc Số điện thoại không hợp lệ.", ErrorCodes.AuthProvideEmailOrPhone);
        if (string.IsNullOrEmpty(registerDto.Password) || registerDto.Password.Length < 6)
            throw new BadRequestException("Mật khẩu mới phải có ít nhất 6 ký tự.", ErrorCodes.AuthPasswordMinLength);
        if (string.IsNullOrEmpty(registerDto.Email) && string.IsNullOrEmpty(registerDto.Phone))
            throw new BadRequestException("Vui lòng nhập Email hoặc Số điện thoại.", ErrorCodes.AuthProvideEmailOrPhone);

        var normalizedPhone = PhoneNormalizer.Normalize(registerDto.Phone);

        var existingUsers = await _unitOfWork.Repository<User>().FindAsync(u =>
            u.Username == registerDto.Username ||
            (!string.IsNullOrEmpty(registerDto.Email) && u.Email == registerDto.Email) ||
            (!string.IsNullOrEmpty(normalizedPhone) && u.Phone == normalizedPhone));
        if (existingUsers.Any())
            throw new BadRequestException("Username, Email hoặc Số điện thoại đã tồn tại.", ErrorCodes.AuthDuplicateAccount);

        if (!string.IsNullOrEmpty(normalizedPhone))
        {
            var matchedByNormalized = _phoneBookingLinker != null
                ? await _phoneBookingLinker.FindUserIdByPhoneAsync(normalizedPhone)
                : null;
            if (matchedByNormalized.HasValue)
                throw new BadRequestException("Số điện thoại này đã được sử dụng bởi tài khoản khác.", ErrorCodes.AuthPhoneAlreadyInUse);
        }

        var user = new User
        {
            Username = registerDto.Username,
            Email = registerDto.Email ?? string.Empty,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
            FullName = registerDto.FullName,
            Phone = normalizedPhone,
            AvatarUrl = DefaultAvatars[registerDto.Username.Sum(c => c) % DefaultAvatars.Length]
        };
        await CreateUserWithDefaultRoleAsync(user);

        if (_phoneBookingLinker != null && !string.IsNullOrEmpty(normalizedPhone))
        {
            await _phoneBookingLinker.LinkUnclaimedRecordsForUserAsync(user.Id, normalizedPhone);
        }

        return await IssueAuthTokensAsync(user);
    }

    public Task<AuthResultDto> GoogleLoginAsync(GoogleLoginDto googleLoginDto)
        => ExternalLoginAsync("Google", googleLoginDto?.Token ?? string.Empty);

    public async Task<AuthResultDto> ExternalLoginAsync(string provider, string token)
    {
        if (string.IsNullOrWhiteSpace(provider) || !_externalProviders.TryGetValue(provider, out var externalProvider))
            throw new BadRequestException($"Unsupported external login provider: {provider}", ErrorCodes.AuthUnsupportedExternalProvider, provider);

        var externalUser = await externalProvider.VerifyTokenAsync(token);
        var user = (await _unitOfWork.Repository<User>().FindAsync(u => u.Email == externalUser.Email)).FirstOrDefault();

        if (user == null)
        {
            var prefix = externalUser.Email.Split('@')[0];
            prefix = prefix.Length > 240 ? prefix[..240] : prefix;
            user = new User
            {
                Username = $"{prefix}{Guid.NewGuid().ToString("N")[..8]}",
                Email = externalUser.Email,
                PasswordHash = null,
                FullName = externalUser.FullName,
                AvatarUrl = externalUser.AvatarUrl,
                Status = true
            };
            externalProvider.ApplyExternalIdentity(user, externalUser);
            await CreateUserWithDefaultRoleAsync(user);
        }
        else
        {
            AuthUserGuard.EnsureActive(user);
            externalProvider.ApplyExternalIdentity(user, externalUser);
        }
        return await IssueAuthTokensAsync(user);
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordDto changePasswordDto)
    {
        ArgumentNullException.ThrowIfNull(changePasswordDto);
        if (string.IsNullOrEmpty(changePasswordDto.NewPassword) || changePasswordDto.NewPassword.Length < 6)
            throw new BadRequestException("Mật khẩu mới phải có ít nhất 6 ký tự.", ErrorCodes.AuthPasswordMinLength);

        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId)
            ?? throw new BadRequestException("User not found.", ErrorCodes.AuthUserNotFound);
        AuthUserGuard.EnsureActive(user);

        if (!string.IsNullOrEmpty(user.PasswordHash) &&
            (string.IsNullOrEmpty(changePasswordDto.OldPassword) || !BCrypt.Net.BCrypt.Verify(changePasswordDto.OldPassword, user.PasswordHash)))
            throw new BadRequestException("Mật khẩu cũ không chính xác.", ErrorCodes.AuthIncorrectOldPassword);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(changePasswordDto.NewPassword);
        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto) => _passwordResetService.ForgotPasswordAsync(dto);
    public Task<bool> ResetPasswordAsync(ResetPasswordDto dto) => _passwordResetService.ResetPasswordAsync(dto);

    public async Task<string> RefreshTokenAsync(Guid userId)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId)
            ?? throw new BadRequestException("User not found.", ErrorCodes.AuthUserNotFound);
        AuthUserGuard.EnsureActive(user, HttpStatusCode.Unauthorized);
        return await _jwtTokenService.GenerateAccessTokenAsync(user);
    }

    public async Task<AuthResultDto> RefreshAsync(RefreshTokenDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.AccessToken))
            throw new BadRequestException("Token không hợp lệ.", ErrorCodes.AuthInvalidToken);

        ClaimsPrincipal principal;
        try { principal = _jwtTokenService.GetPrincipalFromExpiredToken(dto.AccessToken); }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            throw new BadRequestException("Token không hợp lệ.", ErrorCodes.AuthInvalidToken);
        }

        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier) ?? principal.FindFirst(JwtRegisteredClaimNames.Sub);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            throw new BadRequestException("Token không hợp lệ.", ErrorCodes.AuthInvalidToken);

        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId)
            ?? throw new UnauthorizedException("Refresh Token không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidRefreshToken);

        if (!user.Status)
        {
            user.RefreshToken = null;
            user.RefreshTokenExpiry = null;
            _unitOfWork.Repository<User>().Update(user);
            await _unitOfWork.CompleteAsync();
            throw new UnauthorizedException("Tài khoản của bạn đã bị khóa.", ErrorCodes.AuthAccountLocked);
        }

        if (string.IsNullOrEmpty(user.RefreshToken) || string.IsNullOrEmpty(dto.RefreshToken) ||
            !user.RefreshTokenExpiry.HasValue || user.RefreshTokenExpiry.Value <= DateTime.UtcNow ||
            !AuthUserGuard.FixedTimeEquals(user.RefreshToken, dto.RefreshToken))
            throw new UnauthorizedException("Refresh Token không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidRefreshToken);

        return await IssueAuthTokensAsync(user);
    }

    public async Task<bool> LogoutAsync(Guid userId)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user == null)
        {
            return false;
        }

        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    public async Task<bool> LogoutWithTokensAsync(RefreshTokenDto dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.AccessToken) || string.IsNullOrWhiteSpace(dto.RefreshToken))
        {
            throw new UnauthorizedException("Thông tin phiên đăng nhập không hợp lệ.", ErrorCodes.AuthInvalidRefreshToken);
        }

        ClaimsPrincipal principal;
        try
        {
            principal = _jwtTokenService.GetPrincipalFromExpiredToken(dto.AccessToken);
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            throw new UnauthorizedException("Token không hợp lệ.", ErrorCodes.AuthInvalidToken);
        }

        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier) ?? principal.FindFirst(JwtRegisteredClaimNames.Sub);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            throw new UnauthorizedException("Token không hợp lệ.", ErrorCodes.AuthInvalidToken);
        }

        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user == null || string.IsNullOrEmpty(user.RefreshToken) ||
            !AuthUserGuard.FixedTimeEquals(user.RefreshToken, dto.RefreshToken))
        {
            throw new UnauthorizedException("Refresh Token không hợp lệ hoặc đã thu hồi.", ErrorCodes.AuthInvalidRefreshToken);
        }

        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;
        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();
        return true;
    }

    private async Task<User> VerifyPasswordCredentialsAsync(string identifier, string password, bool isAdminLogin)
    {
        var invalidMsg = isAdminLogin ? "Tài khoản hoặc mật khẩu không đúng." : "Invalid username/email or password.";
        var user = (await _unitOfWork.Repository<User>().FindAsync(u =>
            u.Username == identifier || u.Email == identifier || u.Phone == identifier)).FirstOrDefault()
            ?? throw new BadRequestException(invalidMsg, ErrorCodes.AuthInvalidCredentials);

        if (string.IsNullOrEmpty(user.PasswordHash))
            throw isAdminLogin
                ? new BadRequestException("Tài khoản không có mật khẩu hợp lệ.", ErrorCodes.AuthNoValidPassword)
                : new BadRequestException("Vui lòng đăng nhập bằng Google hoặc thiết lập mật khẩu qua Quên mật khẩu.", ErrorCodes.AuthGoogleLoginRequired);

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            throw new BadRequestException(invalidMsg, ErrorCodes.AuthInvalidCredentials);
        return user;
    }

    private async Task CreateUserWithDefaultRoleAsync(User user)
    {
        await _unitOfWork.Repository<User>().AddAsync(user);
        var defaultRole = (await _unitOfWork.Repository<Role>().FindAsync(r => r.RoleName == AppRoles.Default)).FirstOrDefault();
        if (defaultRole == null)
        {
            defaultRole = new Role { RoleName = AppRoles.Default, Description = "Người dùng cơ bản" };
            await _unitOfWork.Repository<Role>().AddAsync(defaultRole);
        }
        await _unitOfWork.Repository<UserRole>().AddAsync(new UserRole { UserId = user.Id, RoleId = defaultRole.Id });
        await _unitOfWork.CompleteAsync();
    }

    private async Task<AuthResultDto> IssueAuthTokensAsync(User user)
    {
        var token = await _jwtTokenService.GenerateAccessTokenAsync(user);
        var refreshToken = _jwtTokenService.GenerateRefreshToken();
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays);
        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();
        return new AuthResultDto { Token = token, RefreshToken = refreshToken };
    }
}
