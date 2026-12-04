# SportConnect Backend — SOLID Refactoring & TDD Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` (recommended) or `superpowers:executing-plans` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. Execution starts **only after** user explicitly replies `"duyệt"`.

**Goal:** Tái cấu trúc toàn bộ `Backend/` giải quyết dứt điểm 22 vấn đề SOLID trong báo cáo review, xây dựng bộ unit/characterization tests tại `Backend/test/SportConnect.UnitTests/` để khóa chặt hành vi tương tác với Frontend, mở rộng sẵn nền tảng thanh toán đa dịch vụ và hệ thống đa ngôn ngữ `en <-> vi`.

**Architecture:** Giữ nguyên kiến trúc N-Tier (`Core` <- `Application` <- `Infrastructure`, `API` -> `Application`/`Infrastructure`). Đưa toàn bộ business logic về đúng tầng `Application` (loại bỏ khỏi `PaymentController`, `AuthController`, `AdminRepository`, `NotificationService`, `FavoriteVenueService`), đẩy I/O adapter (`EmailService`, `GoogleAuthProvider`, `VnPayPaymentGateway`) ra `Infrastructure`, tách các "God Services" (`AuthService`, `UserService`, `MatchService`) theo Collaborator/Strategy vừa đủ, và chuẩn hóa hợp đồng `IGenericRepository` (Read/Write + `TKey`) cùng hệ thống `AppException`/`ILocalizationService`.

**Tech Stack:** .NET 9 (`net9.0`), ASP.NET Core Web API, EF Core 9, SignalR, xUnit, Moq, FluentAssertions, Microsoft.EntityFrameworkCore.InMemory, Microsoft.AspNetCore.Mvc.Testing.

**Spec:** Thống nhất Giai đoạn 1–2 trong phiên hội thoại ngày 2026-12-04 (kèm báo cáo SOLID review 22 vấn đề).

## Global Constraints
- Chỉ thao tác trong `Backend/` (và file kế hoạch `docs/plans/solid-refactor-timeline.md`); **tuyệt đối không sửa `Frontend/` hay schema database / `Migrations/`**.
- **Không đổi hành vi tương tác với giao diện:** giữ nguyên URL endpoint, HTTP method, cấu trúc JSON (`{ isSuccess, message, data, ... }`), tên JWT claims, VNPay `RspCode` và redirect URL.
- **Ngoại lệ HTTP status đã duyệt (`L2(b)`):** được phép chuyển các `new Exception(...)` trong service sang `AppException` / `BadRequestException` / `NotFoundException` / `ForbiddenException` để trả `400/403/404` chuẩn kỹ thuật thay cho `500`.
- **Phạm vi các phần chưa hoàn thiện:** giữ nguyên hành vi hiện tại (chỉ tạo interface/điểm mở rộng) cho `StaffPermissionService`, `ActivityLogService`, `Venue.BankQrUrl`, `PriceRule.SportType`; giữ mapping/validation bằng C# thuần (chưa bật `AutoMapper`/`FluentValidation`).
- **Quy trình TDD & Git:** mỗi task làm trên worktree/branch riêng (`using-git-worktrees`), viết characterization/unit test PASS trên hành vi hiện tại trước khi sửa (`test-driven-development`), tự review (`requesting-code-review`), xác minh bằng output `dotnet build`/`dotnet test` (`verification-before-completion`), rồi báo cáo kết quả sau mỗi task (nhóm 3–4 vấn đề/đợt).

## Review Focus
1. **Localization `Accept-Language` (`en` / `vi` / rỗng):** bảo đảm mọi chuỗi lỗi đã dịch ở `GlobalExceptionMiddleware.LocalizeErrorMessage` giữ nguyên từng câu chữ với Frontend, kể cả trường hợp header `Accept-Language` null, `"vi-VN"` hoặc `"en-US"`.
2. **VNPay Callback & IPN Edge Cases:** chữ ký sai (`97`), sai `TmnCode` (`97`), `OrderId` không parse được GUID / không tìm thấy booking (`01`), lệch số tiền (`04`), booking đã `CONFIRMED` (`02` idempotent), booking không ở `PENDING` (`02`), và cờ `AllowReturnUrlConfirm` theo `IWebHostEnvironment.IsDevelopment()`.
3. **JWT Claims & Refresh Token Rotation:** giữ nguyên claim key (`sub`, `email`, `unique_name`, `FullName`, `AvatarUrl`, `Phone`, `ClaimTypes.Role`) và cơ chế `NameIdentifier` khi validate expired token trong `RefreshAsync`.
4. **Pricing 30-Minute Block & Precedence:** rule có khoảng thời gian nhỏ hơn (ví dụ 17:00–20:00) phải ưu tiên hơn rule cả ngày (05:00–22:00); rule khớp `DayOfWeek` phải ưu tiên hơn rule `DayOfWeek == null`; slot cuối ngày bị cắt theo `OperatingEndHour` vẫn tính theo tỷ lệ `TotalHours`.
5. **Non-Guid Entity Keys (`SportCategory` `int Id` & Composite Keys):** không nơi nào được gọi `GetByIdAsync(Guid)` trên entity khóa `int` hoặc khóa phức hợp; mọi `FindAsync` không được phụ thuộc vào navigation property chưa load như `b.Court.VenueId`.

---

## 3.1 Nguyên tắc sắp xếp

Thứ tự thực hiện chia thành **5 Wave (T0–T9)** theo nguyên tắc **lưới an toàn -> nền tảng ít rủi ro -> tách phụ thuộc (D/S) -> tinh chỉnh mở rộng (O/L/I) -> dọn dẹp**, đồng thời gom mỗi task **3–4 vấn đề liên quan** theo yêu cầu:
1. **Wave 0 (`T0`):** Tạo project `Backend/test/SportConnect.UnitTests/` và viết characterization test trước khi đụng bất kỳ dòng code sản phẩm nào, tạo baseline xanh để kiểm chứng không đổi hành vi.
2. **Wave 1 (`T1` — 4 vấn đề):** Xử lý nền tảng lỗi (`L2(b)`), localization (`O1`, `S6`), cấu hình/logging (`D5`). Làm sớm vì rủi ro thấp, loại bỏ ngay HTTP 500 giả và giúp các task sau dùng chung `IOptions<T>`, `ILogger<T>`, `ILocalizationService`, `AppException`.
3. **Wave 2 (`T2`–`T6` — tách D & S theo cụm 3–4 vấn đề):**
   - `T2` ưu tiên thanh toán trước vì nhạy cảm nhất và liên quan định hướng thanh toán đa dịch vụ (`S3`, `O2`, `D3-VnPay`, `D4-Payment`).
   - `T3` & `T4` xử lý ranh giới tầng Infrastructure–Application–API (`S5`, `D1`, `D2`, `D3-Email`, `D4-Auth`, `L1`, `I3`) để toàn bộ service nghiệp vụ dùng abstraction chuẩn trước khi tách các file khổng lồ.
   - `T5` & `T6` tách `AuthService` và `UserService` (`S1`, `O5`, `D3-HttpClient`, `S2`, `O3`, `I1`) vì đây là 2 file lớn và khó test nhất.
4. **Wave 3 (`T7`–`T8`):** Xử lý `MatchService` (`S4`, `O4-Match`) và `BookingService`/`OwnerVenueService` (`L2(a)`, `O4-Pricing`, `I2`, `I4`) trên nền test và repository đã ổn định.
5. **Wave 4 (`T9`):** Tổng kiểm tra, xóa interface/file thừa cũ, cập nhật knowledge graph (`graphify update .`) và tài liệu cấu trúc giúp bạn làm chủ hoàn toàn codebase.

---

## 3.2 Bảng timeline

**Giả định ước lượng:** Dự án cá nhân, AI là nhân lực chính viết test & refactor qua TDD; ước lượng bên dưới tính theo **thời gian thực thi AI + thời gian bạn review/duyệt PR**. Tổng quỹ thời gian của bạn dự kiến **~2.5–3 giờ** (đã tính buffer 20%), chia thành từng nhịp PR độc lập, **không ép deadline ngày lịch cứng**.

