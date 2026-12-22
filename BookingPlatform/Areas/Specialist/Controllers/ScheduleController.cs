using BookingPlatform.Data;
using BookingPlatform.Helpers;
using BookingPlatform.Models.Entities;
using BookingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Areas.SpecialistPanel.Controllers;

// Chuyên viên tự quản lý ca làm việc hằng tuần + ngày nghỉ
[Area("Specialist"), Authorize(Roles = DbSeeder.RoleSpecialist)]
public class ScheduleController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var me = await CurrentSpecialistAsync();
        if (me is null) return Forbid();

        var vm = new ScheduleViewModel
        {
            Specialist = me,
            WorkingHours = await db.WorkingHours.Where(w => w.SpecialistId == me.Id)
                .OrderBy(w => w.DayOfWeek).ThenBy(w => w.StartTime).ToListAsync(),
            TimeOffs = await db.TimeOffs.Where(t => t.SpecialistId == me.Id && t.EndAt >= DateTime.Now)
                .OrderBy(t => t.StartAt).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddShift(DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime)
    {
        var me = await CurrentSpecialistAsync();
        if (me is null) return Forbid();

        if (endTime <= startTime)
        {
            TempData["Error"] = "Giờ kết thúc phải sau giờ bắt đầu.";
            return RedirectToAction(nameof(Index));
        }

        var overlap = await db.WorkingHours.AnyAsync(w => w.SpecialistId == me.Id && w.DayOfWeek == dayOfWeek
                                                          && w.StartTime < endTime && startTime < w.EndTime);
        if (overlap)
        {
            TempData["Error"] = $"Ca mới bị chồng với một ca đã có trong {Fmt.Day(dayOfWeek)}.";
            return RedirectToAction(nameof(Index));
        }

        db.WorkingHours.Add(new WorkingHour { SpecialistId = me.Id, DayOfWeek = dayOfWeek, StartTime = startTime, EndTime = endTime });
        await db.SaveChangesAsync();
        TempData["Success"] = $"Đã thêm ca {Fmt.Time(startTime)} - {Fmt.Time(endTime)} vào {Fmt.Day(dayOfWeek)}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteShift(int id)
    {
        var me = await CurrentSpecialistAsync();
        if (me is null) return Forbid();

        var shift = await db.WorkingHours.FirstOrDefaultAsync(w => w.Id == id && w.SpecialistId == me.Id);
        if (shift is null) return NotFound();
        db.WorkingHours.Remove(shift);
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa ca làm việc. Các lịch hẹn đã đặt trước đó vẫn giữ nguyên.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTimeOff(DateTime startAt, DateTime endAt, string? reason)
    {
        var me = await CurrentSpecialistAsync();
        if (me is null) return Forbid();

        if (endAt <= startAt)
        {
            TempData["Error"] = "Thời điểm kết thúc phải sau thời điểm bắt đầu.";
            return RedirectToAction(nameof(Index));
        }

        db.TimeOffs.Add(new TimeOff { SpecialistId = me.Id, StartAt = startAt, EndAt = endAt, Reason = reason });
        await db.SaveChangesAsync();

        // Không tự hủy lịch khách đã đặt, chỉ cảnh báo để chuyên viên / admin xử lý
        var affected = await db.Bookings.CountAsync(b => b.SpecialistId == me.Id
            && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
            && b.StartAt < endAt && startAt < b.EndAt);

        TempData[affected > 0 ? "Error" : "Success"] = affected > 0
            ? $"Đã thêm lịch nghỉ, nhưng có {affected} lịch hẹn đang nằm trong khoảng này. Hãy liên hệ khách hoặc hủy các lịch đó."
            : "Đã thêm lịch nghỉ.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTimeOff(int id)
    {
        var me = await CurrentSpecialistAsync();
        if (me is null) return Forbid();

        var off = await db.TimeOffs.FirstOrDefaultAsync(t => t.Id == id && t.SpecialistId == me.Id);
        if (off is null) return NotFound();
        db.TimeOffs.Remove(off);
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa lịch nghỉ.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Models.Entities.Specialist?> CurrentSpecialistAsync()
    {
        var uid = userManager.GetUserId(User);
        return db.Specialists.Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == uid);
    }
}
