# SportConnect V1 Core — Tài liệu Thiết kế Hệ thống & Liên kết Nghiệp vụ

- **Ngày lập:** 27/12/2026
- **Đề tài:** Nghiên cứu, Thiết kế và Triển khai Hệ thống Thông tin Quản lý Sân và Kết nối Cộng đồng Thể thao
- **Trạng thái:** Bản thiết kế chờ duyệt (trước khi lập kế hoạch triển khai chi tiết từng task)

---

## 1. Mục đích & Bối cảnh (Intent & Why)

Hệ thống SportConnect hiện đã có nền móng kỹ thuật rộng (.NET 9 Clean Architecture, 16 Controllers, 23 bảng SQL Server, 2 SignalR Hubs, 163 Unit Tests, Frontend User React 19 + Vite, Frontend Admin Next.js 16 BFF), nhưng 2 vế của tên đề tài (**Quản lý sân** và **Kết nối cộng đồng thể thao**) hiện đang hoạt động rời rạc:
- Khóa slot `PENDING` chưa bắt buộc ảnh chuyển khoản (`ReceiptUrl`); Chủ sân hủy đơn chưa lưu lý do và chưa bắn thông báo realtime cho khách.
- Chủ sân chưa có cơ chế bật/tắt đặt sân online, khóa khung giờ bảo trì tách khỏi doanh thu, chọn các ngày cụ thể trên lịch tháng cho đơn cố định, xuất Bill chuẩn, hay liên kết đơn vãng lai/cố định về tài khoản khách hàng theo số điện thoại.
- Kèo đấu mới chỉ gắn lỏng `BookingId`: khi Booking bị hủy không đồng bộ sang kèo; chưa có quyền ẩn/hiện số lượng người chơi; chưa có duyệt tự động theo bảng tiêu chí; điểm danh `ATTENDED`/`NO_SHOW` chưa cập nhật `TrustScore` và `NoShowCount`.
- Admin mới duyệt Owner và tắt/mở sân cơ bản, chưa có luồng tiếp nhận khiếu nại/báo cáo vi phạm và cơ chế cảnh báo khách khi đình chỉ sân vi phạm.

**Mục tiêu thiết kế V1:** Khép kín chuỗi giá trị **Admin kiểm duyệt ↔ Chủ sân quản lý lịch/đơn/khách ↔ Người chơi đặt sân & Host tổ chức kèo cộng đồng**, biến các phân hệ thành một hệ thống thống nhất có điểm sáng rõ ràng, đồng thời giữ **CSDL mở** để dễ dàng mở rộng trong các giai đoạn sau (bao gồm tích hợp POS và các phân hệ cộng đồng mới).

---

## 2. Mục tiêu, Ngoài phạm vi & Anti-goals

### Goals (Phải đạt ở V1)
1. **Giữ trọn lõi Realtime & chống trùng lịch:** Soft-Hold 180s + SignalR `BookingHub` + SQL Server `sp_getapplock` + `BookingHoldExpirationWorker`.
2. **Luồng thanh toán & kiểm duyệt Bill chặt chẽ:** Đặt sân online bắt buộc upload ảnh chuyển khoản (`ReceiptUrl`) mới khóa slot (`PENDING`); slot được giữ cố định cho đến khi Chủ sân Duyệt (`CONFIRMED`) hoặc Hủy kèm lý do (`CANCELLED` + `CancelReason` → trả slot realtime + cập nhật lịch sử + thông báo khách).
3. **Bộ công cụ Chủ sân đầy đủ theo nghiệp vụ thật:** Bật/tắt nhận đặt sân online (tắt = chỉ xem lịch trống + liên hệ Zalo/SĐT), tạo đơn vãng lai, tạo **đơn cố định bằng cách chọn nhiều ngày cụ thể trên lịch tháng** (sinh nhiều đơn lẻ cùng `MonthlyContractId`), chủ động khóa sân / khóa khung giờ (tách khỏi doanh thu), cài đặt giá linh hoạt, chỉnh sửa/thêm sân, **xuất Bill** (chừa sẵn móc nối POS), và quản lý khách hàng **liên kết tự động qua SĐT** (tên in trên bill độc lập với tên tài khoản).
4. **Kèo đấu linh hoạt & liên kết sâu:** Tạo kèo từ đơn đặt hệ thống (kể cả từng buổi trong đơn cố định) hoặc sân ngoài; khi Booking bị hủy → **tự tách kèo thành kèo sân ngoài hệ thống** (không xóa kèo, mở quyền sửa địa điểm/giờ, bắn thông báo cho Host & người chơi); ẩn/hiện tỷ lệ số lượng `10/16` ngay từ API; **duyệt thành viên tự động theo Bảng tiêu chí tick chọn** kết hợp cả hồ sơ tự khai và chỉ số hệ thống (`TrustScore`, số trận đã hoàn thành) được nuôi sống từ điểm danh.
5. **Trách nhiệm Admin:** Lưu vết Admin duyệt hồ sơ chủ sân; luồng **Báo cáo / Khiếu nại sân vi phạm** từ User → Admin xử lý; đình chỉ sân vi phạm có lý do kèm cảnh báo tới khách đang có đơn sắp diễn ra.

### Non-Goals (Chưa triển khai ở V1 nhưng giữ nguyên/chừa chỗ mở rộng)
- **Không xóa** các trang/phân hệ đã có trong repo (`ExplorePage`, `MapPage`, `Teams`, `MePage`, `OwnerOperations` gồm POS/Kho/Voucher/Analytics).
- **Chưa làm mới luồng bán hàng POS** ở V1 — nhưng giữ nguyên bảng `PosOrders`/`PosOrderItems` và chừa sẵn vùng hiển thị phụ phí POS trong API/mẫu xuất Bill theo `PosOrder.BookingId`.
- Chưa tích hợp thanh toán tự động qua webhook ngân hàng (Casso/SePay) hay thanh toán ví điện tử.
- Chưa làm chat realtime giữa các thành viên trong kèo hoặc giải đấu (Tournament).

### Anti-Goals (Tránh sai lầm thiết kế)
- **Không** dùng bản ghi `Booking` giả với `TotalPrice = 0` để khóa khung giờ bảo trì (gây sai lệch thống kê doanh thu, số đơn và CRM khách hàng).
- **Không** chỉ ẩn số lượng người chơi (`10/16`) bằng CSS ở Frontend trong khi API vẫn trả đủ danh sách/số người thật.
- **Không** gán nhầm đơn khách vãng lai vào `BookerId = ownerId` (làm lịch sử đặt sân của chính Chủ sân lẫn lộn với đơn tạo hộ khách).
- **Không** tự ý hủy đơn `PENDING` (đã upload ảnh bill) bằng Background Worker; Worker chỉ được phép hủy đơn `HOLDING` quá `HoldExpiresAt`.

