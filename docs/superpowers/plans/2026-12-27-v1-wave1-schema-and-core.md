# SportConnect V1 Core — Wave 1 (Schema, Constants & Nullable Booker Foundation) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Mở rộng toàn bộ lược đồ CSDL mở (Entities + `MyDbContext` + EF Core Migration), bổ sung các hằng số/tiện ích miền (`PhoneNormalizer`, `SkillLevelScale`, `VenueStatuses`, `MatchApprovalModes`, `ReportConstants`, `ErrorCodes`) và đảm bảo toàn bộ hệ thống Backend + 163+ Unit Tests chạy xanh hoàn toàn với `Booking.BookerId` nullable để làm nền móng cho Waves 2–5.

**Architecture:** Giữ nguyên kiến trúc Clean Architecture 4 tầng của `.NET 9` (`SportConnect.Core` → `SportConnect.Application` → `SportConnect.Infrastructure` → `SportConnect.API`). Toàn bộ thực thể và quy tắc bất biến thuần túy đặt trong `Core`; ánh xạ DTO và service tương thích đặt trong `Application`/`Infrastructure`; sinh một Migration EF Core duy nhất `AddV1CoreSchema` an toàn với dữ liệu cũ (gồm bước làm sạch `Users.phone` rỗng trước khi tạo filtered unique index `UX_Users_phone`).

**Tech Stack:** .NET 9, Entity Framework Core 9 (SQL Server + EF Core InMemory cho Unit Tests), xUnit, FluentAssertions.

**Spec:** `docs/superpowers/specs/2026-12-27-sportconnect-v1-core-design.md`

> **Phân tách kế hoạch (Scope Check):** Theo bản thiết kế V1, dự án được chia làm **5 kế hoạch độc lập theo từng Wave** (mỗi Wave cho ra phần mềm biên dịch sạch, pass test và nghiệm thu được ngay):
> 1. **Wave 1 (tài liệu này):** Nền móng DB, Entities, Core Utilities/Constants, Migration, tương thích `Booking.BookerId` nullable.
> 2. **Wave 2 (plan riêng sau Wave 1):** Đặt sân bắt buộc upload bill, Chủ sân hủy có lý do, Modal "Hủy đặt lịch" phía khách, Bật/Tắt booking online, Khóa khung giờ `CourtBlock`, Xuất Bill (chừa mục POS).
> 3. **Wave 3 (plan riêng sau Wave 2):** Liên kết SĐT xuyên suốt (`IPhoneBookingLinker`), Đơn cố định chọn nhiều ngày trên lịch tháng (`SelectedDates`), đồng bộ CRM.
> 4. **Wave 4 (plan riêng sau Wave 3):** Kèo xác thực & tách kèo thành sân ngoài khi hủy sân, ẩn/hiện số lượng ở API, Bảng tiêu chí duyệt tự động thang 7 bậc, cập nhật sống `TrustScore`/`CompletedMatchesCount` tại `CompleteMatchAsync`.
> 5. **Wave 5 (plan riêng sau Wave 4):** Trách nhiệm Admin, `VenueReport` trên `FeedbackPage`/`MyFeedbacksPage` & Admin Portal, trạng thái `SUSPENDED` giữ nguyên đơn + cảnh báo khách/chủ sân, cập nhật báo cáo & `graphify update .`.

## Global Constraints

- Không xóa các trang/phân hệ đã có trong repo (`ExplorePage`, `MapPage`, `Teams`, `MePage`, `OwnerOperations`/POS).
- CSDL mở: mọi cột bổ sung đều nullable hoặc có giá trị mặc định rõ ràng; giữ nguyên `PosOrders`/`PosOrderItems` và cột `PosOrder.BookingId` để nối Bill.
- Toàn bộ 163 unit tests hiện có và `DependencyInjectionResolutionTests` phải tiếp tục pass.
- Không hardcode secrets (chỉ dùng `.env`).
- Sau khi thay đổi mã nguồn ở cuối Wave, chạy `graphify update .` để cập nhật knowledge graph.

## Review Focus

1. **Định dạng SĐT Việt Nam thực tế trong `PhoneNormalizer`:** Chuỗi có `+84`, `84`, khoảng trắng, dấu gạch/chấm (`"+84 912-345.678"`, `"84912345678"`, `"0912 345 678"`), chuỗi rỗng/khoảng trắng (`"   "`), hoặc ký tự bẩn không hợp lệ → phải chuẩn hóa về `"0912345678"`, trả `null` khi rỗng, và `IsValidVietnamPhone` từ chối chuỗi sai độ dài/ký tự (kiểm chứng ở Task 1 — `PhoneNormalizerTests`).
2. **Đọc/ánh xạ `Booking` vãng lai khi `BookerId == null` (`BookingDtoMapper`, `AdminModerationService`, `OwnerOperationsService`):** Khi booking do chủ sân tạo có `BookerId = null`, `CustomerName = "Anh Minh"`, `CustomerPhone = "0909123456"`, các luồng ánh xạ DTO, tìm kiếm Admin và gom nhóm CRM không được `NullReferenceException` mà phải trả tên/SĐT từ `CustomerName`/`CustomerPhone` và `BookerId`/`UserId = null` (kiểm chứng ở Task 4 — `V1SchemaAndNullableBookerTests`).
3. **Chuẩn hóa & so khớp thang trình độ 7 bậc (`SkillLevelScale`) với input không đồng nhất:** Input viết thường/có khoảng trắng (`"tb khá"`, `"tb+"`, `"newbie"`), chuỗi ghép cũ (`"Nam: YẾU, TB Khá"`), hoặc `"Chưa cập nhật"` phải được parse an toàn không ném ngoại lệ và trả đúng bậc chuẩn hoặc `null` (kiểm chứng ở Task 1 — `SkillLevelScaleTests`).
4. **Dữ liệu `Users.phone` hiện có chứa chuỗi rỗng `""` hoặc khoảng trắng trước khi tạo Filtered Unique Index `UX_Users_phone`:** Migration `AddV1CoreSchema` phải có câu lệnh `UPDATE Users SET phone = NULL WHERE LTRIM(RTRIM(phone)) = ''` trước khi `CreateIndex` với filter `[phone] IS NOT NULL AND [phone] <> ''`, tránh lỗi SQL Server `1505` khi áp dụng migration lên DB đã có dữ liệu (kiểm chứng ở Task 5).
5. **Lưu trữ & giải quyết DI cho 2 Entity mới ở cả biến thể FK nullable:** `CourtBlock` khóa toàn cơ sở (`CourtId == null`) vs khóa 1 sân con (`CourtId != null`) và `VenueReport` góp ý chung (`VenueId == null`) vs khiếu nại sân (`VenueId != null`) đều phải lưu/truy vấn thành công qua `MyDbContext`/`UnitOfWork` và pass `DependencyInjectionResolutionTests` (kiểm chứng ở Task 3 & Task 4).

