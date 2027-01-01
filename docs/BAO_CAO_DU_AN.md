# BÁO CÁO TỔNG HỢP ĐỒ ÁN TỐT NGHIỆP & KIẾN TRÚC KỸ THUẬT
# NGHIÊN CỨU, THIẾT KẾ VÀ TRIỂN KHAI HỆ THỐNG THÔNG TIN QUẢN LÝ SÂN VÀ KẾT NỐI CỘNG ĐỒNG THỂ THAO — SPORTCONNECT

> **Phiên bản báo cáo:** V1 Core Integrated (Tổng hợp trực tiếp từ mã nguồn thực tế trên nhánh `feat/v1-core-integration`)  
> **Đặc tả thiết kế V1:** `docs/superpowers/specs/2026-12-27-sportconnect-v1-core-design.md`  
> **Ngày cập nhật:** 27/12/2026  
> **Phạm vi tài liệu:** Kết hợp khung Báo cáo Đồ án Tốt nghiệp đầy đủ và Đặc tả Kỹ thuật chi tiết toàn bộ hệ thống (Backend .NET 9 — 17 Controllers, 25 Entities, 223 Unit Tests; Frontend User PWA; Frontend Admin Portal — 10 phân hệ quản trị; Cơ sở dữ liệu SQL Server).

---

## MỤC LỤC