---

## 3. Ràng buộc Kỹ thuật (Constraints)

- **Kiến trúc sẵn có:** Backend `.NET 9` Clean Architecture (4 projects `Core`, `Application`, `Infrastructure`, `API` + `SportConnect.UnitTests`); Frontend User (`React 19 + Vite 8 + TypeScript + TanStack Query + Mantine + CSS modules/files`); Frontend Admin (`Next.js 16 App Router + Tailwind + Shadcn UI + BFF HttpOnly Cookie`).
- **Tương thích ngược & An toàn:** Toàn bộ 163 unit tests hiện có phải tiếp tục pass (hoặc được cập nhật đúng hành vi mới có chủ đích); Migration EF Core phải an toàn với dữ liệu đang có (các cột mới đều nullable hoặc có default value rõ ràng).
- **Bảo mật & Code Quality:** Không hardcode secrets (chỉ dùng `.env`); không viết CSS phức tạp inline; component tái sử dụng tách riêng (DRY); sau khi sửa code chạy `graphify update .`.

---

## 4. Các Phương án Đã Cân nhắc (Approaches)

| Phương án | Mô tả | Đánh đổi | Quyết định |
|---|---|---|---|
| **Hướng 1: Khép vòng Sân thật ↔ Kèo cộng đồng + CSDL mở (Giữ nguyên phân hệ cũ)** | Tận dụng ~70% hạ tầng đặt sân realtime & cộng đồng đang có; nối chặt 5 sợi dây liên kết (SĐT định danh, Booking↔Match, CourtBlock tách riêng, Bảng tiêu chí duyệt tự động + TrustScore sống, Khiếu nại/trách nhiệm Admin); giữ nguyên các module cũ (POS/Explore/Teams/Map) không xóa và để CSDL mở rộng được. | Khớp 100% cả 2 vế đề tài, ít công đập đi xây lại, tạo được điểm sáng demo xuyên suốt từ Chủ sân → Host → Người chơi → Admin. | **Đã chọn** |
| **Hướng 2: Tối giản triệt để (Cắt bỏ POS/Kho/Teams/Explore)** | Chỉ giữ 4 trụ cột tinh khiết và xóa toàn bộ phân hệ phụ trong repo. | Nhẹ hơn khi trình bày, nhưng lãng phí công sức đã đầu tư ở `OwnerOperations` và `Teams`, đi ngược mong muốn giữ nền tảng mở cho tương lai của chủ dự án. | Loại |
| **Hướng 3: Thuần B2B Quản lý sân & lấp giờ trống** | Đặt trọng tâm hoàn toàn vào tối ưu công suất sân + khuyến mãi giờ thấp điểm, hạ nhẹ vai trò cộng đồng kèo đấu. | Phải xây thêm nghiệp vụ yield-management mới, lệch trọng tâm thực tế của người chơi/Host trong bản thảo gốc. | Loại |

---

## 5. Thiết kế CSDL Mở rộng (Extensible Schema Design)

Nguyên tắc chung: Mọi bảng chính đều bổ sung trường nullable hoặc trường JSON mở rộng (`MetadataJson` / `ApprovalCriteriaJson`) để tương lai mở rộng không phải phá vỡ cấu trúc bảng cũ.

### 5.1. Điều chỉnh các Entity hiện có

#### A. `Venue` (`Backend/SportConnect.Core/Entities/Venue.cs`)
| Cột mới | Kiểu C# / SQL | Mặc định | Mục đích |
|---|---|---|---|
| `AllowOnlineBooking` | `bool` / `bit` | `true` | Bật/tắt nhận booking online. Khi `false`, khách chỉ xem được lưới giờ trống và thông tin liên hệ Zalo/SĐT. |
| `ZaloContact` | `string?` / `nvarchar(255)` | `null` | SĐT hoặc link Zalo đặt sân trực tiếp (fallback sang `ContactPhone` nếu null). |
| `ReviewedByAdminId` | `Guid?` | `null` | Lưu vết Admin đã duyệt cơ sở/chủ sân. |
| `ReviewedAt` | `DateTime?` | `null` | Thời điểm Admin duyệt. |
| `SuspendReason` | `string?` / `nvarchar(1000)` | `null` | Lý do Admin đình chỉ/khóa cơ sở vi phạm. |
| `SuspendedAt` | `DateTime?` | `null` | Thời điểm đình chỉ. |
| `SuspendedByAdminId` | `Guid?` | `null` | Admin thực hiện đình chỉ. |
| `MetadataJson` | `string?` / `nvarchar(max)` | `null` | Dự phòng mở rộng (tọa độ GPS thật, tiện ích sân, chính sách hủy...). |

#### B. `OwnerProfile` (`Backend/SportConnect.Core/Entities/OwnerProfile.cs`)
| Cột mới | Kiểu C# / SQL | Mặc định | Mục đích |
|---|---|---|---|
| `ReviewedByAdminId` | `Guid?` | `null` | Lưu vết Admin duyệt/từ chối hồ sơ đăng ký chủ sân. |
| `ReviewedAt` | `DateTime?` | `null` | Thời điểm duyệt/từ chối. |

#### C. `Booking` (`Backend/SportConnect.Core/Entities/Booking.cs`)
| Cột thay đổi / mới | Kiểu C# / SQL | Mặc định | Mục đích |
|---|---|---|---|
| `BookerId` *(sửa thành nullable)* | `Guid?` | `null` | Cho phép chủ sân tạo đơn cho khách vãng lai chưa có tài khoản; tự động gán `User.Id` khi khớp `CustomerPhone` (lúc chủ sân tạo đơn, lúc khách đăng ký mới, hoặc lần đầu thêm SĐT khi `User.Phone` đang trống). Một khi đã gắn `BookerId`, đơn cũ giữ nguyên lịch sử kể cả khi user đổi SĐT về sau *(quyết định kỹ thuật)*. |
| `CreatedByOwnerId` | `Guid?` | `null` | Phân biệt đơn do Chủ sân tạo hộ (`!= null`) với đơn khách tự đặt online (`null`). |
| `CustomerName` | `string?` / `nvarchar(255)` | `null` | Tên hiển thị trên bill của sân (có thể khác `User.FullName`). |
| `CustomerPhone` | `string?` / `nvarchar(50)` | `null` | SĐT đã chuẩn hóa (`0xxxxxxxxx`), đánh index `IX_Bookings_customer_phone` để liên kết nhanh khi khách đăng ký/bổ sung SĐT lần đầu và truy vấn CRM. |
| `Note` | `string?` / `nvarchar(500)` | `null` | Ghi chú đơn đặt sân (in lên bill). |
| `CancelReason` | `string?` / `nvarchar(1000)` | `null` | Lý do hủy đơn (bắt buộc khi Chủ sân hủy đơn của khách). |
| `CancelledByUserId` | `Guid?` | `null` | Người thực hiện hủy (khách / chủ sân / admin / hệ thống). |
| `CancelledAt` | `DateTime?` | `null` | Thời điểm hủy (UTC). |
| `MetadataJson` | `string?` / `nvarchar(max)` | `null` | Dự phòng mở rộng (phương thức thanh toán, phụ phí ngoài POS...). |