---

## File Structure (Wave 1)

### Tạo mới
- `Backend/SportConnect.Core/Utilities/PhoneNormalizer.cs` — Chuẩn hóa SĐT Việt Nam (`Normalize`, `IsValidVietnamPhone`).
- `Backend/SportConnect.Core/Constants/SkillLevelScale.cs` — Định nghĩa thang 7 bậc chuẩn (`NEWBIE`, `YẾU`, `TB YẾU`, `TB`, `TB+`, `TB Khá`, `Khá`), parse và so khớp danh sách bậc.
- `Backend/SportConnect.Core/Constants/VenueStatuses.cs` — Hằng số trạng thái sân (`ACTIVE`, `INACTIVE`, `PENDING_APPROVAL`, `SUSPENDED`).
- `Backend/SportConnect.Core/Constants/MatchApprovalModes.cs` — Hằng số 3 chế độ duyệt kèo (`MANUAL`, `AUTO_ALL`, `AUTO_CRITERIA`).
- `Backend/SportConnect.Core/Constants/ReportConstants.cs` — Hằng số danh mục & trạng thái của `VenueReport`.
- `Backend/SportConnect.Core/Entities/CourtBlock.cs` — Entity khóa sân / khóa khung giờ chủ động (tách khỏi doanh thu).
- `Backend/SportConnect.Core/Entities/VenueReport.cs` — Entity báo cáo/khiếu nại sân vi phạm & góp ý chung.
- `Backend/SportConnect.Infrastructure/Migrations/<timestamp>_AddV1CoreSchema.cs` (+ Designer & Snapshot cập nhật) — EF Core Migration cho toàn bộ schema V1.
- `Backend/test/SportConnect.UnitTests/V1Wave1/PhoneNormalizerTests.cs` — Unit tests cho `PhoneNormalizer`.
- `Backend/test/SportConnect.UnitTests/V1Wave1/SkillLevelScaleTests.cs` — Unit tests cho `SkillLevelScale`.
- `Backend/test/SportConnect.UnitTests/V1Wave1/V1SchemaAndNullableBookerTests.cs` — Tests cho DbContext schema mới, `CourtBlock`, `VenueReport`, và luồng null-safe khi `Booking.BookerId == null`.

### Chỉnh sửa
- `Backend/SportConnect.Core/Constants/ErrorCodes.cs` — Bổ sung các mã lỗi V1 dùng xuyên suốt Waves 2–5.
- `Backend/SportConnect.API/Localization/messages.json` — Thêm bản dịch `vi`/`en` khớp từng mã lỗi mới trong `ErrorCodes.cs`.
- `Backend/SportConnect.Core/Entities/Venue.cs` — Thêm `AllowOnlineBooking`, `ZaloContact`, `ReviewedByAdminId`, `ReviewedAt`, `SuspendReason`, `SuspendedAt`, `SuspendedByAdminId`, `MetadataJson`.
- `Backend/SportConnect.Core/Entities/OwnerProfile.cs` — Thêm `ReviewedByAdminId`, `ReviewedAt`.
- `Backend/SportConnect.Core/Entities/Booking.cs` — Đổi `BookerId` sang `Guid?`, `Booker` sang `User?`; thêm `CreatedByOwnerId`, `CustomerName`, `CustomerPhone`, `Note`, `CancelReason`, `CancelledByUserId`, `CancelledAt`, `MetadataJson`.
- `Backend/SportConnect.Core/Entities/OwnerOperations.cs` — Mở rộng `MonthlyContract` thêm `BookerId`, `SelectedDatesJson`, `Note`, `MetadataJson`.
- `Backend/SportConnect.Core/Entities/Match.cs` — Thêm `ShowPlayerCount`, `ApprovalMode`, `ApprovalCriteriaJson`, `DetachedFromBookingReason`, `MetadataJson`.
- `Backend/SportConnect.Core/Entities/MatchPlayer.cs` — Thêm `AutoApprovalNotes`.
- `Backend/SportConnect.Core/Entities/User.cs` — Thêm `Gender`, `ExperienceMonths`, `SelfRatedScore`, `CompletedMatchesCount`.
- `Backend/SportConnect.Infrastructure/Persistence/Context/MyDbContext.cs` — Thêm `DbSet<CourtBlock>`, `DbSet<VenueReport>`, cấu hình toàn bộ cột mới, FK optional `Booking.Booker`, và indexes (`UX_Users_phone`, `IX_Bookings_customer_phone`, `IX_MonthlyContracts_customer_phone`, `IX_CourtBlocks_venue_id_start_end`, `IX_VenueReports_status_created_at`).
- `Backend/SportConnect.Application/DTOs/Public/PublicVenueDtos.cs` — Mở rộng `BookingDto` thêm `CustomerName`, `CustomerPhone`, `CancelReason`, `CreatedByOwnerId`, `MonthlyContractId`, `Note` (giữ nguyên toàn bộ field cũ).
- `Backend/SportConnect.Application/DTOs/Admin/AdminModerationDtos.cs` — Đổi `AdminBookingItemDto.BookerId` sang `Guid?`, thêm `CancelReason`.
- `Backend/SportConnect.Application/DTOs/Owner/OwnerOperationsDtos.cs` — Đổi `OwnerCustomerDto.UserId` sang `Guid?`, thêm `IsLinkedAccount`.
- `Backend/SportConnect.Application/Services/Bookings/BookingDtoMapper.cs` — Null-safe với `Booking.BookerId`, ưu tiên `CustomerName`/`CustomerPhone` khi phù hợp và điền các trường mới vào `BookingDto`.
- `Backend/SportConnect.Application/Services/Owner/OwnerBookingService.cs` — Tương thích kiểu `Guid?` cho `Booking.BookerId`.
- `Backend/SportConnect.Infrastructure/Services/AdminModerationService.cs` — Null-safe với `b.Booker` trong bộ lọc `search` và projection `AdminBookingItemDto`.
- `Backend/SportConnect.Infrastructure/Services/OwnerOperationsService.cs` — Null-safe trong `GetCustomersAsync` khi `b.BookerId == null` (gom theo `BookerId` hoặc `CustomerPhone`).