| ID | Wave/Tuần | Vấn đề (ref báo cáo) | Nguyên tắc | Việc cần làm | Ưu tiên | Ước lượng (Review của bạn / Thực thi) | Phụ thuộc | Rủi ro | Definition of Done | Trạng thái |
|---|---|---|---|---|---|---|---|---|---|---|
| **T0** | Wave 0 (Nhịp 1) | Tiền đề TDD (`/test` backend) | Nền tảng an toàn | Tạo `Backend/test/SportConnect.UnitTests/`, gắn vào `SportConnect.sln`, viết characterization test cho các vùng sắp sửa | P0 (Bắt buộc) | 15p review / 1 phiên | Không | Thấp | `dotnet test Backend/SportConnect.sln` chạy PASS 100% trên code gốc | Hoàn thành (62/62 PASS) |
| **T1** | Wave 1 (Nhịp 1) | `D5`, `S6`, `O1`, `L2(b)` | S, O, L, D | `IOptions<T>`, `ILogger<T>`, từ điển `en <-> vi` (`ILocalizationService`), `ForbiddenException`/`UnauthorizedException`, bỏ `new Exception` -> `AppException`, tách avatar migration khỏi `AdminSeeder` | P1 (Cao) | 20p review / 1 phiên | T0 | Thấp–TB | Không còn `new Exception` / `Console.WriteLine` trong service; `GlobalExceptionMiddleware` hết `switch` cứng; toàn bộ test PASS | Đã xong (chờ commit) |
| **T2** | Wave 2 (Nhịp 2) | `S3`, `O2`, `D3` (VnPay), `D4` (Payment) | S, O, D | Tách `IPaymentService`, `IPaymentGateway` (nhận `PaymentRequest` đa dịch vụ), `IPaymentGatewayFactory`, `IPaymentOrderHandler` (`BookingPaymentOrderHandler`), `VnPayPaymentGateway`; làm mỏng `PaymentController` | P1 (Cao) | 20p review / 1 phiên | T0, T1 | TB | `PaymentController` chỉ gọi `IPaymentService`; `IPaymentGateway` không phụ thuộc `Booking`; test VNPay IPN/Callback/CreateUrl PASS 100% | Đã xong (chờ commit) |
| **T3** | Wave 2 (Nhịp 2) | `S5`, `D1`, `D3` (Email), `D4` (Auth) | S, D | Chuyển workflow Admin lên `AdminService` (`IAdminRepository` chỉ giữ query/data), tạo `IActivityLogService`/`IStaffPermissionService`/`IClientInfoProvider`, chuyển `EmailService` sang `Infrastructure`, chuyển check `AdminKey` vào `AuthService` | P1 (Cao) | 20p review / 1 phiên | T0, T1 | TB | `AuthController` bỏ `IConfiguration`; `Program.cs` không đăng ký concrete service; `AdminService` unit test được bằng mock `IAdminRepository` | Đã xong (chờ commit) |
| **T4** | Wave 2 (Nhịp 3) | `D2`, `L1`, `I3` | D, L, I | Tách `IReadRepository<T>`, `IRepository<T>`, `IKeyedRepository<T, TKey>`; cập nhật `SportCategoryService`; chuyển `NotificationService` & `FavoriteVenueService` về `Application` (dùng repository abstraction thay `MyDbContext`) | P2 (Cao) | 15p review / 1 phiên | T0, T1 | TB | Không còn service nghiệp vụ ở `Infrastructure` inject `MyDbContext`; `SportCategory` không còn phải lách `GetByIdAsync(Guid)`; test PASS | Đã xong (chờ commit) |
| **T5** | Wave 2 (Nhịp 3) | `S1`, `O5`, `D3` (HttpClient) | S, O, D | Tách `AuthService` (551L) thành `IJwtTokenService`, `IPasswordResetService`, `IExternalAuthProvider` (`GoogleAuthProvider` ở `Infrastructure` dùng `IHttpClientFactory`), gom helper cấp user + role `Default` | P1 (Cao) | 20p review / 1 phiên | T0, T1, T3 | TB | `AuthService` < 200 dòng; không còn `new HttpClient()`; Google login/OTP/JWT/Refresh đều có unit test mock độc lập PASS | Đã xong (chờ commit) |
| **T6** | Wave 2 (Nhịp 4) | `S2`, `O3`, `I1` | S, O, I | Tách `IUserService` thành `IUserProfileService` + `IRecommendationService`; áp dụng `IMatchScoringRule`/`ITeamScoringRule`; tách mapper `TeamDto` dùng chung và khử N+1 query | P2 (TB–Cao) | 20p review / 1 phiên | T0, T4 | TB | `UserProfileService` & `RecommendationService` tách biệt; cập nhật `UserController`; test chứng minh điểm match/team & kết quả `QuickMatch` không đổi | Đã xong (chờ commit) |
| **T7** | Wave 3 (Nhịp 4) | `S4`, `O4` (Match) + Bug `CancelMatchAsync` | S, O | Tách `MatchDtoMapper`, `MatchParticipantStatuses`, helper `TryNotifyAsync`, `IMatchGuestService`; xử lý bug vòng lặp `CancelMatchAsync:390-401` (báo & duyệt trước khi sửa) | P2 (TB) | 15p review / 1 phiên | T0, T1 | TB | `MatchService` gọn, không lặp mapping 2 lần và không lặp 5 khối `try/catch`; unit test vòng đời Match PASS | Đã xong (chờ commit) |
| **T8** | Wave 3 (Nhịp 5) | `L2(a)`, `O4` (Pricing), `I2`, `I4` | L, O, I | Sửa `b.Court.VenueId` ở `BookingService.GetAvailabilityAsync`; tách `IPricingRuleSelector`; tách `IBookingService` với `IOwnerBookingService`; tách `IOwnerVenueService` thành 4 interface/service (`Venue`, `VenueImage`, `Court`, `PriceRule`) | P2 (TB) | 20p review / 1 phiên | T0, T1, T4 | Thấp–TB | `BookingService` pass trên mock repo không proxy EF; bảng giá 30 phút & dashboard stats khớp 100%; `OwnerVenueController` & `BookingController` dùng interface hẹp | Đã xong (chờ commit) |
| **T9** | Wave 4 (Nhịp 5) | Tổng kiểm tra & Tài liệu | Toàn bộ SOLID | Dọn unused interfaces/files (`IUserService`, `IVnPayService` cũ nếu thay thế), rà soát build/test toàn solution, `graphify update .`, viết `docs/architecture-solid-guide.md` | P3 (Hoàn tất) | 15p review / 1 phiên | T1–T8 | Thấp | `dotnet build` & `dotnet test` xanh 100%; 0 cảnh báo thiếu DI; báo cáo nghiệm thu 22/22 vấn đề SOLID | Đã xong (chờ commit) |

---

## 3.3 Chi tiết từng task