> **Lưu ý quan hệ FK:** `Booking.Booker` chuyển thành optional (`IsRequired(false)`, `OnDelete(DeleteBehavior.Restrict)`). Giữ nguyên cột `MonthlyContractId` (`Guid?`) và `ReceiptUrl` (`string?`).

#### D. `MonthlyContract` (`Backend/SportConnect.Core/Entities/OwnerOperations.cs`)
| Cột mới | Kiểu C# / SQL | Mặc định | Mục đích |
|---|---|---|---|
| `BookerId` | `Guid?` | `null` | Tự liên kết về tài khoản người dùng khớp `CustomerPhone` (tương tự `Booking`). |
| `SelectedDatesJson` | `string?` / `nvarchar(max)` | `null` | Mảng các ngày cụ thể chủ sân chọn trên lịch tháng (VD: `["2026-12-03","2026-12-10","2026-12-17"]`). Nếu có giá trị, sinh các `Booking` lẻ theo đúng danh sách ngày này; vẫn giữ tương thích ngược với `DaysOfWeek` + `StartDate`/`EndDate`. |
| `Note` | `string?` / `nvarchar(500)` | `null` | Ghi chú hợp đồng/đơn cố định. |
| `MetadataJson` | `string?` / `nvarchar(max)` | `null` | Dự phòng mở rộng (giảm giá theo gói, chu kỳ gia hạn...). |

> **Index bổ sung:** `IX_MonthlyContracts_customer_phone` trên `CustomerPhone` (chuẩn hóa).

#### E. `Match` & `MatchPlayer` (`Backend/SportConnect.Core/Entities/Match.cs`, `MatchPlayer.cs`)
| Bảng / Cột mới | Kiểu C# / SQL | Mặc định | Mục đích |
|---|---|---|---|
| `Match.ShowPlayerCount` | `bool` / `bit` | `true` | Cho phép Host ẩn hoặc công khai tỷ lệ số lượng người chơi (`10/16`). |
| `Match.ApprovalMode` | `string` / `nvarchar(30)` | `"MANUAL"` | 3 chế độ: `MANUAL` (duyệt tay), `AUTO_ALL` (tự duyệt tất cả), `AUTO_CRITERIA` (tự duyệt theo bảng tiêu chí). |
| `Match.ApprovalCriteriaJson` | `string?` / `nvarchar(max)` | `null` | JSON cấu hình bảng tiêu chí Host tick chọn (xem mục 6.5). |
| `Match.DetachedFromBookingReason` | `string?` / `nvarchar(500)` | `null` | Ghi nhận trường hợp kèo vốn gắn Booking hệ thống nhưng Booking bị hủy nên tự tách thành sân ngoài. |
| `Match.MetadataJson` | `string?` / `nvarchar(max)` | `null` | Dự phòng mở rộng (luật chia tiền cầu, quy định sân...). |
| `MatchPlayer.AutoApprovalNotes` *(quyết định kỹ thuật)* | `string?` / `nvarchar(500)` | `null` | Lưu snapshot kết quả đánh giá tiêu chí (VD: lý do chưa đạt khi đẩy sang chờ duyệt tay) tại thời điểm người chơi xin vào kèo. |

#### F. `User` (`Backend/SportConnect.Core/Entities/User.cs`)
| Cột mới / Thay đổi | Kiểu C# / SQL | Mặc định | Mục đích |
|---|---|---|---|
| `Phone` *(ràng buộc duy nhất)* | `string?` / `nvarchar(50)` | `null` | Lưu SĐT chuẩn hóa; thêm **filtered unique index** `UX_Users_phone` (`WHERE [phone] IS NOT NULL AND [phone] <> ''`) và chặn trùng ở cả `RegisterAsync` lẫn `UpdateUserProfileAsync`. |
| `SportsLevel` *(chuẩn hóa giá trị)* | `string?` / `nvarchar(500)` | `null` | Đổi UI Hồ sơ cá nhân sang chọn theo **thang 7 bậc chuẩn** của dự án (`NEWBIE`, `YẾU`, `TB YẾU`, `TB`, `TB+`, `TB Khá`, `Khá`) để khớp chính xác với kèo. |
| `Gender` | `string?` / `nvarchar(20)` | `null` | `MALE`, `FEMALE`, `OTHER` — phục vụ đối chiếu giới tính & bảng trình độ theo giới tính của kèo. |
| `ExperienceMonths` | `int?` | `null` | Thời gian / kinh nghiệm chơi (tính theo tháng, tự khai trên hồ sơ). |
| `SelfRatedScore` *(mở dự phòng)* | `double?` | `null` | Cột mở dự phòng cho thang chấm điểm số ở giai đoạn sau (V1 dùng thang 7 bậc + `TrustScore`). |
| `CompletedMatchesCount` | `int` | `0` | Số kèo đã hoàn thành có mặt (`ATTENDED`) hoặc làm Host hoàn tất trên hệ thống. |

---

### 5.2. Hai Bảng Mới (Clean Separation & Extensibility)

#### A. `CourtBlock` (Khóa sân / Khóa khung giờ chủ động — tách khỏi doanh thu)
| Cột | Kiểu | Bắt buộc | Mô tả |
|---|---|---|---|
| `Id` | `Guid` | PK | Khóa chính |
| `VenueId` | `Guid` | FK → `Venues` | Cơ sở áp dụng |
| `CourtId` | `Guid?` | FK → `Courts` | `null` = khóa **toàn bộ cơ sở** trong khung giờ đó; có `Guid` = khóa **1 sân con** cụ thể |
| `StartTime` | `DateTime` | Yes | Thời điểm bắt đầu khóa |
| `EndTime` | `DateTime` | Yes | Thời điểm kết thúc khóa |
| `BlockType` | `nvarchar(50)` | Yes | `MAINTENANCE`, `EVENT`, `PRIVATE`, `OTHER` |
| `Reason` | `nvarchar(500)` | No | Ghi chú lý do khóa (hiển thị cho chủ sân, tuỳ chọn nhãn ngắn trên lưới) |
| `CreatedByOwnerId` | `Guid` | Yes | Chủ sân tạo khóa |
| `CreatedAt` | `DateTime` | Yes | Thời điểm tạo |

