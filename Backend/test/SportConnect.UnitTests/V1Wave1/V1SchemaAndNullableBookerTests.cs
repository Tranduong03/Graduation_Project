using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SportConnect.Application.Services.Bookings;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;

namespace SportConnect.UnitTests.V1Wave1;

public class V1SchemaAndNullableBookerTests
{
    [Fact]
    public async Task DbContext_PersistsUnlinkedWalkInBooking_CourtBlocks_AndVenueReports()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var owner = new User { Username = "owner1", Email = "o1@test.com" };
        var reporter = new User { Username = "user1", Email = "u1@test.com", Gender = "MALE", ExperienceMonths = 18 };
        var venue = new Venue
        {
            OwnerId = owner.Id,
            Name = "Sân Cầu Lông A",
            Address = "Thủ Đức",
            AllowOnlineBooking = false,
            ZaloContact = "0909123456"
        };
        var court = new Court { VenueId = venue.Id, CourtName = "Sân 1", SportType = "Cầu lông" };

        db.Users.AddRange(owner, reporter);
        db.Venues.Add(venue);
        db.Courts.Add(court);

        var walkInBooking = new Booking
        {
            BookerId = null,
            CreatedByOwnerId = owner.Id,
            CourtId = court.Id,
            CustomerName = "Anh Minh (Zalo)",
            CustomerPhone = "0912345678",
            StartTime = DateTime.UtcNow.AddDays(1),
            EndTime = DateTime.UtcNow.AddDays(1).AddHours(2),
            TotalPrice = 200000m,
            Status = "CONFIRMED"
        };
        var venueWideBlock = new CourtBlock
        {
            VenueId = venue.Id,
            CourtId = null,
            StartTime = DateTime.UtcNow.AddDays(2),
            EndTime = DateTime.UtcNow.AddDays(2).AddHours(3),
            BlockType = "MAINTENANCE",
            Reason = "Thay đèn toàn sân",
            CreatedByOwnerId = owner.Id
        };
        var courtSpecificBlock = new CourtBlock
        {
            VenueId = venue.Id,
            CourtId = court.Id,
            StartTime = DateTime.UtcNow.AddDays(3),
            EndTime = DateTime.UtcNow.AddDays(3).AddHours(1),
            BlockType = "PRIVATE",
            CreatedByOwnerId = owner.Id
        };
        var generalFeedback = new VenueReport
        {
            ReporterId = reporter.Id,
            VenueId = null,
            Category = ReportConstants.CategoryGeneralFeedback,
            Description = "Góp ý chung về ứng dụng"
        };
        var venueViolation = new VenueReport
        {
            ReporterId = reporter.Id,
            VenueId = venue.Id,
            BookingId = walkInBooking.Id,
            Category = ReportConstants.CategoryFraud,
            Description = "Báo cáo vi phạm sân"
        };

        db.Bookings.Add(walkInBooking);
        db.CourtBlocks.AddRange(venueWideBlock, courtSpecificBlock);
        db.VenueReports.AddRange(generalFeedback, venueViolation);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var savedBooking = await uow.Repository<Booking>().GetByIdAsync(walkInBooking.Id);
        savedBooking.Should().NotBeNull();
        savedBooking!.BookerId.Should().BeNull();
        savedBooking.CustomerPhone.Should().Be("0912345678");

        var savedBlocks = (await uow.ReadRepository<CourtBlock>().FindAsync(b => b.VenueId == venue.Id)).ToList();
        savedBlocks.Should().HaveCount(2);
        savedBlocks.Should().Contain(b => b.CourtId == null);
        savedBlocks.Should().Contain(b => b.CourtId == court.Id);