### Task T0: Wave 0 — Dựng project test & Characterization Tests Baseline
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/test/SportConnect.UnitTests/SportConnect.UnitTests.csproj`
- Create: `Backend/test/SportConnect.UnitTests/Characterization/` (`GlobalExceptionMiddlewareTests.cs`, `VnPayServiceTests.cs`, `PaymentControllerTests.cs`, `AuthServiceTests.cs`, `BookingServiceTests.cs`, `MatchServiceTests.cs`, `UserServiceTests.cs`, `AdminRepositoryTests.cs`, `OwnerVenueServiceTests.cs`, `SportCategoryServiceTests.cs`)
- Modify: `Backend/SportConnect.sln` (add project `SportConnect.UnitTests`)

**Interfaces:**
- Consumes: toàn bộ public signatures hiện tại của `SportConnect.API`, `SportConnect.Application`, `SportConnect.Infrastructure`, `SportConnect.Core`.
- Produces: lệnh baseline `dotnet test Backend/SportConnect.sln` (xUnit + Moq + FluentAssertions + EF Core InMemory).

**Test cần viết trước khi sửa (characterization tests khóa hành vi hiện có):**
- `GlobalExceptionMiddlewareTests`: kiểm tra `Accept-Language: en` vs `vi` cho các câu hiện có trong `LocalizeErrorMessage`, kiểm tra `AppException` -> `StatusCode` tương ứng, `Exception` -> 500.
- `VnPayServiceTests` & `PaymentControllerTests`: khóa hành vi `CreatePaymentUrl` (tính `vnp_Amount = TotalPrice * 100`, `vnp_TxnRef`), `ExecutePayment` (HMACSHA512 signature valid/invalid), `VnPayIpn` (`97`/`01`/`04`/`02`/`00`), `VnPayCallback` redirect URL.
- `AuthServiceTests`: khóa login sai pass, tài khoản bị khóa (`Status == false`), admin login kiểm tra role `Admin`, register gán `AppRoles.Default`, JWT claims (`sub`, `email`, `unique_name`, `FullName`, `AvatarUrl`, `Phone`, `role`), `ForgotPassword` & `ResetPassword` OTP hash, `RefreshAsync`.
- `BookingServiceTests`: khóa `CalculatePriceForBlock` (rule ngắn thắng rule dài, `DayOfWeek` thắng `null`, cắt slot cuối ngày), `CreateBookingAsync` (overlap -> lỗi), `GetOwnerDashboardStatsAsync`.
- `UserServiceTests`, `MatchServiceTests`, `AdminRepositoryTests`, `OwnerVenueServiceTests`, `SportCategoryServiceTests`: khóa kết quả recommendation score, đếm `CurrentPlayers`, duyệt/từ chối owner, CRUD court/price rules, CRUD `SportCategory`.

**Cách xác minh không đổi hành vi:** chạy `dotnet test Backend/SportConnect.sln` và ghi nhận 100% characterization tests PASS trên code gốc trước khi refactor bất kỳ file nào.
**Kế hoạch rollback:** xóa thư mục `Backend/test/` và revert `Backend/SportConnect.sln`.
**Cách chia PR:** `PR #0 — chore(test): add SportConnect.UnitTests and characterization baseline`.

- [x] **Step 1:** Tạo worktree/branch `refactor/t0-test-baseline` bằng `using-git-worktrees` *(fallback làm trực tiếp trên working tree `review-SOLID` do sandbox chặn `.git/index.lock`)*.
- [x] **Step 2:** Tạo `Backend/test/SportConnect.UnitTests/SportConnect.UnitTests.csproj` (net9.0, xunit, Moq, FluentAssertions, Microsoft.EntityFrameworkCore.InMemory) và add vào `Backend/SportConnect.sln`.
- [x] **Step 3:** Viết bộ characterization tests nêu trên cho các module lõi (đã bổ sung đầy đủ edge cases sau code review độc lập: 62 test cases).
- [x] **Step 4:** Chạy `dotnet test Backend/SportConnect.sln` xác nhận toàn bộ PASS (62/62 PASS).
- [ ] **Step 5:** Commit & gửi báo cáo chốt `PR #0` *(chờ chọn phương án chốt nhánh ở `finishing-a-development-branch`)*.

---

### Task T1: Wave 1 — Chuẩn hóa Error, Localization `en <-> vi`, Config Options & Seeder (`D5`, `S6`, `O1`, `L2(b)`)
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/SportConnect.Core/Exceptions/ForbiddenException.cs`, `Backend/SportConnect.Core/Exceptions/UnauthorizedException.cs`, `Backend/SportConnect.Core/Constants/ErrorCodes.cs`
- Create: `Backend/SportConnect.Application/Interfaces/ILocalizationService.cs`, `Backend/SportConnect.Application/Options/` (`JwtSettings.cs`, `EmailSettings.cs`, `VnPaySettings.cs`, `AdminSettings.cs`)
- Create: `Backend/SportConnect.Infrastructure/Services/JsonLocalizationService.cs`, `Backend/SportConnect.API/Localization/messages.json` (bảng matching `en <-> vi` dùng chung cho lỗi & thông báo hệ thống)
- Create: `Backend/SportConnect.API/Seeders/UserAvatarMigrationTask.cs` (hoặc tách runner riêng chạy có điều kiện)
- Modify: `Backend/SportConnect.Core/Exceptions/AppException.cs` (thêm `string? ErrorCode`)
- Modify: `Backend/SportConnect.API/Middleware/GlobalExceptionMiddleware.cs` (inject `ILocalizationService`, bỏ `switch` cứng)
- Modify: `Backend/SportConnect.API/Seeders/AdminSeeder.cs` (chỉ seed role/user Admin, sửa path mặc định dòng 53 về `/icon/avata_boy_1.avif`, bỏ migration avatar ra ngoài)
- Modify: `Backend/SportConnect.API/Program.cs` (bind `Options`, đăng ký `ILocalizationService`)
- Modify: `Backend/SportConnect.Application/Services/` (`BookingService.cs`, `MatchService.cs`, `OwnerVenueService.cs`, `ReviewService.cs`, `TeamService.cs`, `UserService.cs`, `EmailService.cs`, `AuthService.cs`) & `VnPayService.cs` (dùng `AppException` con + `IOptions<T>` + `ILogger<T>`, bỏ `Console.WriteLine`).
- Test: `Backend/test/SportConnect.UnitTests/Wave1/` (`JsonLocalizationServiceTests.cs`, `ExceptionStatusMappingTests.cs`)

**Interfaces:**
- Consumes: baseline tests từ `T0`.
- Produces:
  - `ILocalizationService`: `string GetMessage(string keyOrFallback, string? language);`
  - `AppException(string message, HttpStatusCode statusCode = HttpStatusCode.BadRequest, string? errorCode = null)`
  - `ForbiddenException(string message, string? errorCode = null)` / `UnauthorizedException(string message, string? errorCode = null)`
  - Strongly-typed `IOptions<JwtSettings>`, `IOptions<EmailSettings>`, `IOptions<VnPaySettings>`, `IOptions<AdminSettings>`.

**Test cần viết trước khi sửa:**
- Test `JsonLocalizationServiceTests`: nạp `messages.json`, kiểm tra tra cứu theo `ErrorCode` và fallback theo message cũ cho cả `"vi"`, `"en"`, `"en-US"`, `null`.
- Test `ExceptionStatusMappingTests`: cập nhật assertion mới cho `L2(b)` (đã được duyệt): `BookingService` slot unavailable -> `BadRequestException` (400), `MatchService` unauthorized -> `ForbiddenException` (403), not found -> `NotFoundException` (404), v.v., và verify JSON body vẫn là `{ isSuccess: false, message: ... }`.

**Cách xác minh không đổi hành vi:** Chạy `dotnet test` kiểm tra mọi message cũ của `AuthService` trong `GlobalExceptionMiddlewareTests` giữ nguyên 100%, đồng thời xác nhận `L2(b)` trả đúng 400/403/404 kèm message rõ ràng.
**Kế hoạch rollback:** Revert PR #1 hoặc giữ lại `T0` baseline.
**Cách chia PR:** `PR #1 — refactor(foundation): centralize en-vi localization, AppException hierarchy, IOptions and ILogger`.

- [x] **Step 1:** Chuẩn bị không gian làm việc (sandbox fallback làm trực tiếp trên `review-SOLID` sau commit T0).
- [x] **Step 2:** Viết unit tests cho `JsonLocalizationService`, `ExceptionStatusMappingTests` và `AdminSeederAndOptionsTests` (TDD Red).
- [x] **Step 3:** Implement `ErrorCode` & `MessageArgs` trên `AppException`, `ForbiddenException`, `UnauthorizedException`, file `Localization/messages.json` + `JsonLocalizationService`, và cập nhật `GlobalExceptionMiddleware`.
- [x] **Step 4:** Thay `new Exception(...)` ở các Application Services bằng exception chuẩn kèm `ErrorCodes`, bind `IOptions<T>` + `ILogger<T>`, tách avatar migration khỏi `AdminSeeder`.
- [ ] **Step 5:** Đã chạy `dotnet build` và `dotnet test` xác nhận PASS 77/77 sau fix review; chờ người dùng chọn phương án commit/hoàn tất nhánh.