- **Index:** `IX_CourtBlocks_venue_id_start_end` trên `(VenueId, StartTime, EndTime)`.

#### B. `VenueReport` (Báo cáo / Khiếu nại sân vi phạm & Góp ý — nối trách nhiệm Admin)
| Cột | Kiểu | Bắt buộc | Mô tả |
|---|---|---|---|
| `Id` | `Guid` | PK | Khóa chính |
| `ReporterId` | `Guid` | FK → `Users` | Người gửi phản ánh/khiếu nại |
| `VenueId` | `Guid?` | FK → `Venues` (Nullable) | Cơ sở bị báo cáo; để `null` nếu là góp ý chung cho nền tảng *(quyết định kỹ thuật)* |
| `BookingId` | `Guid?` | FK → `Bookings` | Đơn đặt sân liên quan (bắt buộc khi `Category == UNFAIR_CANCEL`) |
| `MatchId` | `Guid?` | FK → `Matches` | Kèo đấu liên quan (nếu có) |
| `Category` | `nvarchar(50)` | Yes | `FRAUD`, `UNFAIR_CANCEL`, `FAKE_VENUE`, `QUALITY`, `GENERAL_FEEDBACK`, `OTHER` |
| `Description` | `nvarchar(max)` | Yes | Nội dung chi tiết phản ánh |
| `EvidenceUrlsJson` | `nvarchar(max)` | No | Mảng URL ảnh bằng chứng (upload qua `/api/media/upload`) |
| `Status` | `nvarchar(30)` | Yes | `OPEN`, `INVESTIGATING`, `RESOLVED`, `DISMISSED` |
| `AdminNote` | `nvarchar(max)` | No | Phản hồi / kết quả xử lý của Admin gửi lại người báo cáo |
| `ResolvedByAdminId` | `Guid?` | No | Admin xử lý |
| `CreatedAt` | `DateTime` | Yes | Thời điểm gửi |
| `ResolvedAt` | `DateTime?` | No | Thời điểm đóng phiếu |

---

## 6. Đặc tả 6 Luồng Nghiệp vụ Liên kết

### Luồng 1: Đặt sân Realtime, Upload Bill Bắt buộc & Duyệt/Hủy có Lý do
1. **Giữ chỗ tạm (Soft-Hold & `HOLDING`):** Giữ nguyên cơ chế hiện tại (`POST /api/bookings/holds` → `POST /api/bookings` tạo đơn `HOLDING` có `HoldExpiresAt = UtcNow + 180s` dưới `sp_getapplock`).
2. **Thanh toán & Bắt buộc Upload ảnh Bill (`POST /api/bookings/{id}/confirm-payment`):**
   - Người dùng upload ảnh bill chuyển khoản lên Cloudinary qua `POST /api/media/upload` → nhận `receiptUrl`.
   - API `confirm-payment` **bắt buộc `ReceiptUrl` không được rỗng** (trả `400 BadRequest` với error code rõ ràng nếu thiếu).
   - Lưu `booking.ReceiptUrl`, đặt `booking.Status = "PENDING"`, `booking.HoldExpiresAt = null`, phát sự kiện realtime `EventType = "BOOKED"` qua `BookingHub`, đồng thời **tạo thông báo realtime tới Chủ sân** (`NotificationService`) báo có đơn mới chờ duyệt bill.
   - **Quy tắc giữ slot vĩnh viễn khi chờ duyệt:** `BookingHoldExpirationWorker` chỉ hủy đơn `HOLDING` quá `HoldExpiresAt`. Nếu Chủ sân chưa thao tác, đơn `PENDING` tiếp tục khóa slot cho người đặt.
3. **Chủ sân Duyệt hoặc Hủy đơn (`PUT /api/bookings/owner/{id}/status`):**
   - Mở rộng DTO nhận `{ status, cancelReason }`.
   - **Nếu `CONFIRMED`:** Cập nhật `Status = "CONFIRMED"`, bắn `Notification` cho `BookerId` (nếu có) báo đơn đã được xác nhận.
   - **Nếu `CANCELLED`:**
     - **Bắt buộc `cancelReason`** không được rỗng (khi Chủ sân hủy đơn có khách).
     - Lưu `CancelReason`, `CancelledByUserId = ownerId`, `CancelledAt = UtcNow`, hoàn lại lượt `Voucher` (nếu có dùng).
     - Phát realtime `EventType = "CANCELLED"` qua `BookingHub` → slot lập tức chuyển thành `AVAILABLE` trên lưới mọi người dùng.
     - Cập nhật lịch sử đơn của người đặt hiển thị rõ trạng thái `Đã hủy` kèm **`Lý do hủy từ chủ sân`**, đồng thời gửi thông báo realtime qua `NotificationHub`.
     - **Kích hoạt liên kết Luồng 4:** Kiểm tra xem đơn này có `Match` đang gắn `BookingId == booking.Id` không; nếu có → tự động tách kèo thành sân ngoài (xem Luồng 4).
4. **Quyền hủy đơn phía Khách hàng (UI & API):**
   - **API (`BookingService.CancelBookingAsync`):** Chỉ cho phép khách tự hủy đơn khi đang ở trạng thái **`HOLDING`** (chưa upload bill và `CreatedByOwnerId == null`, `MonthlyContractId == null`). Mọi đơn `PENDING` (đã upload bill hoặc do Chủ sân tạo hộ / đơn cố định) và `CONFIRMED` đều bị chặn tự hủy ở Backend (`400 BadRequest`).
   - **Giao diện (`MyBookingsPage` / chi tiết đơn):** Với đơn `PENDING` và `CONFIRMED`, vẫn hiển thị nút **"Hủy đặt lịch"**, nhưng khi khách bấm vào sẽ mở **Modal thông báo**:
     - Tiêu đề: **`Hủy đặt lịch`**
     - Nội dung: **`Bạn vui lòng liên hệ chủ sân để hủy lịch đặt nhé`**
     - Hành động: Nút **`X`** (đóng modal) và nút **`Đồng ý`** màu xanh (cũng đóng modal).

### Luồng 2: Bật/Tắt Đặt sân Online & Khóa Sân / Khóa Khung giờ Chủ động
1. **Bật/Tắt nhận đặt sân online (`Venue.AllowOnlineBooking`):**
   - Chủ sân chỉnh trong màn thông tin/cài đặt sân (`PUT /api/owner/venues/{id}` hoặc `PATCH /api/owner/venues/{id}/booking-settings`).
   - `PublicVenueDto` trả thêm `AllowOnlineBooking` và `ZaloContact`.
   - Khi `AllowOnlineBooking == false`:
     - `GET /api/bookings/venues/{venueId}/availability` **vẫn trả đầy đủ lưới giờ trống/đã đặt** để khách tra cứu.
     - `POST /api/bookings/holds` và `POST /api/bookings` trả `400 BadRequest` (`BOOKING_ONLINE_DISABLED`) để chặn đặt online ở tầng Backend.
     - Giao diện UserBooking / VenueDetail hiển thị rõ banner *"Sân hiện không nhận đặt trực tuyến — xem lịch trống bên dưới và liên hệ trực tiếp qua Zalo / SĐT"* cùng nút gọi điện / mở Zalo.