---

### Task 1: Core Utilities & Domain Constants (`PhoneNormalizer`, `SkillLevelScale`, Statuses & `ErrorCodes`)

**Files:**
- Create: `Backend/SportConnect.Core/Utilities/PhoneNormalizer.cs`
- Create: `Backend/SportConnect.Core/Constants/SkillLevelScale.cs`
- Create: `Backend/SportConnect.Core/Constants/VenueStatuses.cs`
- Create: `Backend/SportConnect.Core/Constants/MatchApprovalModes.cs`
- Create: `Backend/SportConnect.Core/Constants/ReportConstants.cs`
- Modify: `Backend/SportConnect.Core/Constants/ErrorCodes.cs:1-131`
- Modify: `Backend/SportConnect.API/Localization/messages.json:430-462`
- Test: `Backend/test/SportConnect.UnitTests/V1Wave1/PhoneNormalizerTests.cs`
- Test: `Backend/test/SportConnect.UnitTests/V1Wave1/SkillLevelScaleTests.cs`

**Interfaces:**
- Consumes: Không phụ thuộc task trước.
- Produces:
  - `SportConnect.Core.Utilities.PhoneNormalizer.Normalize(string? rawPhone) -> string?`
  - `SportConnect.Core.Utilities.PhoneNormalizer.IsValidVietnamPhone(string? rawPhone) -> bool`
  - `SportConnect.Core.Constants.SkillLevelScale.OrderedLevels : IReadOnlyList<string>` (`["NEWBIE", "YẾU", "TB YẾU", "TB", "TB+", "TB Khá", "Khá"]`)
  - `SportConnect.Core.Constants.SkillLevelScale.NormalizeSingle(string? rawLevel) -> string?`
  - `SportConnect.Core.Constants.SkillLevelScale.ParseAllowedLevels(string? csvOrList) -> IReadOnlyList<string>`
  - `SportConnect.Core.Constants.SkillLevelScale.IsLevelAllowed(string? userLevel, string? allowedLevelsCsv) -> bool`
  - `VenueStatuses` (`Active`, `Inactive`, `PendingApproval`, `Suspended`)
  - `MatchApprovalModes` (`Manual`, `AutoAll`, `AutoCriteria`, `IsValid(string?)`)
  - `ReportConstants` (`CategoryFraud`, `CategoryUnfairCancel`, `CategoryFakeVenue`, `CategoryQuality`, `CategoryGeneralFeedback`, `CategoryOther`, `IsValidCategory(string?)`; `StatusOpen`, `StatusInvestigating`, `StatusResolved`, `StatusDismissed`, `IsValidStatus(string?)`)
  - Các mã lỗi mới trong `ErrorCodes` + bản dịch `vi`/`en` tương ứng trong `messages.json`.

- [ ] **Step 1: Write failing unit tests for `PhoneNormalizer` and `SkillLevelScale`**

Tạo `Backend/test/SportConnect.UnitTests/V1Wave1/PhoneNormalizerTests.cs`:

```csharp
using FluentAssertions;
using SportConnect.Core.Utilities;

namespace SportConnect.UnitTests.V1Wave1;

public class PhoneNormalizerTests
{
    [Theory]
    [InlineData("0912345678", "0912345678")]
    [InlineData(" 0912 345 678 ", "0912345678")]
    [InlineData("+84 912-345.678", "0912345678")]
    [InlineData("84912345678", "0912345678")]
    [InlineData("(0912) 345-678", "0912345678")]
    public void Normalize_ConvertsValidVietnameseFormatsToLeadingZero(string input, string expected)
    {
        PhoneNormalizer.Normalize(input).Should().Be(expected);
        PhoneNormalizer.IsValidVietnamPhone(input).Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_ReturnsNullForBlankInput(string? input)
    {
        PhoneNormalizer.Normalize(input).Should().BeNull();
        PhoneNormalizer.IsValidVietnamPhone(input).Should().BeFalse();
    }

    [Theory]
    [InlineData("abc123")]
    [InlineData("09123")]
    [InlineData("1234567890")]
    [InlineData("09123456789012")]
    public void IsValidVietnamPhone_RejectsMalformedNumbers(string input)
    {
        PhoneNormalizer.IsValidVietnamPhone(input).Should().BeFalse();
    }
}
```

Tạo `Backend/test/SportConnect.UnitTests/V1Wave1/SkillLevelScaleTests.cs`:

```csharp
using FluentAssertions;
using SportConnect.Core.Constants;

namespace SportConnect.UnitTests.V1Wave1;

public class SkillLevelScaleTests
{
    [Fact]
    public void OrderedLevels_ContainsExactSevenLevelsInOrder()
    {
        SkillLevelScale.OrderedLevels.Should().Equal(
            "NEWBIE", "YẾU", "TB YẾU", "TB", "TB+", "TB Khá", "Khá");
    }

    [Theory]
    [InlineData("newbie", "NEWBIE")]
    [InlineData("  YẾU ", "YẾU")]
    [InlineData("tb yếu", "TB YẾU")]
    [InlineData("TB", "TB")]
    [InlineData("tb+", "TB+")]
    [InlineData("tb khá", "TB Khá")]
    [InlineData("KHÁ", "Khá")]
    public void NormalizeSingle_RecognizesAllSevenLevelsCaseInsensitively(string input, string expected)
    {
        SkillLevelScale.NormalizeSingle(input).Should().Be(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Chưa cập nhật")]
    [InlineData("Không rõ trình độ")]
    public void NormalizeSingle_ReturnsNullForUnrecognizedValues(string? input)
    {
        SkillLevelScale.NormalizeSingle(input).Should().BeNull();
    }

    [Fact]
    public void IsLevelAllowed_MatchesNormalizedLevelsAndHandlesCompoundStringsSafely()
    {
        SkillLevelScale.IsLevelAllowed("tb khá", "YẾU, TB Khá, Khá").Should().BeTrue();
        SkillLevelScale.IsLevelAllowed("TB", "TB+, TB Khá").Should().BeFalse();
        SkillLevelScale.IsLevelAllowed("Chưa cập nhật", "TB, TB+").Should().BeFalse();
        SkillLevelScale.ParseAllowedLevels("Nam: YẾU, TB Khá").Should().Contain("TB Khá");
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test Backend/test/SportConnect.UnitTests/SportConnect.UnitTests.csproj --filter "FullyQualifiedName~V1Wave1"`
Expected: FAIL compile error (`PhoneNormalizer` and `SkillLevelScale` do not exist).

- [ ] **Step 3: Implement `PhoneNormalizer` and domain constants**

1. Tạo `Backend/SportConnect.Core/Utilities/PhoneNormalizer.cs`:
   - `Normalize(string? rawPhone)`: trả `null` nếu `string.IsNullOrWhiteSpace(rawPhone)`; bỏ khoảng trắng, `-`, `.`, `(`, `)`; nếu bắt đầu bằng `+84` hoặc `84` (và độ dài sau khi cắt là 9 hoặc 10 chữ số) đổi thành đầu `0`; trả về chuỗi đã làm sạch.
   - `IsValidVietnamPhone(string? rawPhone)`: gọi `Normalize`, kiểm tra độ dài 10 chữ số, bắt đầu bằng `'0'` và mọi ký tự đều là chữ số (`char.IsAsciiDigit`).
2. Tạo `Backend/SportConnect.Core/Constants/SkillLevelScale.cs`:
   - `OrderedLevels`: `["NEWBIE", "YẾU", "TB YẾU", "TB", "TB+", "TB Khá", "Khá"]`.
   - `NormalizeSingle(string? rawLevel)`: trim + gộp nhiều khoảng trắng liên tiếp thành 1, so khớp case-insensitive (và hỗ trợ biến thể không dấu phổ biến như `YEU`→`YẾU`, `TB YEU`→`TB YẾU`, `TB KHA`→`TB Khá`, `KHA`→`Khá`). Trả về giá trị chuẩn trong `OrderedLevels` hoặc `null`.
   - `ParseAllowedLevels(string? csvOrList)`: tách theo `,`, `;`, `|`, bỏ prefix giới tính (`Nam:`, `Nữ:`), gọi `NormalizeSingle`, loại trùng giữ đúng thứ tự.
   - `IsLevelAllowed(string? userLevel, string? allowedLevelsCsv)`: normalize `userLevel`, trả `true` nếu thuộc tập kết quả `ParseAllowedLevels(allowedLevelsCsv)`.
3. Tạo `Backend/SportConnect.Core/Constants/VenueStatuses.cs`:
   - `Active = "ACTIVE"`, `Inactive = "INACTIVE"`, `PendingApproval = "PENDING_APPROVAL"`, `Suspended = "SUSPENDED"`.
4. Tạo `Backend/SportConnect.Core/Constants/MatchApprovalModes.cs`:
   - `Manual = "MANUAL"`, `AutoAll = "AUTO_ALL"`, `AutoCriteria = "AUTO_CRITERIA"`, kèm `IsValid(string? mode)`.
5. Tạo `Backend/SportConnect.Core/Constants/ReportConstants.cs`:
   - Categories (`CategoryFraud = "FRAUD"`, `CategoryUnfairCancel = "UNFAIR_CANCEL"`, `CategoryFakeVenue = "FAKE_VENUE"`, `CategoryQuality = "QUALITY"`, `CategoryGeneralFeedback = "GENERAL_FEEDBACK"`, `CategoryOther = "OTHER"`, `IsValidCategory(string?)`).
   - Statuses (`StatusOpen = "OPEN"`, `StatusInvestigating = "INVESTIGATING"`, `StatusResolved = "RESOLVED"`, `StatusDismissed = "DISMISSED"`, `IsValidStatus(string?)`).
