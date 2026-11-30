# TÀI LIỆU KIẾN TRÚC VÀ GIẢI THÍCH MÃ NGUỒN HỆ THỐNG SPORTCONNECT

Tài liệu này mô tả toàn diện cấu trúc thư mục, quy ước đặt tên, chức năng mã nguồn của từng tầng/tệp tin trong dự án **SportConnect** (Backend .NET 9 Clean Architecture, Frontend User React + Vite, Frontend Admin Next.js, và Scripts Database), đồng thời phân tích chi tiết luồng xử lý End-to-End từ Giao diện (Frontend) → API/Business Logic (Backend) → Cơ sở dữ liệu (SQL Server).

---

## MỤC LỤC

1. [Tổng quan kiến trúc hệ thống](#1-tổng-quan-kiến-trúc-hệ-thống)
2. [Cây thư mục toàn bộ dự án](#2-cây-thư-mục-toàn-bộ-dự-án)
   - [2.1. Thư mục gốc (`Graduation_Project`) & `Data/`](#21-thư-mục-gốc-graduation_project--data)
   - [2.2. Cây thư mục Backend (`Backend/`)](#22-cây-thư-mục-backend-backend)
   - [2.3. Cây thư mục Frontend User (`Frontend/user/`)](#23-cây-thư-mục-frontend-user-frontenduser)
   - [2.4. Cây thư mục Frontend Admin (`Frontend/admin/`)](#24-cây-thư-mục-frontend-admin-frontendadmin)
3. [Quy ước đặt tên (Naming Conventions)](#3-quy-ước-đặt-tên-naming-conventions)
4. [Giải thích chi tiết mã nguồn Backend](#4-giải-thích-chi-tiết-mã-nguồn-backend)
   - [4.1. `SportConnect.Core` (Domain Layer)](#41-sportconnectcore-domain-layer)
   - [4.2. `SportConnect.Application` (Application Layer)](#42-sportconnectapplication-application-layer)
   - [4.3. `SportConnect.Infrastructure` (Infrastructure Layer)](#43-sportconnectinfrastructure-infrastructure-layer)
   - [4.4. `SportConnect.API` (Presentation / Web API Layer)](#44-sportconnectapi-presentation--web-api-layer)
5. [Giải thích chi tiết mã nguồn Frontend User (`Frontend/user`)](#5-giải-thích-chi-tiết-mã-nguồn-frontend-user-frontenduser)
   - [5.1. Cấu hình, Entry point & API Client](#51-cấu-hình-entry-point--api-client)
   - [5.2. Định nghĩa kiểu & Tiện ích (`types/`, `utils/`, `context/`)](#52-định-nghĩa-kiểu--tiện-ích-types-utils-context)
   - [5.3. Tầng giao tiếp API (`services/`) & React Query (`hooks/`)](#53-tầng-giao-tiếp-api-services--react-query-hooks)
   - [5.4. Các thành phần giao diện tái sử dụng (`components/`)](#54-các-thành-phần-giao-diện-tái-sử-dụng-components)
   - [5.5. Các trang màn hình & Route Guards (`pages/`)](#55-các-trang-màn-hình--route-guards-pages)
6. [Giải thích chi tiết mã nguồn Frontend Admin (`Frontend/admin`)](#6-giải-thích-chi-tiết-mã-nguồn-frontend-admin-frontendadmin)
7. [Workflow chi tiết End-to-End: Luồng Đặt sân & Thanh toán VNPay](#7-workflow-chi-tiết-end-to-end-luồng-đặt-sân--thanh-toán-vnpay)
   - [7.1. Sơ đồ tuần tự tổng thể (Sequence Diagram)](#71-sơ-đồ-tuần-tự-tổng-thể-sequence-diagram)
   - [7.2. Phân tích từng giai đoạn xử lý (Frontend ↔ Backend ↔ Database)](#72-phân-tích-từng-giai-đoạn-xử-lý-frontend--backend--database)
   - [7.3. Bảng ánh xạ dữ liệu qua các tầng](#73-bang-anh-xa-du-lieu-qua-cac-tang)

---

## 1. Tổng quan kiến trúc hệ thống

**SportConnect** là nền tảng kết nối thể thao (đặt sân thể thao, tìm kèo/ghép đối giao lưu, quản lý đội nhóm, quản lý cơ sở dành cho chủ sân và cổng quản trị hệ thống). Hệ thống gồm 3 thành phần chính:

- **Backend (`Backend/`)**: Xây dựng trên **.NET 9 (ASP.NET Core Web API)** theo kiến trúc **Clean Architecture** gồm 4 project (`Core`, `Application`, `Infrastructure`, `API`), kết hợp **Entity Framework Core 9** với **SQL Server**, xác thực **JWT Bearer + Refresh Token + Google OAuth2**, thanh toán **VNPay v2.1.0**, gửi email **SMTP** và thông báo thời gian thực qua **SignalR**.
- **Frontend User (`Frontend/user/`)**: Ứng dụng SPA mobile-first cho **Người chơi (Player)** và **Chủ sân (Owner)**, xây dựng bằng **React 19 + TypeScript + Vite 8**, sử dụng **TanStack React Query v5**, **Mantine Core**, **Framer Motion**, **i18next (vi/en)**, **Axios** và **SignalR Client**.
- **Frontend Admin (`Frontend/admin/`)**: Cổng quản trị hệ thống dành cho **Admin**, xây dựng bằng **Next.js 16 (App Router) + TypeScript**, giao diện **shadcn/ui + Radix UI + Tailwind CSS v4 + TanStack Table**.
- **Database (`Data/` & EF Core Migrations)**: Cơ sở dữ liệu **SQL Server** (`Graduation_Project`) gồm 19 bảng được quản lý qua `MyDbContext` và 16 EF Core migrations.

```mermaid
flowchart LR
    U["Frontend User\n(React + Vite :5173)"] -- "HTTP /api & WS /hubs\n(Vite Proxy / CORS)" --> API["Backend ASP.NET Core API\n(SportConnect.API :5001)"]
    A["Frontend Admin\n(Next.js :3000)"] -- "HTTP /api/admin, /api/auth\n(Axios + Bearer JWT)" --> API
    API -- "EF Core 9" --> DB[("SQL Server\nGraduation_Project")]
    API -- "HTTPS Redirect + HMAC-SHA512" --> VNP["VNPay Sandbox\nPayment Gateway"]
    VNP -- "GET /api/payment/vnpay-callback" --> API
    API -- "SignalR ReceiveNotification" --> U
```

---

## 2. Cây thư mục toàn bộ dự án

### 2.1. Thư mục gốc (`Graduation_Project`) & `Data/`

```text
Graduation_Project/
├── .gitignore                  # Quy tắc bỏ qua node_modules, bin, obj, .next, dist, .env*
├── artifacts/                  # Tài liệu đặc tả, báo cáo kiến trúc, ERD, hướng dẫn dự án
│   ├── Agent/                  # Tài liệu kỹ thuật sinh ra trong quá trình phát triển
│   ├── Document/               # Báo cáo kiến trúc, schema DB, trạng thái dự án, tài liệu này
│   └── user/README.md
├── Data/                       # Các file SQL script khởi tạo & seed dữ liệu ban đầu (tham chiếu)
│   ├── Sport_Connect_DB.sql    # Script đầy đủ schema v1 ban đầu (Users, Roles, Venues, Bookings, Matches...)
│   ├── CreateTable_ver1.sql    # Script tạo bảng phiên bản 1
│   ├── CreateTable_v2.sql      # Script nâng cấp schema v2 (thêm Courts, PriceRules, đổi Booking -> CourtId)
│   ├── SeedData_ver1.sql       # Dữ liệu mẫu phiên bản 1
│   └── SeedData_v2.sql         # Dữ liệu mẫu phiên bản 2
├── Backend/                    # Solution .NET 9 Clean Architecture
└── Frontend/                   # Chứa 2 ứng dụng web độc lập: user và admin
    ├── user/
    └── admin/
```

> **Lưu ý về `Data/`**: Các file `.sql` trong `Data/` là bản thiết kế schema và dữ liệu mẫu từ giai đoạn đầu. Hiện tại schema thực tế đã tiến hóa qua 16 bản migration của Entity Framework Core trong `Backend/SportConnect.Infrastructure/Migrations/` (bổ sung `OwnerProfiles`, `SportCategories`, `Notifications`, `FavoriteVenues`, `Reviews`, `Teams`, `TeamMembers`, `OrderNumber`, các trường chi tiết cho `Match` và `User`).

---

### 2.2. Cây thư mục Backend (`Backend/`)

*(Đã lược bỏ các thư mục biên dịch `bin/`, `obj/`, `.vs/` để phản ánh đúng cây mã nguồn.)*

```text
Backend/
├── .gitignore
├── SportConnect.sln                                 # Solution điều phối 4 project Backend
│
├── SportConnect.Core/                               # [Layer 1 - Domain] Entities, Constants, Exceptions (không phụ thuộc layer khác)
│   ├── SportConnect.Core.csproj
│   ├── Constants/
│   │   └── AppRoles.cs                              # Hằng số tên vai trò: Default, Staff, Owner, Admin
│   ├── Entities/                                    # 19 thực thể ánh xạ bảng DB (tổng 20 file kể cả Staff_Code.cs)
│   │   ├── Activity.cs                              # Class ActivityLog: nhật ký thao tác hệ thống
│   │   ├── Booking.cs                               # Đơn đặt sân (HOLDING, PENDING, CONFIRMED, CANCELLED)
│   │   ├── Court.cs                                 # Sân con thuộc một cụm sân (AVAILABLE, MAINTENANCE)
│   │   ├── FavoriteVenue.cs                         # Bảng nối User - Venue yêu thích
│   │   ├── Match.cs                                 # Kèo đấu giao lưu (từ Booking hoặc tự nhập)
│   │   ├── MatchPlayer.cs                           # Người chơi tham gia kèo & trạng thái điểm danh
│   │   ├── Notification.cs                          # Thông báo gửi tới từng User
│   │   ├── OwnerProfile.cs                          # Hồ sơ đăng ký & duyệt trở thành Chủ sân
│   │   ├── Price.cs                                 # Class PriceRule: quy tắc giá theo thứ/giờ/môn
│   │   ├── Review.cs                                # Đánh giá sao & bình luận sau khi đặt sân
│   │   ├── Role.cs                                  # Vai trò phân quyền
│   │   ├── SportCategory.cs                         # Danh mục môn thể thao (tên, màu, icon)
│   │   ├── Staff.cs                                 # Class StaffVenuePermission: phân quyền nhân viên theo sân
│   │   ├── Staff_Code.cs                            # Class StaffPermissionCode: hằng số mã quyền nhân viên
│   │   ├── Team.cs                                  # Đội / Câu lạc bộ thể thao
│   │   ├── TeamMember.cs                            # Thành viên thuộc Team và vai trò CAPTAIN/MEMBER
│   │   ├── User.cs                                  # Người dùng (xác thực, uy tín, thể chất, sở thích)
│   │   ├── User_Role.cs                             # Class UserRole: bảng nối nhiều-nhiều User - Role
│   │   ├── Venue.cs                                 # Cụm sân / Cơ sở thể thao
│   │   └── VenueImage.cs                            # Hình ảnh của cụm sân (Avatar, Cover, Gallery, Logo)
│   └── Exceptions/
│       ├── AppException.cs                          # Exception cơ sở mang HttpStatusCode
│       ├── BadRequestException.cs                   # Lỗi nghiệp vụ 400 Bad Request
│       └── NotFoundException.cs                     # Lỗi không tìm thấy tài nguyên 404 Not Found
│
├── SportConnect.Application/                        # [Layer 2 - Application] Interfaces, DTOs, Business Services
│   ├── SportConnect.Application.csproj
│   ├── DTOs/
│   │   ├── FavoriteVenueDto.cs                      # DTO cụm sân yêu thích
│   │   ├── NotificationDto.cs                       # DTO thông báo trả về client
│   │   ├── Admin/
│   │   │   ├── OwnerRequestDetailDto.cs             # Chi tiết hồ sơ xin làm Owner để Admin duyệt
│   │   │   ├── OwnerRequestDto.cs                   # Tóm tắt danh sách hồ sơ xin làm Owner
│   │   │   ├── RoleDto.cs                           # Thông tin vai trò
│   │   │   ├── SportCategoryDto.cs                  # SportCategoryDto & CreateSportCategoryDto
│   │   │   └── UserListItemDto.cs                   # Thông tin user trong bảng quản lý Admin
│   │   ├── Auth/
│   │   │   ├── AdminLoginDto.cs                     # Payload đăng nhập Admin (username, password, adminKey)
│   │   │   ├── AuthResultDto.cs                     # Cặp JWT Token & RefreshToken trả về
│   │   │   ├── ChangePasswordDto.cs                 # Payload đổi mật khẩu
│   │   │   ├── ForgotPasswordDto.cs                 # Payload quên mật khẩu (email hoặc phone)
│   │   │   ├── GoogleLoginDto.cs                    # Payload Google token
│   │   │   ├── LoginDto.cs                          # Payload đăng nhập thường
│   │   │   ├── RefreshTokenDto.cs                   # Payload làm mới cặp token
│   │   │   └── RegisterDto.cs                       # Payload đăng ký tài khoản mới
│   │   ├── Owner/
│   │   │   ├── OwnerDashboardStatsDto.cs            # Thống kê nhanh cho Owner (lượt đặt, doanh thu, review)
│   │   │   └── VenueManagementDtos.cs               # VenueDto, VenueImageDto, UpdateVenueDto, CourtDto, PriceRuleDto...
│   │   ├── OwnerOnboarding/
│   │   │   ├── OnboardingStatusDto.cs               # Trạng thái wizard đăng ký Owner & draftData
│   │   │   └── SaveDraftDto.cs                      # Lưu bước nháp wizard onboarding
│   │   ├── Public/
│   │   │   ├── MatchDtos.cs                         # MatchDto, MatchPlayerDto, CreateMatchDto
│   │   │   ├── PublicVenueDtos.cs                   # PublicVenueDto, PublicVenueDetailDto, TimeSlotDto, CourtAvailabilityDto, CreateBookingDto, BookingDto
│   │   │   └── ReviewDto.cs                         # ReviewDto, CreateReviewDto
│   │   ├── Recommendation/
│   │   │   └── RecommendationDtos.cs                # MatchRecommendationDto, TeamRecommendationDto, QuickMatchRequestDto
│   │   ├── Team/
│   │   │   └── TeamDtos.cs                          # CreateTeamDto, UpdateTeamDto, TeamDto, TeamMemberDto
│   │   └── User/
│   │       ├── UpdateProfileDto.cs                  # Payload cập nhật hồ sơ & sở thích cá nhân
│   │       └── UserProfileDto.cs                    # Thông tin hồ sơ chi tiết trả về
│   ├── Interfaces/                                  # 19 Contracts cho Repository, UnitOfWork và Services
│   │   ├── IAdminRepository.cs
│   │   ├── IAdminService.cs
│   │   ├── IAuthService.cs
│   │   ├── IBookingService.cs
│   │   ├── IEmailService.cs
│   │   ├── IFavoriteVenueService.cs
│   │   ├── IGenericRepository.cs
│   │   ├── IMatchService.cs
│   │   ├── INotificationPublisher.cs
│   │   ├── INotificationService.cs
│   │   ├── IOwnerOnboardingService.cs
│   │   ├── IOwnerVenueService.cs
│   │   ├── IPublicVenueService.cs
│   │   ├── IReviewService.cs
│   │   ├── ISportCategoryService.cs
│   │   ├── ITeamService.cs
│   │   ├── IUnitOfWork.cs
│   │   ├── IUserService.cs
│   │   └── IVnPayService.cs                         # Bao gồm class VnPayPaymentResponse
│   └── Services/                                    # 12 Service nghiệp vụ chính
│       ├── AdminService.cs
│       ├── AuthService.cs
│       ├── BookingService.cs
│       ├── EmailService.cs
│       ├── MatchService.cs
│       ├── OwnerOnboardingService.cs
│       ├── OwnerVenueService.cs
│       ├── PublicVenueService.cs
│       ├── ReviewService.cs
│       ├── SportCategoryService.cs
│       ├── TeamService.cs
│       └── UserService.cs
│
├── SportConnect.Infrastructure/                     # [Layer 3 - Infrastructure] DbContext, Repositories, External Services
│   ├── SportConnect.Infrastructure.csproj
│   ├── Migrations/                                  # 16 EF Core migrations + Designer + ModelSnapshot
│   │   ├── 20260515082830_InitialCreate.cs
│   │   ├── 20260516174315_AddGoogleIdToUser.cs
│   │   ├── 20260516185200_AddOwnerOnboardingFlow.cs
│   │   ├── 20260521074453_AddSportCategory.cs
│   │   ├── 20260521075848_SeedSportCategories.cs
│   │   ├── 20260530145813_AddNotificationsAndFavorites.cs
│   │   ├── 20260531200521_AddReviewRatingSystem.cs
│   │   ├── 20260609090256_AddRefreshTokenColumns.cs
│   │   ├── 20260612093603_AddTeamsAndUserPersonalization.cs
│   │   ├── 20260613144001_AddContactPhone2ToVenue.cs
│   │   ├── 20260620080810_AddSportTypeToCourt.cs
│   │   ├── 20260620144334_AddSportTypeToPriceRule.cs
│   │   ├── 20260622194204_AddOrderNumberToBooking.cs
│   │   ├── 20260623074456_MakeBookingIdNullableInMatch.cs
│   │   ├── 20260626110853_UpdateTrustScoreTo100Scale.cs
│   │   ├── 20260628103035_AddDetailedMatchFields.cs
│   │   └── MyDbContextModelSnapshot.cs
│   ├── Persistence/
│   │   ├── Context/
│   │   │   └── MyDbContext.cs                       # EF Core DbContext ánh xạ 19 bảng & ràng buộc SQL Server
│   │   └── Repositories/
│   │       ├── AdminRepository.cs                   # Repository chuyên biệt cho tác vụ Admin
│   │       ├── GenericRepository.cs                 # Repository CRUD dùng chung cho mọi Entity
│   │       └── UnitOfWork.cs                        # Điều phối transaction & cache repository instance
│   └── Services/
│       ├── ActivityLogService.cs                    # Ghi nhận audit log vào ActivityLogs
│       ├── FavoriteVenueService.cs                  # Thao tác FavoriteVenues
│       ├── NotificationService.cs                   # Lưu DB + phát thông báo real-time qua INotificationPublisher
│       ├── StaffPermissionService.cs                # Kiểm tra quyền Staff theo từng cụm sân
│       ├── VnPayLibrary.cs                          # Thuật toán sắp xếp tham số & ký HMAC-SHA512 cho VNPay
│       └── VnPayService.cs                          # Tạo URL thanh toán & kiểm tra callback VNPay
│
└── SportConnect.API/                                # [Layer 4 - Presentation] Web API Controllers, Hub, Middleware, Startup
    ├── SportConnect.API.csproj
    ├── SportConnect.API.csproj.user
    ├── SportConnect.API.http                        # File test HTTP request trong IDE
    ├── Program.cs                                   # Điểm khởi chạy, nạp .env, cấu hình DI, Auth JWT, CORS, Pipeline
    ├── appsettings.json                             # Template cấu hình (ConnectionStrings, JwtSettings, AdminSettings, Email, VnPay)
    ├── appsettings.Development.json                 # Cấu hình môi trường phát triển
    ├── .env                                         # Biến môi trường thực tế (không đưa lên Git)
    ├── .env.example                                 # Mẫu biến môi trường cho developer mới
    ├── Properties/
    │   └── launchSettings.json                      # Cấu hình port chạy local (http://localhost:5001)
    ├── Controllers/                                 # 14 REST API Controllers
    │   ├── AdminController.cs                       # /api/admin
    │   ├── AuthController.cs                        # /api/auth
    │   ├── BookingController.cs                     # /api/bookings
    │   ├── FavoriteVenuesController.cs              # /api/favoritevenues
    │   ├── MatchController.cs                       # /api/matches
    │   ├── NotificationsController.cs               # /api/notifications
    │   ├── OwnerOnboardingController.cs             # /api/owneronboarding
    │   ├── OwnerVenueController.cs                  # /api/owner/venues
    │   ├── PaymentController.cs                     # /api/payment
    │   ├── PublicVenueController.cs                 # /api/public/venues
    │   ├── ReviewController.cs                      # /api/reviews
    │   ├── SportCategoriesController.cs             # /api/sportcategories
    │   ├── TeamController.cs                        # /api/teams
    │   └── UserController.cs                        # /api/users
    ├── Hubs/
    │   └── NotificationHub.cs                       # SignalR Hub (/hubs/notification) yêu cầu JWT
    ├── Middleware/
    │   └── GlobalExceptionMiddleware.cs             # Bắt toàn bộ exception, chuẩn hóa JSON & đa ngôn ngữ
    ├── Seeders/
    │   └── AdminSeeder.cs                           # Khởi tạo role/tài khoản Admin & chuẩn hóa avatar mặc định
    └── Services/
        └── SignalRNotificationPublisher.cs          # Triển khai INotificationPublisher đẩy event ReceiveNotification
```

---

### 2.3. Cây thư mục Frontend User (`Frontend/user/`)

*(Đã lược bỏ `node_modules/`, `dist/`, và gom danh sách file `.woff2` lặp lại trong `src/assets/fonts/`.)*

```text
Frontend/user/
├── .env                                             # Biến môi trường Vite (VITE_GOOGLE_CLIENT_ID, VITE_GOOGLE_MAPS_API_KEY...)
├── eslint.config.js                                 # Cấu hình ESLint cho React + TypeScript
├── index.html                                       # File HTML gốc mount #root
├── package.json                                     # Dependencies (React 19, Mantine 9, TanStack Query 5, Framer Motion, SignalR...)
├── package-lock.json
├── tsconfig.json                                    # Cấu hình TypeScript gốc (tham chiếu app & node)
├── tsconfig.app.json                                # TS config cho mã nguồn trình duyệt
├── tsconfig.node.json                               # TS config cho Vite config
├── vite.config.ts                                   # Alias '@', cấu hình port 5173 & proxy /api, /hubs -> localhost:5001
├── public/
│   ├── SportConnect.jpg                             # Ảnh nhận diện thương hiệu
│   ├── icon/                                        # 4 avatar mặc định cho user (avata_boy_1/2, avata_girl_1/2)
│   └── images/                                      # Ảnh sân mẫu (sancaulong-1..3, pickleball-1, bg-default, owner-default, avatar-1..3, PDF thể thức giải)
└── src/
    ├── main.tsx                                     # Khởi tạo React root, QueryClient, Mantine, Toast, GoogleOAuth, prefetch sportCategories
    ├── App.tsx                                      # BrowserRouter, lazy loading, PageTransition, AuthGuard, OwnerGuard, BottomNav, Preloader
    ├── i18n.ts                                      # Cấu hình i18next đa ngôn ngữ (vi / en)
    ├── index.css                                    # Global styles, font imports, biến CSS toàn cục
    ├── vite-env.d.ts                                # Type declaration cho Vite & file .lottie
    ├── api/
    │   └── axiosClient.ts                           # Axios instance baseURL='/api', request JWT interceptor, auto refresh token 401/403
    ├── assets/
    │   ├── preload.lottie                           # Animation Lottie hiển thị khi khởi động/chuyển chế độ Owner
    │   ├── fonts/                                   # inter.css, montserrat.css và các tệp font .woff2 (inter-1..35, Montserrat-*)
    │   ├── images/                                  # backdrop.webp, bg-default.webp, bg-login.webp, google-logo.svg, owner-default.webp, vn-flag.svg
    │   └── locales/
    │       ├── en.json                              # Bộ từ điển tiếng Anh
    │       └── vi.json                              # Bộ từ điển tiếng Việt
    ├── context/
    │   ├── ToastContext.tsx                         # Context quản lý hàng đợi thông báo Toast toàn ứng dụng
    │   └── ToastContext.css
    ├── types/
    │   └── index.ts                                 # Interface TypeScript dùng chung (ApiResponse, TokenResponse, UserResponseDto, UserProfileDbDto)
    ├── services/                                    # 7 tầng gọi HTTP API tới Backend qua axiosClient
    │   ├── authService.ts
    │   ├── bookingService.ts
    │   ├── matchService.ts
    │   ├── notificationService.ts
    │   ├── ownerService.ts
    │   ├── publicService.ts
    │   └── reviewService.ts
    ├── hooks/
    │   ├── queryKeys.ts                             # Định nghĩa React Query keys tập trung cho admin/owner queries
    │   ├── useSignalR.ts                            # Khởi tạo và quản lý kết nối SignalR Hub (/hubs/notification)
    │   ├── queries/                                 # 6 custom hook useQuery (GET dữ liệu & caching)
    │   │   ├── useBookingQueries.ts
    │   │   ├── useMatchQueries.ts
    │   │   ├── useNotificationQueries.ts
    │   │   ├── useOwnerQueries.ts
    │   │   ├── usePublicQueries.ts
    │   │   └── useReviewQueries.ts
    │   └── mutations/                               # 6 custom hook useMutation (POST/PUT/DELETE & invalidate cache)
    │       ├── useAuthMutations.ts
    │       ├── useBookingMutations.ts
    │       ├── useMatchMutations.ts
    │       ├── useNotificationMutations.ts
    │       ├── useOwnerMutations.ts
    │       └── useReviewMutations.ts
    ├── utils/                                       # 5 module tiện ích thuần túy
    │   ├── auth.ts                                  # refreshAccessToken (chống gọi trùng), ensureValidToken, getCurrentUserId
    │   ├── match.ts                                 # getDisplayCourtName
    │   ├── sport.ts                                 # FALLBACK_SPORTS, tra cứu emoji/màu sắc môn thể thao, hexToRgba
    │   ├── time.ts                                  # formatOperatingHour, mapDefaultHoursToOperating, formatMatchTime
    │   └── validation.ts                            # isValidEmail, isValidPhone, isValidPassword, isValidFullName
    ├── mock/                                        # Dữ liệu giả lập cho các phần cộng đồng/mở rộng chưa có API
    │   ├── exploreMockData.ts                       # Mock bài viết, giải đấu, lớp học, ưu đãi tại ExplorePage
    │   └── ownerMockData.ts                         # Mock sản phẩm POS, kho hàng tại OwnerSubFeaturePage
    ├── components/                                  # Component UI tái sử dụng phân chia theo domain/nhóm chức năng
    │   ├── auth/
    │   │   ├── LoginForm.tsx                        # Form đăng nhập tài khoản/SĐT & mật khẩu
    │   │   └── RegisterForm.tsx                     # Form đăng ký tài khoản mới
    │   ├── booking/
    │   │   ├── BookingCard.tsx & BookingCard.css    # Thẻ lịch sử đặt sân phía User
    │   │   ├── BookingCard2.tsx & BookingCard2.css  # Thẻ đơn đặt sân phía Owner (có nút xác nhận đơn)
    │   │   └── BookingGrid.tsx & BookingGrid.css    # Lưới ma trận lịch trống theo sân con x khung giờ 30 phút
    │   ├── common/
    │   │   ├── GlobalNotification.tsx & .css        # Lắng nghe SignalR & hiển thị thông báo nổi real-time
    │   │   ├── LanguageSelectModal.tsx & .css       # Modal chuyển đổi ngôn ngữ vi/en
    │   │   ├── LoadingOverlay.tsx & .css            # Lớp phủ màn hình chờ kèm Lottie
    │   │   ├── Preloader.tsx & .css                 # Màn hình khởi động / chuyển đổi chế độ Owner
    │   │   └── SubPageHeader.tsx                    # Header chuẩn cho các trang con (nút back + tiêu đề)
    │   ├── layout/
    │   │   ├── MainLayout.tsx                       # Layout chính bọc nội dung người dùng
    │   │   ├── BottomNavigation.tsx                 # Thanh 5 tab điều hướng dưới đáy cho Player
    │   │   ├── BottomNavOwner.tsx & .css            # Thanh 4 tab điều hướng dưới đáy cho Owner
    │   │   └── PageTransition.tsx                   # Animation chuyển trang trượt ngang bằng Framer Motion
    │   ├── matches/
    │   │   ├── MatchCard.tsx                        # Thẻ tóm tắt kèo đấu v1
    │   │   └── MatchCard2.tsx                       # Thẻ kèo đấu chi tiết v2 (hiện phí nam/nữ, trình độ, nút tham gia/hủy)
    │   ├── profile/
    │   │   ├── PersonalizationSection.tsx           # Chỉnh sửa trình độ, vị trí, mục tiêu, tần suất chơi
    │   │   └── PhysicalStatsSection.tsx             # Chỉnh sửa chiều cao, cân nặng & tính BMI
    │   ├── ui/                                      # Các UI primitive & widget dùng chung
    │   │   ├── alert-dialog.tsx & .css              # Hộp thoại xác nhận hành động
    │   │   ├── AnimatedTabs.tsx                     # Bộ tab trượt động (useTabDirection, TabUnderline, TabContentSlider)
    │   │   ├── button.tsx & .css                    # Component nút chuẩn hóa
    │   │   ├── CreateMatchButton.tsx & .css         # Nút nổi nhanh tạo kèo đấu
    │   │   ├── FormError.tsx & .css                 # Hiển thị thông báo lỗi/thành công dưới input
    │   │   ├── PasswordInput.tsx & .css             # Ô nhập mật khẩu có ẩn/hiện
    │   │   ├── PhoneInput.tsx & .css                # Ô nhập SĐT kèm mã vùng +84
    │   │   ├── PricingTable.tsx & .css              # Bảng hiển thị giá theo khung giờ & thứ
    │   │   └── Ribbon1a.tsx, Ribbon1b.tsx, Ribbon2a.tsx, Ribbon2b.tsx, Ribbon3.tsx  # SVG dải ruy băng trang trí
    │   └── venue/                                   # Các tab & modal dùng chung cho chi tiết sân (Player & Owner)
    │       ├── index.ts                             # Barrel export
    │       ├── AddPricingTypeModal.tsx & .css       # Modal thêm/sửa nhóm loại bảng giá
    │       ├── ConfirmModal.tsx & .css              # Modal xác nhận hành động/thông báo đặt lịch
    │       ├── ImagesTab.tsx & .css                 # Tab thư viện ảnh sân
    │       ├── InfoTab.tsx & .css                   # Tab thông tin chung & liên hệ sân
    │       ├── PricingTab.tsx & .css                # Tab bảng giá theo loại sân
    │       ├── ReviewsTab.tsx & .css                # Tab danh sách đánh giá sao
    │       └── TermsTab.tsx & .css                  # Tab quy định & điều khoản đặt sân
    └── pages/                                       # 39 files trang màn hình và route guards
        ├── auth/
        │   ├── AuthGuard.tsx                        # Bảo vệ các route yêu cầu đã đăng nhập
        │   ├── ForgotPasswordPage.tsx               # Trang quên mật khẩu (/forgot-password)
        │   ├── LoginPage.tsx                        # Trang đăng nhập thường & Google (/login)
        │   └── RegisterPage.tsx                     # Trang đăng ký (/register)
        ├── error/
        │   └── NotFoundPage.tsx                     # Trang 404 (*)
        ├── home/
        │   ├── BookingConfirmPage.tsx               # Xác nhận thông tin đặt sân (/UserBooking/confirm)
        │   ├── ExplorePage.tsx                      # Khám phá kèo đấu & cộng đồng (/explore)
        │   ├── HomePage.tsx                         # Trang chủ danh sách sân & yêu thích (/)
        │   ├── MapPage.tsx                          # Bản đồ Google Maps tìm sân theo GPS (/map)
        │   ├── NotificationsPage.tsx                # Danh sách thông báo (/notifications)
        │   ├── PaymentResultPage.tsx                # Hiển thị kết quả callback VNPay (/payment-result)
        │   ├── UserBooking.tsx                      # Màn hình lưới chọn ngày & giờ đặt sân (/UserBooking)
        │   ├── VenueDetailPage.tsx                  # Trang chi tiết sân & đặt/thanh toán trực tiếp (/venue/:id)
        │   └── VenueDetailSheet.tsx                 # Bottom sheet kéo thả 3 nấc xem nhanh sân
        ├── matches/
        │   ├── CreateMatchPage.tsx                  # Tạo kèo đấu mới (/matches/create)
        │   ├── MatchDetailPage.tsx                  # Chi tiết kèo, duyệt/điểm danh người chơi (/matches/:id)
        │   ├── MatchListPage.tsx                    # Sảnh tìm đối, gợi ý AI & QuickMatch (/matches)
        │   └── matches.css
        ├── owner/
        │   ├── BookingServicesPage.tsx              # Duyệt đơn chờ xác nhận (/owner/BookingServices)
        │   ├── BookingsPage.tsx                     # Quản lý toàn bộ đơn đặt sân của Owner (/owner/bookings)
        │   ├── CreateCourtPage.tsx                  # Cấu hình sân con, giá & hồ sơ sân (/owner/venues/:id/courts)
        │   ├── DashboardPage.tsx                    # Trang tổng quan & 8 phím tắt Owner (/owner)
        │   ├── OwnerGuard.tsx                       # Kiểm tra JWT role Owner/Admin (/owner/*)
        │   ├── OwnerLayout.tsx                      # Layout wrapper dùng BottomNavOwner
        │   ├── OwnerOnboardingFlow.tsx              # Wizard 5 bước đăng ký làm Chủ sân (/owner/onboarding)
        │   ├── OwnerSubFeaturePage.tsx              # 6 phân hệ POS, Kho, Doanh thu, Khách hàng, Voucher, Đơn tháng
        │   ├── OwnerVenuesPage.tsx                  # Điều phối vào cụm sân đầu tiên (/owner/venues)
        │   ├── OwnerView.tsx                        # Màn hình giữ chỗ cũ (chưa gắn route)
        │   ├── VenueDetailPage.tsx                  # Chi tiết cụm sân chế độ Owner (/owner/venues/:id)
        │   ├── VenueListCourt.tsx                   # Quản lý sân con & bảo trì (/owner/venues/:id/services)
        │   ├── VenuePricePage.tsx                   # Thiết lập bảng giá theo khung giờ (/owner/venues/:id/edit)
        │   └── owner.css
        ├── profile/
        │   ├── AccountPage.tsx                      # Trang tài khoản khi chưa đăng nhập (/account)
        │   ├── ChangePasswordPage.tsx               # Đổi mật khẩu (/settings/change-password)
        │   ├── MePage.tsx                           # Trang cá nhân sau đăng nhập (/me)
        │   ├── MemberPage.tsx                       # Hạng thành viên (/member)
        │   ├── MyBookingsPage.tsx                   # Lịch sử đặt sân của User (/reservedBooking)
        │   ├── SettingsPage.tsx                     # Cài đặt, đổi ngôn ngữ, đăng xuất (/settings)
        │   ├── UserProfile.tsx                      # Chỉnh sửa hồ sơ, thể chất & chuyển chế độ Owner (/UserProfile)
        │   └── profile.css
        └── teams/
            ├── TeamDetailPage.tsx                   # Chi tiết đội nhóm, duyệt thành viên (/teams/:id)
            └── TeamListPage.tsx                     # Danh sách & tạo đội nhóm (/teams)
```

---

### 2.4. Cây thư mục Frontend Admin (`Frontend/admin/`)

*(Ứng dụng Next.js xây dựng trên bộ template `next-shadcn-admin-dashboard`. Dưới đây là toàn bộ cây thư mục cấu trúc, trong đó tách rõ các nhánh **Nghiệp vụ SportConnect** và **Template UI / Demo**.)*

```text
Frontend/admin/
├── .env.local                                       # Biến môi trường Next.js (NEXT_PUBLIC_API_URL)
├── .husky/                                          # Git hooks (pre-commit chạy biome check)
├── biome.json                                       # Cấu hình linter & formatter Biome
├── components.json                                  # Cấu hình shadcn/ui
├── next.config.mjs                                  # Cấu hình Next.js 16
├── package.json                                     # Dependencies (Next 16, React 19, shadcn/ui, TanStack Table 8, Zod 4, Axios)
├── postcss.config.mjs                               # PostCSS cho Tailwind CSS v4
├── tsconfig.json & tsconfig.scripts.json
├── public/                                          # Tài nguyên tĩnh (icon/, images/)
└── src/
    ├── config/
    │   └── app-config.ts                            # Tên app ("SportConnect Admin"), copyright & meta
    ├── lib/
    │   ├── api-client.ts                            # Axios client nối Backend :5001, gắn adminToken & auto refresh token
    │   ├── cookie.client.ts                         # Đọc/ghi cookie phía client (lưu trạng thái sidebar/theme)
    │   ├── local-storage.client.ts                  # Wrapper an toàn đọc/ghi localStorage
    │   ├── utils.ts                                 # Hàm tiện ích cn() gộp class Tailwind
    │   ├── fonts/registry.ts                        # Đăng ký font Google/Geist
    │   └── preferences/                             # Cấu hình layout, theme preset, lưu preferences
    ├── navigation/
    │   └── sidebar/sidebar-items.ts                 # Menu điều hướng sidebar thực tế của Admin SportConnect
    ├── stores/preferences/                          # Zustand store quản lý theme/layout (preferences-store.ts, preferences-provider.tsx)
    ├── styles/                                      # CSS theme presets (brutalist.css, soft-pop.css, tangerine.css) & flag-icons
    ├── scripts/                                     # Script theme-boot.tsx & generate-theme-presets.ts
    ├── server/server-actions.ts                     # Server actions đọc/ghi cookie preferences
    ├── hooks/use-mobile.ts                          # Hook kiểm tra viewport mobile
    ├── data/users.ts                                # Dữ liệu user mẫu cho AccountSwitcher ở header
    ├── components/
    │   ├── date-range-picker.tsx                    # Bộ chọn khoảng ngày dùng chung
    │   ├── simple-icon.tsx                          # Render icon từ thư viện simple-icons
    │   └── ui/                                      # 54 primitives shadcn/ui (button, dialog, table, badge, input, select, sidebar...)
    └── app/
        ├── layout.tsx                               # RootLayout (ThemeBoot, PreferencesStoreProvider, Tooltip, Sonner Toaster)
        ├── globals.css                              # CSS gốc + Tailwind v4
        ├── error.tsx, not-found.tsx, favicon.ico
        ├── (external)/page.tsx                      # Trang gốc chuyển hướng
        └── (main)/
            ├── unauthorized/page.tsx                # Trang thông báo không đủ quyền
            ├── auth/                                # [Nghiệp vụ Đăng nhập Admin]
            │   ├── _components/
            │   │   ├── login-form.tsx               # Form đăng nhập Admin (username, password, adminKey -> POST /api/auth/admin-login)
            │   │   ├── register-form.tsx            # Form đăng ký mẫu của template
            │   │   └── social-auth/google-button.tsx
            │   ├── v1/login/page.tsx & register/page.tsx
            │   └── v2/login/page.tsx & layout.tsx & register/page.tsx
            ├── mail/                                # Giao diện Mail mẫu từ template
            └── dashboard/
                ├── layout.tsx                       # Dashboard Shell (SidebarProvider, AppSidebar, Header, Breadcrumb)
                ├── page.tsx                         # Route /dashboard (trống)
                ├── _components/sidebar/             # AppSidebar, NavMain, NavUser, AccountSwitcher, ThemeSwitcher, SearchDialog...
                │
                │   # --- CÁC MODULE NGHIỆP VỤ CHÍNH CỦA SPORTCONNECT ADMIN ---
                ├── users/                           # [Quản lý Người dùng] (/dashboard/users)
                │   ├── page.tsx
                │   └── _components/
                │       ├── users.tsx                # Gọi GET /api/admin/users, /roles; cập nhật role & khóa/mở khóa user
                │       ├── users-columns.tsx        # Định nghĩa cột bảng TanStack Table
                │       ├── users-table.tsx          # Component render bảng + bộ lọc + phân trang
                │       └── data.tsx                 # Dữ liệu mock cũ của template (chưa dùng)
                ├── owner-requests/                  # [Duyệt hồ sơ Chủ sân] (/dashboard/owner-requests)
                │   ├── page.tsx
                │   └── _components/
                │       ├── owner-requests.tsx       # Gọi GET/POST /api/admin/owner-requests (xem chi tiết, duyệt, từ chối kèm lý do)
                │       ├── requests-columns.tsx     # Cột bảng hồ sơ đăng ký Owner
                │       ├── requests-table.tsx       # Bảng lọc trạng thái Pending/Verified/Rejected
                │       └── types.ts                 # Kiểu dữ liệu OwnerRequestItem, OwnerRequestDetail
                ├── sport-categories/                # [Quản lý Môn thể thao] (/dashboard/sport-categories)
                │   ├── page.tsx
                │   └── _components/
                │       ├── categories.tsx           # CRUD qua /api/SportCategories (màu sắc, icon, trạng thái)
                │       ├── categories-columns.tsx   # Cột bảng danh mục môn thể thao
                │       └── categories-table.tsx     # Bảng tìm kiếm & phân trang danh mục
                ├── venues/                          # [Xem Cơ sở Sân hoạt động] (/dashboard/venues)
                │   ├── page.tsx
                │   └── _components/venues.tsx       # Card grid danh sách sân (GET /api/public/venues) & Dialog chi tiết sân/giá/QR
                ├── roles/                           # [Quản lý Vai trò - hiện dùng Mock Data template] (/dashboard/roles)
                │   ├── page.tsx
                │   └── _components/
                │       ├── roles.tsx
                │       └── roles-table/ (columns.tsx, data.ts, table.tsx)
                │
                │   # --- CÁC TRANG DEMO MẪU CỦA TEMPLATE SHADCN DASHBOARD (chưa nối API nghiệp vụ) ---
                ├── default/, analytics/, crm/, ecommerce/, finance/, logistics/, academy/, productivity/, mail/, coming-soon/, [...not-found]/
                └── (legacy)/ (analytics-v1, crm-v1, default-v1, finance-v1)
```

---

## 3. Quy ước đặt tên (Naming Conventions)

Dự án tuân thủ nhất quán quy ước đặt tên theo từng ngôn ngữ và tầng kiến trúc:

| Phạm vi | Quy ước | Ví dụ trong dự án | Ý nghĩa |
| :--- | :--- | :--- | :--- |
| **C# Namespace & Project** | `SportConnect.<Layer>` | `SportConnect.Core`, `SportConnect.Application` | Phân tách rõ ranh giới phụ thuộc trong Clean Architecture |
| **C# Interfaces** | Tiền tố `I` + `PascalCase` | `IBookingService`, `IUnitOfWork`, `IGenericRepository<T>` | Định nghĩa hợp đồng (contract) phục vụ Dependency Injection |
| **C# Controllers** | `<Domain>Controller.cs` | `BookingController.cs`, `PaymentController.cs` | Nhận HTTP request và định tuyến theo `api/<domain>` |
| **C# Services** | `<Domain>Service.cs` | `BookingService.cs`, `VnPayService.cs` | Chứa xử lý nghiệp vụ hoặc tích hợp hạ tầng |
| **C# DTOs** | `<Action/Domain>Dto.cs` | `CreateBookingDto`, `PublicVenueDetailDto` | Đối tượng truyền dữ liệu giữa Client và API, tách biệt khỏi Entity DB |
| **Database Tables** | `PascalCase` số nhiều | `Users`, `Bookings`, `PriceRules`, `Match_Players` | Bảng lưu trữ trên SQL Server |
| **Database Columns** | `snake_case` chữ thường | `booker_id`, `start_time`, `total_price`, `order_number` | Ánh xạ qua Fluent API `.HasColumnName("...")` trong `MyDbContext` |
| **React Pages & Components** | `PascalCase.tsx` | `UserBooking.tsx`, `BookingGrid.tsx`, `BookingCard.tsx` | Mỗi file đại diện cho 1 React Component; file `.css` đi kèm trùng tên |
| **React Services & Utils** | `camelCase.ts` | `bookingService.ts`, `axiosClient.ts`, `validation.ts` | Các module hàm/object thuần túy không chứa JSX |
| **React Query Hooks** | `use<Domain>Queries.ts` / `use<Domain>Mutations.ts` | `useVenueAvailability`, `useCreateBooking` | Tách biệt hook đọc (`Queries`) và ghi (`Mutations`) |
| **Next.js App Router** | `kebab-case/` + `page.tsx` | `owner-requests/page.tsx`, `sport-categories/page.tsx` | Quy ước chuẩn của Next.js để tạo URL thân thiện |
| **Next.js Private Folders** | Tiền tố `_` (`_components`) | `users/_components/users.tsx` | Đánh dấu thư mục component nội bộ của route, Next.js không biến thành URL |

---

## 4. Giải thích chi tiết mã nguồn Backend

### 4.1. `SportConnect.Core` (Domain Layer)

Layer lõi chứa các khái niệm nghiệp vụ thuần túy, không tham chiếu bất kỳ thư viện database hay web framework nào.

#### `Constants/` & `Exceptions/`
- **`AppRoles.cs`**: Định nghĩa 4 hằng số vai trò chuẩn trong hệ thống: `Default` (người chơi mặc định), `Staff` (nhân viên sân), `Owner` (chủ sân), `Admin` (quản trị viên).
- **`AppException.cs`**: Lớp ngoại lệ cơ sở kế thừa `Exception`, mang theo `HttpStatusCode StatusCode` (mặc định `400 BadRequest`) để `GlobalExceptionMiddleware` bắt và trả về HTTP status tương ứng.
- **`BadRequestException.cs`**: Ngoại lệ chuyên dụng trả HTTP `400` khi dữ liệu đầu vào hoặc trạng thái nghiệp vụ không hợp lệ.
- **`NotFoundException.cs`**: Ngoại lệ chuyên dụng trả HTTP `404` khi bản ghi không tồn tại.

#### `Entities/` (19 thực thể + 1 lớp hằng số quyền)
1. **`User.cs`**: Thực thể người dùng trung tâm. Lưu thông tin định danh (`Username`, `Email`, `PasswordHash`, `GoogleId`), hồ sơ cơ bản (`FullName`, `Phone`, `AvatarUrl`), uy tín (`TrustScore` mặc định `100.0`, `NoShowCount`), token duy trì phiên (`RefreshToken`, `RefreshTokenExpiry`), chỉ số thể chất (`Height`, `Weight`, `SpecialNotes`) và thông tin cá nhân hóa gợi ý (`FavPosition`, `SportsLevel`, `Goals`, `Frequency`, `PreferredSports`, `PreferredLocations`).
2. **`Role.cs` & `User_Role.cs` (`UserRole`)**: Quản lý RBAC (Role-Based Access Control) quan hệ nhiều-nhiều giữa `User` và `Role`.
3. **`OwnerProfile.cs`**: Theo dõi quy trình người dùng nâng cấp lên Chủ sân qua `OnboardingStatus` (`NotStarted` → `InProgress` → `Completed`), `VerificationStatus` (`None` → `Pending` → `Verified`/`Rejected`), `CurrentStep`, chuỗi JSON `DraftData` và `RejectReason`.
4. **`Venue.cs`**: Đại diện cho cụm sân thể thao do `OwnerId` quản lý. Lưu tên, địa chỉ, `ContactPhone`, `ContactPhone2`, `BankQrUrl`, giờ mở/đóng cửa (`OperatingStartHour`, `OperatingEndHour`), danh sách môn hỗ trợ (`List<string> SportTypes`), quy mô (`VenueScale`), trạng thái (`PENDING_APPROVAL`, `ACTIVE`, `INACTIVE`), và thống kê đánh giá (`AverageRating`, `ReviewCount`).
5. **`VenueImage.cs`**: Lưu URL hình ảnh gắn với `Venue` theo `ImageType` (`Avatar`, `Cover`, `Gallery`, `Logo`).
6. **`Court.cs`**: Đại diện cho từng sân con vật lý (VD: Sân 1, Sân VIP) thuộc một `Venue`, có `SportType` và `Status` (`AVAILABLE`, `MAINTENANCE`).
7. **`Price.cs` (`PriceRule`)**: Quy tắc tính giá thuê sân theo giờ cho một `Venue`: theo thứ (`DayOfWeek`: `0` CN..`6` T7, hoặc `null` cho mọi ngày), khung giờ (`StartHour`–`EndHour`), đơn giá theo giờ (`Price`), `SportType` và mô tả (`Description`).
8. **`Booking.cs`**: Đại diện cho đơn đặt sân của `BookerId` trên một `CourtId` trong khoảng `[StartTime, EndTime]`, lưu `TotalPrice`, `ReceiptUrl` (lưu mã giao dịch VNPay khi thanh toán), `Status` (`HOLDING`, `PENDING`, `CONFIRMED`, `CANCELLED`), và `OrderNumber` (số thứ tự đơn tự tăng trong SQL Server).
9. **`Match.cs` & `MatchPlayer.cs`**: Quản lý kèo đấu giao lưu. `Match` có thể gắn với 1 `BookingId` (0..1) hoặc tự tạo bên ngoài qua các trường `CustomVenueName`, `CustomCourtName`, `CustomStartTime`, `CustomEndTime`; hỗ trợ cấu hình chi tiết tỉnh/quận, `CourtCount`, `GenderPreference`, mức phí/trình độ riêng cho Nam và Nữ (`MaleFee`, `FemaleFee`, `FeeVariance`, `MaleSkillLevels`, `FemaleSkillLevels`). `MatchPlayer` lưu danh sách người chơi tham gia với trạng thái `PENDING`, `APPROVED`, `REJECTED`, `ATTENDED`, `NO_SHOW`.
10. **`Team.cs` & `TeamMember.cs`**: Quản lý đội/câu lạc bộ thể thao (`Name`, `SportType`, `SkillLevel`, `Location`, `Status`) và thành viên (`Role`: `CAPTAIN`/`MEMBER`, `Status`: `PENDING`/`APPROVED`/`REJECTED`).
11. **`Review.cs`**: Lưu đánh giá (`Rating` 1-5 sao, `Comment`) gắn chặt với một `BookingId` duy nhất (1-1), đảm bảo chỉ người đã đặt và xác nhận sân mới được đánh giá.
12. **`FavoriteVenue.cs`**: Bảng nối lưu danh sách cụm sân yêu thích của từng người dùng.
13. **`Notification.cs`**: Lưu thông báo gửi tới `UserId` kèm cờ `IsRead`.
14. **`SportCategory.cs`**: Danh mục môn thể thao toàn hệ thống (`Id` int, `Name`, `Color`, `Icon`, `Status`).
15. **`Staff.cs` (`StaffVenuePermission`) & `Staff_Code.cs` (`StaffPermissionCode`)**: Lưu và định nghĩa các mã quyền chi tiết cho nhân viên tại một cụm sân (`CONFIRM_BOOKING`, `CANCEL_BOOKING`, `VIEW_BOOKING`, `UPDATE_COURT_STATUS`, `VIEW_REVENUE`, `CHECKIN_PLAYER`, `VIEW_MATCH`).
16. **`Activity.cs` (`ActivityLog`)**: Lưu audit log hành động, vai trò thực hiện, đối tượng tác động, giá trị cũ/mới (JSON), IP và User-Agent.

---

### 4.2. `SportConnect.Application` (Application Layer)

Chứa các hợp đồng giao tiếp (`Interfaces/`), đối tượng trao đổi dữ liệu (`DTOs/`) và các lớp thực thi nghiệp vụ (`Services/`).

#### `Interfaces/`
- **Truy cập dữ liệu**: `IGenericRepository<T>` (CRUD cơ bản + `FindAsync`), `IUnitOfWork` (truy xuất repository động, `CompleteAsync()`, quản lý `BeginTransactionAsync`/`CommitTransactionAsync`/`RollbackTransactionAsync`), `IAdminRepository` (truy vấn chuyên sâu cho trang quản trị).
- **Hợp đồng nghiệp vụ**: `IAuthService`, `IAdminService`, `IBookingService`, `IEmailService`, `IFavoriteVenueService`, `IMatchService`, `INotificationService`, `INotificationPublisher` (tách rời SignalR khỏi tầng Application), `IOwnerOnboardingService`, `IOwnerVenueService`, `IPublicVenueService`, `IReviewService`, `ISportCategoryService`, `ITeamService`, `IUserService`, `IVnPayService`.

#### `Services/`
1. **`AuthService.cs`**:
   - Đăng nhập thường (`LoginAsync`): tìm theo `Username` hoặc `Email`, kiểm tra `Status` tài khoản, xác minh mật khẩu bằng `BCrypt.Net-Next`, phát sinh JWT Access Token (HMAC-SHA256) chứa claim `NameIdentifier`, `Name`, `Email`, `Role` và `RefreshToken` ngẫu nhiên (lưu DB với hạn 7 ngày).
   - Đăng nhập Admin (`AdminLoginAsync`): kiểm tra tài khoản có vai trò `Admin`.
   - Đăng ký (`RegisterAsync`): kiểm tra trùng `Username`, `Email`, `Phone`, gán avatar ngẫu nhiên (`/icon/...`), băm mật khẩu BCrypt, gán vai trò `Default`.
   - Đăng nhập Google (`GoogleLoginAsync`): xác thực token với Google userinfo API, tự động liên kết `GoogleId` hoặc tạo tài khoản mới chưa có mật khẩu.
   - Đổi/Quên mật khẩu (`ChangePasswordAsync`, `ForgotPasswordAsync`): tạo mật khẩu ngẫu nhiên 8 ký tự, gửi qua `IEmailService` (hoặc in console nếu quên qua SĐT).
   - Làm mới token (`RefreshTokenAsync` cấp lại token với role mới nhất từ DB; `RefreshAsync` xoay vòng cặp `AccessToken` + `RefreshToken`).
2. **`BookingService.cs`**:
   - `GetAvailabilityAsync`: chia khung giờ hoạt động của `Venue` thành các block **30 phút**, kiểm tra giao cắt với các `Booking` có `Status != "CANCELLED"`, đồng thời gọi `CalculatePriceForBlock` để tính giá từng slot (ưu tiên quy tắc có `DayOfWeek` khớp và khoảng giờ hẹp hơn ghi đè khoảng giờ rộng hơn).
   - `CreateBookingAsync`: xác thực sân tồn tại, thời gian hợp lệ (không đặt trong quá khứ), kiểm tra chống trùng lịch (overlap), tính tổng tiền cộng dồn theo từng block 30 phút, lưu `Booking` mới với `Status = "PENDING"`.
   - `GetMyBookingsAsync` & `GetOwnerBookingsAsync`: truy vấn lịch sử đặt sân có tối ưu batch loading (`Court`, `Venue`, `User`, `Match`) để tránh lỗi N+1 query và gắn cờ `HasMatch`.
   - `UpdateBookingStatusAsync`: xác minh chủ sở hữu cụm sân rồi cập nhật trạng thái đơn.
   - `GetOwnerDashboardStatsAsync`: tính số lượt đặt hôm nay, doanh thu tuần của đơn `CONFIRMED` và số đánh giá mới trong tuần.
3. **`MatchService.cs`**:
   - Quản lý toàn bộ vòng đời kèo đấu: tạo kèo từ `BookingId` (chống tạo trùng) hoặc tạo kèo tự do; gửi yêu cầu tham gia (`JoinMatchAsync`); duyệt/từ chối (`ApproveJoinRequestAsync` tự động đổi trạng thái kèo thành `FULL` khi đủ `MaxPlayers`); rời kèo (mở lại `OPEN` nếu đang `FULL`); hủy kèo; điểm danh (`ATTENDED` / `NO_SHOW`); thêm khách ngoài hệ thống (`AddExternalPlayerAsync` tạo user giả `@sportconnect.guest`); tự động gửi thông báo qua `INotificationService`.
4. **`UserService.cs`**:
   - Xem/cập nhật hồ sơ và các trường cá nhân hóa.
   - **Hệ thống gợi ý (Recommendation Engine)** tính điểm trên thang **100**:
     - Gợi ý kèo đấu (`GetMatchRecommendationsAsync`): cộng điểm dựa trên Môn thể thao (40đ), Trình độ (30đ), Địa điểm (20đ), Điểm uy tín Host (10đ), trả về Top 10 kèo `OPEN` kèm danh sách lý do (`MatchReasons`).
     - Gợi ý đội nhóm (`GetTeamRecommendationsAsync`): cộng điểm theo Môn thể thao (45đ), Trình độ (30đ), Khu vực (25đ).
     - Ghép kèo nhanh (`QuickMatchAsync`): tìm kèo phù hợp nhất theo tiêu chí lọc và độ trống chỗ.
5. **`OwnerOnboardingService.cs`**:
   - Lưu từng bước nháp đăng ký chủ sân (`SaveDraftAsync`).
   - Khi nộp hồ sơ (`SubmitAsync`): mở transaction (`BeginTransactionAsync`), cập nhật `OnboardingStatus = "Completed"`, `VerificationStatus = "Pending"`, `CurrentStep = 7`, phân tích JSON `draftData` để tạo bản ghi `Venue` ở trạng thái `PENDING_APPROVAL` kèm 2 ảnh mặc định (`Avatar` và `Cover`).
6. **`OwnerVenueService.cs`**:
   - Các thao tác CRUD của chủ sân (luôn đối chiếu `venue.OwnerId == ownerId`): cập nhật thông tin cụm sân, thêm/xóa ảnh, quản lý sân con `Court` (kiểm tra `SportType` hợp lệ theo `Venue.SportTypes`), thay thế toàn bộ `PriceRules`.
7. **`PublicVenueService.cs`**:
   - Truy vấn danh sách sân `ACTIVE` (lọc theo tên/địa chỉ), nạp batch `PriceRules` và `VenueImages` để tính giá thấp nhất (`MinPrice`), lấy ảnh `Avatar`/`Cover` và danh sách sân con `AVAILABLE`.
8. **`ReviewService.cs`**:
   - Chỉ cho phép đánh giá (1–5 sao) khi `Booking` thuộc về người dùng, có `Status == "CONFIRMED"`, và chưa từng đánh giá trước đó; sau khi lưu `Review`, tự động tính lại `ReviewCount` và `AverageRating` (làm tròn 1 chữ số) cho `Venue`.
9. **`TeamService.cs`**:
   - Quản lý đội nhóm: tạo đội (tự gán người tạo làm `CAPTAIN` - `APPROVED`), xin gia nhập (cho phép xin lại nếu trước đó bị `REJECTED`), rời đội, đội trưởng duyệt/từ chối thành viên.
10. **`SportCategoryService.cs`**: CRUD danh mục môn thể thao thông qua `IUnitOfWork`.
11. **`AdminService.cs`**: Ủy quyền thao tác quản trị cho `IAdminRepository`, kiểm tra điều kiện đầu vào và ném `BadRequestException`/`NotFoundException`.
12. **`EmailService.cs`**: Gửi email SMTP theo cấu hình `EmailSettings`, tự động chuyển sang chế độ mock log console nếu chưa cấu hình SMTP.

---

### 4.3. `SportConnect.Infrastructure` (Infrastructure Layer)

Chịu trách nhiệm kết nối cơ sở dữ liệu SQL Server, triển khai các Repository và tích hợp dịch vụ hạ tầng/bên thứ ba.

- **`Persistence/Context/MyDbContext.cs`**: Ánh xạ 19 entity sang SQL Server bằng Fluent API:
  - Quy ước tên cột `snake_case`, giá trị mặc định (`GETDATE()`, `TrustScore = 100.0`, `Status = "ACTIVE"`...).
  - Cấu hình `ValueConverter` + `ValueComparer` để serialize/deserialize `Venue.SportTypes` (`List<string>`) sang chuỗi JSON trong SQL Server.
  - Cấu hình khóa chính kép cho các bảng nối (`UserRole`, `MatchPlayer`, `StaffVenuePermission`, `FavoriteVenue`, `TeamMember`).
  - Cấu hình `Booking.OrderNumber` tự sinh khi insert (`ValueGeneratedOnAdd`) và không bị ghi đè khi update (`PropertySaveBehavior.Ignore`).
  - Seed sẵn 7 môn thể thao mặc định (`Cầu lông`, `Pickleball`, `Bóng đá`, `Quần vợt`, `Golf`, `Bóng chuyền`, `Bóng rổ`).
- **`Persistence/Repositories/GenericRepository.cs` & `UnitOfWork.cs`**:
  - `GenericRepository<T>` bọc các thao tác trên `DbSet<T>`.
  - `UnitOfWork` sử dụng `Hashtable` để cache các `GenericRepository<T>` theo tên entity trên cùng một vòng đời `MyDbContext`, đảm bảo `CompleteAsync()` (`SaveChangesAsync`) lưu đồng bộ tất cả thay đổi trong một transaction.
- **`Persistence/Repositories/AdminRepository.cs`**:
  - Chứa các truy vấn phức tạp dành riêng cho Admin: phân trang tìm kiếm user kèm role; lấy danh sách hồ sơ Owner có `OnboardingStatus == "Completed"`; `ApproveOwnerAsync` (đổi `VerificationStatus = "Verified"`, thêm role `Owner`, kích hoạt `Venue` sang `ACTIVE`, bổ sung ảnh mặc định nếu thiếu); `RejectOwnerAsync` (lưu `RejectReason`); `ToggleUserStatusAsync`; `UpdateUserRolesAsync` (luôn giữ lại role `Default`).
- **`Services/VnPayLibrary.cs` & `VnPayService.cs`**:
  - `VnPayLibrary` sắp xếp tham số theo chuẩn `VnPayCompare` (Ordinal `en-US`), mã hóa query URL và tính chữ ký **HMAC-SHA512** (`vnp_SecureHash`).
  - `VnPayService` đọc cấu hình `VnPaySettings` (`TmnCode`, `HashSecret`, `BaseUrl`, `ReturnUrl`), nhân số tiền `Booking.TotalPrice * 100` (chuẩn đơn vị tiền tệ VNPay), gán `vnp_TxnRef = booking.Id`, tạo link thanh toán và xác thực chữ ký + mã `vnp_ResponseCode == "00"` khi callback về.
- **`Services/NotificationService.cs`**: Lưu thông báo vào bảng `Notifications`, sau đó gọi `INotificationPublisher.SendNotificationToUserAsync(...)` để đẩy real-time qua SignalR.
- **`Services/FavoriteVenueService.cs`**: Truy vấn, kiểm tra và bật/tắt sân yêu thích của user trong bảng `FavoriteVenues`.
- **`Services/ActivityLogService.cs` & `StaffPermissionService.cs`**: Ghi log thao tác từ `HttpContext` (IP, User-Agent) và kiểm tra quyền nhân viên theo từng sân.

---

### 4.4. `SportConnect.API` (Presentation / Web API Layer)

- **`Program.cs`**:
  - Tự động đọc biến môi trường từ `.env` (ở thư mục hiện tại hoặc thư mục cha).
  - Đăng ký toàn bộ DbContext, Repositories, Services, `SignalRNotificationPublisher` (Singleton), SignalR, Swagger với Bearer JWT, JWT Bearer Authentication (hỗ trợ trích `access_token` từ query string cho route `/hubs` của SignalR), và CORS cho `localhost:5173`, `localhost:3000`, `https://sportconnect.vercel.app`.
  - Thiết lập Middleware pipeline theo đúng thứ tự: `GlobalExceptionMiddleware` → Swagger (Dev) → CORS → HTTPS Redirection (Prod) → `Authentication` → `Authorization` → `MapControllers()` → `MapHub<NotificationHub>("/hubs/notification")`.
  - Gọi `AdminSeeder.SeedAsync` khi khởi động để tạo role/tài khoản `Admin` mặc định và đồng bộ đường dẫn avatar `/icon/...`.
- **`Middleware/GlobalExceptionMiddleware.cs`**:
  - Bắt tập trung mọi ngoại lệ chưa xử lý trong API: `AppException` (dùng `StatusCode` riêng), `UnauthorizedAccessException` (401), `KeyNotFoundException` (404), `Exception` (500). Hỗ trợ bản địa hóa thông báo lỗi Việt/Anh dựa theo header `Accept-Language` và trả về JSON `{ isSuccess: false, message }`.
- **`Hubs/NotificationHub.cs` & `Services/SignalRNotificationPublisher.cs`**:
  - `NotificationHub` gắn `[Authorize]`, quản lý kết nối WebSocket theo `UserIdentifier`; `SignalRNotificationPublisher` dùng `IHubContext<NotificationHub>` bắn sự kiện `"ReceiveNotification"` tới đúng `userId`.
- **`Controllers/` (14 Controllers)**:
  - `AuthController` (`api/auth`): login, admin-login (kiểm tra `AdminSettings:SecretKey`), register, google-login, me, refresh-token, refresh, change-password, forgot-password.
  - `AdminController` (`api/admin`, `[Authorize(Roles = "Admin")]`): quản lý users, roles, toggle-status, xem/duyệt/từ chối owner-requests.
  - `OwnerOnboardingController` (`api/owneronboarding`, `[Authorize]`): lấy trạng thái, lưu draft, gửi duyệt hồ sơ chủ sân.
  - `OwnerVenueController` (`api/owner/venues`, `[Authorize(Roles = "Owner")]`): quản lý cụm sân, ảnh, sân con và bảng giá.
  - `PublicVenueController` (`api/public/venues`): xem danh sách/chi tiết sân công khai và endpoint `seed-demo` tạo nhanh dữ liệu thử nghiệm.
  - `BookingController` (`api/bookings`): xem giờ trống (Public), tạo booking/xem lịch đặt (User), xem danh sách đơn/cập nhật trạng thái/thống kê dashboard (Owner).
  - `PaymentController` (`api/payment`): tạo link thanh toán VNPay (`GET vnpay/{bookingId}`) và nhận callback xác nhận đơn (`GET vnpay-callback`).
  - `MatchController` (`api/matches`): xem danh sách/chi tiết kèo, tạo kèo, tham gia, duyệt/từ chối, rời kèo, hủy kèo, điểm danh, thêm khách ngoài.
  - `TeamController` (`api/teams`): xem, tạo, sửa, xóa đội, tham gia/rời/duyệt thành viên.
  - `UserController` (`api/users`): xem/sửa hồ sơ cá nhân, gợi ý kèo/đội và tìm trận nhanh (`quick-match`).
  - `ReviewController` (`api/reviews`): xem đánh giá sân & tạo đánh giá mới.
  - `FavoriteVenuesController` (`api/favoritevenues`): xem, kiểm tra, bật/tắt sân yêu thích.
  - `NotificationsController` (`api/notifications`): xem thông báo, đếm chưa đọc, đánh dấu đã đọc.
  - `SportCategoriesController` (`api/sportcategories`): lấy danh mục (Public) và CRUD danh mục (Admin).

---

## 5. Giải thích chi tiết mã nguồn Frontend User (`Frontend/user`)

### 5.1. Cấu hình, Entry point & API Client

- **`vite.config.ts`**: Cấu hình alias `@` trỏ về `./src`, chạy dev server tại port `5173`, và thiết lập **reverse proxy** cho `/api` và `/hubs` (kèm `ws: true`) chuyển tiếp về `http://localhost:5001` để tránh CORS khi phát triển local.
- **`src/main.tsx`**: Khởi tạo cây Provider toàn cục: `QueryClientProvider` (cấu hình `staleTime = 5 phút`, tắt `refetchOnWindowFocus`), `MantineProvider`, `ToastProvider`, `GoogleOAuthProvider` (đọc `VITE_GOOGLE_CLIENT_ID`), `Preloader`, `App`. Đồng thời gọi `queryClient.prefetchQuery` tải trước `sportCategories` ngay khi app khởi chạy.
- **`src/App.tsx`**: Định nghĩa hệ thống routing bằng `react-router-dom v7` với **Code Splitting** (`React.lazy` + `Suspense`), hiệu ứng trượt trang theo hướng tab (`PageTransition` + `AnimatePresence`), lớp bảo vệ `AuthGuard` & `OwnerGuard`, hiển thị có điều kiện `BottomNavigation` và `CreateMatchButton` tại các tab chính, gắn `GlobalNotification` (SignalR) và kích hoạt `Preloader` (2450ms) mỗi khi người dùng chuyển đổi giữa chế độ Người chơi và Chủ sân (`/owner`).
- **`src/i18n.ts` & `src/assets/locales/{vi,en}.json`**: Tích hợp `i18next` tự động nhận diện ngôn ngữ qua `localStorage` và trình duyệt, mặc định tiếng Việt (`vi`).
- **`src/api/axiosClient.ts`**:
  - Tạo Axios instance với `baseURL: '/api'`.
  - **Request Interceptor**: Đính kèm `Authorization: Bearer <token>` từ `localStorage`.
  - **Response Interceptor**: Tự động bóc `response.data`; nếu gặp `401` hoặc `403` (trừ đường dẫn `/auth/refresh`, `/auth/login` và chưa từng retry), tự gọi `refreshAccessToken()`, cập nhật token mới và gửi lại request ban đầu; nếu thất bại thì chuyển về `/login`.

---

### 5.2. Định nghĩa kiểu & Tiện ích (`types/`, `utils/`, `context/`)

- **`src/types/index.ts`**: Khai báo các interface dùng chung `ApiResponse<T>`, `TokenResponse`, `UserResponseDto`, `UserProfileDbDto`.
- **`src/context/ToastContext.tsx`**: Cung cấp hook `useToast()` (`toast.success`, `toast.error`, `toast.warning`, `toast.info`) với hàng đợi thông báo tự động ẩn.
- **`src/utils/auth.ts`**:
  - `refreshAccessToken()`: dùng biến lock `refreshPromise` đảm bảo nhiều request lỗi 401 cùng lúc chỉ gọi `POST /api/auth/refresh` **duy nhất 1 lần**.
  - `ensureValidToken()`: giải mã JWT kiểm tra `exp`; nếu sắp hết hạn thì chủ động refresh trước.
  - `getCurrentUserId()`: trích xuất `sub` hoặc claim `nameidentifier` từ JWT.
- **`src/utils/sport.ts`**: Danh sách `FALLBACK_SPORTS`, các hàm tra cứu icon/màu sắc từ danh mục API và chuyển đổi màu `hexToRgba`.
- **`src/utils/time.ts`**: Chuẩn hóa giờ hoạt động (`formatOperatingHour`, `mapDefaultHoursToOperating`) và định dạng giờ kèo đấu (`formatMatchTime`).
- **`src/utils/match.ts`**: `getDisplayCourtName` chuẩn hóa hiển thị số sân của kèo đấu.
- **`src/utils/validation.ts`**: Kiểm tra hợp lệ `email`, SĐT Việt Nam, độ dài mật khẩu (>= 6) và họ tên (>= 2).

---

### 5.3. Tầng giao tiếp API (`services/`) & React Query (`hooks/`)

Ứng dụng áp dụng mô hình phân tầng chuẩn: **Component/Page → Custom Hook (React Query) → Service (Axios) → Backend API**.

- **Tầng `services/` (7 file)**:
  - `authService.ts`: `login`, `register`, `googleLogin`, `forgotPassword`, `changePassword`.
  - `publicService.ts`: `getVenues`, `getVenueDetail`, `getSportCategories`.
  - `bookingService.ts`: `getAvailability`, `createBooking`, `getMyBookings`, `getOwnerBookings`, `updateOwnerBookingStatus`, `getOwnerStats`, `getPaymentUrl`.
  - `matchService.ts`: `getAllMatches`, `getMatchDetail`, `createMatch`, `joinMatch`, `approveJoinRequest`, `rejectJoinRequest`, `leaveMatch`, `cancelMatch`, `updateAttendance`, `addExternalPlayer`.
  - `ownerService.ts`: onboarding (`getOnboardingStatus`, `saveDraft`, `submitOnboarding`), quản lý sân (`getMyVenues`, `getVenueDetail`, `updateVenue`, `addVenueImage`, `deleteVenueImage`), sân con (`getCourts`, `addCourt`, `updateCourt`, `deleteCourt`), giá (`getPriceRules`, `upsertPriceRules`).
  - `reviewService.ts`: `getVenueReviews`, `createReview`.
  - `notificationService.ts`: `getMyNotifications`, `getUnreadCount`, `markAsRead`, `markAllAsRead`.
- **Tầng `hooks/`**:
  - `queryKeys.ts`: Tập trung hóa key cache cho Admin và Owner onboarding.
  - `useSignalR.ts`: Khởi tạo `HubConnectionBuilder` tới `/hubs/notification` kèm `accessTokenFactory` và `withAutomaticReconnect()`.
  - `queries/` (6 file): Bọc `useQuery` cho từng domain (VD: `useVenueAvailability` tự động refetch mỗi 30 giây; `useUnreadNotificationsCount` refetch mỗi 60 giây; `useSportCategories` cache 1 giờ).
  - `mutations/` (6 file): Bọc `useMutation` và tự động gọi `queryClient.invalidateQueries` khi thành công để đồng bộ UI tức thì (VD: `useCreateBooking` làm mới `['venueAvailability']` và `['myBookings']`; `useCreateReview` làm mới `['reviews', venueId]`, `['venueDetail', venueId]` và `['myBookings']`).

---

### 5.4. Các thành phần giao diện tái sử dụng (`components/`)

- **`layout/`**: `MainLayout` (bọc trang có chừa khoảng trống bottom nav), `BottomNavigation` (5 tab Player kèm thanh indicator trượt động), `BottomNavOwner` (4 tab Owner), `PageTransition` (hiệu ứng trượt ngang trái/phải mượt mà khi chuyển route).
- **`auth/`**: `LoginForm` và `RegisterForm` tích hợp validation client-side và gọi mutation xác thực.
- **`booking/`**:
  - `BookingGrid`: Hiển thị ma trận **Sân con × Khung giờ 30 phút** với 4 màu trạng thái (`Trống`, `Đang chọn`, `Đã đặt`, `Khóa` khi quá giờ hiện tại), phân nhóm sân theo môn thể thao và tự động cuộn ngang đến khung giờ trống gần nhất trong tương lai.
  - `BookingCard`: Thẻ hiển thị đơn đặt sân trong lịch sử của người chơi.
  - `BookingCard2`: Thẻ hiển thị đơn đặt sân cho chủ sân kèm thông tin người đặt và nút xác nhận đơn `PENDING`.
- **`matches/`**: `MatchCard` (phiên bản đơn giản) và `MatchCard2` (hiển thị đầy đủ phí nam/nữ, trình độ, số sân, nút tham gia/hủy kèo).
- **`venue/`**: Bộ 5 tab dùng chung cho cả Bottom Sheet người dùng và trang chi tiết Chủ sân (`InfoTab`, `PricingTab`, `ImagesTab`, `ReviewsTab`, `TermsTab`), kèm `AddPricingTypeModal` và `ConfirmModal`.
- **`profile/`**: `PhysicalStatsSection` (tính BMI trực quan) và `PersonalizationSection` (sở thích, trình độ, mục tiêu thể thao).
- **`common/` & `ui/`**: `GlobalNotification` (lắng nghe event `ReceiveNotification` từ SignalR, cập nhật cache unread count và hiển thị popup toast), `Preloader`, `LoadingOverlay`, `LanguageSelectModal`, `SubPageHeader`, `AnimatedTabs`, `PricingTable`, `PasswordInput`, `PhoneInput`, `FormError`, `alert-dialog`, `button`, `CreateMatchButton`, `Ribbon1a..3`.

---

### 5.5. Các trang màn hình & Route Guards (`pages/`)

- **Guards**:
  - `AuthGuard`: Kiểm tra `token` trong `localStorage`; nếu hết hạn mà không có `refreshToken` thì chuyển về `/login`.
  - `OwnerGuard`: Giải mã JWT đọc claim `http://schemas.microsoft.com/ws/2008/06/identity/claims/role`; nếu không có role `Owner`/`Admin` thì điều hướng sang `/owner/onboarding`.
- **Auth (`pages/auth/`)**: `LoginPage` (thường + Google OAuth), `RegisterPage`, `ForgotPasswordPage`.
- **Khám phá & Đặt sân (`pages/home/`)**:
  - `HomePage` (`/`): Hiển thị chào người dùng, lọc theo môn thể thao, danh sách sân yêu thích (lưu thêm ở `localStorage`), mở nhanh chi tiết qua bottom sheet kéo thả 3 nấc `VenueDetailSheet`.
  - `MapPage` (`/map`): Tải Google Maps JS API, định vị GPS người dùng, vẽ marker sân theo màu/icon môn thể thao, lọc theo bán kính km.
  - `ExplorePage` (`/explore`): Hiển thị kèo mới nhất kết hợp tab cộng đồng (bài viết, giải đấu, lớp học, ưu đãi từ `exploreMockData`).
  - `VenueDetailPage` (`/venue/:id`): Chi tiết sân, đánh giá, chọn slot và thanh toán trực tiếp VNPay.
  - `UserBooking` (`/UserBooking`): Carousel chọn 14 ngày tới, lưới `BookingGrid` chọn nhiều slot và tự động gộp các slot liền kề.
  - `BookingConfirmPage` (`/UserBooking/confirm`): Xem lại thông tin đặt lịch, cập nhật tên/SĐT user và gọi API tạo đơn `Booking`.
  - `PaymentResultPage` (`/payment-result`): Đọc query `?status=...&bookingId=...` sau khi VNPay redirect về để báo kết quả.
  - `NotificationsPage` (`/notifications`): Xem và đánh dấu đã đọc thông báo.
- **Kèo đấu & Đội nhóm (`pages/matches/`, `pages/teams/`)**:
  - `MatchListPage` (`/matches`): Danh sách kèo, bộ lọc trạng thái, kèo gợi ý AI (`/users/recommendations/matches`) và tìm trận nhanh (`/users/quick-match`).
  - `MatchDetailPage` (`/matches/:id`): Tham gia/rời kèo, Host duyệt/từ chối/điểm danh/thêm khách ngoài.
  - `CreateMatchPage` (`/matches/create`): Tạo kèo từ đơn đặt sân trong vòng 72h hoặc nhập tay địa điểm ngoài (lấy tỉnh/quận từ API công khai `esgoo.net`), có thẻ xem trước `MatchCard2`.
  - `TeamListPage` (`/teams`) & `TeamDetailPage` (`/teams/:id`): Khám phá, tạo đội nhóm và duyệt thành viên.
- **Tài khoản (`pages/profile/`)**: `AccountPage` (chưa đăng nhập), `MePage` (đã đăng nhập), `UserProfile` (chỉnh sửa hồ sơ + chuyển sang chế độ Chủ sân), `MyBookingsPage` (`/reservedBooking` — xem đơn, thanh toán VNPay, tạo kèo, đánh giá sân), `MemberPage`, `SettingsPage`, `ChangePasswordPage`.
- **Chủ sân (`pages/owner/`)**:
  - `OwnerOnboardingFlow` (`/owner/onboarding`): Wizard 5 bước đăng ký làm Chủ sân (lưu draft từng bước, lấy tỉnh/quận từ `esgoo.net`, nộp hồ sơ chờ duyệt hoặc xem lý do bị từ chối).
  - `DashboardPage` (`/owner`): Banner cụm sân và lưới 8 module quản lý.
  - `OwnerVenuesPage`, `VenueDetailPage` (Owner), `VenueListCourt` (quản lý sân con), `VenuePricePage` (thiết lập giá), `CreateCourtPage` (cấu hình tổng hợp 3 tab courts/pricing/profile).
  - `BookingsPage` (`/owner/bookings`) & `BookingServicesPage` (`/owner/BookingServices`): Theo dõi và xác nhận đơn đặt sân của khách.
  - `OwnerSubFeaturePage`: 6 phân hệ POS, Kho hàng, Thống kê doanh thu SVG (kết hợp dữ liệu thật `useOwnerStats` + `useOwnerBookings`), Khách hàng, Voucher, Đơn tháng.

---

## 6. Giải thích chi tiết mã nguồn Frontend Admin (`Frontend/admin`)

Ứng dụng Admin sử dụng **Next.js App Router** trên nền bộ UI `shadcn/ui`. Mã nguồn thực tế chia làm hai phần: phần **nền tảng template** (layout, preferences theme/sidebar, thư viện `components/ui/`, các trang demo `analytics`, `crm`, `ecommerce`, `finance`...) và phần **nghiệp vụ SportConnect** đã kết nối trực tiếp Backend:

1. **Cấu hình & Axios Client**:
   - `src/config/app-config.ts`: Tên hệ thống `SportConnect Admin`.
   - `src/lib/api-client.ts`: Cấu hình Axios trỏ về `NEXT_PUBLIC_API_URL` (mặc định `http://localhost:5001`), tự động chèn `adminToken` từ `localStorage`, và dùng hàng đợi `refreshSubscribers` để tự động làm mới token qua `POST /api/auth/refresh` khi gặp `401/403` (nếu thất bại xóa token và chuyển về `/auth/v1/login`).
   - `src/navigation/sidebar/sidebar-items.ts`: Định nghĩa các mục menu nghiệp vụ thực tế (`Tổng quan`, `Người dùng`, `Yêu cầu Owner`, `Cơ sở sân`, `Môn thể thao`).
2. **Xác thực Admin (`src/app/(main)/auth/_components/login-form.tsx`)**:
   - Sử dụng `react-hook-form` + `zod` kiểm tra 3 trường: `username`, `password`, và `adminKey` (khóa bí mật đối chiếu với `AdminSettings:SecretKey` ở Backend). Gọi `POST /api/auth/admin-login`, lưu `adminToken` & `adminRefreshToken` vào `localStorage` và điều hướng tới `/dashboard/default`.
3. **Các trang nghiệp vụ chính (`src/app/(main)/dashboard/`)**:
   - **Quản lý Người dùng (`users/_components/users.tsx`, `users-columns.tsx`, `users-table.tsx`)**: Tải danh sách người dùng (`GET /api/admin/users?pageSize=200`) và danh sách vai trò (`GET /api/admin/roles`), lọc client-side theo vai trò/trạng thái, khóa/mở khóa tài khoản (`POST /api/admin/users/{userId}/toggle-status`) và gán đa vai trò (`PUT /api/admin/users/{id}/roles` — luôn giữ cố định vai trò `Default`).
   - **Xét duyệt Chủ sân (`owner-requests/_components/owner-requests.tsx`, `requests-columns.tsx`, `requests-table.tsx`, `types.ts`)**: Tải và lọc danh sách hồ sơ (`GET /api/admin/owner-requests?status=...`), mở hộp thoại xem chi tiết hồ sơ + thông tin cụm sân đề xuất (`GET /api/admin/owner-requests/{userId}`), thực hiện phê duyệt (`POST .../approve`) hoặc từ chối kèm lý do bắt buộc (`POST .../reject`).
   - **Quản lý Danh mục Môn thể thao (`sport-categories/_components/categories.tsx`, `categories-columns.tsx`, `categories-table.tsx`)**: CRUD đầy đủ danh mục môn thể thao (`GET/POST/PUT/DELETE /api/SportCategories`) với color picker, tên icon và trạng thái hoạt động.
   - **Quản lý Cơ sở sân (`venues/_components/venues.tsx`)**: Hiển thị danh sách cụm sân đã duyệt dưới dạng lưới thẻ (`GET /api/public/venues`), hỗ trợ tìm kiếm qua API và mở hộp thoại chi tiết (`GET /api/public/venues/{id}`) xem sân con, bảng giá theo thứ và mã QR ngân hàng.
   - **Vai trò (`roles/_components/roles.tsx`)**: Hiện đang hiển thị dữ liệu mẫu tĩnh của template (`roles-table/data.ts`), chưa kết nối API backend.

---

## 7. Workflow chi tiết End-to-End: Luồng Đặt sân & Thanh toán VNPay

Để minh họa rõ sự phối hợp xuyên suốt giữa **Frontend (React + Vite)**, **Backend (ASP.NET Core Clean Architecture)**, **Cổng thanh toán bên thứ 3 (VNPay)** và **Database (SQL Server)**, dưới đây là phân tích trọn vẹn **Luồng Đặt sân & Thanh toán trực tuyến qua VNPay** — một trong những luồng cốt lõi đã hoàn chỉnh nhất của dự án.

### 7.1. Sơ đồ tuần tự tổng thể (Sequence Diagram)

```mermaid
sequenceDiagram
    actor User as Người dùng (Trình duyệt)
    participant UI as Frontend React<br/>(UserBooking / VenueDetailPage / MyBookingsPage)
    participant Hook as TanStack Query +<br/>bookingService / axiosClient
    participant API as Backend API<br/>(BookingController / PaymentController)
    participant Svc as Application & Infra Services<br/>(BookingService / VnPayService)
    participant UoW as UnitOfWork +<br/>MyDbContext (EF Core)
    participant DB as SQL Server<br/>(Graduation_Project)
    participant VNP as VNPay Sandbox Gateway

    %% GIAI ĐOẠN 1: XEM LỊCH TRỐNG
    rect rgb(235, 245, 255)
        Note over User,DB: Giai đoạn 1: Xem khung giờ trống theo ngày
        User->>UI: Chọn cụm sân & ngày đặt
        UI->>Hook: useVenueAvailability(venueId, date)
        Hook->>API: GET /api/bookings/venues/{venueId}/availability?date=...
        API->>Svc: BookingService.GetAvailabilityAsync(venueId, date)
        Svc->>UoW: Truy vấn Venue, Courts(AVAILABLE), PriceRules, Bookings(!CANCELLED)
        UoW->>DB: SELECT từ Venues, Courts, PriceRules, Bookings
        DB-->>Svc: Trả về dữ liệu thực thể
        Svc-->>API: Chia block 30 phút & tính giá từng slot -> List<CourtAvailabilityDto>
        API-->>Hook: HTTP 200 { isSuccess: true, data }
        Hook-->>UI: Render ma trận BookingGrid (Trống / Đã đặt / Khóa)
    end

    %% GIAI ĐOẠN 2: TẠO ĐƠN ĐẶT SÂN
    rect rgb(240, 253, 244)
        Note over User,DB: Giai đoạn 2: Xác nhận và tạo đơn Booking (PENDING)
        User->>UI: Chọn khung giờ -> Bấm Xác nhận đặt sân
        UI->>Hook: useCreateBooking().mutateAsync({ courtId, startTime, endTime })
        Hook->>API: POST /api/bookings (Header: Bearer JWT)
        API->>Svc: BookingService.CreateBookingAsync(userId, dto)
        Svc->>UoW: Kiểm tra Court, kiểm tra trùng giờ Bookings, lấy PriceRules
        UoW->>DB: SELECT Courts, Bookings, PriceRules
        DB-->>Svc: Không trùng lịch
        Svc->>Svc: Cộng dồn giá theo từng block 30 phút -> TotalPrice
        Svc->>UoW: Repository<Booking>().AddAsync(booking [Status="PENDING"]) + CompleteAsync()
        UoW->>DB: INSERT INTO Bookings (OrderNumber tự tăng)
        DB-->>Svc: Trả về bản ghi đã lưu + OrderNumber
        Svc-->>API: BookingDto (Id, Status="PENDING", TotalPrice, OrderNumber...)
        API-->>Hook: HTTP 200 { isSuccess: true, data: BookingDto }
        Hook-->>UI: Invalidate ['venueAvailability'], ['myBookings']
    end

    %% GIAI ĐOẠN 3: TẠO LINK THANH TOÁN VNPAY
    rect rgb(255, 247, 237)
        Note over User,VNP: Giai đoạn 3: Yêu cầu URL thanh toán VNPay
        User->>UI: Thanh toán ngay (tại VenueDetailPage hoặc MyBookingsPage)
        UI->>Hook: useGetPaymentUrl().mutateAsync(bookingId)
        Hook->>API: GET /api/payment/vnpay/{bookingId} (Header: Bearer JWT)
        API->>UoW: Repository<Booking>().GetByIdAsync(bookingId)
        UoW->>DB: SELECT * FROM Bookings WHERE id = @bookingId
        DB-->>API: Booking (BookerId == userId, Status == "PENDING")
        API->>Svc: VnPayService.CreatePaymentUrl(booking, ipAddress)
        Svc->>Svc: VnPayLibrary sắp xếp tham số, nhân TotalPrice*100,<br/>ký HMAC-SHA512 (vnp_SecureHash)
        Svc-->>API: Trả về paymentUrl
        API-->>Hook: HTTP 200 { isSuccess: true, paymentUrl }
        Hook-->>UI: window.location.href = paymentUrl
        UI->>VNP: Chuyển hướng trình duyệt sang cổng thanh toán VNPay
    end

    %% GIAI ĐOẠN 4: CALLBACK & CẬP NHẬT DB
    rect rgb(250, 245, 255)
        Note over User,VNP: Giai đoạn 4: VNPay Callback, Xác thực chữ ký & Chốt đơn CONFIRMED
        User->>VNP: Nhập thông tin thẻ test & xác nhận thanh toán
        VNP-->>API: Redirect / Gọi GET /api/payment/vnpay-callback?vnp_TxnRef=...&vnp_ResponseCode=00&vnp_SecureHash=...
        API->>Svc: VnPayService.ExecutePayment(queryParams)
        Svc->>Svc: VnPayLibrary.ValidateSignature() kiểm tra HMAC-SHA512 & vnp_ResponseCode == "00"
        Svc-->>API: VnPayPaymentResponse { Success: true, OrderId, TransactionId }
        API->>UoW: Lấy Booking theo OrderId, kiểm tra Status == "PENDING"
        API->>UoW: Cập nhật Status = "CONFIRMED", ReceiptUrl = TransactionId -> CompleteAsync()
        UoW->>DB: UPDATE Bookings SET status = 'CONFIRMED', receipt_url = @txId WHERE id = @id
        DB-->>API: Hoàn tất lưu DB
        API-->>UI: HTTP 302 Redirect -> http://localhost:5173/payment-result?status=success&bookingId=...
        UI-->>User: PaymentResultPage hiển thị "Thanh toán thành công!" & nút xem /reservedBooking
    end
```

---

### 7.2. Phân tích từng giai đoạn xử lý (Frontend ↔ Backend ↔ Database)

#### Giai đoạn 1: Xem khung giờ trống và đơn giá động
1. **Frontend (`UserBooking.tsx` / `VenueDetailPage.tsx`)**:
   - Người dùng chọn ngày trong thanh 14 ngày hoặc lịch tùy chọn (`selectedDate`, dạng `YYYY-MM-DD`).
   - Hook `useVenueAvailability(venueId, selectedDate)` (`src/hooks/queries/useBookingQueries.ts`) được kích hoạt với `refetchInterval: 30000` (tự làm mới mỗi 30 giây), gọi `bookingService.getAvailability` → `axiosClient.get('/bookings/venues/${venueId}/availability', { params: { date } })`.
   - Vite dev server proxy đường dẫn `/api/...` sang `http://localhost:5001/api/...`.
2. **Backend (`BookingController.GetAvailability` → `BookingService.GetAvailabilityAsync`)**:
   - Endpoint này là Public (không gắn `[Authorize]`).
   - `BookingService` gọi `IUnitOfWork.Repository<T>()` truy vấn SQL Server:
     - Lấy `Venue` theo `venueId` (để biết `OperatingStartHour` và `OperatingEndHour`).
     - Lấy danh sách `Court` có `VenueId == venueId && Status == "AVAILABLE"`.
     - Lấy toàn bộ `PriceRule` của `VenueId`.
     - Lấy các `Booking` trong ngày `targetDate` có `Status != "CANCELLED"`.
   - Vòng lặp chia thời gian hoạt động thành các **slot 30 phút**; kiểm tra điều kiện giao nhau (`b.StartTime < slotEnd && b.EndTime > slotStart`) để gắn `IsAvailable`, và gọi `CalculatePriceForBlock` tìm quy tắc giá khớp `DayOfWeek` (ưu tiên khoảng giờ hẹp hơn, nếu không có mới dùng `DayOfWeek == null`) rồi nhân với `0.5` giờ.
3. **Frontend (`BookingGrid.tsx`)**:
   - Nhận mảng `CourtAvailabilityDto[]`, tự động nhóm các sân con theo `sportType`, tô màu ô trống/đã đặt/khóa (slot quá khứ so với `minAllowedTime`), và tự cuộn ngang đến khung giờ trống tiếp theo.
   - Khi người dùng chạm nhiều ô liên tiếp trên cùng một sân trong `UserBooking.tsx`, hàm `getGroupedBookings()` sẽ tự động gộp các slot 30 phút liền kề thành một khoảng liên tục (VD: 18:00–18:30 + 18:30–19:00 → 18:00–19:00) trước khi chuyển sang bước xác nhận.

#### Giai đoạn 2: Xác thực và Khởi tạo đơn đặt sân (`PENDING`)
1. **Frontend**:
   - Tại `BookingConfirmPage.tsx` (sau khi đi qua `UserBooking.tsx`) hoặc trực tiếp tại `VenueDetailPage.tsx`:
     - Nếu người dùng ở `BookingConfirmPage.tsx`: ứng dụng kiểm tra tên & SĐT, gọi `PUT /api/users/profile` cập nhật thông tin người đặt, rồi gọi `useCreateBooking().mutateAsync(...)` cho từng block đã gộp.
     - Request đi qua interceptor của `axiosClient.ts` tự động gắn header `Authorization: Bearer <token>`. Nếu JWT hết hạn, interceptor tự động gọi `POST /api/auth/refresh` trước khi gửi lại request.
2. **Backend (`BookingController.CreateBooking` → `BookingService.CreateBookingAsync`)**:
   - `[Authorize]` xác thực JWT và trích xuất `userId` từ `ClaimTypes.NameIdentifier`.
   - `CreateBookingAsync` kiểm tra `Court` tồn tại, kiểm tra `EndTime > StartTime`, không cho phép đặt thời điểm quá khứ (`StartTime < DateTime.UtcNow`), và truy vấn bảng `Bookings` để đảm bảo không bị người khác đặt trùng trong lúc thao tác.
   - Tính lại `TotalPrice` ở phía server theo từng block 30 phút (tránh giả mạo giá từ client).
   - Khởi tạo entity `Booking` với `Status = "PENDING"`, gọi `_unitOfWork.Repository<Booking>().AddAsync(booking)` và `_unitOfWork.CompleteAsync()`.
3. **Database (SQL Server)**:
   - Thực thi `INSERT INTO [Bookings] (...)` với cột `order_number` được SQL Server tự động tăng (`ValueGeneratedOnAdd`) và trả giá trị về entity để đóng gói vào `BookingDto`.
4. **Phản hồi về Frontend**:
   - Hook `useCreateBooking` kích hoạt `onSuccess`, gọi `invalidateQueries` cho `['venueAvailability']` và `['myBookings']` để lưới giờ trống cập nhật ngay lập tức.
   - *Lưu ý thực tế luồng điều hướng*: Ở `VenueDetailPage.tsx`, sau khi tạo booking xong, hệ thống lấy luôn `bookings[0].id` để chuyển sang Giai đoạn 3 (thanh toán VNPay ngay). Ở `BookingConfirmPage.tsx`, hệ thống hiển thị `ConfirmModal` ("Đặt sân thành công") điều hướng người dùng tới `/reservedBooking` (`MyBookingsPage.tsx`), tại đó đơn đang ở trạng thái `PENDING` ("Chờ thanh toán") và có thể bấm thanh toán qua handler `handlePayNow`.

#### Giai đoạn 3: Tạo chữ ký & Chuyển hướng sang cổng thanh toán VNPay
1. **Frontend (`VenueDetailPage.tsx` / `MyBookingsPage.tsx`)**:
   - Gọi `useGetPaymentUrl().mutateAsync(bookingId)` → `GET /api/payment/vnpay/{bookingId}` kèm Bearer JWT.
2. **Backend (`PaymentController.CreateVnPayUrl` → `VnPayService.CreatePaymentUrl` → `VnPayLibrary`)**:
   - Truy vấn `Booking` từ DB, kiểm tra 3 điều kiện bảo mật: đơn tồn tại, `booking.BookerId == currentUserId`, và `booking.Status == "PENDING"`.
   - Lấy IP của client từ `HttpContext.Connection.RemoteIpAddress`.
   - `VnPayService` nạp bộ tham số chuẩn VNPay v2.1.0 (`vnp_Version`, `vnp_Command="pay"`, `vnp_TmnCode`, `vnp_Amount = TotalPrice * 100`, `vnp_TxnRef = booking.Id`, `vnp_ReturnUrl`...), sau đó `VnPayLibrary.CreateRequestUrl` sắp xếp key theo bảng mã Ordinal (`VnPayCompare`) và ký bằng thuật toán **HMAC-SHA512** với `HashSecret` tạo ra `vnp_SecureHash`.
3. **Chuyển hướng**:
   - Backend trả về `{ isSuccess: true, paymentUrl }`. Frontend thực hiện `window.location.href = paymentUrl` đưa trình duyệt sang trang thanh toán của VNPay Sandbox.

#### Giai đoạn 4: VNPay Callback, Xác thực chữ ký & Hoàn tất đơn (`CONFIRMED`)
1. **Callback về Backend (`PaymentController.VnPayCallback`)**:
   - Sau khi người dùng hoàn tất (hoặc hủy) thanh toán trên cổng VNPay, VNPay trả về endpoint `GET /api/payment/vnpay-callback` kèm toàn bộ tham số `vnp_*` trên query string.
2. **Kiểm tra chữ ký & Cập nhật Database**:
   - `VnPayService.ExecutePayment` nạp các tham số `vnp_*` vào `VnPayLibrary`, tính lại HMAC-SHA512 từ `HashSecret` để so sánh với `vnp_SecureHash` (chống giả mạo kết quả thanh toán qua URL) và kiểm tra `vnp_ResponseCode == "00"`.
   - Nếu hợp lệ và `booking.Status == "PENDING"`, `PaymentController` cập nhật `booking.Status = "CONFIRMED"` và lưu `booking.ReceiptUrl = response.TransactionId` (mã giao dịch VNPay), rồi gọi `_unitOfWork.CompleteAsync()` (`UPDATE Bookings`).
3. **Hiển thị kết quả tại Frontend (`PaymentResultPage.tsx`)**:
   - Backend trả về HTTP 302 `Redirect("http://localhost:5173/payment-result?status=success&bookingId=...")` (hoặc `status=fail` nếu thất bại).
   - `PaymentResultPage` đọc `status` và `bookingId` từ `useSearchParams()`, hiển thị thông báo thành công/thất bại kèm mã đơn, và cung cấp nút điều hướng về `/reservedBooking` (`MyBookingsPage`) — nơi người dùng đã có thể tạo kèo đấu (`CreateMatch`) hoặc gửi đánh giá sân (`CreateReview`) cho đơn `CONFIRMED` này.

---

### 7.3. Bảng ánh xạ dữ liệu qua các tầng

| Bước | Thành phần Frontend | Endpoint / Giao thức | Lớp xử lý Backend | Bảng & Cột SQL Server tác động |
| :--- | :--- | :--- | :--- | :--- |
| **1. Tải giờ trống** | `UserBooking.tsx`<br/>`BookingGrid.tsx`<br/>`useVenueAvailability` | `GET /api/bookings/venues/{venueId}/availability?date=YYYY-MM-DD` | `BookingController.GetAvailability` → `BookingService.GetAvailabilityAsync` | **Đọc**: `Venues`, `Courts`, `PriceRules`, `Bookings` |
| **2. Tạo đơn đặt sân** | `BookingConfirmPage.tsx` hoặc `VenueDetailPage.tsx`<br/>`useCreateBooking` | `POST /api/bookings`<br/>Body: `{ courtId, startTime, endTime }` | `BookingController.CreateBooking` → `BookingService.CreateBookingAsync` | **Đọc**: `Courts`, `Bookings`, `PriceRules`<br/>**Ghi**: `INSERT Bookings` (`status='PENDING'`, `order_number` tự tăng) |
| **3. Lấy link VNPay** | `VenueDetailPage.tsx` / `MyBookingsPage.tsx`<br/>`useGetPaymentUrl` | `GET /api/payment/vnpay/{bookingId}` | `PaymentController.CreateVnPayUrl` → `VnPayService.CreatePaymentUrl` + `VnPayLibrary` | **Đọc**: `Bookings` (kiểm tra `booker_id`, `status='PENDING'`, `total_price`) |
| **4. Xác nhận giao dịch** | VNPay Sandbox → `PaymentResultPage.tsx` (`/payment-result`) | `GET /api/payment/vnpay-callback?vnp_*=...` → `302 Redirect` | `PaymentController.VnPayCallback` → `VnPayService.ExecutePayment` + `VnPayLibrary.ValidateSignature` | **Đọc & Cập nhật**: `UPDATE Bookings SET status='CONFIRMED', receipt_url=@vnp_TransactionNo` |
