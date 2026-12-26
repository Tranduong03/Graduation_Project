using Microsoft.EntityFrameworkCore;
using SportConnect.Application.DTOs.Owner;
using SportConnect.Application.Interfaces.Services;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Core.Exceptions;
using SportConnect.Infrastructure.Persistence.Context;

namespace SportConnect.Infrastructure.Services;

public class OwnerOperationsService : IOwnerOperationsService
{
    private readonly MyDbContext _db;

    public OwnerOperationsService(MyDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    // ==================== INVENTORY ====================

    public async Task<List<VenueProductDto>> GetProductsAsync(Guid venueId, Guid ownerId)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        return await _db.VenueProducts
            .AsNoTracking()
            .Where(p => p.VenueId == venueId && p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => MapProduct(p))
            .ToListAsync();
    }

    public async Task<VenueProductDto> CreateProductAsync(Guid venueId, Guid ownerId, CreateVenueProductDto dto)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        if (string.IsNullOrWhiteSpace(dto.Name) || dto.SellPrice < 0 || dto.CostPrice < 0 || dto.Stock < 0)
        {
            throw new BadRequestException("Thông tin sản phẩm không hợp lệ.");
        }

        var product = new VenueProduct
        {
            VenueId = venueId,
            Name = dto.Name.Trim(),
            Category = string.IsNullOrWhiteSpace(dto.Category) ? "Đồ uống" : dto.Category.Trim(),
            Stock = dto.Stock,
            CostPrice = dto.CostPrice,
            SellPrice = dto.SellPrice,
            LowStockAlert = Math.Max(0, dto.LowStockAlert),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.VenueProducts.Add(product);
        await _db.SaveChangesAsync();
        return MapProduct(product);
    }

    public async Task<VenueProductDto> UpdateProductAsync(Guid venueId, Guid productId, Guid ownerId, UpdateVenueProductDto dto)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var product = await _db.VenueProducts
            .FirstOrDefaultAsync(p => p.Id == productId && p.VenueId == venueId && p.IsActive)
            ?? throw new NotFoundException("Không tìm thấy sản phẩm trong kho.", ErrorCodes.ProductNotFound);

        if (string.IsNullOrWhiteSpace(dto.Name) || dto.SellPrice < 0 || dto.CostPrice < 0)
        {
            throw new BadRequestException("Thông tin sản phẩm không hợp lệ.");
        }

        product.Name = dto.Name.Trim();
        product.Category = string.IsNullOrWhiteSpace(dto.Category) ? product.Category : dto.Category.Trim();
        product.CostPrice = dto.CostPrice;
        product.SellPrice = dto.SellPrice;
        product.LowStockAlert = Math.Max(0, dto.LowStockAlert);