6. Cập nhật `Backend/SportConnect.Core/Constants/ErrorCodes.cs` và `Backend/SportConnect.API/Localization/messages.json` bổ sung bộ mã lỗi chuẩn V1:
   - `AuthPhoneAlreadyInUse = "AUTH_PHONE_ALREADY_IN_USE"`
   - `BookingReceiptRequired = "BOOKING_RECEIPT_REQUIRED"`
   - `BookingCancelReasonRequired = "BOOKING_CANCEL_REASON_REQUIRED"`
   - `BookingOnlineDisabled = "BOOKING_ONLINE_DISABLED"`
   - `BookingSlotBlocked = "BOOKING_SLOT_BLOCKED"`
   - `BookingContactOwnerToCancel = "BOOKING_CONTACT_OWNER_TO_CANCEL"`
   - `OwnerVenueSuspended = "OWNER_VENUE_SUSPENDED"`
   - `CourtBlockNotFound = "COURT_BLOCK_NOT_FOUND"`
   - `CourtBlockConflictWithBooking = "COURT_BLOCK_CONFLICT_WITH_BOOKING"`
   - `MatchCriteriaNotMet = "MATCH_CRITERIA_NOT_MET"`
   - `MatchAttendanceNotAllowed = "MATCH_ATTENDANCE_NOT_ALLOWED"`
   - `AdminSuspendReasonRequired = "ADMIN_SUSPEND_REASON_REQUIRED"`
   - `ReportNotFound = "REPORT_NOT_FOUND"`
   - `ReportDuplicateOpen = "REPORT_DUPLICATE_OPEN"`
   - `ReportBookingRequired = "REPORT_BOOKING_REQUIRED"`

- [ ] **Step 4: Run tests to verify Task 1 passes**

Run: `dotnet test Backend/test/SportConnect.UnitTests/SportConnect.UnitTests.csproj --filter "FullyQualifiedName~V1Wave1"`
Expected: PASS (all `PhoneNormalizerTests` and `SkillLevelScaleTests` green).

- [ ] **Step 5: Commit Task 1**

```bash
git add Backend/SportConnect.Core/Utilities/PhoneNormalizer.cs Backend/SportConnect.Core/Constants/ Backend/SportConnect.API/Localization/messages.json Backend/test/SportConnect.UnitTests/V1Wave1/
git commit -m "feat(core): add PhoneNormalizer, SkillLevelScale, and V1 domain constants"
```

---

### Task 2: Extend Core Entities & Add `CourtBlock` and `VenueReport`

**Files:**
- Create: `Backend/SportConnect.Core/Entities/CourtBlock.cs`
- Create: `Backend/SportConnect.Core/Entities/VenueReport.cs`
- Modify: `Backend/SportConnect.Core/Entities/Venue.cs:1-32`
- Modify: `Backend/SportConnect.Core/Entities/OwnerProfile.cs:1-25`
- Modify: `Backend/SportConnect.Core/Entities/Booking.cs:1-35`
- Modify: `Backend/SportConnect.Core/Entities/OwnerOperations.cs:73-103`
- Modify: `Backend/SportConnect.Core/Entities/Match.cs:1-45`
- Modify: `Backend/SportConnect.Core/Entities/MatchPlayer.cs:1-17`
- Modify: `Backend/SportConnect.Core/Entities/User.cs:1-44`

**Interfaces:**
- Consumes: `VenueStatuses`, `MatchApprovalModes`, `ReportConstants` từ Task 1.
- Produces: Các Entity hoàn chỉnh khớp 100% mục 5 của Spec (`CourtBlock`, `VenueReport`, `Booking.BookerId` là `Guid?`, `Booking.Booker` là `User?`, cùng toàn bộ các thuộc tính mở rộng trên `Venue`, `OwnerProfile`, `Booking`, `MonthlyContract`, `Match`, `MatchPlayer`, `User`).

- [ ] **Step 1: Create `CourtBlock` and `VenueReport` entities**

1. Tạo `Backend/SportConnect.Core/Entities/CourtBlock.cs` với đầy đủ thuộc tính:
   - `Guid Id = Guid.NewGuid()`, `Guid VenueId`, `Guid? CourtId`, `DateTime StartTime`, `DateTime EndTime`, `string BlockType = "MAINTENANCE"`, `string? Reason`, `Guid CreatedByOwnerId`, `DateTime CreatedAt = DateTime.UtcNow`.
   - Navigation properties: `Venue Venue = null!`, `Court? Court`.
2. Tạo `Backend/SportConnect.Core/Entities/VenueReport.cs` với đầy đủ thuộc tính:
   - `Guid Id = Guid.NewGuid()`, `Guid ReporterId`, `Guid? VenueId`, `Guid? BookingId`, `Guid? MatchId`, `string Category = ReportConstants.CategoryOther`, `string Description = string.Empty`, `string? EvidenceUrlsJson`, `string Status = ReportConstants.StatusOpen`, `string? AdminNote`, `Guid? ResolvedByAdminId`, `DateTime CreatedAt = DateTime.UtcNow`, `DateTime? ResolvedAt`.
   - Navigation properties: `User Reporter = null!`, `Venue? Venue`, `Booking? Booking`, `Match? Match`.

- [ ] **Step 2: Add V1 extensible properties to existing Entities**

1. `Venue.cs`: thêm `bool AllowOnlineBooking = true`, `string? ZaloContact`, `Guid? ReviewedByAdminId`, `DateTime? ReviewedAt`, `string? SuspendReason`, `DateTime? SuspendedAt`, `Guid? SuspendedByAdminId`, `string? MetadataJson`, và `ICollection<CourtBlock> CourtBlocks = new List<CourtBlock>()`.
2. `OwnerProfile.cs`: thêm `Guid? ReviewedByAdminId`, `DateTime? ReviewedAt`.
3. `Booking.cs`: đổi `public Guid? BookerId { get; set; }` và `public User? Booker { get; set; }`; thêm `Guid? CreatedByOwnerId`, `string? CustomerName`, `string? CustomerPhone`, `string? Note`, `string? CancelReason`, `Guid? CancelledByUserId`, `DateTime? CancelledAt`, `string? MetadataJson`.
4. `OwnerOperations.cs` (`MonthlyContract`): thêm `Guid? BookerId`, `string? SelectedDatesJson`, `string? Note`, `string? MetadataJson`.
5. `Match.cs`: thêm `bool ShowPlayerCount = true`, `string ApprovalMode = MatchApprovalModes.Manual`, `string? ApprovalCriteriaJson`, `string? DetachedFromBookingReason`, `string? MetadataJson`.
6. `MatchPlayer.cs`: thêm `string? AutoApprovalNotes`.
7. `User.cs`: thêm `string? Gender`, `int? ExperienceMonths`, `double? SelfRatedScore`, `int CompletedMatchesCount = 0`.