2. **Khóa sân & Khóa khung giờ chủ động (`CourtBlock`):**
   - Khóa cả sân dài hạn: dùng `Court.Status = "MAINTENANCE"` (đã có).
   - Khóa khung giờ cụ thể (1 sân con hoặc toàn cơ sở): thêm endpoints dưới `OwnerVenueController` (`GET/POST/DELETE /api/owner/venues/{venueId}/blocks`).
   - Khi tạo `CourtBlock`: kiểm tra không chồng lấn đơn `PENDING`/`CONFIRMED` đang hoạt động (trả lỗi rõ để Chủ sân chủ động hủy đơn có lý do trước, tránh tự ý đè lên khách đã trả tiền); lưu `CourtBlock` và phát sự kiện `EventType = "BLOCKED"` qua `BookingHub`. Khi xóa `CourtBlock`: phát `EventType = "RELEASED"`.
   - `GetAvailabilityAsync` nạp cả `Bookings`, `ActiveSoftHolds` và `CourtBlocks`: ô bị khóa hiển thị trạng thái riêng `BLOCKED` (`IsAvailable = false`), hoàn toàn **không tính vào doanh thu** trong `OwnerBookingService` và `OwnerOperationsService`.

### Luồng 3: Đơn Vãng lai, Đơn Cố định Chọn Ngày Tháng, Liên kết SĐT & Xuất Bill
1. **Chuẩn hóa & Liên kết SĐT (`PhoneNormalizer` + `IPhoneBookingLinker`):**
   - Quy ước chuẩn hóa: bỏ khoảng trắng/dấu gạch, chuyển đầu `+84` hoặc `84` thành `0` (VD: `+84 912 345 678` → `0912345678`).
   - **Khi Chủ sân tạo đơn lẻ (`CreateOwnerBookingAsync`):** Nhận `CustomerName`, `CustomerPhone`, `CourtId`, `StartTime`, `EndTime`, `Status`, `Note`.
     - Tra `Users` theo SĐT chuẩn hóa: nếu tìm thấy `matchedUser` → gán `BookerId = matchedUser.Id`; nếu chưa có → `BookerId = null`.
     - Luôn lưu `CreatedByOwnerId = ownerId`, `CustomerName`, `CustomerPhone`. (Tên trên bill `CustomerName` giữ nguyên đúng tên chủ sân nhập, độc lập với `matchedUser.FullName`).
   - **Khi Người dùng đăng ký mới (`AuthService.RegisterAsync`) hoặc lần đầu thêm SĐT khi `User.Phone` đang trống (`UserProfileService.UpdateProfileAsync`):**
     - Chuẩn hóa SĐT, kiểm tra không trùng với tài khoản khác (nhờ filtered unique index `UX_Users_phone`), lưu `User.Phone` và gọi `LinkUnclaimedBookingsByPhoneAsync(user.Id, normalizedPhone)`: tìm toàn bộ `Booking` và `MonthlyContract` có `BookerId == null && CustomerPhone == normalizedPhone` để gán `BookerId = user.Id`.
     - Nếu user **đổi từ SĐT đã có sang SĐT khác** về sau: vẫn kiểm tra trùng, nhưng **không tự động chiếm thêm đơn chưa có chủ** của SĐT mới; các đơn cũ đã gắn `BookerId` giữ nguyên lịch sử thuộc về user.
   - **Xem lịch sử (`GetMyBookingsAsync`):** Chỉ truy vấn theo `b.BookerId == userId` *(quyết định kỹ thuật — tránh mọi rủi ro lộ đơn nếu dữ liệu cũ có trùng SĐT)* → người dùng thấy đầy đủ cả đơn tự đặt online lẫn đơn lẻ / từng buổi của đơn cố định do chủ sân tạo đã được liên kết!
   - **CRM Khách hàng (`GetCustomersAsync`) & Thống nhất doanh thu *(quyết định kỹ thuật)*:**
     - CRM gom cả đơn lẻ lẫn đơn cố định theo `CustomerPhone` chuẩn hóa (hoặc `BookerId`), hiển thị tổng số buổi hiệu lực, tổng chi tiêu và trạng thái *"Đã liên kết tài khoản"* vs *"Khách chưa có tài khoản"*.
     - Thống nhất nguồn sự thật doanh thu giữa `OwnerBookingService` và `OwnerOperationsService`: doanh thu tiền sân tính theo tổng `TotalPrice` của các `Booking` `CONFIRMED`/`COMPLETED` không bị hủy (vì mỗi buổi đơn cố định là 1 `Booking` lẻ mang `perSlotPrice`, nên hủy lẻ 1 buổi tự phản ánh chính xác mà không tính trùng).
2. **Đơn Cố định Chọn Nhiều Ngày Cụ thể trên Lịch Tháng (`CreateMonthlyContractAsync`):**
   - Mở rộng `CreateMonthlyContractDto` nhận thêm `SelectedDates: List<DateTime>?` (ưu tiên nếu được gửi lên; vẫn hỗ trợ `DaysOfWeek` + `StartDate`/`EndDate` cho tương thích ngược).
   - Chủ sân chọn sân con + khung giờ (`StartHour`–`EndHour`) + click chọn các ngày cụ thể trên lịch tháng + nhập `CustomerName`, `CustomerPhone`, tổng tiền (hoặc tự tính theo `PriceRule` từng ngày rồi cho chủ sân chỉnh tay).
   - Backend kiểm tra trùng lịch với cả `Bookings` và `CourtBlocks` dưới transaction/app-lock cho toàn bộ ngày đã chọn; tạo 1 `MonthlyContract` (lưu `SelectedDatesJson`, `CustomerPhone`, `BookerId` nếu khớp SĐT) + **N bản ghi `Booking` lẻ** có cùng `MonthlyContractId`, `CustomerName`, `CustomerPhone`, `BookerId`, `CreatedByOwnerId = ownerId`; phát sự kiện realtime `BOOKED` qua `BookingHub`.
   - Khi hủy toàn bộ `MonthlyContract` (`UpdateMonthlyContractStatusAsync(CANCELLED)`): nhận `CancelReason`, hủy các buổi tương lai qua chung luồng `IBookingCancellationSyncService` (tách kèo gắn các buổi đó nếu có), phát realtime `BookingHub` và bắn thông báo cho khách *(quyết định kỹ thuật)*.
   - Nhờ sinh thành nhiều `Booking` lẻ: chủ sân dễ dàng hủy/đổi/xác nhận từng buổi riêng lẻ, và Host (khi đã liên kết tài khoản theo SĐT) có thể chọn **từng buổi lẻ** để tạo Kèo đấu cộng đồng!
