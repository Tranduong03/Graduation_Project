# SportConnect Backend — Kiến Trúc & Hướng Dẫn Mở Rộng Chuẩn SOLID

Tài liệu này tổng hợp kiến trúc Backend sau đợt tái cấu trúc SOLID (Waves `T0`–`T9`), bảng nghiệm thu 22 vấn đề SOLID và hướng dẫn thực hành mở rộng cho các tính năng tương lai.

---

## 1. Sơ Đồ Kiến Trúc Phân Tầng (N-Tier Clean Dependencies)

Mọi phụ thuộc đi theo chiều một chiều hướng vào `SportConnect.Core` và `SportConnect.Application`:

```mermaid
flowchart TD
    API["SportConnect.API (Controllers, Middleware, Hubs, Seeders, Extensions)"]
    APP["SportConnect.Application (Interfaces, Services, Scoring Rules, Mappers, Options, DTOs)"]
    INFRA["SportConnect.Infrastructure (MyDbContext, Repositories, Gateways, External Adapters)"]
    CORE["SportConnect.Core (Entities, Exceptions, Constants, ErrorCodes, MatchStatuses)"]

    API --> APP
    API --> INFRA
    INFRA --> APP
    INFRA --> CORE
    APP --> CORE
```

**Nguyên tắc ranh giới đã được khóa bằng unit test (`DependencyInjectionResolutionTests`):**
1. **`SportConnect.Application`** không tham chiếu hay inject `MyDbContext` hoặc `IConfiguration` trực tiếp; mọi truy cập dữ liệu đi qua `IUnitOfWork`, `IReadRepository<T>`, `IWriteRepository<T>`, `IKeyedRepository<T, TKey>`, `IAdminRepository`, `IFavoriteVenueRepository`.
2. **`SportConnect.API` Controllers** không inject `MyDbContext` hay `IConfiguration`; controller chỉ làm nhiệm vụ điều phối HTTP, xác thực claims và ủy quyền cho Service interface.
3. **Ngoại lệ & Đa ngôn ngữ (`AppException` + `ILocalizationService`):** Mọi lỗi nghiệp vụ ném exception kế thừa `AppException` (`BadRequestException`, `NotFoundException`, `ForbiddenException`, `UnauthorizedException`) kèm `ErrorCodes`; `GlobalExceptionMiddleware` tự ánh xạ HTTP status `400/401/403/404` và dịch `vi <-> en` qua `Backend/SportConnect.API/Localization/messages.json`.
4. **Cấu hình & Logging:** Dùng `IOptions<JwtSettings>`, `IOptions<EmailSettings>`, `IOptions<VnPaySettings>`, `IOptions<AdminSettings>` và `ILogger<T>` (không còn `Console.WriteLine` hay `new HttpClient()`).

---

## 2. Bảng Nghiệm Thu 22/22 Vấn Đề SOLID (`T0`–`T9`)

