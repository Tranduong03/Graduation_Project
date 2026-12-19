# Tiến độ Onboarding — SportConnect

> Đánh dấu `[x]` sau khi người học xác nhận hoàn thành từng mục.

## Giai đoạn 0 - Bức tranh tổng thể
- [ ] Đọc README, tài liệu có sẵn, file solution (.sln), package.json
- [ ] Liệt kê cây thư mục cấp 1-2 của toàn repo (backend, frontend, infra, docs)
- [ ] Xác định tech stack thực tế: version .NET, DB, ORM, thư viện chính cả BE và FE
- [ ] Cách chạy dự án local: biến môi trường, database, lệnh chạy BE/FE
- [ ] Vẽ sơ đồ kiến trúc tổng thể: FE <-> API <-> DB <-> dịch vụ ngoài (payment, email, storage...)
- [ ] Rà nhanh: README/tài liệu có khớp với code thực tế không, biến môi trường FE/BE có khớp không

## Giai đoạn 1 - Backend: Cấu trúc & điểm khởi đầu
- [ ] Danh sách project trong solution và quan hệ phụ thuộc giữa chúng
- [ ] Kiến trúc đang dùng (Clean/Onion/N-layer/Vertical Slice...) và dấu hiệu nhận biết
- [ ] Program.cs / Startup: đăng ký DI, middleware pipeline, thứ tự middleware
- [ ] Cấu hình: appsettings, Options pattern, secrets
- [ ] Authentication/Authorization: JWT/cookie/Identity, role, policy
- [ ] Quy ước đặt tên và tổ chức thư mục/namespace có nhất quán không

## Giai đoạn 2 - Backend: Domain & dữ liệu
- [ ] Các Entity chính (Booking, Resource/Room/Service, Customer, Payment, Schedule/Slot...) và quan hệ
- [ ] DbContext, Fluent API/configurations, migrations (chỉ đọc cái quan trọng)
- [ ] Enum/trạng thái booking và state machine (Pending -> Confirmed -> Cancelled...)
- [ ] Vẽ ERD từ code thực tế
- [ ] Seed data, index, constraint quan trọng
- [ ] Entity/cấu hình có chỗ nào lệch nhau không (nullable, độ dài, kiểu ngày giờ/UTC)

## Giai đoạn 3 - Backend: Business logic & API
- [ ] Tầng Application/Service: cách tổ chức use case (service, handler, command/query)
- [ ] DTO, validation (FluentValidation/DataAnnotations), mapping
- [ ] Controllers/Minimal API endpoints: liệt kê toàn bộ route kèm mục đích
- [ ] Xử lý lỗi toàn cục, response format chuẩn, logging
- [ ] Background jobs, cache, tích hợp dịch vụ ngoài (nếu có)
- [ ] Rà tính nhất quán: tên route, HTTP verb/status code, response format, validation giữa các endpoint

## Giai đoạn 4 - Trace luồng nghiệp vụ end-to-end (backend)
- [ ] Tìm kiếm / kiểm tra availability
- [ ] Tạo booking (bao gồm chống double-booking / concurrency)
- [ ] Thanh toán và xác nhận
- [ ] Hủy / đổi lịch / hoàn tiền
- [ ] Thông báo (email/SMS/notification)
- [ ] Luồng phân quyền admin vs user

## Giai đoạn 5 - Frontend: Cấu trúc & nền tảng
- [ ] Kiến trúc Frontend thực tế (`Frontend/user` Vite SPA vs `Frontend/admin` Next.js App Router)
- [ ] Layout, routing, route groups, proxy/middleware
- [ ] Phân biệt Server Component và Client Component trong `Frontend/admin`; chỗ nào dùng `"use client"`
- [ ] Cấu hình: `vite.config.ts`, `next.config.mjs`, biến môi trường, alias import
- [ ] Styling và thư viện UI (Mantine / Tailwind / shadcn...)
- [ ] Quy ước đặt tên file/component/thư mục có nhất quán không

## Giai đoạn 6 - Frontend: Dữ liệu, state & tính năng
- [ ] API client/lớp gọi backend, xử lý token và lỗi
- [ ] Cách fetch dữ liệu (TanStack Query, server fetch, ...)
- [ ] State management (Context / Zustand...) và state nào ở đâu
- [ ] Form và validation (React Hook Form / Zod...)
- [ ] Luồng đăng nhập, bảo vệ route
- [ ] Các trang chính: danh sách, chi tiết, form đặt chỗ, thanh toán, lịch sử booking, trang admin
- [ ] Thư mục components: component dùng chung vs component theo tính năng
- [ ] Rà tính nhất quán: cách fetch data, xử lý loading/error, type dùng chung

## Giai đoạn 7 - Trace luồng end-to-end FE <-> BE
- [ ] Luồng "đặt booking": từ click nút trên UI -> request -> API -> DB -> response -> cập nhật UI
- [ ] Đối chiếu contract giữa FE và BE (type/interface FE vs DTO BE)
- [ ] CORS, cookie/token, xử lý lỗi và loading state
- [ ] Bảng đối chiếu field/enum/format ngày giờ giữa FE và BE

## Giai đoạn 8 - Chất lượng & vận hành
- [ ] Test hiện có (unit/integration/e2e): cách chạy, mức độ bao phủ
- [ ] Docker, CI/CD, môi trường dev/staging/prod
- [ ] Logging, monitoring, health check

## Giai đoạn 9 - Tổng kết
- [ ] Tóm tắt 1 trang: kiến trúc, luồng chính, quy ước đặt tên và tổ chức code
- [ ] Bảng thuật ngữ nghiệp vụ (glossary)
- [ ] Tổng kết `docs/INCONSISTENCIES.md`
- [ ] Danh sách điểm lạ/nợ kỹ thuật/rủi ro phát hiện được
- [ ] 3 bài tập thực hành tăng dần độ khó