3. **Quản lý & Xuất Bill (`GET /api/bookings/{id}/invoice` & `GET /api/owner/venues/{venueId}/monthly-contracts/{id}/invoice`):**
   - Trả về `BookingInvoiceDto` chuẩn gồm: mã hóa đơn (`OrderNumber`), thông tin cơ sở (tên, địa chỉ, SĐT, ngân hàng/QR), tên khách trên bill (`CustomerName`) + SĐT (`CustomerPhone`), chi tiết sân/khung giờ, giá gốc, giảm giá voucher, tiền sân (`CourtAmount`), danh sách **Dịch vụ / POS đính kèm (`PosItems`, `PosAmount` — đọc tự động từ `PosOrders` có `BookingId == booking.Id` trạng thái `PENDING`/`PAID`, loại `CANCELLED`; hiện trả mảng rỗng & `0đ` nếu chưa phát sinh POS)**, tổng cộng (`GrandTotal`), trạng thái thanh toán & ảnh bill chuyển khoản (`ReceiptUrl`).
   - Với hóa đơn `MonthlyContract`: liệt kê đầy đủ danh sách các buổi con (kèm trạng thái hiệu lực/đã hủy), hiển thị giá hợp đồng gốc, tổng thực thu các buổi còn hiệu lực và gom `PosOrders` gắn vào các buổi con nếu có *(quyết định kỹ thuật)*.
   - Giao diện Frontend tạo component tái sử dụng `BookingInvoiceModal` hỗ trợ xem đẹp chuẩn hóa đơn, in (`window.print()` với `@media print` sạch) hoặc tải ảnh/chia sẻ cho khách.

### Luồng 4: Kèo đấu & Tự động Tách Thành Sân Ngoài Khi Booking Bị Hủy
1. **Tạo kèo (`CreateMatchAsync`):**
   - Giữ cơ chế `BookingId` tùy chọn (có thể chọn bất kỳ Booking hợp lệ của user — kể cả buổi thuộc đơn cố định do chủ sân tạo đã liên kết SĐT — hoặc nhập tay sân ngoài).
   - Khi tạo từ `BookingId`: kiểm tra `booking.Status != "CANCELLED"`, chỉ `booking.BookerId == userId` mới được tạo.
   - `MatchDto` trả thêm `BookingStatus` (`CONFIRMED`, `PENDING`, `HOLDING`, hoặc `null` nếu sân ngoài) để UI hiển thị nhãn rõ ràng: *"Sân đã xác nhận"* / *"Chờ sân duyệt bill"* / *"Sân ngoài hệ thống"*.
2. **Quy tắc Tách Kèo Khi Booking Bị Hủy (do Chủ sân hoặc chính Host hủy):**
   - Chạy trong cùng transaction hủy booking (`IBookingCancellationSyncService` hoặc helper dùng chung cho cả `BookingService.CancelBookingAsync` và `OwnerBookingService.UpdateBookingStatusAsync`):
   - Tìm `Match` có `BookingId == booking.Id` và `Status` chưa phải `CANCELLED`/`COMPLETED`.
   - Sao chép snapshot thông tin sân/giờ hiện tại sang các trường custom của `Match`:
     - `CustomVenueName = venue.Name`, `CustomCourtName = court.CourtName`, `CustomStartTime = booking.StartTime`, `CustomEndTime = booking.EndTime` (giữ nguyên `Province`/`District` nếu đã có).
   - Đặt `match.BookingId = null` và `match.DetachedFromBookingReason = cancelReason ?? "Đơn đặt sân đã bị hủy"`.
   - Kèo **giữ nguyên trạng thái `OPEN`/`FULL` và toàn bộ danh sách thành viên**, trở thành **kèo sân ngoài hệ thống** (tự động mở quyền cho Host chỉnh sửa lại địa điểm/giờ mới trong `UpdateMatchAsync`).
   - Gửi thông báo realtime qua `NotificationService`:
     - Tới **Host**: *"Đơn sân đã bị hủy (Lý do: ...). Kèo '{Title}' đã được chuyển sang dạng sân ngoài hệ thống — vui lòng cập nhật sân mới hoặc hủy kèo."*
     - Tới **toàn bộ người chơi đã được duyệt (`APPROVED`)**: *"Lịch đặt sân gắn với kèo '{Title}' vừa bị hủy. Kèo đang chờ Host cập nhật lại địa điểm/giờ chơi mới."*

### Luồng 5: Thẻ Kèo (Ẩn/Hiện Số lượng), Bảng Tiêu chí Duyệt Tự động & Uy tín Sống
1. **Ẩn / Hiện số lượng `10/16` (`ShowPlayerCount`):**
   - Trên `CreateMatchDto` / `UpdateMatchDto` / `MatchDto` thêm `ShowPlayerCount` (mặc định `true`).
   - Khi trả `MatchDto` (truyền thêm `viewerUserId?` vào `GetAllMatchesAsync` / `GetMatchByIdAsync` / `MatchDtoMapper`):
     - Nếu `match.ShowPlayerCount == true` **HOẶC** `viewerUserId == match.HostId` **HOẶC** viewer là Admin → trả đủ `CurrentPlayers`, `MaxPlayers`, `Players`.
     - Nếu `match.ShowPlayerCount == false` và người xem là khách/người chơi thường → trả `CurrentPlayers = null`, `MaxPlayers = null` (hoặc giữ cờ `IsFull = currentTotal >= maxPlayers` và chỉ trả `Players` rút gọn gồm bản ghi của chính viewer để viewer biết trạng thái xin vào của mình!).
   - Thẻ `MatchCard2` hiển thị: khi công khai hiện `10/16 người`; khi ẩn hiện nhãn `"Còn chỗ"` / `"Đã đủ chỗ"`.