| Mã | Nguyên tắc | Vấn đề gốc | Giải pháp & Thành phần mới | Đợt | Trạng thái |
|---|---|---|---|---|---|
| `S1` | SRP | `AuthService` (584L) gộp JWT, OTP/Reset Password, Google OAuth, Auth guard | Tách `IJwtTokenService`, `IPasswordResetService`, `IExternalAuthProvider`, `AuthUserGuard` (`AuthService` còn 249L kèm security guards) | T5 | Đạt |
| `S2` | SRP | `UserService` (489L) gộp Profile CRUD và Recommendation/QuickMatch + N+1 | Tách `UserProfileService`, `RecommendationService`, `TeamMapper` và batch loading | T6 | Đạt |
| `S3` | SRP | `PaymentController` và `VnPayService` gộp validate đơn, ký URL, IPN/Callback | Tách `PaymentService`, `BookingPaymentOrderHandler`, `VnPayPaymentGateway` | T2 | Đạt |
| `S4` | SRP | `MatchService` (508L) lặp DTO mapper 2 lần, lặp 5 `try/catch` notify, ôm tạo khách | Tách `MatchDtoMapper`, `IMatchGuestService`/`MatchGuestService`, helper `TryNotifyAsync`, `GetMatchOwnedByHostAsync` | T7 | Đạt (+ Fix bug `CancelMatchAsync`) |
| `S5` | SRP | `AdminRepository` ôm workflow duyệt/từ chối Owner, cập nhật role & ảnh mặc định | Chuyển toàn bộ nghiệp vụ lên `AdminService`; `AdminRepository` chỉ giữ query/data access | T3 | Đạt |
| `S6` | SRP | `AdminSeeder` kiêm nhiệm migration avatar người dùng | Tách `UserAvatarMigrationTask` chạy có điều kiện qua `AdminSettings.RunAvatarMigration` | T1 | Đạt |
| `O1` | OCP | `GlobalExceptionMiddleware.LocalizeErrorMessage` hardcode `switch/if` chuỗi lỗi | Tạo `ILocalizationService` + `JsonLocalizationService` đọc từ điển `messages.json` theo `ErrorCodes` | T1 | Đạt |
| `O2` | OCP | Thanh toán gắn chặt VNPay và entity `Booking` | Tạo `IPaymentGateway` + `IPaymentGatewayFactory` + `IPaymentOrderHandler` + `IPaymentOrderHandlerFactory` với `PaymentRequest` | T2 | Đạt |
| `O3` | OCP | Điểm gợi ý match/team hardcode chuỗi `if/else` trong `UserService` | Tạo `IMatchScoringRule` (4 rules) và `ITeamScoringRule` (3 rules) inject qua `IEnumerable<...>` | T6 | Đạt |
| `O4` | OCP | Magic status trong Match và logic tính giá 30 phút hardcode trong `BookingService` | Tạo `MatchStatuses` (kèm helpers) và `IPricingRuleSelector`/`PricingRuleSelector` | T7, T8 | Đạt (+ Fix bug qua `00:00`) |
| `O5` | OCP | `AuthService.GoogleLoginAsync` gắn chặt Google userinfo trong `Application` | Tạo `IExternalAuthProvider` (`VerifyTokenAsync` + `ApplyExternalIdentity`) + `ExternalLoginAsync` | T5 | Đạt |
| `L1` | LSP | `IGenericRepository<T>` ép `GetByIdAsync(Guid)` khiến entity khóa `int` (`SportCategory`) phải lách | Tách `IKeyedRepository<T, TKey>` (`SportCategoryService` dùng `KeyedRepository<SportCategory, int>()`) | T4 | Đạt |
| `L2(a)` | LSP | `BookingService.GetAvailabilityAsync` truy cập `b.Court.VenueId` phụ thuộc proxy/navigation EF | Thay bằng `courtIds.Contains(b.CourtId)` và khoảng ngày `[targetDate, dayEnd)` | T8 | Đạt |
| `L2(b)` | LSP | Service ném `new Exception(...)` gây HTTP 500 giả và sai hợp đồng lỗi | Chuẩn hóa `BadRequestException` (400), `UnauthorizedException` (401), `ForbiddenException` (403), `NotFoundException` (404) | T1 | Đạt |
| `I1` | ISP | `IUserService` ép consumer profile phụ thuộc chung recommendation | Tách `IUserProfileService` (2 methods) và `IRecommendationService` (3 methods) | T6 | Đạt |
| `I2` | ISP | `IBookingService` gộp API đặt sân public/player và API quản trị của Owner | Tách `IBookingService` (public/player) và `IOwnerBookingService` (Owner) + `BookingDtoMapper` | T8 | Đạt (+ Fix bug Chủ Nhật) |
| `I3` | ISP | Repository gộp ép mọi caller phụ thuộc đủ Read/Write/Guid-Keyed | Tách `IReadRepository<T>`, `IWriteRepository<T>` (`ReadWriteRepository<T>`), `IKeyedRepository<T, TKey>`, `IGenericRepository<T>` | T4 | Đạt |
| `I4` | ISP | `IOwnerVenueService` (11 methods) gộp Venue, Images, Courts, Pricing | Tách 4 interface: `IVenueManagementService`, `IVenueImageService`, `ICourtManagementService`, `IVenuePricingService` | T8 | Đạt |
| `D1` | DIP | `NotificationService`, `FavoriteVenueService` ở `Infrastructure` inject thẳng `MyDbContext` | Chuyển cả 2 lên `Application` dùng `IUnitOfWork`/`IFavoriteVenueRepository`/`INotificationPublisher`; thêm `IActivityLogService`, `IStaffPermissionService`, `IClientInfoProvider` | T3, T4 | Đạt |
| `D2` | DIP | `SportCategoryService` lách query & layer chưa tách Read/Write abstraction | Chuẩn hóa `IReadRepository`/`IKeyedRepository`/`UnitOfWork` | T4 | Đạt |
| `D3` | DIP | Infrastructure/IO (`VnPayService`, `EmailService`, `new HttpClient()`) nằm sai tầng hoặc tự `new` | Đẩy `VnPayPaymentGateway`, `EmailService`, `GoogleAuthProvider` (`AddHttpClient`) ra `Infrastructure` | T2, T3, T5 | Đạt |
| `D4` | DIP | `PaymentController` & `AuthController` inject `IUnitOfWork` / `IConfiguration` xử lý nghiệp vụ | Đưa check `AdminKey` vào `AuthService`; `PaymentController` chỉ gọi `IPaymentService` | T2, T3 | Đạt |
| `D5` | DIP | Đọc `IConfiguration["..."]` rải rác & log bằng `Console.WriteLine` | Bind `IOptions<T>` tập trung trong `ServiceCollectionExtensions` & thay toàn bộ bằng `ILogger<T>` | T1 | Đạt |