---

### Task T2: Wave 2 — Tách Payment Service & Strategy Đa Dịch Vụ / Đa Cổng (`S3`, `O2`, `D3-VnPay`, `D4-Payment`)
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/SportConnect.Application/DTOs/Payment/PaymentModels.cs` (`PaymentRequest`, `PaymentGatewayCallbackResult`, `PaymentProcessResult`)
- Create: `Backend/SportConnect.Application/Interfaces/IPaymentService.cs`, `IPaymentGateway.cs`, `IPaymentGatewayFactory.cs`, `IPaymentOrderHandler.cs`, `IVnPayLibrary.cs`
- Create: `Backend/SportConnect.Application/Services/PaymentService.cs`, `Backend/SportConnect.Application/Services/BookingPaymentOrderHandler.cs`
- Create: `Backend/SportConnect.Infrastructure/Services/VnPayPaymentGateway.cs`, `PaymentGatewayFactory.cs`
- Modify: `Backend/SportConnect.Infrastructure/Services/VnPayLibrary.cs` (implement `IVnPayLibrary`)
- Modify: `Backend/SportConnect.API/Controllers/PaymentController.cs` (gỡ `IUnitOfWork` & `IConfiguration` xử lý VNPay, chỉ inject `IPaymentService` & `IWebHostEnvironment`/`IOptions<VnPaySettings>`)
- Modify: `Backend/SportConnect.API/Program.cs` (đăng ký `IPaymentService`, `IPaymentGateway`, `IPaymentGatewayFactory`, `IPaymentOrderHandler`)
- Deprecate/Remove (sau khi chuyển xong caller): `IVnPayService.cs`, `VnPayService.cs`
- Test: `Backend/test/SportConnect.UnitTests/Wave2/PaymentServiceTests.cs`, `VnPayPaymentGatewayTests.cs`

**Interfaces:**
- Consumes: `IUnitOfWork`, `IOptions<VnPaySettings>`, `AppException` (`T1`).
- Produces:
  - `IPaymentService`:
    - `Task<string> CreatePaymentUrlAsync(string provider, string serviceType, Guid referenceId, Guid userId, string ipAddress);`
    - `Task<PaymentProcessResult> HandleCallbackAsync(string provider, IDictionary<string, string> queryParams, bool allowCommit);`
  - `IPaymentGateway`: `string ProviderName { get; }`, `string CreatePaymentUrl(PaymentRequest request);`, `PaymentGatewayCallbackResult ParseAndVerifyCallback(IDictionary<string, string> queryParams);`
  - `IPaymentOrderHandler`: `string ServiceType { get; }`, `Task<PaymentRequest> ValidateAndBuildRequestAsync(Guid referenceId, Guid userId);`, `Task<PaymentOrderTransitionResult> CompleteOrderAsync(Guid referenceId, long paidAmountTimes100, string transactionId, bool isSuccess, bool allowCommit);`

**Test cần viết trước khi sửa:**
- `PaymentServiceTests`: mock `IPaymentGatewayFactory` + `IPaymentOrderHandler` kiểm tra đủ 6 nhánh VNPay (`InvalidSignature -> 97`, `InvalidTmnCode -> 97`, `OrderNotFound -> 01`, `InvalidAmount -> 04`, `AlreadyConfirmed -> 02`, `Success + allowCommit=false -> pending`, `Success + allowCommit=true -> success`).
- `BookingPaymentOrderHandlerTests`: kiểm tra ownership (`BookerId != userId`), status != `"PENDING"`, cập nhật `CONFIRMED` + `ReceiptUrl`.
- `PaymentControllerTests`: cập nhật mock sang `IPaymentService`, xác minh route `/api/payment/vnpay/{bookingId}`, `/api/payment/vnpay-ipn`, `/api/payment/vnpay-callback` giữ nguyên 100% HTTP response & Redirect URL.

**Cách xác minh không đổi hành vi:** Chạy `PaymentControllerTests` & `VnPayPaymentGatewayTests`, so sánh URL query params và response JSON/Redirect khớp với characterization tests ở `T0`.
**Kế hoạch rollback:** Revert PR #2.
**Cách chia PR:** `PR #2 — refactor(payment): extract IPaymentService and multi-service IPaymentGateway strategy`.

- [x] **Step 1:** Làm tiếp trên nhánh `review-SOLID` theo xác nhận (sau khi giữ T1 ở working tree).
- [x] **Step 2:** Viết unit tests cho `PaymentService`, `BookingPaymentOrderHandler`, `VnPayPaymentGateway` (TDD Red).
- [x] **Step 3:** Tạo interfaces `IPaymentService`, `IPaymentGateway`, `IPaymentGatewayFactory`, `IPaymentOrderHandler`, `IPaymentOrderHandlerFactory` và DTO tổng quát `PaymentRequest`.
- [x] **Step 4:** Implement `VnPayPaymentGateway`, `PaymentGatewayFactory`, `BookingPaymentOrderHandler`, `PaymentOrderHandlerFactory`, `PaymentService`, làm mỏng `PaymentController`, cập nhật `Program.cs` & xóa `IVnPayService`/`VnPayService` cũ.
- [ ] **Step 5:** Đã chạy `dotnet build` & `dotnet test` (103/103 PASS) sau fix review; chờ người dùng chọn phương án commit trước khi sang T3.

---

### Task T3: Wave 2 — Tách nghiệp vụ khỏi AdminRepository, Chuẩn hóa Interfaces Infrastructure & AuthController (`S5`, `D1`, `D3-Email`, `D4-Auth`)
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/SportConnect.Application/Interfaces/IActivityLogService.cs`, `IStaffPermissionService.cs`, `IClientInfoProvider.cs`
- Create: `Backend/SportConnect.Infrastructure/Services/HttpClientInfoProvider.cs`, `Backend/SportConnect.Infrastructure/Services/EmailService.cs` (di chuyển từ Application)
- Modify: `Backend/SportConnect.Application/Interfaces/IAdminRepository.cs` (trả domain entities / pagination data thay vì chứa workflow approve/reject/role)
- Modify: `Backend/SportConnect.Infrastructure/Persistence/Repositories/AdminRepository.cs` (chỉ giữ EF Core queries & persistence, chuyển logic nghiệp vụ approve/reject/role & ảnh mặc định lên `AdminService`)
- Modify: `Backend/SportConnect.Application/Services/AdminService.cs` (ôm workflow duyệt/từ chối/cập nhật role & mapping DTO)
- Modify: `Backend/SportConnect.Application/Services/AuthService.cs` & `IAuthService.cs` (nhận `AdminKey` trong `AdminLoginAsync(AdminLoginDto)` hoặc validate `IOptions<AdminSettings>`)
- Modify: `Backend/SportConnect.API/Controllers/AuthController.cs` (bỏ `IConfiguration` khỏi constructor)
- Modify: `Backend/SportConnect.Infrastructure/Services/ActivityLogService.cs` & `StaffPermissionService.cs` (implement interface, `ActivityLogService` dùng `IClientInfoProvider` thay `IHttpContextAccessor`)
- Modify: `Backend/SportConnect.API/Program.cs` (đăng ký qua interface)
- Delete: `Backend/SportConnect.Application/Services/EmailService.cs` (sau khi di chuyển sang Infrastructure)
- Test: `Backend/test/SportConnect.UnitTests/Wave2/AdminServiceTests.cs`, `ActivityLogServiceTests.cs`, `AuthControllerAndAdminLoginTests.cs`

**Interfaces:**
- Consumes: `IOptions<AdminSettings>`, `IOptions<EmailSettings>`, `IUnitOfWork`.
- Produces: `IActivityLogService`, `IStaffPermissionService`, `IClientInfoProvider`, `IAdminRepository` (data-only methods).

**Test cần viết trước khi sửa:**
- `AdminServiceTests` (dùng Moq `IAdminRepository` — KHÔNG cần `MyDbContext`): test `ApproveOwnerAsync` (đổi status `Verified`, tạo/gán role `Owner`, chuyển Venue `PENDING_APPROVAL -> ACTIVE`, thêm 2 ảnh mặc định nếu chưa có ảnh), `RejectOwnerAsync`, `UpdateUserRolesAsync` (luôn giữ `AppRoles.Default`).
- `AuthControllerTests`: kiểm tra `AdminLogin` với key sai -> `401` `{ isSuccess: false, message: "Admin key không hợp lệ." }` khi logic đã chuyển vào `AuthService`.
- `ActivityLogServiceTests`: mock `IClientInfoProvider` kiểm tra IP và UserAgent được ghi đúng.

**Cách xác minh không đổi hành vi:** Đối chiếu kết quả `AdminServiceTests` với `AdminRepositoryTests` từ `T0`; kiểm tra `AuthController.AdminLogin` giữ nguyên response 401/200.
**Kế hoạch rollback:** Revert PR #3.
**Cách chia PR:** `PR #3 — refactor(layers): move Admin workflow to Application, EmailService to Infrastructure, add interfaces for ActivityLog and StaffPermission`.

