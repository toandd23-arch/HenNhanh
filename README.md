# Hẹn Nhanh – Nền tảng đặt lịch hẹn và đặt dịch vụ trực tuyến

Đồ án môn Application Development of Advanced Web.
ASP.NET Core MVC · .NET 10 · EF Core 10 · SQL Server LocalDB · ASP.NET Core Identity.

## Chạy lần đầu

1. Mở `BookingPlatform.slnx` bằng Visual Studio 2026. VS tự restore NuGet.
2. Mở **Tools → NuGet Package Manager → Package Manager Console**, chạy:
   ```
   Add-Migration InitialCreate
   Update-Database
   ```
3. Nhấn F5. Khi khởi động, app tự tạo 3 role, các tài khoản mẫu, 4 danh mục, 8 dịch vụ và 4 chuyên viên có sẵn lịch làm việc từ Thứ Hai đến Thứ Bảy.

Lỗi `PendingModelChangesWarning` nghĩa là đã sửa entity mà chưa tạo migration mới. Cách xử lý: chạy `Add-Migration TenMoTa` rồi `Update-Database`.

## Tài khoản mẫu

| Vai trò | Email | Mật khẩu |
|---|---|---|
| Admin | admin@booking.local | Admin@123 |
| Chuyên viên | bs.lan@booking.local, ktv.hoa@booking.local, pt.nam@booking.local, gv.trang@booking.local | Specialist@123 |
| Khách hàng | khachhang@booking.local | Customer@123 |

## Cấu trúc thư mục

```
Areas/Admin        Tổng quan, lịch hẹn, dịch vụ, danh mục, chuyên viên
Areas/Specialist   Lịch hẹn được giao, ca làm việc, ngày nghỉ
Controllers        Home, Account, Services (tìm kiếm), Booking (đặt lịch), MyBookings
Data               ApplicationDbContext, DbSeeder (dữ liệu mẫu)
Helpers            Fmt (định dạng VN), BookingRules (quy tắc trạng thái), bộ lọc + phân trang
Models/Entities    Category, Service, Specialist, SpecialistService, WorkingHour, TimeOff, Booking
Services           SlotService (tính giờ trống), BookingService (đặt / đổi / hủy, chống trùng lịch)
```

## Tiến độ (khoảng 65%)

### Đã xong (yêu cầu cơ bản)
- [x] Đăng ký, đăng nhập, đăng xuất, sửa hồ sơ, đổi mật khẩu; phân quyền 3 role Admin / Specialist / Customer
- [x] Quản lý dịch vụ: tên, thời lượng, giá, danh mục, bật/tắt (không xóa cứng để giữ lịch sử)
- [x] Quản lý danh mục
- [x] Quản lý chuyên viên: Admin tạo tài khoản, sửa hồ sơ, phân công dịch vụ, tạm ngừng
- [x] Lịch làm việc: chuyên viên tự thêm/xóa ca hằng tuần (chặn ca chồng nhau) và ngày nghỉ đột xuất
- [x] Tìm kiếm dịch vụ theo tên và danh mục; đặt lịch 4 bước: dịch vụ → chuyên viên → ngày giờ trống (AJAX) → xác nhận
- [x] Khách xem, đổi giờ, hủy lịch (chỉ được làm trước giờ hẹn 2 tiếng)
- [x] **Chống trùng lịch an toàn đồng thời**: transaction + `sp_getapplock` khóa theo từng chuyên viên (xem `Services/BookingService.cs`); `RowVersion` chống 2 người cùng sửa 1 lịch
- [x] Trạng thái Pending / Confirmed / Completed / Cancelled / NoShow, có sơ đồ chuyển trạng thái hợp lệ (`Helpers/BookingRules.cs`); chuyên viên chỉ sửa được lịch của mình
- [x] Lịch sử đặt hẹn có lọc theo khoảng ngày, dịch vụ, chuyên viên, trạng thái, khách hàng; có phân trang
- [x] Dashboard admin cơ bản: lịch hôm nay, số lịch chờ xác nhận, doanh thu tháng, tỷ lệ no-show tháng

### Chưa làm (yêu cầu nâng cao, nhóm làm tiếp)
- [ ] Lịch tương tác ngày/tuần/tháng cho chuyên viên và admin (gợi ý: FullCalendar, đọc dữ liệu từ một action trả JSON)
- [ ] Email xác nhận và nhắc lịch tự động (gợi ý: MailKit + Hangfire, tạo job nhắc trước 24h khi lịch được xác nhận)
- [ ] Thanh toán cọc hoặc toàn phần qua sandbox (VNPay / MoMo test) + chính sách hoàn tiền / phạt khi hủy sát giờ
- [ ] Đánh giá và nhận xét chuyên viên, dịch vụ (chỉ cho lịch đã Completed, mỗi lịch đánh giá 1 lần)
- [ ] Dashboard dạng biểu đồ: lịch theo ngày, tỷ lệ sử dụng thời gian chuyên viên, doanh thu theo dịch vụ (Chart.js)
- [ ] Tải file .ics để đồng bộ lịch cá nhân (Ical.Net)
- [ ] Xuất lịch làm việc và báo cáo doanh thu ra Excel / PDF (ClosedXML, QuestPDF)
- [ ] Admin tạo lịch hộ khách, khóa/mở tài khoản người dùng, quên mật khẩu qua email

## Ghi chú kỹ thuật

- Kiểm tra chồng giờ dùng công thức `A.Start < B.End && B.Start < A.End`.
- `Booking.Price` lưu giá tại thời điểm đặt, nên admin đổi giá dịch vụ sau đó không làm sai doanh thu cũ.
- Giao diện dùng Bootstrap 5 và font Be Vietnam Pro qua CDN, nên máy chạy demo cần có mạng.