*(Kèm 2 bug nghiệp vụ đã báo cáo, xin duyệt và sửa triệt để: gửi thông báo hủy kèo trong `MatchService.CancelMatchAsync` ở T7, và công thức tuần ngày Chủ Nhật trong `OwnerBookingService.GetOwnerDashboardStatsAsync` cùng tính tiền đặt sân qua `00:00` trong `PricingRuleSelector.CalculateTotalPrice` ở T8.)*

---

## 3. Danh Mục Thành Phần & Đăng Ký DI

### 3.1. Thành phần đăng ký qua DI (`ServiceCollectionExtensions.AddSportConnectServices`)
Toàn bộ cấu hình DI được tập trung trong `Backend/SportConnect.API/Extensions/ServiceCollectionExtensions.cs`, dùng chung giữa `Program.cs` và `DependencyInjectionResolutionTests`:

- **Controllers (`14` controllers):** `AdminController`, `AuthController`, `BookingController`, `FavoriteVenuesController`, `MatchController`, `NotificationsController`, `OwnerOnboardingController`, `OwnerVenueController`, `PaymentController`, `PublicVenueController`, `ReviewController`, `SportCategoriesController`, `TeamController`, `UserController`.
- **Auth (`Application` + `Infrastructure`):** `IAuthService` (`AuthService`), `IJwtTokenService` (`JwtTokenService`), `IPasswordResetService` (`PasswordResetService`), `IExternalAuthProvider` (`GoogleAuthProvider` đăng ký qua `AddHttpClient` với timeout 10s).
- **User & Recommendation:** `IUserProfileService` (`UserProfileService`), `IRecommendationService` (`RecommendationService`), `IMatchScoringRule` (4 rules), `ITeamScoringRule` (3 rules).
- **Booking & Owner Venue:** `IBookingService` (`BookingService`), `IOwnerBookingService` (`OwnerBookingService`), `IPricingRuleSelector` (`PricingRuleSelector`), `IVenueManagementService` (`VenueManagementService`), `IVenueImageService` (`VenueImageService`), `ICourtManagementService` (`CourtManagementService`), `IVenuePricingService` (`VenuePricingService`).
- **Match & Team:** `IMatchService` (`MatchService`), `IMatchGuestService` (`MatchGuestService`), `ITeamService` (`TeamService`).
- **Payment:** `IPaymentService` (`PaymentService`), `IPaymentGatewayFactory` (`PaymentGatewayFactory`), `IPaymentOrderHandlerFactory` (`PaymentOrderHandlerFactory`), `IPaymentGateway` (`VnPayPaymentGateway`), `IPaymentOrderHandler` (`BookingPaymentOrderHandler`).
- **Admin, Data & Cross-Cutting:** `IAdminService`, `IAdminRepository`, `IOwnerOnboardingService`, `IPublicVenueService`, `IFavoriteVenueService`, `IFavoriteVenueRepository`, `INotificationService`, `INotificationPublisher` (`SignalRNotificationPublisher` - Singleton), `IReviewService`, `ISportCategoryService`, `IEmailService`, `IClientInfoProvider`, `IActivityLogService`, `IStaffPermissionService`, `ILocalizationService` (`JsonLocalizationService` - Singleton), `IHttpContextAccessor`, `IUnitOfWork`, `IReadRepository<>`, `IWriteRepository<>`, `IKeyedRepository<,>`, `IGenericRepository<>`, cùng SignalR (`AddSignalR()`).