- [x] **Step 1:** Làm tiếp trên working tree nhánh `review-SOLID` theo xác nhận.
- [x] **Step 2:** Viết tests cho `AdminService`, `ActivityLogService`/`StaffPermissionService`, `AuthController` & `AuthService.AdminLoginAsync` (TDD Red).
- [x] **Step 3:** Tạo `IActivityLogService`, `IStaffPermissionService`, `IClientInfoProvider` + `HttpClientInfoProvider`; di chuyển `EmailService` sang `Infrastructure`.
- [x] **Step 4:** Tái cấu trúc `IAdminRepository` / `AdminRepository` / `AdminService` và chuyển check `AdminKey` khỏi `AuthController` vào `AuthService`.
- [ ] **Step 5:** Đã chạy `dotnet build` & `dotnet test` (120/120 PASS) sau fix review; chờ người dùng chọn phương án commit trước khi sang T4.

---

### Task T4: Wave 2 — Tách Repository Read/Write/Keyed & Chuyển Notification/Favorite về Application (`D2`, `L1`, `I3`)
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/SportConnect.Application/Interfaces/IReadRepository.cs`, `IKeyedRepository.cs`, `IFavoriteVenueRepository.cs`
- Create: `Backend/SportConnect.Application/Services/NotificationService.cs`, `Backend/SportConnect.Application/Services/FavoriteVenueService.cs`
- Create: `Backend/SportConnect.Infrastructure/Persistence/Repositories/FavoriteVenueRepository.cs` (giữ EF Core query `PriceRules.Min()` tối ưu)
- Modify: `Backend/SportConnect.Application/Interfaces/IGenericRepository.cs` (kế thừa `IReadRepository<T>`, bỏ ép `GetByIdAsync(Guid)` bắt buộc cho mọi `T` -> chuyển sang `IKeyedRepository<T, TKey>` hoặc `IGuidRepository<T>`), `IUnitOfWork.cs`
- Modify: `Backend/SportConnect.Infrastructure/Persistence/Repositories/GenericRepository.cs`, `UnitOfWork.cs`
- Modify: `Backend/SportConnect.Application/Services/SportCategoryService.cs` (dùng `GetByIdAsync(int id)` chuẩn thay vì lách `FindAsync`)
- Modify: `Backend/SportConnect.API/Program.cs`
- Delete: `Backend/SportConnect.Infrastructure/Services/NotificationService.cs`, `FavoriteVenueService.cs` (sau khi chuyển sang Application)
- Test: `Backend/test/SportConnect.UnitTests/Wave2/NotificationServiceTests.cs`, `FavoriteVenueServiceTests.cs`, `SportCategoryServiceTests.cs`

**Interfaces:**
- Consumes: `INotificationPublisher`, `IUnitOfWork`.
- Produces:
  - `IReadRepository<T>` (`GetAllAsync`, `FindAsync`, `CountAsync`) & `IWriteRepository<T>` (backed by `ReadWriteRepository<T>` không giả định khóa `Guid`)
  - `IKeyedRepository<T, TKey>` (`where TKey : notnull`, `Task<T?> GetByIdAsync(TKey id)`)
  - `IGenericRepository<T> : IKeyedRepository<T, Guid>` (tương thích ngược cho entity khóa `Guid` qua `UnitOfWork.Repository<T>()`, thêm `UnitOfWork.KeyedRepository<T, TKey>()` cho `int`/single-key; khóa composite dùng repo chuyên biệt như `IFavoriteVenueRepository`).

**Test cần viết trước khi sửa:**
- `NotificationServiceTests` (dùng Moq `IUnitOfWork` + `INotificationPublisher` — không cần `MyDbContext`): test `CreateNotificationAsync` gọi lưu DB và đẩy SignalR qua `INotificationPublisher`, `MarkAsReadAsync`, `MarkAllAsReadAsync`.
- `FavoriteVenueServiceTests` (dùng Moq `IFavoriteVenueRepository` + `IUnitOfWork`): test `ToggleFavoriteAsync` (thêm/xóa), `GetFavoriteVenuesAsync` giữ nguyên `Rating = 5.0` & `MinPrice`.
- `SportCategoryServiceTests`: verify `GetByIdAsync(int)` hoạt động qua `IKeyedRepository<SportCategory, int>`.

**Cách xác minh không đổi hành vi:** Chạy toàn bộ test + `SportCategoryServiceTests` từ `T0`; verify `NotificationService` & `FavoriteVenueService` vẫn giữ nguyên DTO và gọi SignalR đúng thứ tự.
**Kế hoạch rollback:** Revert PR #4.
**Cách chia PR:** `PR #4 — refactor(data-access): split IReadRepository/IKeyedRepository and move Notification/Favorite services to Application`.

- [x] **Step 1:** Làm tiếp trên working tree nhánh `review-SOLID` theo xác nhận.
- [x] **Step 2:** Viết tests với mock `IUnitOfWork`/`IFavoriteVenueRepository` cho `NotificationService`, `FavoriteVenueService`, `SportCategoryService`.
- [x] **Step 3:** Tạo `IReadRepository<T>`, `IWriteRepository<T>`, `IKeyedRepository<T, TKey>`, tách `ReadWriteRepository<T>`, cập nhật `GenericRepository`, `UnitOfWork` & `SportCategoryService`.
- [x] **Step 4:** Chuyển `NotificationService` & `FavoriteVenueService` lên `Application`, tạo `FavoriteVenueRepository` ở `Infrastructure`, cập nhật `Program.cs`.
- [ ] **Step 5:** Đã chạy `dotnet build` & `dotnet test` (128/128 PASS) sau fix review; chờ người dùng chọn phương án commit trước khi sang T5.

---

