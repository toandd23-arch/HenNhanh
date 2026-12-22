using BookingPlatform.Data;
using BookingPlatform.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Services;

public interface ISlotService
{
    /// <summary>
    /// Trả về các giờ bắt đầu còn trống của chuyên viên cho 1 dịch vụ trong 1 ngày.
    /// excludeBookingId: bỏ qua chính lịch hẹn đang đổi giờ (để nó không tự "va" với chính nó).
    /// </summary>
    Task<List<DateTime>> GetAvailableSlotsAsync(int specialistId, int serviceId, DateOnly date, int? excludeBookingId = null);
}

public class SlotService(ApplicationDbContext db) : ISlotService
{
    private const int StepMinutes = 15; // bước nhảy giữa các khung giờ: 08:00, 08:15, 08:30...

    public async Task<List<DateTime>> GetAvailableSlotsAsync(int specialistId, int serviceId, DateOnly date, int? excludeBookingId = null)
    {
        var duration = await db.Services
            .Where(s => s.Id == serviceId)
            .Select(s => (int?)s.DurationMinutes)
            .FirstOrDefaultAsync();
        if (duration is null) return [];
        var length = TimeSpan.FromMinutes(duration.Value);

        var shifts = await db.WorkingHours
            .Where(w => w.SpecialistId == specialistId && w.DayOfWeek == date.DayOfWeek)
            .OrderBy(w => w.StartTime)
            .ToListAsync();
        if (shifts.Count == 0) return [];

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        // Lịch hẹn đang chiếm chỗ: mọi trạng thái trừ "Đã hủy"
        var busy = await db.Bookings
            .Where(b => b.SpecialistId == specialistId
                        && b.Status != BookingStatus.Cancelled
                        && b.StartAt < dayEnd && b.EndAt > dayStart
                        && (excludeBookingId == null || b.Id != excludeBookingId))
            .Select(b => new { b.StartAt, b.EndAt })
            .ToListAsync();

        var offs = await db.TimeOffs
            .Where(t => t.SpecialistId == specialistId && t.StartAt < dayEnd && t.EndAt > dayStart)
            .Select(t => new { t.StartAt, t.EndAt })
            .ToListAsync();

        var now = DateTime.Now;
        var result = new List<DateTime>();

        foreach (var shift in shifts)
        {
            var slot = date.ToDateTime(shift.StartTime);
            var shiftEnd = date.ToDateTime(shift.EndTime);

            while (slot + length <= shiftEnd)
            {
                var end = slot + length;
                // Hai khoảng [A1, A2) và [B1, B2) chồng nhau khi: A1 < B2 && B1 < A2
                var overlap = busy.Any(b => slot < b.EndAt && b.StartAt < end)
                           || offs.Any(t => slot < t.EndAt && t.StartAt < end);

                if (!overlap && slot > now)
                    result.Add(slot);

                slot = slot.AddMinutes(StepMinutes);
            }
        }
        return result;
    }
}
