using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using SportConnect.Application.DTOs.Auth;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.User;
using SportConnect.Application.Interfaces.External;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Application.Options;
using SportConnect.Application.Services.Auth;
using SportConnect.Application.Services.Bookings;
using SportConnect.Application.Services.Owner;
using SportConnect.Application.Services.Users;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;

namespace SportConnect.UnitTests.V1Wave3;

public class Wave3PhoneLinkAndMonthlyContractTests
{
    private static (User owner, Venue venue, Court court) SeedOwnerVenue(SportConnect.Infrastructure.Persistence.Context.MyDbContext db)
    {
        var owner = new User { Username = $"own_{Guid.NewGuid():N}"[..14], Email = $"{Guid.NewGuid():N}@o.com", FullName = "Chủ Sân" };
        var venue = new Venue
        {
            OwnerId = owner.Id,
            Name = "Sân Cầu Lông Thủ Đức",
            Address = "123 Võ Văn Ngân",
            OperatingStartHour = new TimeSpan(6, 0, 0),
            OperatingEndHour = new TimeSpan(22, 0, 0),
            Status = VenueStatuses.Active
        };
        var court = new Court { VenueId = venue.Id, CourtName = "Sân 1", SportType = "Cầu lông", Status = "AVAILABLE" };
        db.Roles.Add(new Role { RoleName = AppRoles.Default });
        db.Users.Add(owner);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        db.PriceRules.Add(new PriceRule
        {
            VenueId = venue.Id,
            DayOfWeek = null,
            StartHour = new TimeSpan(6, 0, 0),
            EndHour = new TimeSpan(22, 0, 0),
            Price = 100000m,
            SportType = "Cầu lông"
        });
        db.SaveChanges();
        return (owner, venue, court);
    }

    [Fact]
    public async Task OwnerWalkInBooking_LinksToAccountAutomaticallyOnRegister_AndPreservesBillName()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (owner, _, court) = SeedOwnerVenue(db);
        using var uow = new UnitOfWork(db);
        IPhoneBookingLinker linker = new PhoneBookingLinker(uow);
        var ownerBookingService = new OwnerBookingService(uow, new PricingRuleSelector(), phoneBookingLinker: linker);

        var start = VietnamTime.Now.Date.AddDays(2).AddHours(18);
        var created = await ownerBookingService.CreateOwnerBookingAsync(owner.Id, new CreateOwnerBookingDto
        {
            CourtId = court.Id,
            StartTime = start,
            EndTime = start.AddHours(2),
            CustomerName = "Anh Dương (Zalo)",
            CustomerPhone = "+84 912-345-678",
            Status = "CONFIRMED"
        });

        created.CustomerName.Should().Be("Anh Dương (Zalo)");
        created.CustomerPhone.Should().Be("0912345678");
        db.Bookings.Single(b => b.Id == created.Id).BookerId.Should().BeNull();

        // Khách đăng ký tài khoản với tên khác nhưng cùng SĐT
        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(j => j.GenerateAccessTokenAsync(It.IsAny<User>())).ReturnsAsync("access-token");
        var resetMock = new Mock<IPasswordResetService>();
        var authService = new AuthService(
            uow,
            Options.Create(new JwtSettings { SecretKey = "0123456789abcdef0123456789abcdef", ExpiryMinutes = 15 }),
            jwtMock.Object,
            resetMock.Object,
            Array.Empty<IExternalAuthProvider>(),
            linker);

        await authService.RegisterAsync(new RegisterDto
        {
            Username = "duong_player",
            Email = "duong@test.com",
            Password = "Password123!",
            FullName = "Trần Minh Dương",
            Phone = "0912 345 678"
        });

        var registeredUser = db.Users.Single(u => u.Username == "duong_player");
        registeredUser.Phone.Should().Be("0912345678");