### Task T5: Wave 2 — Tách AuthService & External Auth Provider (`S1`, `O5`, `D3-HttpClient`)
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/SportConnect.Application/Interfaces/IJwtTokenService.cs`, `IPasswordResetService.cs`, `IExternalAuthProvider.cs`, `ExternalUserInfo.cs`
- Create: `Backend/SportConnect.Application/Services/JwtTokenService.cs`, `PasswordResetService.cs`
- Create: `Backend/SportConnect.Infrastructure/Services/GoogleAuthProvider.cs` (dùng `IHttpClientFactory`, thay thế `new HttpClient()`)
- Modify: `Backend/SportConnect.Application/Interfaces/IAuthService.cs` & `AuthService.cs` (thu gọn còn điều phối login/register/external-login/change-password, gom helper tạo user + gán role `Default` dùng chung)
- Modify: `Backend/SportConnect.API/Program.cs` (`AddHttpClient<IExternalAuthProvider, GoogleAuthProvider>()` hoặc registry theo provider name)
- Test: `Backend/test/SportConnect.UnitTests/Wave2/JwtTokenServiceTests.cs`, `PasswordResetServiceTests.cs`, `GoogleAuthProviderTests.cs`, `AuthServiceRefactoredTests.cs`

**Interfaces:**
- Consumes: `IUnitOfWork`, `IEmailService`, `ILocalizationService`, `IOptions<JwtSettings>`, `IOptions<AdminSettings>`.
- Produces:
  - `IJwtTokenService`: `Task<string> GenerateAccessTokenAsync(User user);`, `string GenerateRefreshToken();`, `ClaimsPrincipal GetPrincipalFromExpiredToken(string token);`
  - `IPasswordResetService`: `Task RequestResetOtpAsync(string email);`, `Task ResetPasswordAsync(string email, string otp, string newPassword);`
  - `IExternalAuthProvider`: `string ProviderName { get; }`, `Task<ExternalUserInfo> VerifyTokenAsync(string token);`

**Test cần viết trước khi sửa:**
- `JwtTokenServiceTests`: kiểm tra đúng đủ 6 claims + roles, kiểm tra `GetPrincipalFromExpiredToken` ném lỗi khi alg không phải HS256.
- `PasswordResetServiceTests`: kiểm tra OTP 6 số, HMAC hash khớp, hết hạn -> lỗi, email gửi fail -> rollback token hash trong DB, reset thành công -> xóa refresh token.
- `GoogleAuthProviderTests`: mock `HttpMessageHandler` cho `HttpClient` kiểm tra parse `email`/`name`/`picture`/`sub` và lỗi khi thiếu email hoặc status != 200.

**Cách xác minh không đổi hành vi:** Chạy lại toàn bộ `AuthServiceTests` characterization từ `T0` + test mới trên collaborators, xác nhận JWT payload, RefreshTokenExpiry và behavior forgot/reset giống hệt bản gốc.
**Kế hoạch rollback:** Revert PR #5.
**Cách chia PR:** `PR #5 — refactor(auth): split AuthService into JwtTokenService, PasswordResetService and IExternalAuthProvider`.

- [x] **Step 1:** Thực hiện trực tiếp trên branch hiện tại `review-SOLID` (theo xác nhận người dùng).
- [x] **Step 2:** Viết unit tests cho `JwtTokenService`, `PasswordResetService`, `GoogleAuthProvider` (TDD Red).
- [x] **Step 3:** Tạo interfaces & implement `JwtTokenService`, `PasswordResetService`, `GoogleAuthProvider` (dùng `IHttpClientFactory`).
- [x] **Step 4:** Tái cấu trúc `AuthService` dùng 3 collaborator trên + helper tạo user & gán role mặc định, cập nhật `Program.cs`.
- [ ] **Step 5:** Chạy `dotnet build` & `dotnet test`, kiểm tra PASS 100% (146/146 PASS). Chờ commit & sang T6.

---

### Task T6: Wave 2 — Tách UserService, Recommendation Engine & Scoring Rules (`S2`, `O3`, `I1`)
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/SportConnect.Application/Interfaces/IUserProfileService.cs`, `IRecommendationService.cs`, `IMatchScoringRule.cs`, `ITeamScoringRule.cs`
- Create: `Backend/SportConnect.Application/Services/UserProfileService.cs`, `RecommendationService.cs`, `TeamMapper.cs`
- Create: `Backend/SportConnect.Application/Services/Scoring/` (`MatchSportScoringRule.cs`, `MatchSkillScoringRule.cs`, `MatchLocationScoringRule.cs`, `MatchHostTrustScoringRule.cs`, `TeamSportScoringRule.cs`, `TeamSkillScoringRule.cs`, `TeamLocationScoringRule.cs`, `UserPreferenceParser.cs`)
- Modify: `Backend/SportConnect.API/Controllers/UserController.cs` (inject `IUserProfileService` và `IRecommendationService`)
- Modify: `Backend/SportConnect.Application/Services/TeamService.cs` (tái sử dụng `TeamMapper`)
- Modify: `Backend/SportConnect.API/Program.cs`
- Deprecate/Delete: `IUserService.cs`, `UserService.cs` (sau khi cập nhật toàn bộ caller)
- Test: `Backend/test/SportConnect.UnitTests/Wave2/UserProfileServiceTests.cs`, `RecommendationServiceTests.cs`, `ScoringRulesTests.cs`

**Interfaces:**
- Consumes: `IUnitOfWork`, `IMatchService`, `AppException`.
- Produces:
  - `IUserProfileService`: `GetUserProfileAsync(Guid userId)`, `UpdateUserProfileAsync(Guid userId, UpdateProfileDto dto)`
  - `IRecommendationService`: `GetMatchRecommendationsAsync(Guid userId)`, `GetTeamRecommendationsAsync(Guid userId)`, `QuickMatchAsync(Guid userId, QuickMatchRequestDto dto)`
  - `IMatchScoringRule` / `ITeamScoringRule`: `ScoringContribution Evaluate(ScoringContext context);`

**Test cần viết trước khi sửa:**
- `UserProfileServiceTests`: kiểm tra Get/Update profile độc lập không cần mock `IMatchService` hay danh sách `IMatchScoringRule`.
- `RecommendationServiceTests` & `ScoringRulesTests`: kiểm tra từng rule riêng lẻ (+40/+30/+20/+10 cho Match; +45/+30/+25 cho Team), kiểm tra batch load `Booking`/`Court`/`Venue`/`User` (không còn query N+1 trong vòng lặp `foreach`) mà **điểm `MatchScore` và `MatchReasons` đầu ra trùng khớp 100% với `UserServiceTests` của `T0`**.

**Cách xác minh không đổi hành vi:** So sánh trực tiếp output `MatchScore`, `MatchReasons`, thứ tự `.OrderByDescending` trên cùng bộ fixture giữa `UserService` cũ và `RecommendationService` mới.
**Kế hoạch rollback:** Revert PR #6.
**Cách chia PR:** `PR #6 — refactor(user): split IUserProfileService and rule-based IRecommendationService`.

- [x] **Step 1:** Thực hiện trực tiếp trên branch hiện tại `review-SOLID` (theo xác nhận người dùng).
- [x] **Step 2:** Viết unit tests cho `UserProfileService`, từng `IMatchScoringRule` / `ITeamScoringRule` và `RecommendationService` (TDD Red).
- [x] **Step 3:** Tạo `IUserProfileService`, `IRecommendationService`, `TeamMapper`, `UserPreferenceParser` và các class scoring rule.
- [x] **Step 4:** Implement `UserProfileService` & `RecommendationService` (batch load dữ liệu tránh N+1), cập nhật `UserController`, `TeamService`, `Program.cs` (dọn `IUserService`/`UserService`).
- [ ] **Step 5:** Chạy `dotnet build` & `dotnet test`, kiểm tra PASS 100% (173/173 PASS). Chờ commit & sang T7.

---