- [ ] **Step 3: Build `SportConnect.Core` to verify zero compile errors in Core**

Run: `dotnet build Backend/SportConnect.Core/SportConnect.Core.csproj`
Expected: Build succeeded (0 errors).

- [ ] **Step 4: Commit Task 2**

*(Gộp commit cùng Task 3 & Task 4 hoặc commit riêng Core nếu solution chưa compile hết do `Booking.BookerId` nullable ở tầng trên — ưu tiên giữ working tree sạch chỉ commit sau khi toàn solution compile ở cuối Task 4; đánh dấu xong bước này rồi chuyển thẳng sang Task 3.)*

---

### Task 3: Configure `MyDbContext` for V1 Schema & Verify Persistence Tests

**Files:**
- Modify: `Backend/SportConnect.Infrastructure/Persistence/Context/MyDbContext.cs:8-35,60-95,215-260,420-585,600-630,900-930`
- Test: `Backend/test/SportConnect.UnitTests/V1Wave1/V1SchemaAndNullableBookerTests.cs`

**Interfaces:**
- Consumes: Các Entity cập nhật/mới từ Task 2.
- Produces:
  - `MyDbContext.CourtBlocks : DbSet<CourtBlock>`
  - `MyDbContext.VenueReports : DbSet<VenueReport>`
  - Cấu hình EF Core hoàn chỉnh cho tất cả cột mới, FK optional `Booking.Booker`, filtered unique index `UX_Users_phone`, và các index hiệu năng cho `CustomerPhone`, `CourtBlocks`, `VenueReports`.

- [ ] **Step 1: Write failing persistence & schema tests in `V1SchemaAndNullableBookerTests.cs`**

Tạo `Backend/test/SportConnect.UnitTests/V1Wave1/V1SchemaAndNullableBookerTests.cs`:

```csharp
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SportConnect.Core.Constants;
using SportConnect.Core.Entities;
using SportConnect.Infrastructure.Persistence.Repositories;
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
}
```

- [ ] **Step 2: Configure `MyDbContext` for all V1 entities, columns, relations, and indexes**

Cập nhật `Backend/SportConnect.Infrastructure/Persistence/Context/MyDbContext.cs`:
1. Thêm `public DbSet<CourtBlock> CourtBlocks => Set<CourtBlock>();` và `public DbSet<VenueReport> VenueReports => Set<VenueReport>();`.
2. Trong `User`: cấu hình `Gender` (`nvarchar(20)`), `ExperienceMonths`, `SelfRatedScore`, `CompletedMatchesCount` (default `0`), và filtered unique index:
   ```csharp
   entity.HasIndex(e => e.Phone)
       .IsUnique()
       .HasFilter("[phone] IS NOT NULL AND [phone] <> ''")
       .HasDatabaseName("UX_Users_phone");
   ```
3. Trong `OwnerProfile`: cấu hình `ReviewedByAdminId` (`reviewed_by_admin_id`), `ReviewedAt` (`reviewed_at`).
4. Trong `Venue`: cấu hình `AllowOnlineBooking` (default `true`), `ZaloContact` (`nvarchar(255)`), `ReviewedByAdminId`, `ReviewedAt`, `SuspendReason` (`nvarchar(1000)`), `SuspendedAt`, `SuspendedByAdminId`, `MetadataJson` (`nvarchar(max)`).
5. Trong `Booking`:
   - `BookerId` optional (`IsRequired(false)`), `HasOne(b => b.Booker).WithMany(u => u.Bookings).HasForeignKey(b => b.BookerId).IsRequired(false).OnDelete(DeleteBehavior.Restrict)`.
   - Cấu hình `CreatedByOwnerId`, `CustomerName` (`nvarchar(255)`), `CustomerPhone` (`nvarchar(50)`), `Note` (`nvarchar(500)`), `CancelReason` (`nvarchar(1000)`), `CancelledByUserId`, `CancelledAt`, `MetadataJson` (`nvarchar(max)`).
   - Thêm index `IX_Bookings_customer_phone` trên `CustomerPhone`.
6. Trong `MonthlyContract`: cấu hình `BookerId`, `SelectedDatesJson` (`nvarchar(max)`), `Note` (`nvarchar(500)`), `MetadataJson` (`nvarchar(max)`), index `IX_MonthlyContracts_customer_phone` trên `CustomerPhone`.
7. Trong `Match`: cấu hình `ShowPlayerCount` (default `true`), `ApprovalMode` (`nvarchar(30)`, default `"MANUAL"`), `ApprovalCriteriaJson` (`nvarchar(max)`), `DetachedFromBookingReason` (`nvarchar(500)`), `MetadataJson` (`nvarchar(max)`).
8. Trong `MatchPlayer`: cấu hình `AutoApprovalNotes` (`auto_approval_notes`, `nvarchar(500)`).
9. Thêm block cấu hình `CourtBlock` (bảng `CourtBlocks`, FK `VenueId` Cascade, FK `CourtId` optional `NoAction`, index `IX_CourtBlocks_venue_id_start_end` trên `(VenueId, StartTime, EndTime)`).
10. Thêm block cấu hình `VenueReport` (bảng `VenueReports`, FK `ReporterId` `Restrict`, FK `VenueId` optional `SetNull`/`NoAction` — dùng `NoAction` tránh SQL Server multiple cascade paths, FK `BookingId` optional `NoAction`, FK `MatchId` optional `NoAction`, index `IX_VenueReports_status_created_at` trên `(Status, CreatedAt)`).

