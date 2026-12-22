using BookingPlatform.Data;
using BookingPlatform.Helpers;
using BookingPlatform.Models.Entities;
using BookingPlatform.Models.ViewModels;
using BookingPlatform.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Controllers;

// Luồng đặt lịch 4 bước: Dịch vụ -> Chuyên viên -> Thời gian -> Xác nhận
public class BookingController(
    ApplicationDbContext db,
    ISlotService slotService,
    IBookingService bookingService,
    UserManager<ApplicationUser> userManager) : Controller
{
    public const int DaysAhead = 14; // cho đặt trước tối đa 14 ngày

    // Bước 2: chọn chuyên viên
    public async Task<IActionResult> ChooseSpecialist(int serviceId)
    {
        var service = await db.Services.Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        if (service is null) return NotFound();

        var specialists = await db.Specialists.Include(s => s.User)
            .Where(s => s.IsActive && s.SpecialistServices.Any(x => x.ServiceId == serviceId))
            .OrderBy(s => s.User.FullName)
            .ToListAsync();

        return View(new ChooseSpecialistViewModel { Service = service, Specialists = specialists });
    }

    // Bước 3: chọn ngày + giờ
    public async Task<IActionResult> ChooseTime(int serviceId, int specialistId)
    {
        var service = await db.Services.Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);
        var specialist = await db.Specialists.Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == specialistId && s.IsActive
                                   && s.SpecialistServices.Any(x => x.ServiceId == serviceId));
        if (service is null || specialist is null) return NotFound();

        return View(new ChooseTimeViewModel { Service = service, Specialist = specialist, Days = NextDays() });
    }

    // API trả khung giờ trống (gọi bằng fetch từ wwwroot/js/booking.js)
    [HttpGet]
    public async Task<IActionResult> Slots(int serviceId, int specialistId, DateOnly date, int? excludeBookingId = null)
    {
        // chỉ chủ lịch hẹn mới được "loại trừ" lịch hẹn của mình khi đổi giờ
        if (excludeBookingId is int bid)
        {
            var uid = userManager.GetUserId(User);
            var owns = uid != null && await db.Bookings.AnyAsync(b => b.Id == bid && b.CustomerId == uid);
            if (!owns) excludeBookingId = null;
        }

        var list = await slotService.GetAvailableSlotsAsync(specialistId, serviceId, date, excludeBookingId);
        return Json(list.Select(x => new { value = x.ToString("yyyy-MM-ddTHH:mm:ss"), label = x.ToString("HH:mm") }));
    }

    // Bước 4: xác nhận
    [HttpGet, Authorize(Roles = DbSeeder.RoleCustomer)]
    public async Task<IActionResult> Confirm(int serviceId, int specialistId, DateTime startAt)
    {
        var vm = new ConfirmBookingViewModel { ServiceId = serviceId, SpecialistId = specialistId, StartAt = startAt };
        if (!await FillConfirmAsync(vm)) return NotFound();

        var free = await slotService.GetAvailableSlotsAsync(specialistId, serviceId, DateOnly.FromDateTime(startAt));
        if (!free.Contains(startAt))
        {
            TempData["Error"] = "Khung giờ bạn chọn không còn trống, vui lòng chọn giờ khác.";
            return RedirectToAction(nameof(ChooseTime), new { serviceId, specialistId });
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = DbSeeder.RoleCustomer)]
    public async Task<IActionResult> Confirm(ConfirmBookingViewModel vm)
    {
        var customerId = userManager.GetUserId(User)!;
        var result = await bookingService.CreateAsync(customerId, vm.SpecialistId, vm.ServiceId, vm.StartAt, vm.Note);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(ChooseTime), new { serviceId = vm.ServiceId, specialistId = vm.SpecialistId });
        }
        return RedirectToAction(nameof(Success), new { id = result.Booking!.Id });
    }

    [Authorize(Roles = DbSeeder.RoleCustomer)]
    public async Task<IActionResult> Success(int id)
    {
        var uid = userManager.GetUserId(User);
        var booking = await db.Bookings
            .Include(b => b.Service)
            .Include(b => b.Specialist).ThenInclude(s => s.User)
            .FirstOrDefaultAsync(b => b.Id == id && b.CustomerId == uid);
        if (booking is null) return NotFound();
        return View(booking);
    }

    // ===== Helpers =====
    public static List<DateOnly> NextDays()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return Enumerable.Range(0, DaysAhead).Select(i => today.AddDays(i)).ToList();
    }

    private async Task<bool> FillConfirmAsync(ConfirmBookingViewModel vm)
    {
        vm.Service = await db.Services.Include(s => s.Category).FirstOrDefaultAsync(s => s.Id == vm.ServiceId && s.IsActive);
        vm.Specialist = await db.Specialists.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == vm.SpecialistId && s.IsActive);
        return vm.Service is not null && vm.Specialist is not null;
    }
}
