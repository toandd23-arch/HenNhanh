using BookingPlatform.Data;
using BookingPlatform.Helpers;
using BookingPlatform.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Services;

public record BookingResult(bool Success, string? Error, Booking? Booking = null)
{
    public static BookingResult Fail(string message) => new(false, message);
    public static BookingResult Ok(Booking booking) => new(true, null, booking);
}

public interface IBookingService
{
    Task<BookingResult> CreateAsync(string customerId, int specialistId, int serviceId, DateTime startAt, string? note);
    Task<BookingResult> RescheduleAsync(int bookingId, string customerId, DateTime newStartAt);
    Task<BookingResult> CancelByCustomerAsync(int bookingId, string customerId, string? reason);

    /// <summary>Nhân viên / admin đổi trạng thái. onlySpecialistId != null: chỉ được đổi lịch của chuyên viên đó.</summary>
    Task<BookingResult> ChangeStatusAsync(int bookingId, BookingStatus newStatus, int? onlySpecialistId = null, string? reason = null);
}

/*
 * CHỐNG TRÙNG LỊCH KHI NHIỀU NGƯỜI ĐẶT ĐỒNG THỜI
 * ------------------------------------------------
 * Nếu chỉ "kiểm tra còn trống -> lưu", hai request chạy song song đều thấy trống và đều lưu => trùng lịch.
 * Unique index cũng không đủ vì thời lượng dịch vụ khác nhau (09:00-10:00 vẫn chồng 09:30-10:30).
 *
 * Giải pháp: mở transaction, gọi sp_getapplock khóa theo TỪNG chuyên viên, rồi mới kiểm tra + lưu.
 * Request thứ 2 cho cùng chuyên viên phải đợi request 1 commit; khi tới lượt nó sẽ thấy giờ đã bị chiếm.
 * Đặt lịch với chuyên viên khác không bị ảnh hưởng. Khóa tự nhả khi transaction commit / rollback.
 */