        var bookingService = new BookingService(uow, new PricingRuleSelector());
        var myBookings = (await bookingService.GetMyBookingsAsync(registeredUser.Id)).ToList();
        myBookings.Should().ContainSingle(b => b.Id == created.Id);
        myBookings[0].CustomerName.Should().Be("Anh Dương (Zalo)");
    }

    [Fact]
    public async Task UserProfile_FirstTimePhoneAddLinksBookings_ButChangingExistingPhoneDoesNotStealNewOnes_AndRejectsDuplicatePhone()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (owner, _, court) = SeedOwnerVenue(db);
        var googleUser = new User { Username = "google_u", Email = "g@test.com", Phone = null };
        var otherUser = new User { Username = "other_u", Email = "other@test.com", Phone = "0988111222" };
        db.Users.AddRange(googleUser, otherUser);

        var start = VietnamTime.Now.Date.AddDays(3).AddHours(17);
        var unclaimed1 = new Booking { BookerId = null, CreatedByOwnerId = owner.Id, CourtId = court.Id, CustomerName = "Khách 1", CustomerPhone = "0909333444", StartTime = start, EndTime = start.AddHours(1), TotalPrice = 100000m, Status = "CONFIRMED" };
        var unclaimed2 = new Booking { BookerId = null, CreatedByOwnerId = owner.Id, CourtId = court.Id, CustomerName = "Khách 2", CustomerPhone = "0909555666", StartTime = start.AddHours(2), EndTime = start.AddHours(3), TotalPrice = 100000m, Status = "CONFIRMED" };
        db.Bookings.AddRange(unclaimed1, unclaimed2);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        IPhoneBookingLinker linker = new PhoneBookingLinker(uow);
        var profileService = new UserProfileService(uow, linker);

        // Duplicate phone rejected
        var dupEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            profileService.UpdateUserProfileAsync(googleUser.Id, new UpdateProfileDto { Phone = "+84 988 111 222" }));
        dupEx.ErrorCode.Should().Be(ErrorCodes.AuthPhoneAlreadyInUse);

        // First-time adding phone -> auto-links unclaimed1
        await profileService.UpdateUserProfileAsync(googleUser.Id, new UpdateProfileDto { Phone = "0909 333 444" });
        db.Bookings.Single(b => b.Id == unclaimed1.Id).BookerId.Should().Be(googleUser.Id);

        // Changing existing phone to another -> keeps unclaimed1 on googleUser and does NOT steal unclaimed2
        await profileService.UpdateUserProfileAsync(googleUser.Id, new UpdateProfileDto { Phone = "0909 555 666" });
        db.Bookings.Single(b => b.Id == unclaimed1.Id).BookerId.Should().Be(googleUser.Id);
        db.Bookings.Single(b => b.Id == unclaimed2.Id).BookerId.Should().BeNull();
    }

    [Fact]
    public async Task CreateMonthlyContract_SupportsSelectedSpecificDates_LinksByPhone_ChecksCourtBlocks_AndGeneratesInvoice()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var (owner, venue, court) = SeedOwnerVenue(db);
        var member = new User { Username = "clb_host", Email = "host@test.com", FullName = "Host CLB", Phone = "0933111222" };
        db.Users.Add(member);

        var d1 = VietnamTime.Now.Date.AddDays(5);
        var d2 = VietnamTime.Now.Date.AddDays(9);
        var d3 = VietnamTime.Now.Date.AddDays(14);
        var blockedDay = VietnamTime.Now.Date.AddDays(16);

        db.CourtBlocks.Add(new CourtBlock
        {
            VenueId = venue.Id,
            CourtId = court.Id,
            StartTime = blockedDay.AddHours(18),
            EndTime = blockedDay.AddHours(20),
            BlockType = "MAINTENANCE",
            CreatedByOwnerId = owner.Id
        });
        await db.SaveChangesAsync();

        var ops = new OwnerOperationsService(db);

        // Selecting a blocked date -> rejected
        var blockEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            ops.CreateMonthlyContractAsync(venue.Id, owner.Id, new CreateMonthlyContractDto
            {
                CourtId = court.Id,
                CustomerName = "CLB Cầu Lông Tối",
                CustomerPhone = "+84 933 111 222",
                SelectedDates = [d1, blockedDay],
                StartHour = "18:00",
                EndHour = "20:00",
                TotalPrice = 400000m,
                Status = "PAID"
            }));
        blockEx.ErrorCode.Should().Be(ErrorCodes.BookingSlotBlocked);

        // Valid specific dates -> creates 1 contract + 3 linked individual Bookings
        var contract = await ops.CreateMonthlyContractAsync(venue.Id, owner.Id, new CreateMonthlyContractDto
        {
            CourtId = court.Id,
            CustomerName = "CLB Cầu Lông Tối",
            CustomerPhone = "+84 933 111 222",
            SelectedDates = [d1, d2, d3],
            StartHour = "18:00",
            EndHour = "20:00",
            TotalPrice = 600000m,
            Status = "PAID"
        });

        contract.GeneratedBookingsCount.Should().Be(3);
        contract.SelectedDates.Should().HaveCount(3);
        contract.BookerId.Should().Be(member.Id);
        contract.IsLinkedAccount.Should().BeTrue();

        var childBookings = db.Bookings.Where(b => b.MonthlyContractId == contract.Id).ToList();
        childBookings.Should().HaveCount(3);
        childBookings.Should().OnlyContain(b =>
            b.BookerId == member.Id &&
            b.CreatedByOwnerId == owner.Id &&
            b.CustomerName == "CLB Cầu Lông Tối" &&
            b.CustomerPhone == "0933111222" &&
            b.Status == "CONFIRMED");

        // CRM includes fixed-contract customer & analytics reflects exact revenue when 1 session is cancelled
        childBookings[0].Status = "CANCELLED";
        await db.SaveChangesAsync();

        var customers = await ops.GetCustomersAsync(venue.Id, owner.Id);
        customers.Should().ContainSingle(c => c.UserId == member.Id && c.TotalBookings == 2 && c.TotalSpend == 400000m);

        var analytics = await ops.GetAnalyticsAsync(venue.Id, owner.Id, d1.AddDays(-1), d3.AddDays(1));
        analytics.MonthlyContractRevenue.Should().Be(400000m);
        analytics.BookingRevenue.Should().Be(0m);
        analytics.TotalRevenue.Should().Be(400000m);

        var invoice = await ops.GetMonthlyContractInvoiceAsync(venue.Id, contract.Id, owner.Id);
        invoice.OriginalTotalPrice.Should().Be(600000m);
        invoice.ActiveCourtAmount.Should().Be(400000m);
        invoice.Sessions.Should().HaveCount(3);
    }
}