### 3.2. Helper / Constant nội bộ (không đăng ký DI)
- `AuthUserGuard`, `UserPreferenceParser`, `TeamMapper`, `BookingDtoMapper`, `OwnerVenueAccessHelper`, `MatchDtoMapper`, `MatchStatuses`, `ErrorCodes`, `SystemMessageKeys`, `AppRoles`, và `VnPayLibrary` (được `VnPayPaymentGateway` sử dụng trực tiếp trong `Infrastructure`).

---

## 4. Hướng Dẫn Mở Rộng Trong Tương Lai (Open/Closed Recipes)

### A. Thêm Cổng Thanh Toán Mới (ví dụ: MoMo / ZaloPay)
1. Tạo class implement `IPaymentGateway` trong `Backend/SportConnect.Infrastructure/Services/` (ví dụ `MoMoPaymentGateway`), đặt `ProviderName => "MoMo"`.
2. Đăng ký thêm trong `ServiceCollectionExtensions.AddSportConnectServices`:
   `services.AddScoped<IPaymentGateway, MoMoPaymentGateway>();`
3. Không cần sửa `PaymentService` hay `PaymentGatewayFactory` — factory tự phân giải theo `ProviderName` (case-insensitive). *(Lưu ý ở tầng API: nếu `PaymentController` đang chỉ định `"VNPay"` tại endpoint, bổ sung route/query `provider` ở `PaymentController` để expose cổng mới).*

### B. Thanh Toán Cho Loại Dịch Vụ Mới (ví dụ: Phí tham gia kèo đấu `MatchFee`)
1. Tạo class implement `IPaymentOrderHandler` trong `Backend/SportConnect.Application/Services/` (ví dụ `MatchFeePaymentOrderHandler`), đặt `ServiceType => "MatchFee"`.
2. Đăng ký: `services.AddScoped<IPaymentOrderHandler, MatchFeePaymentOrderHandler>();`.
3. `PaymentService` và `PaymentOrderHandlerFactory` tự động xử lý cả luồng tạo URL lẫn IPN/Callback *(chỉ cần thêm endpoint hoặc tham số `serviceType` tương ứng trên `PaymentController` nếu mở API mới)*.

### C. Thêm Tiêu Chí Chấm Điểm Gợi Ý Mới (`Recommendation`)
1. Tạo class implement `IMatchScoringRule` hoặc `ITeamScoringRule` trong `Backend/SportConnect.Application/Services/Scoring/` trả về `ScoringContribution(score, reason)`.
2. Đăng ký thêm vào `ServiceCollectionExtensions`: `services.AddScoped<IMatchScoringRule, YourNewRule>();`.
3. Không cần chỉnh sửa `RecommendationService`.

### D. Thêm Nhà Cung Cấp Đăng Nhập Ngoài (`Facebook`, `Apple`, ...)
1. Tạo provider implement `IExternalAuthProvider` trong `Backend/SportConnect.Infrastructure/Services/`, đăng ký bằng `services.AddHttpClient<IExternalAuthProvider, ...>()` (tránh tạo `new HttpClient()`).
2. `AuthService.ExternalLoginAsync(provider, token)` tự định tuyến theo `ProviderName` và gọi `ApplyExternalIdentity(user, externalUser)` *(chỉ cần thêm endpoint tương ứng trong `AuthController` gọi `_authService.ExternalLoginAsync(...)`)*.

### E. Thêm Thông Báo Lỗi `vi`/`en` Hoặc Mở Rộng Ngôn Ngữ Mới
1. Khai báo hằng số trong `Backend/SportConnect.Core/Constants/ErrorCodes.cs`.
2. Thêm key mới trực tiếp ở root object JSON của `Backend/SportConnect.API/Localization/messages.json` (`{ "YOUR_ERROR_CODE": { "vi": "...", "en": "..." } }`) — không cần sửa `GlobalExceptionMiddleware`.
3. Throw exception con của `AppException` (ví dụ `new BadRequestException("Thông báo mặc định", ErrorCodes.YourCode, arg0)`).
4. *(Lưu ý nếu thêm ngôn ngữ thứ 3 như `"ja"`, `"ko"`)*: ngoài việc thêm field mới vào `messages.json`, cần mở rộng `LocalizedMessageEntry` và logic chọn ngôn ngữ trong `Backend/SportConnect.Infrastructure/Services/JsonLocalizationService.cs` (hiện đang hỗ trợ song ngữ `Vi`/`En`).