public class BookingService(ApplicationDbContext db, ISlotService slots) : IBookingService
{
    public async Task<BookingResult> CreateAsync(string customerId, int specialistId, int serviceId, DateTime startAt, string? note)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null) return BookingResult.Fail("Dịch vụ không tồn tại hoặc đã ngừng cung cấp.");

        var specialistOk = await db.Specialists.AnyAsync(s => s.Id == specialistId && s.IsActive
            && s.SpecialistServices.Any(x => x.ServiceId == serviceId));
        if (!specialistOk) return BookingResult.Fail("Chuyên viên không thực hiện dịch vụ này.");

        var endAt = startAt.AddMinutes(service.DurationMinutes);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await AcquireSpecialistLockAsync(specialistId);

            // Kiểm tra lại BÊN TRONG khóa
            if (!await IsSlotFreeAsync(specialistId, serviceId, startAt, null))
                return BookingResult.Fail("Khung giờ này vừa có người đặt hoặc không còn khả dụng. Vui lòng chọn giờ khác.");

            if (await CustomerHasOverlapAsync(customerId, startAt, endAt, null))
                return BookingResult.Fail("Bạn đã có một lịch hẹn khác trùng khung giờ này.");

            var booking = new Booking
            {
                CustomerId = customerId,
                SpecialistId = specialistId,
                ServiceId = serviceId,
                StartAt = startAt,
                EndAt = endAt,
                Price = service.Price,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                Status = BookingStatus.Pending
            };
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return BookingResult.Ok(booking);
        }
        catch (SqlException)
        {
            return BookingResult.Fail("Hệ thống đang bận, vui lòng thử lại sau vài giây.");
        }
    }

    public async Task<BookingResult> RescheduleAsync(int bookingId, string customerId, DateTime newStartAt)
    {
        var booking = await db.Bookings.Include(b => b.Service)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);
        if (booking is null) return BookingResult.Fail("Không tìm thấy lịch hẹn.");
        if (!BookingRules.CustomerCanChange(booking))
            return BookingResult.Fail($"Chỉ được đổi giờ lịch đang chờ hoặc đã xác nhận, và trước giờ hẹn ít nhất {BookingRules.MinHoursBeforeChange} tiếng.");
        if (newStartAt == booking.StartAt)
            return BookingResult.Fail("Bạn đang chọn đúng giờ cũ.");

        var newEnd = newStartAt.AddMinutes(booking.Service.DurationMinutes);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await AcquireSpecialistLockAsync(booking.SpecialistId);

            if (!await IsSlotFreeAsync(booking.SpecialistId, booking.ServiceId, newStartAt, booking.Id))
                return BookingResult.Fail("Khung giờ mới không còn trống. Vui lòng chọn giờ khác.");

            if (await CustomerHasOverlapAsync(customerId, newStartAt, newEnd, booking.Id))
                return BookingResult.Fail("Bạn đã có một lịch hẹn khác trùng khung giờ này.");

            booking.StartAt = newStartAt;
            booking.EndAt = newEnd;
            booking.Status = BookingStatus.Pending; // đổi giờ thì cần xác nhận lại
            booking.UpdatedAt = DateTime.Now;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return BookingResult.Ok(booking);
        }
        catch (DbUpdateConcurrencyException)
        {
            return BookingResult.Fail("Lịch hẹn vừa được cập nhật bởi người khác. Vui lòng tải lại trang.");
        }
        catch (SqlException)
        {
            return BookingResult.Fail("Hệ thống đang bận, vui lòng thử lại sau vài giây.");
        }
    }

    public async Task<BookingResult> CancelByCustomerAsync(int bookingId, string customerId, string? reason)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customerId);
        if (booking is null) return BookingResult.Fail("Không tìm thấy lịch hẹn.");
        if (!BookingRules.CustomerCanChange(booking))
            return BookingResult.Fail($"Chỉ được hủy trước giờ hẹn ít nhất {BookingRules.MinHoursBeforeChange} tiếng.");

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTime.Now;
        booking.CancelReason = string.IsNullOrWhiteSpace(reason) ? "Khách hủy" : reason.Trim();
        booking.UpdatedAt = DateTime.Now;

        return await SaveAsync(booking);
    }

    public async Task<BookingResult> ChangeStatusAsync(int bookingId, BookingStatus newStatus, int? onlySpecialistId = null, string? reason = null)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId);
        if (booking is null) return BookingResult.Fail("Không tìm thấy lịch hẹn.");

        if (onlySpecialistId is not null && booking.SpecialistId != onlySpecialistId)
            return BookingResult.Fail("Bạn không có quyền cập nhật lịch hẹn này.");

        if (!BookingRules.CanTransition(booking.Status, newStatus))
            return BookingResult.Fail($"Không thể chuyển từ \"{BookingRules.Label(booking.Status)}\" sang \"{BookingRules.Label(newStatus)}\".");

        if (BookingRules.RequiresStarted(newStatus) && booking.StartAt > DateTime.Now)
            return BookingResult.Fail("Lịch hẹn chưa tới giờ nên chưa thể ghi nhận kết quả.");

        booking.Status = newStatus;
        booking.UpdatedAt = DateTime.Now;
        if (newStatus == BookingStatus.Cancelled)
        {
            booking.CancelledAt = DateTime.Now;
            booking.CancelReason = string.IsNullOrWhiteSpace(reason) ? "Nhân viên hủy" : reason.Trim();
        }

        return await SaveAsync(booking);
    }

    // ===== Helpers =====

    private async Task<BookingResult> SaveAsync(Booking booking)
    {
        try
        {
            await db.SaveChangesAsync();
            return BookingResult.Ok(booking);
        }
        catch (DbUpdateConcurrencyException)
        {
            return BookingResult.Fail("Lịch hẹn vừa được cập nhật bởi người khác. Vui lòng tải lại trang.");
        }
    }

    private async Task<bool> IsSlotFreeAsync(int specialistId, int serviceId, DateTime startAt, int? excludeBookingId)
    {
        var available = await slots.GetAvailableSlotsAsync(specialistId, serviceId, DateOnly.FromDateTime(startAt), excludeBookingId);
        return available.Contains(startAt);
    }

    private Task<bool> CustomerHasOverlapAsync(string customerId, DateTime start, DateTime end, int? excludeBookingId) =>
        db.Bookings.AnyAsync(b => b.CustomerId == customerId
                                  && b.Status != BookingStatus.Cancelled
                                  && (excludeBookingId == null || b.Id != excludeBookingId)
                                  && b.StartAt < end && start < b.EndAt);

    private async Task AcquireSpecialistLockAsync(int specialistId)
    {
        var resource = $"booking_specialist_{specialistId}";
        await db.Database.ExecuteSqlInterpolatedAsync($@"
            DECLARE @result INT;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                                         @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @result < 0 THROW 50001, N'Không lấy được khóa đặt lịch', 1;");
    }
}