*(Không cần chạy test ngay nếu `Application`/`Infrastructure` còn lỗi biên dịch do `Booking.BookerId` thành `Guid?` — tiến thẳng sang Task 4 để giải quyết toàn bộ lỗi biên dịch rồi chạy test chung cả Task 3 + Task 4.)*

---

### Task 4: Make All Booking Consumers, DTOs & Services Null-Safe for `Booking.BookerId`

**Files:**
- Modify: `Backend/SportConnect.Application/DTOs/Public/PublicVenueDtos.cs:88-110`
- Modify: `Backend/SportConnect.Application/DTOs/Admin/AdminModerationDtos.cs:3-20`
- Modify: `Backend/SportConnect.Application/DTOs/Owner/OwnerOperationsDtos.cs:161-170`
- Modify: `Backend/SportConnect.Application/Services/Bookings/BookingDtoMapper.cs:62-115`
- Modify: `Backend/SportConnect.Application/Services/Owner/OwnerBookingService.cs:120-195`
- Modify: `Backend/SportConnect.Infrastructure/Services/AdminModerationService.cs:65-115`
- Modify: `Backend/SportConnect.Infrastructure/Services/OwnerOperationsService.cs:585-635`
- Test: `Backend/test/SportConnect.UnitTests/V1Wave1/V1SchemaAndNullableBookerTests.cs` (bổ sung test null-safe cho Mapper, AdminModeration, CRM)

**Interfaces:**
- Consumes: `Booking.BookerId : Guid?`, `Booking.CustomerName`, `Booking.CustomerPhone`, `Booking.CancelReason` từ Task 2 & Task 3.
- Produces:
  - `BookingDto` bổ sung `CustomerName : string?`, `CustomerPhone : string?`, `CancelReason : string?`, `CreatedByOwnerId : Guid?`, `MonthlyContractId : Guid?`, `Note : string?`.
  - `AdminBookingItemDto.BookerId : Guid?`, `AdminBookingItemDto.CancelReason : string?`.
  - `OwnerCustomerDto.UserId : Guid?`, `OwnerCustomerDto.IsLinkedAccount : bool`.
  - `BookingDtoMapper.MapToDtosAsync`, `AdminModerationService.GetBookingsPagedAsync`, `OwnerOperationsService.GetCustomersAsync` chạy an toàn 100% khi `Booking.BookerId == null`.

- [ ] **Step 1: Add failing null-safe service tests to `V1SchemaAndNullableBookerTests.cs`**

Thêm 2 test vào `Backend/test/SportConnect.UnitTests/V1Wave1/V1SchemaAndNullableBookerTests.cs`:

```csharp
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
```

- [ ] **Step 2: Update DTOs (`BookingDto`, `AdminBookingItemDto`, `OwnerCustomerDto`)**

1. `PublicVenueDtos.cs` (`BookingDto`): thêm `string? CustomerName`, `string? CustomerPhone`, `string? CancelReason`, `Guid? CreatedByOwnerId`, `Guid? MonthlyContractId`, `string? Note`.
2. `AdminModerationDtos.cs` (`AdminBookingItemDto`): đổi `public Guid? BookerId { get; set; }`; thêm `public string? CancelReason { get; set; }`.
3. `OwnerOperationsDtos.cs` (`OwnerCustomerDto`): đổi `public Guid? UserId { get; set; }`; thêm `public bool IsLinkedAccount { get; set; }`.

- [ ] **Step 3: Update `BookingDtoMapper`, `OwnerBookingService`, `AdminModerationService`, `OwnerOperationsService`**

1. `BookingDtoMapper.cs`:
   - Khi thu thập `bookerIds`: lọc `bookings.Where(b => b.BookerId.HasValue).Select(b => b.BookerId!.Value).Distinct().ToList()`.
   - Khi tra cứu `booker`: kiểm tra `if (bookersById != null && b.BookerId.HasValue) bookersById.TryGetValue(b.BookerId.Value, out booker);`.
   - Khi ánh xạ `BookerName`/`BookerPhone`: nếu `includeBookerDetails`, dùng `b.CustomerName ?? booker?.FullName ?? booker?.Username ?? "Unknown"` và `b.CustomerPhone ?? booker?.Phone ?? string.Empty` (giữ tương thích 100% với các booking cũ có `CustomerName == null`!).
   - Ánh xạ thêm `CustomerName = b.CustomerName`, `CustomerPhone = b.CustomerPhone`, `CancelReason = b.CancelReason`, `CreatedByOwnerId = b.CreatedByOwnerId`, `MonthlyContractId = b.MonthlyContractId`, `Note = b.Note`.
2. `OwnerBookingService.cs`:
   - `Guid? bookerId = dto.BookerId.HasValue && dto.BookerId.Value != Guid.Empty ? dto.BookerId.Value : ownerId;` *(giữ hành vi hiện tại ở Wave 1 để không vỡ test cũ; Wave 3 sẽ chuyển sang gắn theo `CustomerPhone` khi thêm form nhập SĐT)*.
3. `AdminModerationService.cs`:
   - Trong filter `search`: thêm null-check `b.Booker != null` và bổ sung tìm theo `b.CustomerName`, `b.CustomerPhone`.
   - Trong projection `AdminBookingItemDto`: `BookerName = b.CustomerName ?? (b.Booker != null ? (b.Booker.FullName ?? b.Booker.Username) : "Khách vãng lai")`, `BookerPhone = b.CustomerPhone ?? (b.Booker != null ? b.Booker.Phone : null)`, `CancelReason = b.CancelReason`.