1. [Chương 1: Tổng quan đề tài & Phân tích bài toán](#chương-1-tổng-quan-đề-tài--phân-tích-bài-toán)
2. [Chương 2: Phân tích yêu cầu hệ thống](#chương-2-phân-tích-yêu-cầu-hệ-thống)
3. [Chương 3: Kiến trúc hệ thống & Công nghệ sử dụng](#chương-3-kiến-trúc-hệ-thống--công-nghệ-sử-dụng)
4. [Chương 4: Thiết kế Cơ sở dữ liệu (Database & ERD)](#chương-4-thiết-kế-cơ-sở-dữ-liệu-database--erd)
5. [Chương 5: Thiết kế & Đặc tả Backend API (.NET 9)](#chương-5-thiết-kế--đặc-tả-backend-api-net-9)
6. [Chương 6: Thiết kế & Cài đặt Frontend (User & Admin)](#chương-6-thiết-kế--cài-đặt-frontend-user--admin)
7. [Chương 7: Kiểm thử, Đánh giá Hiện trạng & Nợ kỹ thuật](#chương-7-kiểm-thử-đánh-giá-hiện-trạng--nợ-kỹ-thuật)
8. [Chương 8: Kết luận & Hướng phát triển](#chương-8-kết-luận--hướng-phát-triển)

---

## CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI & PHÂN TÍCH BÀI TOÁN

### 1.1. Bối cảnh và vấn đề thực tế
Phong trào chơi thể thao phong trào (Cầu lông, Bóng đá, Pickleball, Tennis, Bóng rổ, ...) tại các đô thị lớn như TP.HCM đang phát triển mạnh mẽ. Tuy nhiên, quy trình tìm sân, đặt lịch, tuyển người chơi vãng lai và vận hành cơ sở sân hiện vẫn còn rời rạc và thủ công (chủ yếu qua hội nhóm Facebook, Zalo):

- **Đối với Người chơi vãng lai (Guest):**
  - Phải tham gia quá nhiều nhóm Facebook/Zalo, tin tuyển người bị trôi hoặc sai khu vực địa lý.
  - Khi hỏi tham gia thường bị báo hết chỗ hoặc phản hồi chậm; dễ gặp nhóm không phù hợp trình độ, thu phí thiếu minh bạch, nhồi nhét quá số lượng người/sân hoặc "nhóm ma" (đăng tuyển nhưng đến sân không có người).
  - Thiếu cơ chế đánh giá, xác minh uy tín để bảo vệ người chơi.
- **Đối với Trưởng nhóm / Người tạo kèo (Host):**
  - Khó tìm kiếm danh sách sân xung quanh khu vực, không nắm được lịch trống và giá sân theo thời gian thực (phải nhắn Zalo hỏi từng chủ sân).
  - Đăng bài tuyển vãng lai lên nhóm mất thời gian chờ duyệt, khó cập nhật trạng thái đủ/thiếu người, khó quản lý điểm danh và theo dõi người hay hủy kèo/bùng kèo (no-show).
- **Đối với Chủ sân (Owner):**
  - Quản lý lịch đặt sân, khách cố định theo tháng, bán nước/phụ kiện (POS), tồn kho và doanh thu thủ công bằng sổ sách hoặc Excel, dễ xảy ra trùng lịch (double-booking).
  - Khó làm marketing và tiếp cận tệp khách hàng/host mới trong khu vực.
- **Đối với Quản trị viên hệ thống (Admin):**
  - Cần công cụ tập trung để kiểm duyệt yêu cầu đăng ký chủ sân, quản lý tài khoản, cơ sở sân, đơn đặt, kèo đấu, đội nhóm và đánh giá nhằm giữ sự công bằng và minh bạch cho hệ sinh thái.

### 1.2. Mục tiêu của hệ thống SportConnect
Hệ thống **SportConnect** được xây dựng nhằm giải quyết trọn vẹn các vấn đề trên với 5 mục tiêu cốt lõi:
1. **Minh bạch hóa lịch sân thời gian thực:** Cho phép tìm sân trên bản đồ/danh sách, xem giá theo khung giờ, giữ chỗ (slot hold) và cập nhật lưới giờ tức thì qua SignalR để loại bỏ tình trạng double-booking.
2. **Kết nối Host & Guest thông minh:** Hỗ trợ tạo kèo đấu (Match) gắn liền với đơn đặt sân hoặc độc lập, quản lý duyệt thành viên, điểm danh, điểm uy tín (`TrustScore`) và **Hệ thống gợi ý (Recommendation Engine)** theo môn thể thao, trình độ, khu vực và uy tín.
3. **Số hóa toàn diện hoạt động vận hành cho Chủ sân:** Từ quy trình đăng ký chủ sân (Onboarding nhiều bước có lưu nháp) đến quản lý cơ sở, sân con, bảng giá linh hoạt, duyệt đơn, hợp đồng tháng, bán hàng tại quầy (POS), kho hàng, voucher và báo cáo doanh thu.
4. **Xây dựng cộng đồng Đội nhóm (Teams) & Đánh giá minh bạch:** Cho phép thành lập CLB/đội nhóm, đánh giá sân sau khi trải nghiệm.
5. **Quản trị & Kiểm duyệt tập trung:** Cung cấp cổng Admin độc lập (Next.js) để giám sát chỉ số vận hành và kiểm duyệt toàn bộ thực thể trong hệ thống.

---

## CHƯƠNG 2: PHÂN TÍCH YÊU CẦU HỆ THỐNG

### 2.1. Phân quyền và Đối tượng sử dụng (Actors)
Trong phiên bản hiện tại (sau khi tinh gọn vai trò `Staff` tại commit `af0a64b`), hệ thống định nghĩa chính xác **3 vai trò (Roles)** trong `AppRoles`:

| Vai trò (`AppRoles`) | Mô tả | Chức năng chính |
|---|---|---|
| **`Default`** (Guest / Host) | Người dùng phổ thông (có thể vừa là khách đi chơi vãng lai, vừa là Host tạo kèo/đội nhóm) | Tìm sân, đặt sân + giữ chỗ realtime, thanh toán VietQR, tạo/tham gia kèo đấu, điểm danh, tạo/tham gia đội nhóm, nhận gợi ý kèo/đội, đánh giá sân, lưu sân yêu thích, nhận thông báo realtime, đăng ký trở thành Chủ sân. |
| **`Owner`** (Chủ sân) | Người dùng đã hoàn tất Onboarding và được Admin phê duyệt | Kế thừa quyền `Default` + Quản lý cơ sở sân, ảnh sân, danh sách sân con, cấu hình luật giá động, quản lý & tạo đơn đặt sân, hợp đồng cố định theo tháng, bán hàng POS, quản lý kho sản phẩm, quản lý voucher, danh sách khách hàng CRM và thống kê doanh thu. |
| **`Admin`** (Quản trị viên) | Quản trị toàn hệ thống qua Admin Portal | Xem thống kê tổng quan, quản lý người dùng (khóa/mở, phân quyền), duyệt/từ chối yêu cầu đăng ký Owner (kèm lý do), quản lý cơ sở sân, CRUD danh mục môn thể thao, kiểm duyệt đơn đặt sân, kèo đấu, đội nhóm và đánh giá. |

### 2.2. Yêu cầu phi chức năng (Non-Functional Requirements)
- **Tính đồng thời & Thời gian thực (Concurrency & Realtime):** Khi một người dùng chọn khung giờ đặt sân, hệ thống phải giữ chỗ tạm thời (`HOLDING`, mặc định 180 giây) và phát tín hiệu cập nhật lưới giờ tới mọi client đang xem cùng sân/ngày qua **SignalR (`BookingHub`)**, đồng thời có **Background Worker** tự động giải phóng slot quá hạn.
- **Bảo mật (Security):**
  - Mật khẩu băm bằng **BCrypt**; xác thực bằng **JWT (Access Token 15 phút)** kết hợp **Refresh Token Rotation** lưu DB.
  - Hỗ trợ đăng nhập **Google OAuth 2.0**.
  - Giới hạn tần suất truy cập (**Rate Limiting**): chính sách `auth-strict` (10 req/phút/IP) cho API xác thực và `booking-write` (20 req/phút/user) cho API ghi đặt sân.
  - Frontend Admin sử dụng mô hình **BFF Proxy** (`/api/[...path]`) lưu token trong **HttpOnly Cookie** (chống XSS đọc token).
  - Không lưu cứng bí mật (secrets) trong mã nguồn; toàn bộ cấu hình nhạy cảm nạp qua `.env` (`DotNetEnv`).
- **Khả năng bảo trì & Mở rộng (Maintainability):** Backend tuân thủ **Clean Architecture** và các nguyên lý **SOLID** (đã trải qua 4 đợt tái cấu trúc Waves 1–4 với bộ kiểm thử đơn vị 163 test cases).
- **Đa ngôn ngữ & Chuẩn hóa phản hồi:** Hỗ trợ i18n phía Frontend (`i18next`) và localization thông điệp lỗi phía Backend (`JsonLocalizationService` từ `Localization/messages.json`), chuẩn hóa mọi phản hồi qua `ApiResponse<T>` và `GlobalExceptionMiddleware`.

---

## CHƯƠNG 3: KIẾN TRÚC HỆ THỐNG & CÔNG NGHỆ SỬ DỤNG

### 3.1. Sơ đồ kiến trúc tổng thể

```mermaid
flowchart TB
    subgraph Clients["Tầng Client (Frontend)"]
        FE_User["Frontend User PWA<br/>React 19 + Vite 8 + TS 6<br/>TanStack Query + Mantine + SignalR"]
        FE_Admin["Frontend Admin Portal<br/>Next.js 16 (App Router) + Shadcn UI<br/>BFF API Proxy + HttpOnly Cookie"]
    end

    subgraph Backend["SportConnect Backend (.NET 9 Web API)"]
        API["SportConnect.API<br/>17 Controllers + GlobalExceptionMiddleware<br/>Rate Limiter + SignalR Hubs + Background Worker"]
        APP["SportConnect.Application<br/>Services, DTOs, Interfaces, Scoring Rules, Options"]
        INFRA["SportConnect.Infrastructure<br/>EF Core 9 (MyDbContext), Repositories, UnitOfWork<br/>External Services (Cloudinary, SMTP, Google, SlotHoldStore)"]
        CORE["SportConnect.Core<br/>25 Entities, Constants, Utilities, Custom Exceptions"]
    end

    subgraph Storage_Ext["Cơ sở dữ liệu & Dịch vụ bên ngoài"]
        SQL[("SQL Server<br/>(EF Core 9 Migrations)")]
        Cloud["Cloudinary<br/>(Lưu trữ hình ảnh)"]
        Google["Google OAuth 2.0"]
        SMTP["SMTP Email Server<br/>(OTP Quên mật khẩu)"]
        VietQR["VietQR Image API<br/>(Tạo mã QR chuyển khoản)"]
    end

    FE_User -- "REST API (/api/*)<br/>WebSocket (/hubs/booking, /hubs/notification)" --> API
    FE_Admin -- "Next.js BFF Proxy (/api/[...path])<br/>Bearer JWT từ HttpOnly Cookie" --> API

    API --> APP
    API --> INFRA
    APP --> CORE
    INFRA --> APP
    INFRA --> CORE

    INFRA --> SQL
    INFRA --> Cloud
    INFRA --> Google
    INFRA --> SMTP
    FE_User -. "Hiển thị QR thanh toán" .-> VietQR
```

### 3.2. Công nghệ sử dụng (Tech Stack thực tế)

| Phân hệ | Công nghệ / Thư viện chính | Phiên bản thực tế | Vai trò |
|---|---|---|---|
| **Backend** | .NET / ASP.NET Core Web API | `.NET 9.0` | Nền tảng API, DI, Middleware, Rate Limiter, BackgroundService |
| | Entity Framework Core + SQL Server | `9.0.0` / `9.0.4` | ORM, Code-First Migrations, quản lý 23 bảng dữ liệu |
| | ASP.NET Core SignalR | Built-in `.NET 9` | Realtime lưới giờ đặt sân (`BookingHub`) & thông báo (`NotificationHub`) |
| | JWT Bearer + BCrypt + DotNetEnv | `9.0.4` / `3.2.0` | Xác thực phân quyền, mã hóa mật khẩu, nạp biến môi trường `.env` |
| | Swashbuckle (Swagger) | `6.9.0` | Tài liệu hóa & kiểm thử OpenAPI trong môi trường Development |
| | xUnit (Unit Tests) | `SportConnect.UnitTests` | 163 test cases kiểm thử nghiệp vụ, DI & endpoint |
| **Frontend User** | React + TypeScript + Vite | `19.2.5` / `~6.0.2` / `8.0.10` | SPA/PWA hướng mobile-first cho Người chơi & Chủ sân |
| | React Router DOM | `7.15.0` | Định tuyến Public, User Protected & Owner Protected |
| | TanStack React Query | `5.100.11` | Quản lý Server State, caching, invalidation |
| | Mantine Core + Framer Motion + Lucide/Tabler Icons | `9.4.1` / `12.40.0` | UI components, animation chuyển trang, bộ icon |
| | `@microsoft/signalr` | `10.0.0` | Kết nối WebSocket realtime với `BookingHub` & `NotificationHub` |
| | `@react-oauth/google` + `i18next` + `Axios` | `0.13.5` / `26.3.0` / `1.16.1` | Đăng nhập Google, đa ngôn ngữ, HTTP client có auto-refresh token |
| **Frontend Admin** | Next.js (App Router) + React + TypeScript | `16.2.7` / `19.2.7` / `5.9.3` | Cổng quản trị hiện đại kết hợp Server/Client Components & BFF |
| | Tailwind CSS + Shadcn UI + Radix UI / Base UI | `4.1.5` / `4.10.0` | Hệ thống thiết kế UI quản trị, Dark/Light & Theme Presets |
| | TanStack React Table + Recharts | `8.21.3` / `3.8.0` | Bảng dữ liệu phân trang/lọc và biểu đồ thống kê |
| | Zustand + React Hook Form + Zod + Biome | `5.0.14` / `7.77.0` / `4.4.3` / `2.4.16` | State giao diện, validate form, lint/format code |

### 3.3. Kiến trúc Clean Architecture & Tái cấu trúc SOLID (Waves 1–4)
Backend được tổ chức thành 4 project độc lập trong `Backend/SportConnect.sln`:
1. **`SportConnect.Core`:** Chứa Domain Entities (23 thực thể), Constants (`AppRoles`, `ErrorCodes`, `MatchStatuses`, `SystemMessageKeys`, `VietnamTime`), Custom Exceptions (`AppException`, `BadRequestException`, `NotFoundException`, `UnauthorizedException`, `ForbiddenException`). Không phụ thuộc tầng nào.
2. **`SportConnect.Application`:** Chứa toàn bộ Business Logic Services, DTOs, Options (`JwtSettings`, `EmailSettings`, `AdminSettings`, `CorsSettings`, `CloudinarySettings`, `BookingHoldSettings`), Interfaces (`Repositories`, `Services`, `External`).
3. **`SportConnect.Infrastructure`:** Triển khai `MyDbContext`, Repository Pattern tách biệt giao diện theo ISP (`IReadRepository<T>`, `IWriteRepository<T>`, `IKeyedRepository<T, TKey>`, `IGenericRepository<T>`, `IUnitOfWork`), và các dịch vụ hạ tầng (`CloudinaryMediaStorageService`, `EmailService`, `GoogleAuthProvider`, `InMemorySlotHoldStore`, `JsonLocalizationService`, `OwnerOperationsService`, `AdminModerationService`).
4. **`SportConnect.API`:** Tầng Presentation gồm 16 Controllers kế thừa `BaseApiController`, `GlobalExceptionMiddleware`, `ServiceCollectionExtensions.AddSportConnectServices` (tập trung toàn bộ cấu hình DI để dùng chung cho `Program.cs` và DI Smoke Test), `AdminSeeder`, 2 SignalR Hubs và `BookingHoldExpirationWorker`.

---

## CHƯƠNG 4: THIẾT KẾ CƠ SỞ DỮ LIỆU (DATABASE & ERD)

### 4.1. Sơ đồ quan hệ thực thể (ERD tổng quan)

```mermaid
erDiagram
    Users ||--o{ User_Role : "has"
    Roles ||--o{ User_Role : "assigned_to"
    Users ||--o| OwnerProfiles : "onboarding"
    Users ||--o{ Venues : "owns"
    Users ||--o{ Bookings : "books"
    Users ||--o{ Matches : "hosts"
    Users ||--o{ MatchPlayers : "joins"
    Users ||--o{ Teams : "creates"
    Users ||--o{ TeamMembers : "joins"
    Users ||--o{ Reviews : "writes"
    Users ||--o{ FavoriteVenues : "favorites"
    Users ||--o{ Notifications : "receives"
    Users ||--o{ ActivityLogs : "triggers"

    Venues ||--o{ VenueImages : "has"
    Venues ||--o{ Courts : "contains"
    Venues ||--o{ PriceRules : "defines"
    Venues ||--o{ Reviews : "receives"
    Venues ||--o{ FavoriteVenues : "favorited_by"
    Venues ||--o{ VenueProducts : "stocks"
    Venues ||--o{ PosOrders : "processes"
    Venues ||--o{ Vouchers : "issues"
    Venues ||--o{ MonthlyContracts : "signs"

    Courts ||--o{ Bookings : "scheduled_in"
    Courts ||--o{ MonthlyContracts : "reserved_by"
    Bookings ||--o| Matches : "links_to"
    Bookings ||--o| Reviews : "reviewed_by"
    Matches ||--o{ MatchPlayers : "has_players"
    Teams ||--o{ TeamMembers : "has_members"
    PosOrders ||--o{ PosOrderItems : "contains"
    VenueProducts ||--o{ PosOrderItems : "sold_as"
```

### 4.2. Chi tiết 23 bảng dữ liệu (`MyDbContext`)

| Nhóm nghiệp vụ | Tên bảng (DbSet) | Mô tả & Các trường nổi bật |
|---|---|---|
| **1. Tài khoản & Phân quyền** | `Users` | Thông tin tài khoản, `PasswordHash`, `RefreshToken`, `PasswordResetTokenHash`, hồ sơ thể thao (`Height`, `Weight`, `SportsLevel`, `FavPosition`, `PreferredSports`, `PreferredLocations`, `Goals`, `Frequency`), điểm uy tín (`TrustScore` mặc định `100.0`, `NoShowCount`). |
| | `Roles` | Danh mục vai trò (`Default`, `Owner`, `Admin`). |
| | `User_Role` | Bảng trung gian N-N giữa `Users` và `Roles`. |
| | `OwnerProfiles` | Lưu trạng thái Onboarding chủ sân (`OnboardingStatus`, `VerificationStatus`, `CurrentStep`, `DraftData` JSON, `RejectReason`). |
| **2. Cơ sở sân & Đặt lịch** | `SportCategories` | Danh mục môn thể thao do Admin quản lý. |
| | `Venues` | Cơ sở sân: tên, địa chỉ, SĐT, giờ mở/đóng cửa, `SportTypes` (JSON list), quy mô (`VenueScale`), thông tin thanh toán ngân hàng (`BankQrUrl`, tên ngân hàng, STK, chủ TK), trạng thái (`ACTIVE`/`INACTIVE`). |
| | `VenueImages` | Bộ sưu tập ảnh sân (`ImageUrl`, `ImageType`: Cover/Gallery). |
| | `Courts` | Sân con thuộc `Venue` (tên sân, loại môn, trạng thái). |
| | `PriceRules` | Bảng giá động theo khung giờ, ngày trong tuần / cuối tuần / ngày lễ cho từng sân. |
| | `Bookings` | Đơn đặt sân: `BookerId`, `CourtId`, `StartTime`, `EndTime`, `TotalPrice`, `DiscountAmount`, `VoucherId`, `MonthlyContractId`, `ReceiptUrl`, `OrderNumber`, trạng thái (`HOLDING`, `PENDING`, `CONFIRMED`, `CANCELLED`), `HoldExpiresAt` (UTC). |
| **3. Vận hành Chủ sân** | `VenueProducts` | Sản phẩm bán tại sân (nước uống, cầu, phụ kiện): tồn kho `Stock`, giá nhập `CostPrice`, giá bán `SellPrice`, cảnh báo sắp hết `LowStockAlert`. |
| | `PosOrders` | Đơn bán hàng POS tại quầy, có thể gắn với `CourtId` / `BookingId`, trạng thái `PENDING`/`PAID`/`CANCELLED`, lưu `TotalAmount` & `TotalCost`. |
| | `PosOrderItems` | Chi tiết dòng hàng trong đơn POS (lưu snapshot tên sản phẩm, đơn giá bán/nhập tại thời điểm bán). |
| | `Vouchers` | Mã giảm giá theo cơ sở (`Code`, `DiscountPercent`, `MaxUse`, `UsedCount`, `ExpiryDate`, `Status`). |
| | `MonthlyContracts` | Hợp đồng đặt sân cố định theo tháng (`DaysOfWeek` dạng `"1,3,5"`, `StartHour`, `EndHour`, `StartDate`, `EndDate`, `TotalPrice`, `Status`). |
| **4. Kèo đấu & Đội nhóm** | `Matches` | Kèo giao lưu/tuyển vãng lai do Host tạo (có thể gắn `BookingId`), thông tin trình độ, số lượng người, chi phí, khu vực, trạng thái (`OPEN`, `FULL`, `COMPLETED`, `CANCELLED`). |
| | `MatchPlayers` | Danh sách thành viên tham gia kèo (trạng thái duyệt, điểm danh `ATTENDED`/`NO_SHOW`, hỗ trợ thêm khách ngoài `external-player`). |
| | `Teams` | Đội nhóm / CLB thể thao (tên, môn thể thao, trình độ, khu vực, mô tả, trạng thái `ACTIVE`). |
| | `TeamMembers` | Thành viên đội nhóm & yêu cầu gia nhập chờ đội trưởng duyệt. |
| **5. Tương tác & Hệ thống** | `Reviews` | Đánh giá & nhận xét của người dùng về cơ sở sân (gắn với `Booking` đã hoàn thành). |
| | `FavoriteVenues` | Danh sách sân yêu thích của từng người dùng. |
| | `Notifications` | Thông báo trong hệ thống (đọc/chưa đọc), đẩy realtime qua `NotificationHub`. |
| | `ActivityLogs` | Nhật ký hoạt động hệ thống (ghi nhận hành động quan trọng kèm thông tin client IP/User-Agent). |

---

## CHƯƠNG 5: THIẾT KẾ & ĐẶC TẢ BACKEND API (.NET 9)

### 5.1. Danh sách 16 Controllers & Nhóm Endpoints thực tế

| # | Controller | Base Route | Quyền truy cập | Các chức năng / Endpoints chính |
|---|---|---|---|---|
| 1 | `AuthController` | `/api/auth` | Public / `[Authorize]` + `auth-strict` | `POST login`, `admin-login`, `register`, `google-login`, `refresh`, `refresh-token`, `logout`, `forgot-password`, `reset-password`; `GET me`; `PUT change-password`. |
| 2 | `UserController` | `/api/users` | `[Authorize]` / Public | `GET/PUT profile`, `GET {id}` (hồ sơ công khai), `GET recommendations/matches`, `GET recommendations/teams`, `POST quick-match`. |
| 3 | `PublicVenueController` | `/api/public/venues` | Public | `GET /` (tìm kiếm/lọc danh sách sân), `GET {id}` (chi tiết sân công khai kèm sân con, bảng giá, ảnh, thông tin ngân hàng). |
| 4 | `BookingController` | `/api/bookings` | Public / `[Authorize]` / `Owner` + `booking-write` | `GET venues/{venueId}/availability?date=...`, `POST holds`, `DELETE holds` / `POST holds/release`, `POST /` (tạo đơn), `POST {id}/confirm-payment`, `GET my-bookings`, `GET {id}`, `PUT/POST {id}/cancel`; Chủ sân: `GET/POST owner`, `PUT owner/{id}/status`, `GET owner/stats`. |
| 5 | `MatchController` | `/api/matches` | Public / `[Authorize]` | `GET /`, `GET my-matches`, `GET {id}`, `POST /`, `PUT {id}`, `POST {id}/join`, `PUT {id}/approve/{userId}`, `PUT {id}/reject/{userId}`, `POST {id}/leave`, `DELETE {id}/players/{userId}`, `PUT {id}/complete`, `DELETE {id}`, `PUT {id}/attendance/{userId}`, `POST {id}/external-player`. |
| 6 | `TeamController` | `/api/teams` | Public / `[Authorize]` | `GET /`, `GET my-teams`, `GET {id}`, `POST /`, `PUT {id}`, `DELETE {id}`, `POST {id}/join`, `POST {id}/leave`, `PUT {id}/approve/{memberId}`, `PUT {id}/reject/{memberId}`. |
| 7 | `ReviewController` | `/api/reviews` | Public / `[Authorize]` | `GET venue/{venueId}`, `POST /`, `PUT {id}`, `DELETE {id}`. |
| 8 | `FavoriteVenueController` | `/api/favorite-venues` | `[Authorize]` | `GET /`, `POST {venueId}/toggle`, `GET {venueId}/check`. |
| 9 | `NotificationController` | `/api/notifications` | `[Authorize]` | `GET /`, `GET unread-count`, `PATCH {id}/read`, `PATCH read-all`. |
| 10 | `MediaController` | `/api/media` | `[Authorize]` | `POST upload` (tải ảnh lên Cloudinary trả về URL & PublicId). |
| 11 | `SportCategoryController` | `/api/sport-categories` | Public / `Admin` | `GET /`, `GET {id}` (Public); `POST /`, `PUT {id}`, `DELETE {id}` (Admin). |
| 12 | `OwnerOnboardingController` | `/api/owner-onboarding` | `[Authorize]` | `GET status`, `POST save-draft`, `POST submit`. |
| 13 | `OwnerVenueController` | `/api/owner/venues` | `Owner` | `GET /`, `GET {id}`, `PUT {id}`, `PATCH {id}/status`; Ảnh (`POST/DELETE {id}/images`); Sân con (`GET/POST/PUT/DELETE {id}/courts`); Luật giá (`GET/POST {id}/price-rules`). |
| 14 | `OwnerOperationsController` | `/api/owner/venues/{venueId}` | `Owner` (+ Public Validate) | Kho hàng (`products` CRUD + `restock`), POS (`pos/orders` GET/POST/PUT status), Voucher (`vouchers` CRUD/toggle + `POST /api/public/venues/{venueId}/vouchers/validate`), Hợp đồng tháng (`monthly-contracts`), CRM (`customers`), Doanh thu (`analytics`). |
| 15 | `AdminController` | `/api/admin` | `Admin` | `GET stats`, `GET venues`, `GET venues/{venueId}`, `PATCH venues/{venueId}/status`, `GET users`, `PATCH users/{userId}/status`, `PUT users/{userId}/roles`, `GET roles`, `GET owner-requests`, `GET owner-requests/{userId}`, `POST approve`, `POST reject`. |
| 16 | `AdminModerationController` | `/api/admin` | `Admin` | `GET bookings`, `PUT bookings/{id}/status`, `GET matches`, `DELETE matches/{id}`, `GET teams`, `DELETE teams/{id}`, `GET reviews`, `DELETE reviews/{id}`. |

### 5.2. Các luồng nghiệp vụ trọng tâm

#### 5.2.1. Luồng Đặt sân, Giữ chỗ Realtime (Slot Hold) & Thanh toán VietQR
Tại phiên bản mới nhất (commit `9d73220`), hệ thống đã **chuyển đổi từ cổng thanh toán VNPay sang cơ chế Giữ chỗ thời gian thực + Chuyển khoản VietQR trực tiếp cho chủ sân**, tối ưu tính thực tế cho mô hình sân thể thao tại Việt Nam:

```mermaid
sequenceDiagram
    actor User as Người chơi (FE User)
    participant Hub as SignalR BookingHub
    participant API as BookingController / BookingService
    participant Store as InMemorySlotHoldStore
    participant DB as SQL Server (Bookings)
    participant Worker as BookingHoldExpirationWorker

    User->>Hub: JoinVenueDateGroup(venueId, date)
    User->>API: POST /api/bookings/holds (chọn các ô giờ)
    API->>Store: Khóa tạm các slot theo TTL (180s)
    API->>Hub: Broadcast SlotAvailabilityEvent tới các client khác
    User->>API: POST /api/bookings (áp dụng Voucher nếu có)
    API->>DB: Tạo Booking trạng thái HOLDING + HoldExpiresAt
    API-->>User: Trả về BookingDto + thông tin ngân hàng sân
    Note over User: Trang BookingPaymentPage hiển thị<br/>HoldCountdownBanner + mã QR (BankQrUrl / VietQR)
    alt Thanh toán thành công trong thời hạn
        User->>API: POST /api/bookings/{id}/confirm-payment (kèm ReceiptUrl nếu có)
        API->>DB: Cập nhật trạng thái PENDING (chờ chủ sân xác nhận)
        API->>Store: Giải phóng hold tạm
        API->>Hub: Phát cập nhật lưới giờ đã đặt
    else Hết thời gian giữ chỗ (180s)
        Worker->>DB: Quét đơn HOLDING quá HoldExpiresAt -> CANCELLED
        Worker->>Store: Xóa các slot hold hết hạn
        Worker->>Hub: Broadcast giải phóng slot cho mọi client
    end
```

**Cơ chế xử lý tranh chấp đồng thời (Race Condition & Double-Booking Prevention):**

Để giải quyết bài toán hai người dùng đặt cùng một sân, cùng khung giờ tại đúng một thời điểm (kể cả khi hai request đến cùng một chu kỳ xung nhịp), hệ thống không so sánh thời gian bằng đồng hồ ứng dụng mà áp dụng cơ chế **Khóa loại trừ tương hỗ (Mutual Exclusion)** theo kiến trúc **2 lớp khóa (Defense-in-Depth)** nhằm đảm bảo tính tuần tự hóa ở cấp phần cứng (lệnh nguyên tử Atomic CAS / Bus Arbiter) và cấp DBMS (SQL Server Lock Manager):

1. **Lớp 1 — Khóa mềm trên bộ nhớ ứng dụng (`InMemorySlotHoldStore.cs`):**
   - Sử dụng khối `lock (_gate)` (`Monitor.Enter`) trong `TryAcquireAsync` để đảm bảo tại một thời điểm chỉ có duy nhất một luồng được kiểm tra xung đột và ghi nhận giữ chỗ tạm (TTL 180 giây) khi người dùng bấm "Tiếp theo".
   - *Vai trò:* Tối ưu trải nghiệm người dùng (Soft-Hold UX) và giảm tải ghi bản ghi rác xuống CSDL khi khách mới ở bước điền thông tin/chọn mã giảm giá.
2. **Lớp 2 — Khóa độc quyền tại CSDL (`UnitOfWork.cs` & `BookingService.cs`):**
   - Khi tạo đơn đặt sân (`CreateBookingAsync`), hệ thống mở SQL Transaction và gọi `AcquireAppLockAsync($"booking:court:{dto.CourtId}")` thực thi stored procedure hệ thống của SQL Server:
     `EXEC @Result = sp_getapplock @Resource = 'booking:court:{CourtId}', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;`
   - Khóa theo phạm vi từng sân con (`CourtId`) để không gây nghẽn chéo giữa các sân khác nhau; chế độ `Exclusive` kết hợp `Transaction` buộc các request trùng sân phải xếp hàng tuần tự cho đến khi giao dịch trước `COMMIT` hoặc `ROLLBACK` hoàn tất.
   - *Vai trò:* Là chốt chặn cuối cùng bắt buộc đảm bảo toàn vẹn dữ liệu (Data Integrity) trước mọi luồng ghi (khách đặt trực tiếp qua API, chủ sân tạo đơn hộ, hoặc mở rộng đa server).

| Kịch bản giả định | Còn chống được Double-Booking trong DB? | Hệ quả thực tế |
|---|---|---|
| **Bỏ khóa CSDL (`sp_getapplock`)**, chỉ giữ khóa RAM | **Không (vẫn bị trùng lịch)** | Request gọi thẳng `POST /api/bookings` bỏ qua bước hold, hoặc chủ sân đặt hộ cùng lúc khách đặt, hoặc chạy nhiều instance API sẽ cùng đọc thấy trống và ghi đè hai đơn trùng nhau. |
| **Bỏ khóa RAM (`InMemorySlotHoldStore`)**, chỉ giữ khóa CSDL | **Có (DB vẫn an toàn 100%)** | Không xảy ra double-booking trong bảng `Bookings`, nhưng mất tính năng giữ chỗ mềm khi khách đang điền form (hoặc phải ghi sớm bản ghi rác vào CSDL gây tăng tải I/O). |

*Khả năng mở rộng (Scale-out):* Vì lớp giữ chỗ mềm đã được trừu tượng hóa qua interface `ISlotHoldStore` tại tầng Application, khi hệ thống mở rộng sang nhiều server API chạy song song sau Load Balancer, chỉ cần thay thế `InMemorySlotHoldStore` bằng `RedisSlotHoldStore` (sử dụng lệnh nguyên tử `SET key value NX EX 180` trên kiến trúc đơn luồng của Redis) mà không cần thay đổi logic nghiệp vụ trong `BookingService`, trong khi lớp khóa `sp_getapplock` tại SQL Server vốn đã an toàn đa server sẵn.

#### 5.2.2. Hệ thống Gợi ý Kèo đấu & Đội nhóm (Recommendation Engine)
`RecommendationService` áp dụng **Strategy Pattern** (tuân thủ Open/Closed Principle) cho phép dễ dàng bổ sung hoặc điều chỉnh tiêu chí chấm điểm mà không sửa code lõi:
- **Gợi ý Kèo đấu (`GET /api/users/recommendations/matches`):** Lọc các kèo đang `OPEN` mà người dùng chưa tham gia và không phải Host, nạp batch dữ liệu (Booking, Court, Venue, Host) để tránh N+1 query, sau đó chạy qua 4 luật chấm điểm (`IMatchScoringRule`):
  1. `MatchSportScoringRule` (độ khớp môn thể thao yêu thích)
  2. `MatchSkillScoringRule` (độ khớp trình độ chơi)
  3. `MatchLocationScoringRule` (độ khớp khu vực ưu tiên)
  4. `MatchHostTrustScoringRule` (điểm uy tín `TrustScore` của Host)
  → Tổng hợp điểm, kèm danh sách lý do (`MatchReasons`), sắp xếp giảm dần và trả về **Top 10**.
- **Gợi ý Đội nhóm (`GET /api/users/recommendations/teams`):** Lọc các đội `ACTIVE` chưa tham gia, chấm điểm qua 3 luật (`ITeamScoringRule`: Sport, Skill, Location), lấy Top 10 rồi mới batch-load thành viên qua `TeamMapper`.
- **Ghép kèo nhanh (`POST /api/users/quick-match`):** Hỗ trợ tìm và đề xuất kèo phù hợp nhất theo tiêu chí tức thời.

#### 5.2.3. Quy trình Onboarding Chủ sân & Vận hành
1. **Onboarding:** Người dùng (`Default`) truy cập `/owner/onboarding`, nhập thông tin cơ sở/giấy tờ qua nhiều bước. Hệ thống hỗ trợ lưu nháp (`POST /api/owner-onboarding/save-draft`) vào `OwnerProfiles.DraftData` và gửi duyệt (`POST /api/owner-onboarding/submit`).
2. **Phê duyệt:** Admin xem chi tiết hồ sơ tại `/dashboard/owner-requests`, chọn **Duyệt** (tự động cấp role `Owner`, khởi tạo cơ sở sân tương ứng) hoặc **Từ chối** kèm lý do (`RejectReason`).
3. **Vận hành nâng cao (`OwnerOperationsService`):** Quản lý tồn kho sản phẩm, bán hàng POS (tự động trừ kho và tính giá vốn/lợi nhuận), phát hành & kiểm tra mã Voucher, lập hợp đồng khách cố định theo tháng (tự động sinh lịch khóa sân theo các thứ trong tuần), tra cứu khách hàng quen (CRM) và thống kê doanh thu theo khoảng thời gian.

---

## CHƯƠNG 6: THIẾT KẾ & CÀI ĐẶT FRONTEND (USER & ADMIN)

### 6.1. Frontend User (`Frontend/user` — React 19 + Vite 8 + TypeScript 6)

#### 6.1.1. Tổ chức kiến trúc
- **Routing & Code Splitting (`src/App.tsx`):** Toàn bộ màn hình được nạp `React.lazy` + `Suspense`, bọc `PageTransition` (Framer Motion tính hướng trượt tự động theo tab/navigation type), và hiệu ứng `Preloader` khi chuyển đổi giữa chế độ Người dùng và Chủ sân (`/owner/*`).
- **Route Guards:** `ProtectedRoute` bảo vệ các tuyến đăng nhập và phân quyền `allowedRoles={['Owner', 'Admin']}` (tự động chuyển hướng về `/owner/onboarding` nếu chưa là Chủ sân).
- **Quản lý dữ liệu:** TanStack Query v5 (`src/hooks/queries`, `src/hooks/mutations`) kết hợp lớp `src/services/*` (9 service: `authService`, `bookingService`, `favoriteService`, `matchService`, `notificationService`, `ownerOperationsService`, `ownerService`, `publicService`, `reviewService`) và `axiosClient.ts` có interceptor tự động làm mới token.
- **Realtime Hook:** `src/hooks/useBookingRealtime.ts` kết nối `@microsoft/signalr` tới `/hubs/booking`, tự động join/leave group `venue:{venueId}:{date}` và cập nhật cache TanStack Query ngay khi có sự kiện giữ chỗ/đặt sân/hết hạn.

#### 6.1.2. Bản đồ tuyến đường (Routing Map) thực tế

| Nhóm Route | Đường dẫn | Màn hình (`Page`) | Chức năng chính |
|---|---|---|---|
| **Public** | `/` | `HomePage` | Trang chủ, tìm kiếm nhanh, đề xuất sân & kèo nổi bật |
| | `/map` | `MapPage` | Bản đồ Google Maps, định vị GPS, lọc theo bán kính & môn thể thao, Bottom Sheet (`VenueDetailSheet`) |
| | `/explore` | `ExplorePage` | Khám phá kèo đấu mới nhất (API thật) + Bảng tin/Giải đấu/Lớp học/Khuyến mãi (hiện dùng mock data) |
| | `/venue/:id` | `VenueDetailPage` | Chi tiết cơ sở sân, bảng giá, ảnh, đánh giá, nút yêu thích & đặt sân |
| | `/UserBooking`, `/UserBooking/confirm` | `UserBooking`, `BookingConfirmPage` | Lưới chọn nhiều sân con & nhiều khung giờ realtime, áp dụng voucher, xác nhận đơn |
| | `/booking-payment`, `/booking-payment/:bookingId` | `BookingPaymentPage` | Đếm ngược giữ chỗ, hiển thị mã VietQR, sao chép STK, xác nhận đã chuyển khoản |
| | `/matches`, `/matches/:id` | `MatchListPage`, `MatchDetailPage` | Danh sách & chi tiết kèo đấu, xin tham gia, quản lý thành viên & điểm danh |
| | `/teams`, `/teams/:id` | `TeamListPage`, `TeamDetailPage` | Danh sách & chi tiết đội nhóm/CLB, xin gia nhập, duyệt thành viên |
| | `/login`, `/register`, `/forgot-password`, `/account` | Auth Pages | Đăng nhập (Email/SĐT + Google), đăng ký, quên mật khẩu OTP |
| **User Protected** | `/me`, `/UserProfile`, `/member` | `MePage`, `UserProfile`, `MemberPage` | Trung tâm tài khoản, chỉnh sửa hồ sơ thể thao (BMI, trình độ, sở thích) |
| | `/reservedBooking` | `MyBookingsPage` | Lịch sử đặt sân (hỗ trợ thanh toán lại đơn đang giữ, tạo kèo từ đơn, đánh giá sân, hủy đơn) |
| | `/matches/create` | `CreateMatchPage` | Tạo kèo đấu mới (từ booking có sẵn hoặc tự do) |
| | `/notifications` | `NotificationsPage` | Danh sách thông báo realtime, đánh dấu đã đọc |
| | `/settings`, `/settings/change-password` | `SettingsPage`, `ChangePasswordPage` | Cài đặt ngôn ngữ/ứng dụng, đổi mật khẩu |
| | `/feedback`, `/feedback/history` | `FeedbackPage`, `MyFeedbacksPage` | Góp ý chung hệ thống & báo cáo vi phạm sân (đính kèm ảnh minh chứng, theo dõi phản hồi Admin) |
| | `/owner/onboarding` | `OwnerOnboardingFlow` | Quy trình đăng ký làm Chủ sân nhiều bước có lưu nháp |
| **Owner Protected** | `/owner` | `DashboardPage` | Bảng điều khiển tổng quan Chủ sân |
| | `/owner/bookings`, `/owner/BookingServices` | `BookingsPage`, `BookingServicesPage` | Quản lý lịch đặt sân (lọc theo tab, duyệt/từ chối/tạo đơn trực tiếp) |
| | `/owner/venues`, `/owner/venues/:id`, `/edit`, `/services`, `/courts` | `OwnerVenuesPage`, `VenueDetailPage`, `VenuePricePage`, `VenueListCourt`, `CreateCourtPage` | Quản lý danh sách sân, thông tin cơ sở, ảnh, sân con và cấu hình bảng giá |
| | `/owner/pos`, `/owner/inventory`, `/owner/services` | `OwnerPosPage`, `OwnerInventoryPage` | Bán hàng tại quầy POS & quản lý kho đồ uống/phụ kiện |
| | `/owner/vouchers`, `/owner/monthly-bookings` | `OwnerVouchersPage`, `OwnerMonthlyBookingsPage` | Quản lý mã giảm giá & hợp đồng đặt sân cố định theo tháng |
| | `/owner/customers`, `/owner/analytics` | `OwnerCustomersPage`, `OwnerAnalyticsPage` | Quản lý khách hàng CRM & báo cáo phân tích doanh thu |

### 6.2. Frontend Admin (`Frontend/admin` — Next.js 16 + Shadcn UI)

#### 6.2.1. Kiến trúc bảo mật BFF (Backend-for-Frontend)
- Đăng nhập quản trị viên qua `/auth/v1/login` gọi tới Route Handler của Next.js, xác thực với Backend `POST /api/auth/admin-login`.
- Token (`adminToken`, `adminRefreshToken`) được lưu hoàn toàn trong **HttpOnly Cookie** (`sameSite: "lax"`, `maxAge: 7 ngày`).
- Toàn bộ yêu cầu API từ giao diện Admin đi qua proxy `/api/[...path]/route.ts`; khi Access Token sắp hết hạn hoặc trả `401`, tầng server tự động gọi `refreshAdminSession` (`/api/auth/refresh`) để gia hạn phiên liền mạch mà không lộ token ra trình duyệt.
- Giao diện hỗ trợ tùy biến theme (Light/Dark, presets Brutalist / Soft-Pop / Tangerine) lưu bằng Zustand (`preferences-store.ts`).

#### 6.2.2. 10 Phân hệ quản trị trên Sidebar (`sidebar-items.ts`)
1. **Tổng quan (`/dashboard/default`):** Thống kê chỉ số toàn hệ thống (người dùng, sân, đơn đặt, doanh thu, biểu đồ).
2. **Người dùng (`/dashboard/users`):** Tìm kiếm, phân trang, khóa/mở tài khoản, chỉnh sửa vai trò (`Default`/`Owner`/`Admin`).
3. **Yêu cầu Owner (`/dashboard/owner-requests`):** Xem hồ sơ đăng ký chủ sân, phê duyệt hoặc từ chối kèm lý do (lưu vết `ReviewedByAdminId`, `ReviewedAt`).
4. **Cơ sở sân (`/dashboard/venues`):** Danh sách cơ sở toàn hệ thống, xem chi tiết, bật/tắt trạng thái hoạt động, **đình chỉ vi phạm (`SUSPENDED` kèm lý do bắt buộc, giữ nguyên trạng thái đơn hiện tại và gửi cảnh báo cho khách + chủ sân)** và gỡ đình chỉ.
5. **Môn thể thao (`/dashboard/sport-categories`):** Thêm, sửa, xóa danh mục môn thể thao.
6. **Đơn đặt sân (`/dashboard/bookings`):** Giám sát và can thiệp trạng thái đơn đặt sân toàn hệ thống.
7. **Kèo đấu (`/dashboard/matches`):** Kiểm duyệt danh sách kèo đấu, hủy kèo vi phạm.
8. **Đội nhóm (`/dashboard/teams`):** Kiểm duyệt đội nhóm/CLB, xóa đội vi phạm.
9. **Đánh giá (`/dashboard/reviews`):** Kiểm duyệt đánh giá người dùng, gỡ bỏ đánh giá rác/vi phạm.
10. **Khiếu nại & Vi phạm (`/dashboard/reports`):** Tiếp nhận, xác minh, phản hồi báo cáo lừa đảo/hủy đơn vô cớ/góp ý hệ thống kèm ảnh minh chứng và hỗ trợ đình chỉ nhanh cơ sở sân vi phạm.

---

## CHƯƠNG 7: KIỂM THỬ, ĐÁNH GIÁ HIỆN TRẠNG & NỢ KỸ THUẬT

### 7.1. Hệ thống Kiểm thử Tự động (Automated Unit Tests)
Project `Backend/test/SportConnect.UnitTests` hiện sở hữu **223 test cases** (đã xác minh `dotnet test`: 223/223 passed) được tổ chức bài bản theo lộ trình kiểm chứng hành vi, tái cấu trúc SOLID và tích hợp lõi V1:
- **Characterization Tests (9 file):** Đảm bảo giữ nguyên hành vi nghiệp vụ trước/sau refactor cho `AuthService`, `BookingService`, `MatchService`, `UserService`, `AdminRepository`, `OwnerVenue`, `ReviewAndTeam`, `NotificationAndFavorite`, `GlobalExceptionMiddleware`.
- **Wave 1–3 SOLID Tests (19 file):** Kiểm thử chuyên sâu từng dịch vụ đã tách nhỏ (`JwtTokenService`, `PasswordResetService`, `GoogleAuthProvider`, `PricingRuleSelector`, `ScoringRules`, `RecommendationService`, `MatchGuestService`, `MatchDtoMapper`, `OwnerBookingService`, `OwnerVenueServices`, `ActivityLogService`, `JsonLocalizationService`, `AdminSeeder`, ...).
- **Wave 4 & Endpoint Tests (4 file):** Kiểm chứng toàn bộ đồ thị Dependency Injection (`DependencyInjectionResolutionTests` cho 17 Controllers và toàn bộ services), cơ chế giữ chỗ & hết hạn tự động (`SlotHoldAndExpirationTests`), và các nhóm endpoint (`GroupAEndpointsTests`, `GroupCEndpointsTests`).
- **V1 Core Integration Tests (Waves 1–5 + Review Regression, 7 file):** Kiểm thử đầy đủ `PhoneNormalizer`, thang trình độ 7 bậc `SkillLevelScale`, nullable `Booking.BookerId`, bill chuyển khoản bắt buộc, hủy đơn có lý do, khóa sân `CourtBlock`, liên kết đơn qua SĐT (`PhoneBookingLinker`), hợp đồng cố định chọn nhiều ngày (`SelectedDates`), đồng bộ hủy sân tách kèo sân ngoài, ẩn sĩ số `ShowPlayerCount`, bảng tiêu chí duyệt tự động, `TrustScore` chốt một lần, đình chỉ sân `SUSPENDED`, báo cáo vi phạm `VenueReport` và toàn bộ các case hồi quy bảo mật/đồng thời.

### 7.2. Ma trận Trạng thái Hoàn thiện Thực tế

| Phân hệ | Backend | Frontend User | Frontend Admin | Trạng thái thực tế | Ghi chú xác minh từ mã nguồn |
|---|---|---|---|---|---|
| Xác thực & Phân quyền (JWT, Google, OTP, Rate Limit, SĐT duy nhất) | ✅ | ✅ | ✅ (BFF Cookie) | **Hoàn thành** | 3 role: `Default`, `Owner`, `Admin`; liên kết tự động đơn vãng lai lần đầu qua SĐT |
| Hồ sơ cá nhân & Thể thao (BMI, thang trình độ 7 bậc, kinh nghiệm, TrustScore) | ✅ | ✅ | - | **Hoàn thành** | Đồng bộ trình độ 7 bậc & `TrustScore`/`CompletedMatchesCount` sống |
| Tìm kiếm sân & Bản đồ GPS | ✅ | ✅ | - | **Hoàn thành** | Google Maps API + Bottom Sheet |
| Đặt sân, Giữ chỗ Realtime, Bill bắt buộc & Xuất hóa đơn (gộp POS) | ✅ | ✅ | ✅ (Kiểm duyệt) | **Hoàn thành** | SignalR `BookingHub` + `BookingHoldExpirationWorker` + upload bill bắt buộc + modal liên hệ chủ sân khi hủy |
| Bật/tắt đặt sân online (`AllowOnlineBooking`) & Khóa khung giờ (`CourtBlock`) | ✅ | ✅ | - | **Hoàn thành** | Chế độ chỉ xem giờ + liên hệ Zalo/SĐT; khóa sân bảo trì/giải đấu tách khỏi doanh thu |
| Khách vãng lai & Hợp đồng cố định chọn nhiều ngày trong tháng | ✅ | ✅ | - | **Hoàn thành** | Lịch chọn đa ngày (`SelectedDates`), gắn SĐT liên kết tài khoản, thống nhất CRM & Analytics |
| Kèo đấu (Match), Tách kèo khi hủy sân, Ẩn sĩ số & Bảng tiêu chí tự duyệt | ✅ | ✅ | ✅ (Kiểm duyệt) | **Hoàn thành** | Xác thực kèo đặt sân, ẩn sĩ số thật từ API, tự duyệt 3 chế độ, chốt `TrustScore` một lần |
| Đội nhóm (Teams) | ✅ | ✅ | ✅ (Kiểm duyệt) | **Hoàn thành** | Tạo đội, duyệt/từ chối thành viên |
| Gợi ý thông minh (Recommendation & Quick Match) | ✅ | ✅ | - | **Hoàn thành** | 4 rule cho Match, 3 rule cho Team, tương thích kèo ẩn sĩ số |
| Đánh giá sân (Reviews) & Yêu thích | ✅ | ✅ | ✅ (Kiểm duyệt) | **Hoàn thành** | CRUD Review + Toggle Favorite |
| Thông báo Realtime | ✅ | ✅ | - | **Hoàn thành** | SignalR `NotificationHub` |
| Onboarding & Quản lý Sân (Owner) | ✅ | ✅ | ✅ (Duyệt + Đình chỉ) | **Hoàn thành** | Lưu vết Admin duyệt, đình chỉ vi phạm `SUSPENDED` kèm lý do |
| Vận hành Chủ sân (POS, Kho, Voucher, Hợp đồng tháng, CRM, Thống kê) | ✅ | ✅ | - | **Hoàn thành** | Đầy đủ API `OwnerOperationsController` & 6 trang subfeatures |
| Quản trị Hệ thống, Kiểm duyệt & Xử lý Khiếu nại (Admin) | ✅ | ✅ (Gửi & xem) | ✅ | **Hoàn thành** | 10 phân hệ trên Next.js 16 Admin Portal; luồng báo cáo vi phạm end-to-end |
| Mạng xã hội Khám phá (`/explore`) | 🟡 (Kèo đấu) | 🟡 (Một phần Mock) | - | **Hoàn thiện 1 phần** | Tab Kèo đấu dùng API thật; Posts/Giải đấu/Lớp học/KM giữ nguyên cho giai đoạn mở rộng |

### 7.3. Các điểm chưa đồng bộ & Nợ kỹ thuật đã ghi nhận
Tổng hợp từ `docs/INCONSISTENCIES.md` và rà soát mã nguồn mới nhất:
1. **Lệch nhẹ phiên bản package EF Core (Mục #6 — Để sau):** `SportConnect.API.csproj` dùng `EF Core Design 9.0.0` và `Microsoft.AspNetCore.OpenApi 9.0.0-preview.7` trong khi Infrastructure dùng `9.0.4`.
2. **Khác biệt công nghệ giữa 2 Frontend (Mục #7 — Để sau):** `Frontend/user` (React 19 + Vite + Mantine) và `Frontend/admin` (Next.js 16 + Tailwind + Shadcn UI) tách biệt hoàn toàn.
3. **Tính năng mở rộng sau V1:** Thay thế dữ liệu mẫu tại các tab cộng đồng của `ExplorePage` bằng API thật, thêm UI chỉnh sửa kèo sau khi tách thành sân ngoài, và bổ sung giao diện xuất bill hợp đồng tháng phía Owner.

---

## CHƯƠNG 8: KẾT LUẬN & HƯỚNG PHÁT TRIỂN

### 8.1. Kết quả đạt được
Dự án **SportConnect** (*Nghiên cứu, Thiết kế và Triển khai Hệ thống Thông tin Quản lý Sân và Kết nối Cộng đồng Thể thao*) đã tích hợp thành công mạch nghiệp vụ khép kín giữa Quản lý sân và Cộng đồng thể thao:
- **Backend .NET 9** thiết kế chuẩn Clean Architecture & SOLID, cung cấp **17 Controllers**, **25 bảng CSDL SQL Server** (với thiết kế mở `MetadataJson`, `Booking.BookerId` nullable, `CourtBlock`, `VenueReport`), 2 SignalR Hubs thời gian thực, `sp_getapplock` chống trùng lịch đa luồng, bảo mật đa lớp và **223 unit tests**.
- **Frontend User PWA** bao phủ trọn vẹn hành trình đặt sân realtime có bill bắt buộc, xem/in hóa đơn gộp POS, bật/tắt đặt sân online, khóa khung giờ, đặt khách vãng lai & cố định chọn nhiều ngày liên kết SĐT, tạo kèo gắn sân/sân ngoài có bảng tiêu chí tự duyệt & ẩn sĩ số, cùng phản ánh vi phạm.
- **Frontend Admin Portal** trên Next.js 16 với kiến trúc BFF HttpOnly Cookie an toàn và **10 phân hệ quản trị/kiểm duyệt**, bao gồm xử lý khiếu nại và đình chỉ sân vi phạm có trách nhiệm giải trình.

### 8.2. Hướng phát triển tương lai
1. **Xác nhận thanh toán tự động (Webhook ngân hàng / Casso / SePay):** Tự động đối soát giao dịch VietQR để chuyển trạng thái đơn từ `HOLDING`/`PENDING` sang `CONFIRMED` mà không cần chủ sân duyệt tay.
2. **Số hóa toàn bộ phân hệ Khám phá (`/explore`):** Xây dựng Backend cho Bảng tin cộng đồng, tổ chức Giải đấu (Tournament brackets) và Lớp học thể thao.
3. **Mở rộng quy mô Realtime (Horizontal Scaling):** Chuyển `InMemorySlotHoldStore` và SignalR Backplane sang **Redis** khi triển khai đa máy chủ (multi-instance).
4. **Ứng dụng di động Native / Push Notification:** Tích hợp Firebase Cloud Messaging (FCM) để gửi thông báo đẩy khi có người xin vào kèo hoặc sắp đến giờ ra sân.
