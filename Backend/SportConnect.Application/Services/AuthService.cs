using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Application.Interfaces;
using SportConnect.Application.Options;
using SportConnect.Core.Entities;
using SportConnect.Core.Constants;
using SportConnect.Core.Exceptions;

namespace SportConnect.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly JwtSettings _jwtSettings;
    private readonly IEmailService _emailService;
    private readonly AdminSettings _adminSettings;

    public AuthService(
        IUnitOfWork unitOfWork,
        IOptions<JwtSettings> jwtOptions,
        IEmailService emailService,
        IOptions<AdminSettings> adminOptions)
    {
        _unitOfWork = unitOfWork;
        _jwtSettings = jwtOptions.Value;
        _emailService = emailService;
        _adminSettings = adminOptions.Value;
    }

    public async Task<AuthResultDto> LoginAsync(LoginDto loginDto)
    {
        var users = await _unitOfWork.Repository<User>().FindAsync(u => 
            u.Username == loginDto.UsernameOrEmail || u.Email == loginDto.UsernameOrEmail || u.Phone == loginDto.UsernameOrEmail);
        
        var user = users.FirstOrDefault();

        if (user == null)
        {
            throw new BadRequestException("Invalid username/email or password.", ErrorCodes.AuthInvalidCredentials);
        }

        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new BadRequestException("Vui lòng đăng nhập bằng Google hoặc thiết lập mật khẩu qua Quên mật khẩu.", ErrorCodes.AuthGoogleLoginRequired);
        }

        if (!BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
        {
            throw new BadRequestException("Invalid username/email or password.", ErrorCodes.AuthInvalidCredentials);
        }

        EnsureUserIsActive(user);

        var token = await GenerateJwtTokenAsync(user);
        var refreshToken = GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        var expiryDays = _jwtSettings.RefreshTokenExpiryDays;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(expiryDays);

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        return new AuthResultDto { Token = token, RefreshToken = refreshToken };
    }

    public async Task<AuthResultDto> AdminLoginAsync(AdminLoginDto adminLoginDto)
    {
        var expectedKey = _adminSettings.SecretKey;
        var providedKey = adminLoginDto?.AdminKey;
        if (string.IsNullOrWhiteSpace(expectedKey) ||
            expectedKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrEmpty(providedKey) ||
            !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(providedKey)),
                SHA256.HashData(Encoding.UTF8.GetBytes(expectedKey))))
        {
            throw new UnauthorizedException("Admin key không hợp lệ.", ErrorCodes.AuthInvalidAdminKey);
        }

        if (string.IsNullOrWhiteSpace(adminLoginDto!.Username) || string.IsNullOrEmpty(adminLoginDto.Password))
        {
            throw new BadRequestException("Tài khoản hoặc mật khẩu không đúng.", ErrorCodes.AuthInvalidCredentials);
        }

        var identifier = adminLoginDto.Username;
        var users = await _unitOfWork.Repository<User>().FindAsync(u => 
            u.Username == identifier || u.Email == identifier || u.Phone == identifier);
        
        var user = users.FirstOrDefault();

        if (user == null)
        {
            throw new BadRequestException("Tài khoản hoặc mật khẩu không đúng.", ErrorCodes.AuthInvalidCredentials);
        }

        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            throw new BadRequestException("Tài khoản không có mật khẩu hợp lệ.", ErrorCodes.AuthNoValidPassword);
        }

        if (!BCrypt.Net.BCrypt.Verify(adminLoginDto.Password, user.PasswordHash))
        {
            throw new BadRequestException("Tài khoản hoặc mật khẩu không đúng.", ErrorCodes.AuthInvalidCredentials);
        }

        EnsureUserIsActive(user);

        // Kiểm tra Role Admin
        var userRoles = await _unitOfWork.Repository<UserRole>().FindAsync(ur => ur.UserId == user.Id);
        user.UserRoles = userRoles.ToList();
        
        bool isAdmin = false;
        foreach (var userRole in user.UserRoles)
        {
            userRole.Role = (await _unitOfWork.Repository<Role>().GetByIdAsync(userRole.RoleId))!;
            if (userRole.Role != null && userRole.Role.RoleName == AppRoles.Admin)
            {
                isAdmin = true;
            }
        }

        if (!isAdmin)
        {
            throw new BadRequestException("Bạn không có quyền truy cập trang quản trị.", ErrorCodes.AuthAdminForbidden);
        }

        var token = await GenerateJwtTokenAsync(user);
        var refreshToken = GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        var expiryDays = _jwtSettings.RefreshTokenExpiryDays;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(expiryDays);

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        return new AuthResultDto { Token = token, RefreshToken = refreshToken };
    }


    public async Task<AuthResultDto> RegisterAsync(RegisterDto registerDto)
    {
        if (string.IsNullOrEmpty(registerDto.Email) && string.IsNullOrEmpty(registerDto.Phone))
        {
            throw new BadRequestException("Vui lòng nhập Email hoặc Số điện thoại.", ErrorCodes.AuthProvideEmailOrPhone);
        }

        var existingUsers = await _unitOfWork.Repository<User>().FindAsync(u => 
            u.Username == registerDto.Username || 
            (!string.IsNullOrEmpty(registerDto.Email) && u.Email == registerDto.Email) || 
            (!string.IsNullOrEmpty(registerDto.Phone) && u.Phone == registerDto.Phone));
            
        if (existingUsers.Any())
        {
            throw new BadRequestException("Username, Email hoặc Số điện thoại đã tồn tại.", ErrorCodes.AuthDuplicateAccount);
        }

        var defaultAvatars = new[]
        {
            "/icon/avata_boy_1.avif",
            "/icon/avata_boy_2.jpg",
            "/icon/avata_girl_1.jpg",
            "/icon/avata_girl_2.avif"
        };
        var charSum = 0;
        foreach (var c in registerDto.Username) charSum += c;
        var avatarIndex = charSum % defaultAvatars.Length;

        var user = new User
        {
            Username = registerDto.Username,
            Email = registerDto.Email ?? string.Empty,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
            FullName = registerDto.FullName,
            Phone = registerDto.Phone,
            AvatarUrl = defaultAvatars[avatarIndex]
        };

        await _unitOfWork.Repository<User>().AddAsync(user);

        var roles = await _unitOfWork.Repository<Role>().FindAsync(r => r.RoleName == AppRoles.Default);
        var defaultRole = roles.FirstOrDefault();
        if (defaultRole == null)
        {
            defaultRole = new Role { RoleName = AppRoles.Default, Description = "Người dùng cơ bản" };
            await _unitOfWork.Repository<Role>().AddAsync(defaultRole);
        }

        await _unitOfWork.Repository<UserRole>().AddAsync(new UserRole
        {
            UserId = user.Id,
            RoleId = defaultRole.Id
        });

        await _unitOfWork.CompleteAsync();

        var token = await GenerateJwtTokenAsync(user);
        var refreshToken = GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        var expiryDays = _jwtSettings.RefreshTokenExpiryDays;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(expiryDays);

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        return new AuthResultDto { Token = token, RefreshToken = refreshToken };
    }

    public async Task<AuthResultDto> GoogleLoginAsync(GoogleLoginDto googleLoginDto)
    {
        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", googleLoginDto.Token);

        var response = await httpClient.GetAsync("https://www.googleapis.com/oauth2/v3/userinfo");
        if (!response.IsSuccessStatusCode)
        {
            throw new BadRequestException("Invalid Google token.", ErrorCodes.AuthInvalidGoogleToken);
        }

        var content = await response.Content.ReadAsStringAsync();
        var payload = JsonSerializer.Deserialize<JsonElement>(content);

        var email = payload.GetProperty("email").GetString();
        var name = payload.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : string.Empty;
        var picture = payload.TryGetProperty("picture", out var picProp) ? picProp.GetString() : string.Empty;
        var googleId = payload.TryGetProperty("sub", out var subProp) ? subProp.GetString() : string.Empty;

        if (string.IsNullOrEmpty(email))
        {
            throw new BadRequestException("Google token did not contain an email.", ErrorCodes.AuthGoogleEmailMissing);
        }

        var existingUsers = await _unitOfWork.Repository<User>().FindAsync(u => u.Email == email);
        var user = existingUsers.FirstOrDefault();

        if (user == null)
        {
            user = new User
            {
                Username = email.Split('@')[0] + Guid.NewGuid().ToString().Substring(0, 4),
                Email = email,
                PasswordHash = null,
                GoogleId = googleId,
                FullName = name,
                AvatarUrl = picture,
                Status = true
            };
            await _unitOfWork.Repository<User>().AddAsync(user);

            var roles = await _unitOfWork.Repository<Role>().FindAsync(r => r.RoleName == AppRoles.Default);
            var defaultRole = roles.FirstOrDefault();
            if (defaultRole == null)
            {
                defaultRole = new Role { RoleName = AppRoles.Default, Description = "Người dùng cơ bản" };
                await _unitOfWork.Repository<Role>().AddAsync(defaultRole);
            }

            await _unitOfWork.Repository<UserRole>().AddAsync(new UserRole
            {
                UserId = user.Id,
                RoleId = defaultRole.Id
            });

            await _unitOfWork.CompleteAsync();
        }
        else
        {
            EnsureUserIsActive(user);

            // If user already exists but has no googleId, link the account
            if (string.IsNullOrEmpty(user.GoogleId))
            {
                user.GoogleId = googleId;
                _unitOfWork.Repository<User>().Update(user);
                await _unitOfWork.CompleteAsync();
            }
        }

        var token = await GenerateJwtTokenAsync(user);
        var refreshToken = GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        var expiryDays = _jwtSettings.RefreshTokenExpiryDays;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(expiryDays);

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        return new AuthResultDto { Token = token, RefreshToken = refreshToken };
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordDto changePasswordDto)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user == null)
        {
            throw new BadRequestException("User not found.", ErrorCodes.AuthUserNotFound);
        }

        EnsureUserIsActive(user);

        // If user does not have a password (e.g. Google Login only), allow them to set one without OldPassword
        if (!string.IsNullOrEmpty(user.PasswordHash))
        {
            if (string.IsNullOrEmpty(changePasswordDto.OldPassword) || !BCrypt.Net.BCrypt.Verify(changePasswordDto.OldPassword, user.PasswordHash))
            {
                throw new BadRequestException("Mật khẩu cũ không chính xác.", ErrorCodes.AuthIncorrectOldPassword);
            }
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(changePasswordDto.NewPassword);
        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        return true;
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var email = dto.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new BadRequestException("Email không được để trống.", ErrorCodes.AuthEmailRequired);
        }

        var users = await _unitOfWork.Repository<User>().FindAsync(u => u.Email == email);
        var user = users.FirstOrDefault();

        // Không tiết lộ sự tồn tại hay trạng thái tài khoản; chỉ gửi OTP khi tài khoản hợp lệ và đang hoạt động.
        if (user == null || !user.Status)
        {
            return true;
        }

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString("D6");
        user.PasswordResetTokenHash = ComputeResetTokenHash(user.Id, otp);
        user.PasswordResetTokenExpiry = DateTime.UtcNow.AddMinutes(15);

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        string subject = "Mã xác thực đặt lại mật khẩu - SportConnect";
        string body = $@"
            <h3>Xin chào {user.FullName ?? user.Username},</h3>
            <p>Bạn đã yêu cầu đặt lại mật khẩu. Mã xác thực (OTP) của bạn là:</p>
            <p style=""font-size:24px;font-weight:bold;letter-spacing:4px;"">{otp}</p>
            <p>Mã có hiệu lực trong <strong>15 phút</strong>. Mật khẩu hiện tại của bạn sẽ chỉ thay đổi sau khi bạn nhập mã xác thực này.</p>
            <p>Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email.</p>
            <p>Trân trọng,<br>Đội ngũ SportConnect</p>";

        try
        {
            await _emailService.SendEmailAsync(user.Email, subject, body);
        }
        catch
        {
            user.PasswordResetTokenHash = null;
            user.PasswordResetTokenExpiry = null;
            _unitOfWork.Repository<User>().Update(user);
            await _unitOfWork.CompleteAsync();
            throw;
        }

        return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var email = dto.Email?.Trim();
        var otp = dto.Otp?.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otp))
        {
            throw new BadRequestException("Mã xác thực không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidOrExpiredOtp);
        }

        if (string.IsNullOrEmpty(dto.NewPassword) || dto.NewPassword.Length < 6)
        {
            throw new BadRequestException("Mật khẩu mới phải có ít nhất 6 ký tự.", ErrorCodes.AuthPasswordMinLength);
        }

        var users = await _unitOfWork.Repository<User>().FindAsync(u => u.Email == email);
        var user = users.FirstOrDefault();

        if (user == null ||
            string.IsNullOrEmpty(user.PasswordResetTokenHash) ||
            !user.PasswordResetTokenExpiry.HasValue ||
            user.PasswordResetTokenExpiry.Value <= DateTime.UtcNow)
        {
            throw new BadRequestException("Mã xác thực không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidOrExpiredOtp);
        }

        EnsureUserIsActive(user);

        var expectedHashBytes = Encoding.UTF8.GetBytes(user.PasswordResetTokenHash);
        var actualHashBytes = Encoding.UTF8.GetBytes(ComputeResetTokenHash(user.Id, otp));

        if (expectedHashBytes.Length != actualHashBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedHashBytes, actualHashBytes))
        {
            throw new BadRequestException("Mã xác thực không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidOrExpiredOtp);
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenExpiry = null;
        user.RefreshToken = null;
        user.RefreshTokenExpiry = null;

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        return true;
    }

    public async Task<string> RefreshTokenAsync(Guid userId)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user == null) throw new BadRequestException("User not found.", ErrorCodes.AuthUserNotFound);
        EnsureUserIsActive(user, HttpStatusCode.Unauthorized);
        // GenerateJwtTokenAsync sẽ load roles mới nhất từ DB
        return await GenerateJwtTokenAsync(user);
    }

    private async Task<string> GenerateJwtTokenAsync(User user)
    {
        var secretKey = _jwtSettings.SecretKey;

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username ?? ""),
            new Claim("FullName", user.FullName ?? ""),
            new Claim("AvatarUrl", user.AvatarUrl ?? ""),
            new Claim("Phone", user.Phone ?? "")
        };

        // Fix N+1: load all roles in one query, then look up in memory
        var userRoles = (await _unitOfWork.Repository<UserRole>().FindAsync(ur => ur.UserId == user.Id)).ToList();
        if (userRoles.Any())
        {
            var roleIds = userRoles.Select(ur => ur.RoleId).ToHashSet();
            var roles = await _unitOfWork.Repository<Role>().FindAsync(r => roleIds.Contains(r.Id));
            var rolesById = roles.ToDictionary(r => r.Id);
            foreach (var userRole in userRoles)
            {
                if (rolesById.TryGetValue(userRole.RoleId, out var role))
                    claims.Add(new Claim(ClaimTypes.Role, role.RoleName));
            }
        }

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task<AuthResultDto> RefreshAsync(RefreshTokenDto dto)
    {
        var principal = GetPrincipalFromExpiredToken(dto.AccessToken);
        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            throw new BadRequestException("Token không hợp lệ.", ErrorCodes.AuthInvalidToken);
        }

        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user == null)
        {
            throw new UnauthorizedException("Refresh Token không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidRefreshToken);
        }

        if (!user.Status)
        {
            user.RefreshToken = null;
            user.RefreshTokenExpiry = null;
            _unitOfWork.Repository<User>().Update(user);
            await _unitOfWork.CompleteAsync();
            throw new UnauthorizedException("Tài khoản của bạn đã bị khóa.", ErrorCodes.AuthAccountLocked);
        }

        if (user.RefreshToken != dto.RefreshToken || user.RefreshTokenExpiry <= DateTime.UtcNow)
        {
            throw new UnauthorizedException("Refresh Token không hợp lệ hoặc đã hết hạn.", ErrorCodes.AuthInvalidRefreshToken);
        }

        var newAccessToken = await GenerateJwtTokenAsync(user);
        var newRefreshToken = GenerateRefreshToken();

        user.RefreshToken = newRefreshToken;
        var expiryDays = _jwtSettings.RefreshTokenExpiryDays;
        user.RefreshTokenExpiry = DateTime.UtcNow.AddDays(expiryDays);

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.CompleteAsync();

        return new AuthResultDto
        {
            Token = newAccessToken,
            RefreshToken = newRefreshToken
        };
    }

    private static void EnsureUserIsActive(User user, HttpStatusCode statusCode = HttpStatusCode.Forbidden)
    {
        if (!user.Status)
        {
            if (statusCode == HttpStatusCode.Unauthorized)
            {
                throw new UnauthorizedException("Tài khoản của bạn đã bị khóa.", ErrorCodes.AuthAccountLocked);
            }

            if (statusCode == HttpStatusCode.Forbidden)
            {
                throw new ForbiddenException("Tài khoản của bạn đã bị khóa.", ErrorCodes.AuthAccountLocked);
            }

            throw new AppException("Tài khoản của bạn đã bị khóa.", statusCode, ErrorCodes.AuthAccountLocked);
        }
    }

    private string ComputeResetTokenHash(Guid userId, string otp)
    {
        var secretKey = _jwtSettings.SecretKey;
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException("Missing JwtSettings:SecretKey configuration.");
        }

        var keyBytes = Encoding.UTF8.GetBytes(secretKey);
        var payloadBytes = Encoding.UTF8.GetBytes($"{userId:N}:{otp}");
        using var hmac = new HMACSHA256(keyBytes);
        return Convert.ToHexString(hmac.ComputeHash(payloadBytes));
    }

    private string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    private ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
    {
        var secretKey = _jwtSettings.SecretKey;

        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = true,
            ValidateIssuer = true,
            ValidIssuer = _jwtSettings.Issuer,
            ValidAudience = _jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ValidateLifetime = false // Cho phép token đã hết hạn
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out var securityToken);
        var jwtSecurityToken = securityToken as JwtSecurityToken;
        if (jwtSecurityToken == null || !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            throw new SecurityTokenException("Token không hợp lệ.");

        return principal;
    }
}