4. `OwnerOperationsService.cs` (`GetCustomersAsync`):
   - Thay `GroupBy(b => b.BookerId)` bằng khóa gom an toàn: nếu `b.BookerId.HasValue` dùng `"u:" + b.BookerId.Value`, else nếu `!string.IsNullOrWhiteSpace(b.CustomerPhone)` dùng `"p:" + b.CustomerPhone`, else `"b:" + b.Id`.
   - Gán `UserId = first.BookerId`, `IsLinkedAccount = first.BookerId.HasValue`, `Name = first.CustomerName ?? first.Booker?.FullName ?? first.Booker?.Username ?? "Khách hàng"`, `Phone = first.CustomerPhone ?? first.Booker?.Phone ?? "—"`.

- [ ] **Step 4: Run full Backend build and complete unit test suite (including DI smoke test)**

Run: `dotnet test Backend/SportConnect.sln`
Expected: Build succeeded & **ALL tests PASS** (163 existing tests + all new `V1Wave1` tests, including `DependencyInjectionResolutionTests`).

- [ ] **Step 5: Commit Tasks 2–4**

```bash
git add Backend/SportConnect.Core/Entities/ Backend/SportConnect.Infrastructure/Persistence/Context/MyDbContext.cs Backend/SportConnect.Application/ Backend/SportConnect.Infrastructure/Services/ Backend/test/SportConnect.UnitTests/V1Wave1/
git commit -m "feat(schema): extend entities, add CourtBlock and VenueReport, and make Booking.BookerId nullable"
```

---

### Task 5: Generate EF Core Migration `AddV1CoreSchema` & Update Knowledge Graph

**Files:**
- Create: `Backend/SportConnect.Infrastructure/Migrations/<timestamp>_AddV1CoreSchema.cs`
- Create: `Backend/SportConnect.Infrastructure/Migrations/<timestamp>_AddV1CoreSchema.Designer.cs`
- Modify: `Backend/SportConnect.Infrastructure/Migrations/MyDbContextModelSnapshot.cs`

**Interfaces:**
- Consumes: `MyDbContext` hoàn chỉnh từ Task 3.
- Produces: Migration `AddV1CoreSchema` sẵn sàng áp dụng lên SQL Server (`Graduation_Project`) mà không lỗi dữ liệu cũ.

- [ ] **Step 1: Generate EF Core Migration**

Run:
```powershell
dotnet ef migrations add AddV1CoreSchema --project Backend/SportConnect.Infrastructure/SportConnect.Infrastructure.csproj --startup-project Backend/SportConnect.API/SportConnect.API.csproj
```
Expected: Tạo thành công `<timestamp>_AddV1CoreSchema.cs` và cập nhật `MyDbContextModelSnapshot.cs`.

- [ ] **Step 2: Inspect generated migration & harden `UX_Users_phone` against existing blank phones**

Đọc file `<timestamp>_AddV1CoreSchema.cs` vừa sinh ra và xác minh:
1. Không có `DropColumn` / `DropTable` ngoài ý muốn.
2. Trước câu lệnh `migrationBuilder.CreateIndex(name: "UX_Users_phone", ...)`, thêm bước làm sạch dữ liệu an toàn cho các bản ghi `Users` cũ có chuỗi rỗng hoặc khoảng trắng:
   ```csharp
   migrationBuilder.Sql("UPDATE Users SET phone = NULL WHERE phone IS NOT NULL AND LTRIM(RTRIM(phone)) = '';");
   ```
3. Kiểm tra không có multiple cascade paths trên `CourtBlocks` hoặc `VenueReports` (`ReferentialAction.NoAction` / `ReferentialAction.Restrict`).

- [ ] **Step 3: Verify full build, all unit tests, and apply migration (or verify SQL script)**

Run:
```powershell
dotnet test Backend/SportConnect.sln
dotnet ef migrations script --idempotent --project Backend/SportConnect.Infrastructure/SportConnect.Infrastructure.csproj --startup-project Backend/SportConnect.API/SportConnect.API.csproj -o graphify-out/wave1_verify.sql
```
Expected:
- Toàn bộ unit tests PASS (0 failed).
- Lệnh sinh script SQL idempotent kết thúc với exit code `0` (xác minh EF model & migration hợp lệ hoàn toàn; sau khi kiểm tra xóa file tạm `graphify-out/wave1_verify.sql`).
- Nếu SQL Server local đang chạy, áp dụng migration bằng `dotnet ef database update --project Backend/SportConnect.Infrastructure/SportConnect.Infrastructure.csproj --startup-project Backend/SportConnect.API/SportConnect.API.csproj` (nếu SQL Server chưa bật, ghi rõ trong báo cáo để người dùng chạy khi mở DB).

- [ ] **Step 4: Commit Migration & run `graphify update .`**

```bash
git add Backend/SportConnect.Infrastructure/Migrations/
git commit -m "chore(db): add AddV1CoreSchema migration for V1 core entities and indexes"
graphify update .
```

---

## Self-Review Summary (Đã kiểm tra trước khi bàn giao)

- **Spec coverage (Wave 1):** Đã bao phủ 100% mục 5 (`Venue`, `OwnerProfile`, `Booking` nullable `BookerId`, `MonthlyContract`, `Match`, `MatchPlayer.AutoApprovalNotes`, `User` + `UX_Users_phone`, `CourtBlock`, `VenueReport`), `PhoneNormalizer`, thang 7 bậc `SkillLevelScale`, trạng thái `SUSPENDED`, mã lỗi `ErrorCodes` + `messages.json`, và Migration an toàn.
- **Type consistency:** Mọi chữ ký giữa Task 1 → Task 4 (`PhoneNormalizer.Normalize`, `SkillLevelScale.OrderedLevels`, `Booking.BookerId : Guid?`, `AdminBookingItemDto.BookerId : Guid?`, `OwnerCustomerDto.UserId : Guid?`, `CourtBlock`, `VenueReport`) đã đối chiếu trực tiếp với code hiện tại trong repo.
- **Review Focus coverage:** Toàn bộ 5 kịch bản rủi ro trong mục Review Focus đều đã gắn test cụ thể ở Task 1, Task 3, Task 4 và kiểm tra migration ở Task 5.