### Task T7: Wave 3 — Refactor MatchService & Xử lý Bug `CancelMatchAsync` (`S4`, `O4-Match`)
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/SportConnect.Core/Constants/MatchStatuses.cs` (chứa constant + helper `IsActiveParticipant`)
- Create: `Backend/SportConnect.Application/Services/MatchDtoMapper.cs`, `Backend/SportConnect.Application/Interfaces/IMatchGuestService.cs`, `Backend/SportConnect.Application/Services/MatchGuestService.cs`
- Modify: `Backend/SportConnect.Application/Services/MatchService.cs` (dùng `MatchDtoMapper`, `MatchStatuses`, helper `TryNotifyAsync` với `ILogger<MatchService>`, `IMatchGuestService`)
- Modify: `Backend/SportConnect.API/Program.cs`
- Test: `Backend/test/SportConnect.UnitTests/Wave3/MatchDtoMapperTests.cs`, `MatchServiceRefactoredTests.cs`

**Interfaces:**
- Consumes: `IUnitOfWork`, `INotificationService`, `ILogger<MatchService>`, `AppException`.
- Produces: `MatchDtoMapper` (dùng chung cho `GetAllMatchesAsync` và `GetMatchByIdAsync`), `IMatchGuestService`.

**Lưu ý quy trình `systematic-debugging`:**
- Tại `MatchService.CancelMatchAsync:390-401`, code hiện tại set `mp.Status = "REJECTED"` trước khi kiểm tra `if (mp.Status == "APPROVED" || ...)` để gửi thông báo hủy. Khi tới Task T7, **dừng báo cáo xác nhận lại với bạn** trước khi fix bug gửi thông báo này (để đảm bảo đồng ý thay đổi hành vi từ "không gửi thông báo hủy" -> "gửi đúng cho người chơi trước đó đang `APPROVED`/`PENDING`/`ATTENDED`").

**Test cần viết trước khi sửa:**
- `MatchDtoMapperTests`: test map danh sách nhiều match và 1 match đơn cho ra DTO giống hệt nhau.
- `MatchServiceRefactoredTests`: test `Join`, `Approve` (chuyển `"FULL"` khi đủ `MaxPlayers`), `Leave` (mở lại `"OPEN"`), `UpdateAttendance`, `AddExternalPlayer` (qua `IMatchGuestService`), `CancelMatch` (mock `INotificationService` Verify notification).

**Cách xác minh không đổi hành vi:** Chạy lại `MatchServiceTests` characterization từ `T0` + test mới.
**Kế hoạch rollback:** Revert PR #7.
**Cách chia PR:** `PR #7 — refactor(match): extract MatchDtoMapper, status helpers, guest service and clean notification handling`.

- [x] **Step 1:** Thực hiện trực tiếp trên branch hiện tại `review-SOLID` (theo xác nhận người dùng).
- [x] **Step 2:** Dùng `systematic-debugging` kiểm tra lại `CancelMatchAsync`, báo bạn xác nhận và sửa bug notification hủy kèo (lọc theo trạng thái trước khi set `REJECTED` & bỏ qua `@sportconnect.guest`).
- [x] **Step 3:** Viết unit tests cho `MatchDtoMapper`, `MatchGuestService`, `MatchService` (TDD Red).
- [x] **Step 4:** Tách `MatchStatuses`, `MatchDtoMapper`, `MatchGuestService`, `TryNotifyAsync`, cập nhật `MatchService` và `Program.cs`.
- [ ] **Step 5:** Chạy `dotnet build` & `dotnet test`, kiểm tra PASS 100% (181/181 PASS). Chờ commit & sang T8.

---

### Task T8: Wave 3 — Refactor BookingService & Tách OwnerVenueService (`L2(a)`, `O4-Pricing`, `I2`, `I4`)
**Phạm vi file/class bị ảnh hưởng:**
- Create: `Backend/SportConnect.Application/Interfaces/IPricingRuleSelector.cs`, `IOwnerBookingService.cs`
- Create: `Backend/SportConnect.Application/Interfaces/IVenueManagementService.cs`, `IVenueImageService.cs`, `ICourtManagementService.cs`, `IVenuePricingService.cs`
- Create: `Backend/SportConnect.Application/Services/PricingRuleSelector.cs`, `OwnerBookingService.cs`
- Create: `Backend/SportConnect.Application/Services/Owner/` (`VenueManagementService.cs`, `VenueImageService.cs`, `CourtManagementService.cs`, `VenuePricingService.cs`)
- Modify: `Backend/SportConnect.Application/Interfaces/IBookingService.cs` & `BookingService.cs` (giữ `GetAvailabilityAsync`, `CreateBookingAsync`, `GetMyBookingsAsync`; sửa `GetAvailabilityAsync` bỏ `b.Court.VenueId` dùng `courtIds.Contains(b.CourtId)`)
- Modify: `Backend/SportConnect.API/Controllers/BookingController.cs` (inject `IBookingService` + `IOwnerBookingService`)
- Modify: `Backend/SportConnect.API/Controllers/OwnerVenueController.cs` (inject 4 interface hẹp thay `IOwnerVenueService`)
- Modify: `Backend/SportConnect.API/Program.cs`
- Deprecate/Delete: `IOwnerVenueService.cs`, `OwnerVenueService.cs`
- Test: `Backend/test/SportConnect.UnitTests/Wave3/PricingRuleSelectorTests.cs`, `OwnerBookingServiceTests.cs`, `OwnerVenueServicesTests.cs`

**Interfaces:**
- Consumes: `IUnitOfWork`, `AppException`.
- Produces: `IPricingRuleSelector`, `IBookingService` (Player/Public), `IOwnerBookingService` (Owner), `IVenueManagementService`, `IVenueImageService`, `ICourtManagementService`, `IVenuePricingService`.

**Test cần viết trước khi sửa:**
- `BookingServiceTests`: test `GetAvailabilityAsync` với `Mock<IReadRepository<Booking>>` trả entity có `Court = null` (chứng minh hết phụ thuộc navigation property `b.Court.VenueId`).
- `PricingRuleSelectorTests`: test đủ case rule ngắn vs dài, `DayOfWeek` vs `null`, slot 30 phút và slot lẻ cuối ngày.
- `OwnerBookingServiceTests` & `OwnerVenueServicesTests`: test phân quyền `venue.OwnerId != ownerId` ném `ForbiddenException`/`NotFoundException`, test thêm/sửa/xóa court, image, price rules.

**Cách xác minh không đổi hành vi:** Chạy lại `BookingServiceTests` & `OwnerVenueServiceTests` characterization từ `T0` + test mới; kiểm tra toàn bộ endpoint của `BookingController` & `OwnerVenueController` giữ nguyên route/payload.
**Kế hoạch rollback:** Revert PR #8.
**Cách chia PR:** `PR #8 — refactor(booking-venue): split Booking/OwnerBooking, IPricingRuleSelector and segregate OwnerVenue services`.

- [x] **Step 1:** Thực hiện trực tiếp trên branch hiện tại `review-SOLID` (theo xác nhận người dùng).
- [x] **Step 2:** Viết unit tests cho `PricingRuleSelector`, `OwnerBookingService`, 4 OwnerVenue services và test mock `Court = null` cho `BookingService` (TDD Red).
- [x] **Step 3:** Tách `IPricingRuleSelector` & `IOwnerBookingService`, sửa query `courtIds` trong `BookingService` và sửa bug Chủ Nhật ở `GetOwnerDashboardStatsAsync`.
- [x] **Step 4:** Tách `OwnerVenueService` thành 4 service gọn, cập nhật `BookingController`, `OwnerVenueController`, `Program.cs`, xóa `IOwnerVenueService`/`OwnerVenueService`.
- [ ] **Step 5:** Chạy `dotnet build` & `dotnet test`, kiểm tra PASS 100% (193/193 PASS). Chờ commit & sang T9.

---

### Task T9: Wave 4 — Dọn dẹp, Tổng kiểm tra, Graphify & Tài liệu hệ thống
**Phạm vi file/class bị ảnh hưởng:**
- Create: `docs/architecture-solid-guide.md` (sơ đồ các tầng, danh sách service/interface mới, hướng dẫn thêm payment gateway / scoring rule / ngôn ngữ mới để bạn tự đọc hiểu & mở rộng)
- Modify / Delete: dọn các `using` dư thừa, xóa file cũ đã thay thế hoàn toàn (`IUserService.cs`, `UserService.cs`, `IVnPayService.cs`, `VnPayService.cs`, `IOwnerVenueService.cs`, `OwnerVenueService.cs` nếu chưa xóa ở các task trước), chạy `graphify update .`.
- Test: chạy toàn bộ `dotnet build Backend/SportConnect.sln` và `dotnet test Backend/SportConnect.sln --verbosity normal`.

**Interfaces:** Không tạo interface mới.
**Test cần viết trước khi sửa:** bổ sung DI Smoke Test (`DependencyInjectionResolutionTests.cs` dùng `WebApplicationFactory<Program>` hoặc build `ServiceProvider` từ `Program` kiểm tra mọi Controller và Service resolve được không lỗi thiếu DI!).
**Cách xác minh không đổi hành vi:** `dotnet test` PASS 100% + DI Smoke Test resolve toàn bộ controller/service thành công.
**Kế hoạch rollback:** Revert PR #9.
**Cách chia PR:** `PR #9 — chore(cleanup): verify full DI resolution, update graphify and add architecture guide`.