        var savedReports = (await uow.ReadRepository<VenueReport>().FindAsync(r => r.ReporterId == reporter.Id)).ToList();
        savedReports.Should().HaveCount(2);
        savedReports.Should().Contain(r => r.VenueId == null);
        savedReports.Should().Contain(r => r.VenueId == venue.Id && r.BookingId == walkInBooking.Id);
    }

    [Fact]
    public void DbContextModel_DefinesFilteredUniqueIndexOnUserPhone_AndNullableBookingBooker()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userEntity = db.Model.FindEntityType(typeof(User))!;
        var phoneIndex = userEntity.GetIndexes().FirstOrDefault(i => i.GetDatabaseName() == "UX_Users_phone");
        phoneIndex.Should().NotBeNull();
        phoneIndex!.IsUnique.Should().BeTrue();
        phoneIndex.GetFilter().Should().Contain("[phone] IS NOT NULL");

        var bookingEntity = db.Model.FindEntityType(typeof(Booking))!;
        bookingEntity.FindProperty(nameof(Booking.BookerId))!.IsNullable.Should().BeTrue();
    }

    [Fact]
    public async Task BookingDtoMapper_And_AdminModeration_HandleNullBookerIdGracefully()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var owner = new User { Username = "owner_null", Email = "on@test.com" };
        var venue = new Venue { OwnerId = owner.Id, Name = "Sân A", Address = "Q9" };
        var court = new Court { VenueId = venue.Id, CourtName = "Sân 1" };
        var walkIn = new Booking
        {
            BookerId = null,
            CreatedByOwnerId = owner.Id,
            CourtId = court.Id,
            CustomerName = "Khách Vãng Lai",
            CustomerPhone = "0988777666",
            StartTime = DateTime.UtcNow.AddHours(2),
            EndTime = DateTime.UtcNow.AddHours(3),
            TotalPrice = 120000m,
            Status = "CONFIRMED",
            CancelReason = null
        };
        db.Users.Add(owner);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        db.Bookings.Add(walkIn);
        await db.SaveChangesAsync();

        using var uow = new UnitOfWork(db);
        var mapped = await BookingDtoMapper.MapToDtosAsync(uow, new[] { walkIn }, includeBookerDetails: true);
        mapped.Should().ContainSingle();
        mapped[0].BookerName.Should().Be("Khách Vãng Lai");
        mapped[0].BookerPhone.Should().Be("0988777666");
        mapped[0].CustomerName.Should().Be("Khách Vãng Lai");

        var moderation = new AdminModerationService(db);
        var (adminItems, total) = await moderation.GetBookingsPagedAsync("0988777666", null, null, null, null, 1, 10);
        total.Should().Be(1);
        adminItems[0].BookerId.Should().BeNull();
        adminItems[0].BookerName.Should().Be("Khách Vãng Lai");
        adminItems[0].BookerPhone.Should().Be("0988777666");
    }

    [Fact]
    public async Task OwnerOperationsService_GetCustomersAsync_GroupsUnlinkedWalkInCustomersByPhone()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var owner = new User { Username = "owner_crm", Email = "oc@test.com" };
        var venue = new Venue { OwnerId = owner.Id, Name = "Sân CRM", Address = "Q1" };
        var court = new Court { VenueId = venue.Id, CourtName = "Sân 1" };
        db.Users.Add(owner);
        db.Venues.Add(venue);
        db.Courts.Add(court);
        db.Bookings.AddRange(
            new Booking
            {
                BookerId = null,
                CreatedByOwnerId = owner.Id,
                CourtId = court.Id,
                CustomerName = "Chị Lan",
                CustomerPhone = "0901112222",
                StartTime = DateTime.UtcNow.AddHours(1),
                EndTime = DateTime.UtcNow.AddHours(2),
                TotalPrice = 100000m,
                Status = "CONFIRMED"
            },
            new Booking
            {
                BookerId = null,
                CreatedByOwnerId = owner.Id,
                CourtId = court.Id,
                CustomerName = "Chị Lan",
                CustomerPhone = "0901112222",
                StartTime = DateTime.UtcNow.AddDays(1),
                EndTime = DateTime.UtcNow.AddDays(1).AddHours(1),
                TotalPrice = 150000m,
                Status = "CONFIRMED"
            });
        await db.SaveChangesAsync();

        var ops = new OwnerOperationsService(db);
        var customers = await ops.GetCustomersAsync(venue.Id, owner.Id);
        customers.Should().ContainSingle();
        customers[0].UserId.Should().BeNull();
        customers[0].IsLinkedAccount.Should().BeFalse();
        customers[0].Name.Should().Be("Chị Lan");
        customers[0].Phone.Should().Be("0901112222");
        customers[0].TotalBookings.Should().Be(2);
        customers[0].TotalSpend.Should().Be(250000m);
    }
}
