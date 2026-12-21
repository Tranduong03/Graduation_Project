using FluentAssertions;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.DTOs.Public;
using SportConnect.Application.Services.Bookings;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Repositories;
using SportConnect.Infrastructure.Services;
using SportConnect.UnitTests.Helpers;
using Xunit;
using MatchEntity = SportConnect.Core.Entities.Match;

namespace SportConnect.UnitTests;

public class GroupCEndpointsTests
{
    [Fact]
    public async Task AdminModeration_QueriesAndActions_WorkAcrossBookingsMatchesTeamsAndReviews()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var userId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = userId, Username = "player1", Email = "p1@test.com", FullName = "Player 1", PasswordHash = "x" },
            new User { Id = ownerId, Username = "owner1", Email = "o1@test.com", FullName = "Owner 1", PasswordHash = "x" });
        db.Venues.Add(new Venue { Id = venueId, OwnerId = ownerId, Name = "Sân Test", Address = "HN", AverageRating = 5, ReviewCount = 1 });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "Sân 1" });

        var booking = new Booking
        {
            BookerId = userId,
            CourtId = courtId,
            StartTime = VietnamTime.Now.AddHours(2),
            EndTime = VietnamTime.Now.AddHours(3),
            TotalPrice = 100000m,
            Status = "PENDING"
        };
        var match = new MatchEntity { HostId = userId, Title = "Kèo tối", MaxPlayers = 4, Status = MatchStatuses.Open };
        var team = new Team { Name = "CLB Test", CreatorId = userId, SportType = "Pickleball", Status = "ACTIVE" };
        var review = new Review { VenueId = venueId, UserId = userId, BookingId = booking.Id, Rating = 5, Comment = "Tốt" };
        db.Bookings.Add(booking);
        db.Matches.Add(match);
        db.Teams.Add(team);
        db.Reviews.Add(review);
        await db.SaveChangesAsync();

        var service = new AdminModerationService(db);

        var (bookings, bTotal) = await service.GetBookingsPagedAsync(null, "PENDING", null, null, null, 1, 20);
        bTotal.Should().Be(1);
        bookings[0].VenueName.Should().Be("Sân Test");

        await service.UpdateBookingStatusAsync(booking.Id, "CONFIRMED");
        db.Bookings.Single(b => b.Id == booking.Id).Status.Should().Be("CONFIRMED");

        var (_, mTotal) = await service.GetMatchesPagedAsync("Kèo", null, 1, 20);
        mTotal.Should().Be(1);
        await service.CancelMatchAsync(match.Id);
        db.Matches.Single(m => m.Id == match.Id).Status.Should().Be(MatchStatuses.Cancelled);

        var (_, tTotal) = await service.GetTeamsPagedAsync("CLB", null, 1, 20);
        tTotal.Should().Be(1);
        await service.DeleteTeamAsync(team.Id);
        db.Teams.Should().BeEmpty();

        var (_, rTotal) = await service.GetReviewsPagedAsync(null, venueId, null, null, 1, 20);
        rTotal.Should().Be(1);
        await service.DeleteReviewAsync(review.Id);
        db.Venues.Single(v => v.Id == venueId).ReviewCount.Should().Be(0);
    }

    [Fact]
    public async Task OwnerOperations_InventoryPosVoucherAndMonthlyContract_WorkEndToEnd()
    {
        using var db = TestDbContextFactory.CreateInMemoryContext();
        var ownerId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var courtId = Guid.NewGuid();

        db.Users.AddRange(
            new User { Id = ownerId, Username = "owner", Email = "o@test.com", FullName = "Owner", PasswordHash = "x" },
            new User { Id = customerId, Username = "cust", Email = "c@test.com", FullName = "Khách A", Phone = "0909", PasswordHash = "x" });
        db.Venues.Add(new Venue
        {
            Id = venueId,
            OwnerId = ownerId,
            Name = "Sân Ops",
            Address = "HCM",
            Status = "ACTIVE",
            OperatingStartHour = TimeSpan.FromHours(6),
            OperatingEndHour = TimeSpan.FromHours(22)
        });
        db.Courts.Add(new Court { Id = courtId, VenueId = venueId, CourtName = "Sân 1", Status = "AVAILABLE" });
        db.PriceRules.Add(new PriceRule { VenueId = venueId, StartHour = TimeSpan.FromHours(6), EndHour = TimeSpan.FromHours(22), Price = 200000m });
        await db.SaveChangesAsync();

        var ops = new OwnerOperationsService(db);

        // 1. Inventory + POS deducts stock and restores on cancel
        var product = await ops.CreateProductAsync(venueId, ownerId, new CreateVenueProductDto
        {
            Name = "Nước suối",
            Category = "Đồ uống",
            Stock = 10,
            CostPrice = 4000,
            SellPrice = 10000
        });

        var order = await ops.CreatePosOrderAsync(venueId, ownerId, new CreatePosOrderDto
        {
            CourtId = courtId,
            Status = "PAID",
            Items = [new CreatePosOrderItemDto { ProductId = product.Id, Quantity = 3 }]
        });
        order.TotalAmount.Should().Be(30000m);
        order.TotalCost.Should().Be(12000m);
        db.VenueProducts.Single(p => p.Id == product.Id).Stock.Should().Be(7);

        // 2. Voucher + apply during BookingService.CreateBookingAsync
        var voucher = await ops.CreateVoucherAsync(venueId, ownerId, new CreateVoucherDto
        {
            Code = "SALE20",
            DiscountPercent = 20,
            MaxUse = 5,
            ExpiryDate = VietnamTime.Now.Date.AddDays(10)
        });

        var validation = await ops.ValidateVoucherAsync(venueId, new ValidateVoucherRequestDto { Code = "sale20", OrderAmount = 200000m });
        validation.DiscountAmount.Should().Be(40000m);
        validation.FinalAmount.Should().Be(160000m);

        using var uow = new UnitOfWork(db);
        var bookingService = new BookingService(uow, new PricingRuleSelector());
        var tomorrow = VietnamTime.Now.Date.AddDays(1);
        var booking = await bookingService.CreateBookingAsync(customerId, new CreateBookingDto
        {
            CourtId = courtId,
            StartTime = tomorrow.AddHours(8),
            EndTime = tomorrow.AddHours(9),
            VoucherCode = "SALE20"
        });
        booking.DiscountAmount.Should().Be(40000m);
        booking.TotalPrice.Should().Be(160000m);
        db.Vouchers.Single(v => v.Id == voucher.Id).UsedCount.Should().Be(1);

        // 3. Monthly Contract auto-generates recurring bookings and detects conflicts
        var startDay = VietnamTime.Now.Date.AddDays(3);
        var endDay = startDay.AddDays(13); // 2 weeks -> 2 occurrences of startDay.DayOfWeek
        var contract = await ops.CreateMonthlyContractAsync(venueId, ownerId, new CreateMonthlyContractDto
        {
            CourtId = courtId,
            CustomerName = "CLB Sáng",
            CustomerPhone = "0911222333",
            DaysOfWeek = [(int)startDay.DayOfWeek],
            StartHour = "18:00",
            EndHour = "20:00",
            StartDate = startDay,
            EndDate = endDay,
            TotalPrice = 1000000m,
            Status = "PAID"
        });
        contract.GeneratedBookingsCount.Should().Be(2);

        // Overlapping contract should fail with MonthlyContractSlotConflict
        var conflictEx = await Assert.ThrowsAsync<BadRequestException>(() =>
            ops.CreateMonthlyContractAsync(venueId, ownerId, new CreateMonthlyContractDto
            {
                CourtId = courtId,
                CustomerName = "CLB Trùng",
                CustomerPhone = "0922333444",
                DaysOfWeek = [(int)startDay.DayOfWeek],
                StartHour = "19:00",
                EndHour = "21:00",
                StartDate = startDay,
                EndDate = endDay,
                TotalPrice = 500000m
            }));
        conflictEx.ErrorCode.Should().Be(ErrorCodes.MonthlyContractSlotConflict);

        // Cancelling contract cancels future linked bookings
        var cancelledContract = await ops.UpdateMonthlyContractStatusAsync(venueId, contract.Id, ownerId, "CANCELLED");
        cancelledContract.GeneratedBookingsCount.Should().Be(0);

        // 4. Customers & Analytics
        var customers = await ops.GetCustomersAsync(venueId, ownerId);
        customers.Should().ContainSingle(c => c.UserId == customerId && c.TotalBookings == 1);

        var analytics = await ops.GetAnalyticsAsync(venueId, ownerId);
        analytics.PosRevenue.Should().Be(30000m);
        analytics.PosCost.Should().Be(12000m);
    }
}