2. **Bảng Tiêu chí Duyệt Tự động (`ApprovalMode` + `ApprovalCriteriaJson`):**
   - Cấu trúc `MatchApprovalCriteria` (deserialize từ `ApprovalCriteriaJson`, dễ mở rộng thêm tiêu chí mới về sau):
     ```json
     {
       "requireSkillMatch": true,
       "minExperienceMonths": 6,
       "minTrustScore": 85,
       "minCompletedMatches": 3,
       "requireGenderMatch": false,
       "fallbackToManual": true
     }
     ```
     *(Mỗi trường là tùy chọn — `null` hoặc `false` nghĩa là Host không tick tiêu chí đó. Trường `minSelfRatedScore` giữ mở dự phòng trong CSDL/JSON cho giai đoạn sau; ở V1 so khớp trình độ dùng **thang 7 bậc chuẩn**: `NEWBIE`, `YẾU`, `TB YẾU`, `TB`, `TB+`, `TB Khá`, `Khá`.)*
   - Tạo dịch vụ thuần Application **`IMatchAutoApprovalEvaluator`** đánh giá người xin vào theo `ApprovalMode`:
     - `MANUAL` → luôn vào `PENDING` chờ Host duyệt tay.
     - `AUTO_ALL` → tự động vào `APPROVED` ngay nếu còn chỗ (tự cập nhật `Match.Status = FULL` nếu đủ `MaxPlayers` + bắn thông báo cho Host & người chơi).
     - `AUTO_CRITERIA` → kiểm tra lần lượt từng tiêu chí Host đã tick:
       - `requireSkillMatch`: đối chiếu `User.SportsLevel` (thuộc 1 trong 7 bậc chuẩn) với danh sách bậc yêu cầu tương ứng theo `User.Gender` (`MaleSkillLevels` / `FemaleSkillLevels`, hoặc hợp của cả 2 nếu không phân biệt giới tính).
       - Các tiêu chí còn lại: `ExperienceMonths >= minExperienceMonths`, `TrustScore >= minTrustScore`, `CompletedMatchesCount >= minCompletedMatches`, và khớp `Gender` nếu bật `requireGenderMatch`.
       - **Đạt tất cả tiêu chí đã tick** → tự động `APPROVED` ngay lập tức + lưu ghi chú vào `MatchPlayer.AutoApprovalNotes`.
       - **Không đạt ít nhất 1 tiêu chí** → nếu `fallbackToManual == true` thì chuyển sang `PENDING` chờ Host duyệt tay kèm lưu snapshot các tiêu chí chưa đạt vào `MatchPlayer.AutoApprovalNotes` để Host thấy ngay; nếu `fallbackToManual == false` thì trả `BadRequest` nêu rõ tiêu chí chưa đạt (và nhắc người chơi cập nhật hồ sơ nếu thiếu thông tin).
3. **Cập nhật sống `TrustScore`, `NoShowCount`, `CompletedMatchesCount` *(quyết định kỹ thuật chống lệch điểm)*:**
   - **Điểm danh (`MatchService.UpdateAttendanceAsync`):** Chặn điểm danh trên kèo `CANCELLED`, `COMPLETED` hoặc khi chưa tới giờ bắt đầu kèo (`StartTime > VietnamTime.Now`). Trong thời gian kèo diễn ra/chưa hoàn tất, Host thoải mái chuyển qua lại giữa `ATTENDED`, `NO_SHOW`, `APPROVED` mà chưa cộng/trừ điểm ngay.
   - **Chốt điểm 1 lần duy nhất khi Hoàn tất kèo (`MatchService.CompleteMatchAsync`):**
     - Chỉ áp dụng cho tài khoản thành viên thật (bỏ qua khách ngoài `IsGuest`).
     - Thành viên đang ở `APPROVED` (chưa bị Host đánh `NO_SHOW`) tự động chốt thành `ATTENDED`.
     - Với mỗi `ATTENDED`: cộng `TrustScore` (`Math.Min(100.0, TrustScore + 2.0)`), tăng `CompletedMatchesCount` (+1).
     - Với mỗi `NO_SHOW`: trừ `TrustScore` (`Math.Max(0.0, TrustScore - 10.0)`), tăng `NoShowCount` (+1).
     - Bản thân **Host** được tăng `CompletedMatchesCount` (+1).
     - Chuyển `Match.Status = COMPLETED` và khóa chỉnh sửa điểm danh (tránh hoàn toàn lỗi lệch điểm khi chạm trần `100.0` và chống cày điểm ảo).
   - Hiển thị `TrustScore`, `NoShowCount`, `CompletedMatchesCount`, `ExperienceMonths`, `SportsLevel` (7 bậc) trong màn hình hồ sơ cá nhân & trong danh sách người xin vào kèo của Host.