        await _db.SaveChangesAsync();
        return MapProduct(product);
    }

    public async Task<VenueProductDto> RestockProductAsync(Guid venueId, Guid productId, Guid ownerId, int quantity)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        if (quantity <= 0)
        {
            throw new BadRequestException("Số lượng nhập kho phải lớn hơn 0.");
        }

        var product = await _db.VenueProducts
            .FirstOrDefaultAsync(p => p.Id == productId && p.VenueId == venueId && p.IsActive)
            ?? throw new NotFoundException("Không tìm thấy sản phẩm trong kho.", ErrorCodes.ProductNotFound);

        product.Stock += quantity;
        await _db.SaveChangesAsync();
        return MapProduct(product);
    }

    public async Task<bool> DeleteProductAsync(Guid venueId, Guid productId, Guid ownerId)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var product = await _db.VenueProducts
            .FirstOrDefaultAsync(p => p.Id == productId && p.VenueId == venueId && p.IsActive)
            ?? throw new NotFoundException("Không tìm thấy sản phẩm trong kho.", ErrorCodes.ProductNotFound);

        product.IsActive = false;
        await _db.SaveChangesAsync();
        return true;
    }

    // ==================== POS ====================

    public async Task<List<PosOrderDto>> GetPosOrdersAsync(Guid venueId, Guid ownerId, string? status = null)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var query = _db.PosOrders
            .AsNoTracking()
            .Include(o => o.Court)
            .Include(o => o.Items)
            .Where(o => o.VenueId == venueId);

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var normalized = status.Trim().ToUpperInvariant();
            query = query.Where(o => o.Status == normalized);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Take(100)
            .ToListAsync();

        return orders.Select(MapPosOrder).ToList();
    }

    public async Task<PosOrderDto> CreatePosOrderAsync(Guid venueId, Guid ownerId, CreatePosOrderDto dto)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        if (dto.Items == null || dto.Items.Count == 0 || dto.Items.Any(i => i.Quantity <= 0))
        {
            throw new BadRequestException("Giỏ hàng không được để trống.", ErrorCodes.PosOrderEmpty);
        }

        var normalizedStatus = string.IsNullOrWhiteSpace(dto.Status)
            ? "PAID"
            : dto.Status.Trim().ToUpperInvariant();
        if (normalizedStatus is not ("PAID" or "PENDING"))
        {
            throw new BadRequestException("Trạng thái hóa đơn không hợp lệ.");
        }

        Court? court = null;
        if (dto.CourtId.HasValue && dto.CourtId.Value != Guid.Empty)
        {
            court = await _db.Courts.FirstOrDefaultAsync(c => c.Id == dto.CourtId.Value && c.VenueId == venueId)
                ?? throw new NotFoundException("Không tìm thấy sân con trong cơ sở này.", ErrorCodes.OwnerVenueCourtNotFound);
        }

        var groupedItems = dto.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var productIds = groupedItems.Select(x => x.ProductId).ToList();
        var products = await _db.VenueProducts
            .Where(p => p.VenueId == venueId && p.IsActive && productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var order = new PosOrder
        {
            VenueId = venueId,
            CourtId = court?.Id,
            BookingId = dto.BookingId,
            Status = normalizedStatus,
            Note = dto.Note?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        decimal totalAmount = 0m;
        decimal totalCost = 0m;

        foreach (var reqItem in groupedItems)
        {
            if (!products.TryGetValue(reqItem.ProductId, out var product))
            {
                throw new NotFoundException("Không tìm thấy sản phẩm trong kho.", ErrorCodes.ProductNotFound);
            }

            if (product.Stock < reqItem.Quantity)
            {
                throw new BadRequestException(
                    $"Sản phẩm '{product.Name}' không đủ tồn kho (còn {product.Stock}).",
                    ErrorCodes.ProductInsufficientStock);
            }

            product.Stock -= reqItem.Quantity;
            totalAmount += product.SellPrice * reqItem.Quantity;
            totalCost += product.CostPrice * reqItem.Quantity;

            order.Items.Add(new PosOrderItem
            {
                ProductId = product.Id,
                ProductNameSnapshot = product.Name,
                Quantity = reqItem.Quantity,
                UnitPrice = product.SellPrice,
                UnitCost = product.CostPrice
            });
        }

        order.TotalAmount = totalAmount;
        order.TotalCost = totalCost;
        order.Court = court;

        _db.PosOrders.Add(order);
        await _db.SaveChangesAsync();
        return MapPosOrder(order);
    }

    public async Task<PosOrderDto> UpdatePosOrderStatusAsync(Guid venueId, Guid orderId, Guid ownerId, string status)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var normalized = (status ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized is not ("PAID" or "PENDING" or "CANCELLED"))
        {
            throw new BadRequestException("Trạng thái hóa đơn không hợp lệ.");
        }

        var order = await _db.PosOrders
            .Include(o => o.Court)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.VenueId == venueId)
            ?? throw new NotFoundException("Không tìm thấy hóa đơn dịch vụ.", ErrorCodes.PosOrderNotFound);

        var wasCancelled = order.Status == "CANCELLED";
        if (!wasCancelled && normalized == "CANCELLED")
        {
            var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
            var products = await _db.VenueProducts
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            foreach (var item in order.Items)
            {
                if (products.TryGetValue(item.ProductId, out var product))
                {
                    product.Stock += item.Quantity;
                }
            }
        }

        order.Status = normalized;
        await _db.SaveChangesAsync();
        return MapPosOrder(order);
    }

    // ==================== VOUCHERS ====================

    public async Task<List<VoucherDto>> GetVouchersAsync(Guid venueId, Guid ownerId)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var today = VietnamTime.Now.Date;
        var list = await _db.Vouchers
            .AsNoTracking()
            .Where(v => v.VenueId == venueId)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();

        return list.Select(v => MapVoucher(v, today)).ToList();
    }

    public async Task<VoucherDto> CreateVoucherAsync(Guid venueId, Guid ownerId, CreateVoucherDto dto)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var code = (dto.Code ?? string.Empty).Trim().ToUpperInvariant().Replace(" ", string.Empty);
        if (string.IsNullOrWhiteSpace(code) || dto.DiscountPercent < 1 || dto.DiscountPercent > 100 || dto.MaxUse < 1)
        {
            throw new BadRequestException("Thông tin mã giảm giá không hợp lệ (giảm từ 1-100%, lượt dùng >= 1).");
        }

        var exists = await _db.Vouchers.AnyAsync(v => v.VenueId == venueId && v.Code == code);
        if (exists)
        {
            throw new BadRequestException("Mã giảm giá đã tồn tại tại cơ sở này.", ErrorCodes.VoucherDuplicateCode);
        }

        var voucher = new Voucher
        {
            VenueId = venueId,
            Code = code,
            DiscountPercent = dto.DiscountPercent,
            MaxUse = dto.MaxUse,
            UsedCount = 0,
            ExpiryDate = dto.ExpiryDate.Date,
            Status = "ACTIVE",
            CreatedAt = DateTime.UtcNow
        };

        _db.Vouchers.Add(voucher);
        await _db.SaveChangesAsync();
        return MapVoucher(voucher, VietnamTime.Now.Date);
    }

    public async Task<VoucherDto> ToggleVoucherAsync(Guid venueId, Guid voucherId, Guid ownerId)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var voucher = await _db.Vouchers
            .FirstOrDefaultAsync(v => v.Id == voucherId && v.VenueId == venueId)
            ?? throw new NotFoundException("Không tìm thấy mã giảm giá.", ErrorCodes.VoucherNotFound);

        voucher.Status = voucher.Status == "ACTIVE" ? "INACTIVE" : "ACTIVE";
        await _db.SaveChangesAsync();
        return MapVoucher(voucher, VietnamTime.Now.Date);
    }

    public async Task<bool> DeleteVoucherAsync(Guid venueId, Guid voucherId, Guid ownerId)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var voucher = await _db.Vouchers
            .FirstOrDefaultAsync(v => v.Id == voucherId && v.VenueId == venueId)
            ?? throw new NotFoundException("Không tìm thấy mã giảm giá.", ErrorCodes.VoucherNotFound);

        _db.Vouchers.Remove(voucher);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<ValidateVoucherResultDto> ValidateVoucherAsync(Guid venueId, ValidateVoucherRequestDto dto)
    {
        var code = (dto.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || dto.OrderAmount < 0)
        {
            throw new BadRequestException("Mã giảm giá không hợp lệ.", ErrorCodes.VoucherInvalidOrExpired);
        }

        var voucher = await _db.Vouchers
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.VenueId == venueId && v.Code == code);

        var today = VietnamTime.Now.Date;
        if (voucher == null ||
            voucher.Status != "ACTIVE" ||
            voucher.ExpiryDate.Date < today ||
            voucher.UsedCount >= voucher.MaxUse)
        {
            throw new BadRequestException(
                "Mã giảm giá không hợp lệ, đã hết hạn hoặc đã hết lượt sử dụng.",
                ErrorCodes.VoucherInvalidOrExpired);
        }

        var discount = Math.Round(dto.OrderAmount * voucher.DiscountPercent / 100m, 0, MidpointRounding.AwayFromZero);
        if (discount > dto.OrderAmount) discount = dto.OrderAmount;

        return new ValidateVoucherResultDto
        {
            IsValid = true,
            Code = voucher.Code,
            DiscountPercent = voucher.DiscountPercent,
            DiscountAmount = discount,
            FinalAmount = dto.OrderAmount - discount
        };
    }

    // ==================== MONTHLY CONTRACTS (AUTO-GENERATE BOOKINGS) ====================

    public async Task<List<MonthlyContractDto>> GetMonthlyContractsAsync(Guid venueId, Guid ownerId)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var contracts = await _db.MonthlyContracts
            .AsNoTracking()
            .Include(c => c.Court)
            .Where(c => c.VenueId == venueId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var contractIds = contracts.Select(c => c.Id).ToList();
        var bookingCounts = contractIds.Count == 0
            ? new Dictionary<Guid, int>()
            : await _db.Bookings
                .AsNoTracking()
                .Where(b => b.MonthlyContractId.HasValue && contractIds.Contains(b.MonthlyContractId.Value) && b.Status != "CANCELLED")
                .GroupBy(b => b.MonthlyContractId!.Value)
                .ToDictionaryAsync(g => g.Key, g => g.Count());

        return contracts.Select(c => MapContract(c, bookingCounts.GetValueOrDefault(c.Id, 0))).ToList();
    }

    public async Task<MonthlyContractDto> CreateMonthlyContractAsync(Guid venueId, Guid ownerId, CreateMonthlyContractDto dto)
    {
        var venue = await EnsureVenueOwnedAsync(venueId, ownerId);

        var court = await _db.Courts.FirstOrDefaultAsync(c => c.Id == dto.CourtId && c.VenueId == venueId)
            ?? throw new NotFoundException("Không tìm thấy sân con trong cơ sở này.", ErrorCodes.OwnerVenueCourtNotFound);

        if (string.IsNullOrWhiteSpace(dto.CustomerName) || string.IsNullOrWhiteSpace(dto.CustomerPhone))
        {
            throw new BadRequestException("Vui lòng nhập tên và số điện thoại khách hàng.");
        }

        if (!TimeSpan.TryParse(dto.StartHour, out var startHour) ||
            !TimeSpan.TryParse(dto.EndHour, out var endHour) ||
            endHour <= startHour)
        {
            throw new BadRequestException("Khung giờ hợp đồng không hợp lệ.", ErrorCodes.MonthlyContractInvalidSchedule);
        }

        var startDate = dto.StartDate.Date;
        var endDate = dto.EndDate.Date;
        if (endDate < startDate || (endDate - startDate).TotalDays > 366)
        {
            throw new BadRequestException("Khoảng thời gian hợp đồng không hợp lệ (tối đa 12 tháng).", ErrorCodes.MonthlyContractInvalidSchedule);
        }

        var validDays = (dto.DaysOfWeek ?? new List<int>())
            .Where(d => d >= 0 && d <= 6)
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        if (validDays.Count == 0)
        {
            throw new BadRequestException("Vui lòng chọn ít nhất một thứ trong tuần.", ErrorCodes.MonthlyContractInvalidSchedule);
        }

        var daySet = validDays.ToHashSet();
        var occurrences = new List<(DateTime Start, DateTime End)>();
        for (var d = startDate; d <= endDate; d = d.AddDays(1))
        {
            if (daySet.Contains((int)d.DayOfWeek))
            {
                occurrences.Add((d.Add(startHour), d.Add(endHour)));
            }
        }

        if (occurrences.Count == 0)
        {
            throw new BadRequestException("Không có ngày nào khớp với thứ đã chọn trong khoảng thời gian.", ErrorCodes.MonthlyContractInvalidSchedule);
        }

        var normalizedStatus = string.IsNullOrWhiteSpace(dto.Status)
            ? "PENDING"
            : dto.Status.Trim().ToUpperInvariant();
        if (normalizedStatus is not ("PENDING" or "PAID"))
        {
            throw new BadRequestException("Trạng thái hợp đồng không hợp lệ.");
        }

        // Kiểm tra trùng lịch với tất cả booking đang hoạt động trên sân này trong khoảng thời gian hợp đồng
        var rangeStart = occurrences.First().Start;
        var rangeEnd = occurrences.Last().End;
        var existingBookings = await _db.Bookings
            .AsNoTracking()
            .Where(b =>
                b.CourtId == court.Id &&
                b.Status != "CANCELLED" &&
                b.StartTime < rangeEnd &&
                b.EndTime > rangeStart)
            .Select(b => new { b.StartTime, b.EndTime })
            .ToListAsync();

        foreach (var occ in occurrences)
        {
            if (existingBookings.Any(b => b.StartTime < occ.End && b.EndTime > occ.Start))
            {
                throw new BadRequestException(
                    $"Khung giờ ngày {occ.Start:dd/MM/yyyy} ({dto.StartHour}-{dto.EndHour}) đã có người đặt trước.",
                    ErrorCodes.MonthlyContractSlotConflict);
            }
        }

        var contract = new MonthlyContract
        {
            VenueId = venue.Id,
            CourtId = court.Id,
            Court = court,
            CustomerName = dto.CustomerName.Trim(),
            CustomerPhone = dto.CustomerPhone.Trim(),
            DaysOfWeek = string.Join(",", validDays),
            StartHour = startHour,
            EndHour = endHour,
            StartDate = startDate,
            EndDate = endDate,
            TotalPrice = Math.Max(0m, dto.TotalPrice),
            Status = normalizedStatus,
            CreatedAt = DateTime.UtcNow
        };

        var bookingStatus = normalizedStatus == "PAID" ? "CONFIRMED" : "PENDING";
        var perSlotPrice = occurrences.Count > 0
            ? Math.Round(contract.TotalPrice / occurrences.Count, 0, MidpointRounding.AwayFromZero)
            : 0m;

        _db.MonthlyContracts.Add(contract);
        foreach (var occ in occurrences)
        {
            _db.Bookings.Add(new Booking
            {
                BookerId = ownerId,
                CourtId = court.Id,
                StartTime = occ.Start,
                EndTime = occ.End,
                TotalPrice = perSlotPrice,
                Status = bookingStatus,
                MonthlyContractId = contract.Id,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
        return MapContract(contract, occurrences.Count);
    }

    public async Task<MonthlyContractDto> UpdateMonthlyContractStatusAsync(Guid venueId, Guid contractId, Guid ownerId, string status)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var normalized = (status ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized is not ("PENDING" or "PAID" or "CANCELLED"))
        {
            throw new BadRequestException("Trạng thái hợp đồng không hợp lệ.");
        }

        var contract = await _db.MonthlyContracts
            .Include(c => c.Court)
            .FirstOrDefaultAsync(c => c.Id == contractId && c.VenueId == venueId)
            ?? throw new NotFoundException("Không tìm thấy hợp đồng đặt sân theo tháng.", ErrorCodes.MonthlyContractNotFound);

        contract.Status = normalized;

        var now = VietnamTime.Now;
        var linkedBookings = await _db.Bookings
            .Where(b => b.MonthlyContractId == contract.Id && b.StartTime >= now)
            .ToListAsync();

        if (normalized == "CANCELLED")
        {
            foreach (var b in linkedBookings)
            {
                b.Status = "CANCELLED";
            }
        }
        else if (normalized == "PAID")
        {
            foreach (var b in linkedBookings.Where(b => b.Status == "PENDING"))
            {
                b.Status = "CONFIRMED";
            }
        }

        await _db.SaveChangesAsync();

        var activeCount = await _db.Bookings
            .AsNoTracking()
            .CountAsync(b => b.MonthlyContractId == contract.Id && b.Status != "CANCELLED");

        return MapContract(contract, activeCount);
    }

    // ==================== CUSTOMERS & ANALYTICS ====================

    public async Task<List<OwnerCustomerDto>> GetCustomersAsync(Guid venueId, Guid ownerId, string? search = null)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var courtIds = await _db.Courts
            .AsNoTracking()
            .Where(c => c.VenueId == venueId)
            .Select(c => c.Id)
            .ToListAsync();

        if (courtIds.Count == 0)
        {
            return new List<OwnerCustomerDto>();
        }

        var bookings = await _db.Bookings
            .AsNoTracking()
            .Include(b => b.Booker)
            .Where(b => courtIds.Contains(b.CourtId) && b.Status != "CANCELLED" && b.MonthlyContractId == null)
            .ToListAsync();

        var grouped = bookings
            .GroupBy(b =>
                b.BookerId.HasValue
                    ? $"u:{b.BookerId.Value}"
                    : !string.IsNullOrWhiteSpace(b.CustomerPhone)
                        ? $"p:{b.CustomerPhone.Trim()}"
                        : $"b:{b.Id}")
            .Select(g =>
            {
                var first = g.OrderByDescending(x => x.CreatedAt).First();
                var count = g.Count();
                var spend = g.Sum(x => x.TotalPrice);
                var tier = count >= 15 ? "Kim cương"
                    : count >= 10 ? "Vàng"
                    : count >= 5 ? "Bạc"
                    : "Đồng";

                return new OwnerCustomerDto
                {
                    UserId = first.BookerId,
                    IsLinkedAccount = first.BookerId.HasValue,
                    Name = first.CustomerName ?? first.Booker?.FullName ?? first.Booker?.Username ?? "Khách hàng",
                    Phone = first.CustomerPhone ?? first.Booker?.Phone ?? "—",
                    TotalBookings = count,
                    TotalSpend = spend,
                    Tier = tier,
                    LastBookingAt = g.Max(x => x.StartTime)
                };
            })
            .OrderByDescending(c => c.TotalSpend)
            .ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLowerInvariant();
            grouped = grouped
                .Where(c => c.Name.ToLowerInvariant().Contains(s) || c.Phone.Contains(s))
                .ToList();
        }

        return grouped;
    }

    public async Task<OwnerAnalyticsDto> GetAnalyticsAsync(Guid venueId, Guid ownerId, DateTime? from = null, DateTime? to = null)
    {
        await EnsureVenueOwnedAsync(venueId, ownerId);

        var vnNow = VietnamTime.Now;
        var start = (from ?? vnNow.Date.AddDays(-29)).Date;
        var end = (to ?? vnNow.Date).Date.AddDays(1).AddTicks(-1);

        var courtIds = await _db.Courts
            .AsNoTracking()
            .Where(c => c.VenueId == venueId)
            .Select(c => c.Id)
            .ToListAsync();

        // Chỉ tính Booking lẻ (không tính trùng với MonthlyContract đã cộng riêng)
        var bookings = courtIds.Count == 0
            ? new List<Booking>()
            : await _db.Bookings
                .AsNoTracking()
                .Where(b =>
                    courtIds.Contains(b.CourtId) &&
                    b.MonthlyContractId == null &&
                    (b.Status == "CONFIRMED" || b.Status == "COMPLETED") &&
                    b.StartTime >= start &&
                    b.StartTime <= end)
                .ToListAsync();

        var posOrders = await _db.PosOrders
            .AsNoTracking()
            .Where(o =>
                o.VenueId == venueId &&
                o.Status == "PAID" &&
                o.CreatedAt >= start.AddHours(-7) &&
                o.CreatedAt <= end.AddHours(-7))
            .ToListAsync();

        var contracts = await _db.MonthlyContracts
            .AsNoTracking()
            .Where(c =>
                c.VenueId == venueId &&
                c.Status == "PAID" &&
                c.CreatedAt >= start.AddHours(-7) &&
                c.CreatedAt <= end.AddHours(-7))
            .ToListAsync();

        var dailyMap = new Dictionary<DateTime, OwnerAnalyticsDailyDto>();
        for (var d = start; d <= end.Date; d = d.AddDays(1))
        {
            dailyMap[d] = new OwnerAnalyticsDailyDto { Date = d.ToString("yyyy-MM-dd") };
        }

        foreach (var b in bookings)
        {
            var day = b.StartTime.Date;
            if (dailyMap.TryGetValue(day, out var entry))
            {
                entry.BookingRevenue += b.TotalPrice;
                entry.BookingsCount += 1;
            }
        }

        foreach (var o in posOrders)
        {
            var day = o.CreatedAt.AddHours(7).Date;
            if (dailyMap.TryGetValue(day, out var entry))
            {
                entry.PosRevenue += o.TotalAmount;
            }
        }

        return new OwnerAnalyticsDto
        {
            From = start,
            To = end.Date,
            BookingRevenue = bookings.Sum(b => b.TotalPrice),
            PosRevenue = posOrders.Sum(o => o.TotalAmount),
            PosCost = posOrders.Sum(o => o.TotalCost),
            MonthlyContractRevenue = contracts.Sum(c => c.TotalPrice),
            TotalBookings = bookings.Count,
            TotalPosOrders = posOrders.Count,
            DailySeries = dailyMap.Values.OrderBy(x => x.Date).ToList()
        };
    }

    // ==================== HELPERS ====================

    private async Task<Venue> EnsureVenueOwnedAsync(Guid venueId, Guid ownerId)
    {
        var venue = await _db.Venues.FirstOrDefaultAsync(v => v.Id == venueId)
            ?? throw new NotFoundException("Không tìm thấy cơ sở thể thao.", ErrorCodes.OwnerVenueNotFound);

        if (venue.OwnerId != ownerId)
        {
            throw new ForbiddenException("Bạn không có quyền truy cập cơ sở này.", ErrorCodes.OwnerVenueUnauthorized);
        }

        return venue;
    }

    private static VenueProductDto MapProduct(VenueProduct p) => new()
    {
        Id = p.Id,
        VenueId = p.VenueId,
        Name = p.Name,
        Category = p.Category,
        Stock = p.Stock,
        CostPrice = p.CostPrice,
        SellPrice = p.SellPrice,
        LowStockAlert = p.LowStockAlert
    };

    private static PosOrderDto MapPosOrder(PosOrder o) => new()
    {
        Id = o.Id,
        VenueId = o.VenueId,
        CourtId = o.CourtId,
        CourtName = o.Court?.CourtName,
        TotalAmount = o.TotalAmount,
        TotalCost = o.TotalCost,
        Status = o.Status,
        Note = o.Note,
        CreatedAt = o.CreatedAt,
        Items = o.Items.Select(i => new PosOrderItemDto
        {
            ProductId = i.ProductId,
            ProductName = i.ProductNameSnapshot,
            Quantity = i.Quantity,
            UnitPrice = i.UnitPrice
        }).ToList()
    };

    private static VoucherDto MapVoucher(Voucher v, DateTime today) => new()
    {
        Id = v.Id,
        VenueId = v.VenueId,
        Code = v.Code,
        DiscountPercent = v.DiscountPercent,
        MaxUse = v.MaxUse,
        UsedCount = v.UsedCount,
        ExpiryDate = v.ExpiryDate,
        Status = v.Status,
        IsExpired = v.ExpiryDate.Date < today || v.UsedCount >= v.MaxUse
    };

    private static MonthlyContractDto MapContract(MonthlyContract c, int generatedBookingsCount) => new()
    {
        Id = c.Id,
        VenueId = c.VenueId,
        CourtId = c.CourtId,
        CourtName = c.Court?.CourtName ?? "Sân",
        CustomerName = c.CustomerName,
        CustomerPhone = c.CustomerPhone,
        DaysOfWeek = c.DaysOfWeek
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.TryParse(s, out var d) ? d : -1)
            .Where(d => d >= 0 && d <= 6)
            .ToList(),
        StartHour = c.StartHour.ToString(@"hh\:mm"),
        EndHour = c.EndHour.ToString(@"hh\:mm"),
        StartDate = c.StartDate,
        EndDate = c.EndDate,
        TotalPrice = c.TotalPrice,
        Status = c.Status,
        GeneratedBookingsCount = generatedBookingsCount,
        CreatedAt = c.CreatedAt
    };
}