- [x] **Step 1:** Thực hiện trực tiếp trên branch hiện tại `review-SOLID` (theo xác nhận người dùng).
- [x] **Step 2:** Viết `DependencyInjectionResolutionTests` kiểm tra mọi Controller/Service resolve được từ `WebApplication` container (`ValidateScopes = true`, `ValidateOnBuild = true`).
- [x] **Step 3:** Rà soát dead code, tách `ServiceCollectionExtensions`, dọn `using` dư trong `Program.cs`, đối chiếu nghiệm thu 22/22 vấn đề SOLID.
- [x] **Step 4:** Chạy `dotnet build Backend/SportConnect.sln` & `dotnet test` (195/195 PASS); *bỏ qua `graphify update .` theo yêu cầu người dùng*.
- [x] **Step 5:** Viết `docs/architecture-solid-guide.md`, hoàn tất kiểm chứng cuối (195/195 PASS) — chờ commit tổng kết.

---

## 3.4 Phần chung

### Các mốc kiểm tra (Milestones)
1. **M0 — Lưới an toàn sẵn sàng (Sau T0):** Project `Backend/test/SportConnect.UnitTests/` build sạch và chạy PASS toàn bộ characterization tests trên code gốc.
2. **M1 — Nền tảng Error/i18n/Config ổn định (Sau T1):** Toàn bộ exception nghiệp vụ chuẩn hóa `AppException`, file matching `en <-> vi` hoạt động, bỏ `Console.WriteLine`/`IConfiguration` thô.
3. **M2 — Tầng sạch & Mở khóa Testability (Sau T4):** Hoàn tất tách Payment (`T2`), Admin/Infrastructure interfaces (`T3`), Repository/Notification/Favorite (`T4`) — không còn nghiệp vụ ở Controller/Repository hay phụ thuộc cứng `MyDbContext` trong Application services.
4. **M3 — Chia nhỏ God Services & Đạt 22/22 SOLID (Sau T8):** `AuthService`, `UserService`, `MatchService`, `BookingService`, `OwnerVenueService` đều gọn, đạt S-O-L-I-D và có test coverage cho từng unit.
5. **M4 — Nghiệm thu Production-ready (Sau T9):** `dotnet build` 0 warnings mới, `dotnet test` xanh 100%, DI container resolve đủ toàn bộ controller, tài liệu kiến trúc hoàn chỉnh.

### Rủi ro tổng thể & Cách giảm thiểu
- **Rủi ro 1 — Thay đổi ngầm hành vi trả về Frontend (đặc biệt Auth claims, VNPay redirect, Booking price):**
  - *Giảm thiểu:* Khóa hành vi bằng characterization test ở `T0` trước khi chạm code; giữ nguyên toàn bộ DTO và JSON wrapper `{ isSuccess, message, data }`.
- **Rủi ro 2 — Lệch EF Core tracking hoặc transaction khi tách `AdminRepository` -> `AdminService` (`T3`) hoặc `Notification`/`Favorite` (`T4`):**
  - *Giảm thiểu:* Test trực tiếp các luồng save/update bằng EF Core InMemory trong integration/repository tests và kiểm tra hành vi `SaveChangesAsync`/`CompleteAsync`.
- **Rủi ro 3 — Thiếu sót đăng ký DI ở `Program.cs` khi tách nhiều interface nhỏ (`T5`, `T6`, `T8`):**
  - *Giảm thiểu:* Bổ sung `DependencyInjectionResolutionTests` kiểm tra resolve mọi controller ngay từ `T9` (và chạy kiểm chứng `dotnet build` sau mỗi task).
- **Rủi ro 4 — Đụng bug có sẵn trong codebase khi refactor (ví dụ `MatchService.CancelMatchAsync`):**
  - *Giảm thiểu:* Thực hiện đúng quy trình: dừng lại, tái hiện bằng test (`systematic-debugging`), báo cáo và xin lệnh duyệt của bạn trước khi sửa.

### Danh sách việc cố tình KHÔNG làm (kèm lý do)
1. **Không sửa `Frontend/user`, `Frontend/admin` và `Migrations/`:** Theo ranh giới an toàn đã chốt ở Giai đoạn 1 để tránh rủi ro dây chuyền và không đụng schema DB.
2. **Không thiết lập CI/CD hay cấu hình deploy:** Theo thống nhất của bạn ở Câu hỏi 4/6 (để sau khi hoàn tất refactor SOLID).
3. **Không chuyển Domain Entities (`Core/Entities/*`) sang Rich Domain Model (DDD) và không dùng `MediatR`/CQRS:** Giữ phong cách Service Layer N-Tier nhất quán để bạn dễ đọc hiểu và tự phát triển tính năng sau này.
4. **Không viết lại toàn bộ `GenericRepository<T>` cho cả 18 entity:** Chỉ sửa `IReadRepository`/`IKeyedRepository` (`L1`, `I3`) và bổ sung repository chuyên biệt ở nơi có query phức tạp (`Admin`, `FavoriteVenue`).
5. **Không tự ý bật `AutoMapper`, `FluentValidation` hay gắn logic `StaffPermission` / `ActivityLog` / `BankQrUrl` / `PriceRule.SportType` vào endpoint:** Giữ nguyên hành vi hiện tại; chỉ mở sẵn interface/điểm cắm sạch để bạn phát triển ở giai đoạn tính năng tiếp theo.

### Buffer cho phát sinh
- **Mức buffer:** **20%** (~35–40 phút trên tổng quỹ ~3 giờ review của bạn), dự phòng cho việc:
  - Xử lý bug tiềm ẩn phát hiện giữa chừng (`CancelMatchAsync` hoặc edge case null).
  - Tinh chỉnh câu chữ song ngữ `en <-> vi` trong `messages.json` cho các thông báo cũ vừa chuyển từ `new Exception(...)` ở `L2(b)`.
  - Kiểm tra smoke test thủ công lại các màn hình mở sẵn trên Frontend (Auth, ForgotPassword, PaymentResult, Booking, OwnerVenue).

---

## Phát hiện thêm (Ghi nhận trong quá trình khảo sát — không tự ý sửa trước khi hỏi)
- **Bug tiềm ẩn tại `Backend/SportConnect.Application/Services/MatchService.cs:390-401` (`CancelMatchAsync`):** Vòng lặp đầu gán toàn bộ `mp.Status = "REJECTED"`, sau đó vòng lặp gửi thông báo lại kiểm tra `if (mp.Status == "APPROVED" || mp.Status == "PENDING" || mp.Status == "ATTENDED")` nên thực tế không gửi thông báo hủy kèo cho ai. Sẽ dùng `systematic-debugging` tái hiện và hỏi ý kiến bạn tại **Task T7**.
- **Bug tiềm ẩn tại `Backend/SportConnect.Application/Services/BookingService.cs:324` (`GetOwnerDashboardStatsAsync`):** Công thức `now.Date.AddDays(-(int)now.DayOfWeek + (int)DayOfWeek.Monday)` khiến vào Chủ Nhật (`DayOfWeek.Sunday == 0`), `startOfWeek` bị cộng `+1` sang thứ Hai tuần kế tiếp nên `WeeklyRevenue` và `NewReviews` trả về `0`. Sẽ báo & hỏi bạn trước khi sửa tại **Task T8**.
- **Package cài sẵn chưa dùng tại `Backend/SportConnect.Application/SportConnect.Application.csproj:8,10`:** `AutoMapper` (16.1.1) và `FluentValidation.DependencyInjectionExtensions` (12.1.1) đang nằm trong `.csproj` nhưng chưa sử dụng (giữ nguyên trong đợt refactor, cân nhắc dọn hoặc áp dụng khi bắt đầu giai đoạn tính năng mới).