### Luồng 6: Trách nhiệm Admin & Khiếu nại Sân Vi phạm
1. **Lưu vết duyệt Owner:** `AdminService.ApproveOwnerRequestAsync` / `RejectOwnerRequestAsync` ghi rõ `ReviewedByAdminId` và `ReviewedAt` trên `OwnerProfile` và `Venue` + ghi `ActivityLog`.
2. **Luồng Khiếu nại / Báo cáo vi phạm (`VenueReport`):**
   - Backend: `VenueReportController` (`/api/reports`) với:
     - User: `POST /api/reports` (gửi khiếu nại sân gắn `VenueId` hoặc góp ý chung khi `VenueId == null`; tùy chọn `BookingId`/`MatchId` + ảnh bằng chứng; bắt buộc `BookingId` thuộc về user khi `Category == UNFAIR_CANCEL`; chặn spam tạo trùng phiếu đang `OPEN`/`INVESTIGATING` cùng `(ReporterId, VenueId, BookingId, Category)`), `GET /api/reports/my`.
     - Admin: `GET /api/admin/reports` (lọc theo `status`, `venueId`, `category`), `PUT /api/admin/reports/{id}` (cập nhật trạng thái `INVESTIGATING`/`RESOLVED`/`DISMISSED` + `AdminNote` → tự gửi thông báo cho người báo cáo).
   - Frontend User: Hoàn thiện 2 màn hình đang trống [FeedbackPage.tsx](file:///d:/IT/HK2_Y4/Graduation_Project/Frontend/user/src/pages/profile/FeedbackPage.tsx) (form gửi phản ánh/khiếu nại có chọn loại góp ý chung hoặc báo cáo sân/đơn đặt & upload ảnh) và [MyFeedbacksPage.tsx](file:///d:/IT/HK2_Y4/Graduation_Project/Frontend/user/src/pages/profile/MyFeedbacksPage.tsx) (theo dõi trạng thái & phản hồi của Admin), đồng thời đặt nút *"Báo cáo vi phạm"* từ chi tiết sân & chi tiết đơn đã bị hủy.
   - Frontend Admin: Thêm mục **"Khiếu nại & Vi phạm"** trên sidebar Admin Portal để tra cứu, xem ảnh bằng chứng, phản hồi và dẫn thẳng tới thao tác đình chỉ sân.
3. **Đình chỉ sân vi phạm có trách nhiệm (`PATCH /api/admin/venues/{venueId}/status`):**
   - Tách rõ trạng thái **`SUSPENDED`** do Admin áp đặt (khác với `INACTIVE` do Chủ sân tự tạm ngưng): khi sân ở trạng thái `SUSPENDED`, Chủ sân **không thể tự mở lại sân**, không thể tự bật lại `AllowOnlineBooking` và không thể tạo đơn mới; chỉ Admin mới được gỡ đình chỉ *(quyết định kỹ thuật)*.
   - Khi Admin chuyển sân sang `SUSPENDED` (bắt buộc nhập `SuspendReason`): lưu `SuspendReason`, `SuspendedAt`, `SuspendedByAdminId`, đặt `AllowOnlineBooking = false`, ẩn sân khỏi tìm kiếm công khai, và **giữ nguyên trạng thái** các đơn `PENDING`/`CONFIRMED` sắp diễn ra (`StartTime > VietnamTime.Now`) đồng thời **gửi thông báo sân bị đình chỉ** tới toàn bộ khách có đơn sắp tới và tới Chủ sân.
   - Khi Admin gỡ đình chỉ (`SUSPENDED` → `ACTIVE`): xóa cờ đình chỉ, giữ `AllowOnlineBooking = false` để Chủ sân chủ động rà soát lịch rồi tự bật lại *(quyết định kỹ thuật)*.

---

## 7. Lộ trình Triển khai (5 Waves Độc lập — Code, Test & Nghiệm thu Từng Phần)

Mỗi Wave đều khép kín từ DB/Backend → Unit Tests → Frontend, tránh sửa dở dang lan man toàn repo:

| Wave | Trọng tâm | Thay đổi chính (BE / FE) | Kiểm chứng hoàn thành |
|---|---|---|---|
| **Wave 1** | **Nền móng DB & Core Utilities** | Cập nhật Entities (`Venue`, `OwnerProfile`, `Booking`, `MonthlyContract`, `Match`, `MatchPlayer`, `User`), tạo `CourtBlock` & `VenueReport`, cập nhật `MyDbContext` (gồm filtered unique index `UX_Users_phone`), tạo EF Core Migration, viết `PhoneNormalizer`, cập nhật DI & Unit Tests cũ. | `dotnet build` & toàn bộ 163+ unit tests pass; migration apply sạch lên SQL Server. |
| **Wave 2** | **Đặt sân Bill bắt buộc, Hủy có lý do, Bật/Tắt Online, Khóa khung giờ & Xuất Bill** | BE: `BookingService` (bắt buộc bill + chỉ tự hủy khi `HOLDING`), `OwnerBookingService` (hủy có lý do + thống nhất doanh thu), `VenueManagementService` (`AllowOnlineBooking`), `CourtBlockService`, `BookingInvoice` API (sẵn mục POS). FE User: bắt buộc up bill ở `BookingPaymentPage`, modal *"Hủy đặt lịch"* hướng dẫn liên hệ chủ sân ở `MyBookingsPage`, modal hủy có lý do ở `BookingsPage`, bật/tắt online & quản lý khóa khung giờ ở Owner, `BookingInvoiceModal`. | Demo end-to-end 2 tab realtime + up bill khóa slot + hủy có lý do trả slot + khóa khung giờ + xuất Bill. |
| **Wave 3** | **Liên kết SĐT xuyên suốt & Đơn cố định chọn ngày trên lịch tháng** | BE: `IPhoneBookingLinker` tích hợp vào `OwnerBookingService`, `OwnerOperationsService`, `AuthService`, `UserProfileService` (chỉ auto-link lúc đăng ký mới & lần đầu thêm SĐT khi đang trống); nâng cấp `CreateMonthlyContractAsync` hỗ trợ `SelectedDates` + đồng bộ CRM gộp đơn cố định. FE User: Calendar multi-date picker ở `OwnerMonthlyBookingsPage`, form nhập SĐT + Tên bill khi tạo đơn vãng lai, cập nhật `OwnerCustomersPage` & `MyBookingsPage`. | Chủ sân tạo đơn lẻ & đơn cố định theo SĐT → khách đăng ký SĐT đó thấy ngay toàn bộ đơn & tạo được kèo từ buổi cố định. |
| **Wave 4** | **Kèo đấu xác thực, Tách kèo khi hủy sân, Ẩn/Hiện số lượng, Bảng tiêu chí Duyệt tự động & Uy tín sống** | BE: `IBookingCancellationSyncService`, `IMatchAutoApprovalEvaluator` (thang 7 bậc + bảng tiêu chí tick chọn + `MatchPlayer.AutoApprovalNotes`), cập nhật `MatchService` (`ShowPlayerCount` DTO masking, chốt `TrustScore`/`NoShowCount`/`CompletedMatchesCount` 1 lần tại `CompleteMatchAsync`), cập nhật `UserProfileService` (`Gender`, `ExperienceMonths`, `SportsLevel` 7 bậc). FE User: UI `CreateMatchPage` (toggle ẩn số lượng + bảng tiêu chí tick chọn), `MatchCard2`, `MatchDetailPage`, `UserProfile` (chọn 7 bậc chuẩn). | Chủ sân hủy booking → kèo tự chuyển sân ngoài + báo thành viên; test đủ 3 chế độ duyệt + bảng tiêu chí; hoàn tất kèo cập nhật điểm uy tín thật. |
| **Wave 5** | **Trách nhiệm Admin, Khiếu nại vi phạm & Kiểm thử tổng thể** | BE: `VenueReportService` & `VenueReportController` (`VenueId` nullable + chống spam), lưu vết duyệt Owner & trạng thái `SUSPENDED` có lý do + giữ nguyên đơn và bắn cảnh báo khách/chủ sân trong `AdminService` + chặn Owner tự mở lại khi `SUSPENDED`. FE User: hoàn thiện `FeedbackPage`, `MyFeedbacksPage`, nút báo cáo vi phạm. FE Admin: thêm trang Khiếu nại & dialog đình chỉ sân có lý do. Đồng bộ `docs/BAO_CAO_DU_AN.md` & `graphify update .`. | Luồng báo cáo vi phạm User → Admin xử lý → đình chỉ sân cảnh báo khách/chủ sân chạy trọn vẹn; toàn bộ BE tests + FE builds pass. |

---

## 8. Phần Giao cho Bước Lập Kế hoạch & Triển khai (Left to the Builder)

- Tên mã lỗi chi tiết trong `ErrorCodes.cs` và thông điệp dịch tương ứng trong `Localization/messages.json`.
- Chi tiết cấu trúc component UI, CSS Modules (không viết inline CSS phức tạp) và định dạng print stylesheet cho `BookingInvoiceModal`.
- Chiến lược tách test files theo từng Wave trong `Backend/test/SportConnect.UnitTests` và bộ seed data demo sau khi hoàn tất Wave 5.
- Tối ưu chi tiết truy vấn EF Core (batch loading tránh N+1) tương đồng với chuẩn kiến trúc đã áp dụng ở các Waves SOLID trước.
