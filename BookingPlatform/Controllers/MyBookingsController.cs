using BookingPlatform.Data;
using BookingPlatform.Helpers;
using BookingPlatform.Models.Entities;
using BookingPlatform.Models.ViewModels;
using BookingPlatform.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Controllers;

// Khách hàng: xem, đổi giờ, hủy lịch hẹn + lịch sử có bộ lọc
[Authorize(Roles = DbSeeder.RoleCustomer)]
public class MyBookingsController(
    ApplicationDbContext db,
    IBookingService bookingService,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(BookingFilterViewModel filter)
    {
        var uid = userManager.GetUserId(User);
        var query = db.Bookings
            .Include(b => b.Service)
            .Include(b => b.Specialist).ThenInclude(s => s.User)
            .Where(b => b.CustomerId == uid)
            .ApplyFilter(filter)
            .OrderByDescending(b => b.StartAt);

        var vm = new BookingListViewModel
        {
            Filter = filter,
            Result = await query.ToPagedAsync(filter.Page, 8),
            ServiceOptions = await db.Services.OrderBy(s => s.Name)
                .Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToListAsync(),
            SpecialistOptions = await db.Specialists.OrderBy(s => s.User.FullName)
                .Select(s => new SelectListItem(s.User.FullName, s.Id.ToString())).ToListAsync()
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Reschedule(int id)
    {
        var uid = userManager.GetUserId(User);
        var booking = await db.Bookings
            .Include(b => b.Service)
            .Include(b => b.Specialist).ThenInclude(s => s.User)
            .FirstOrDefaultAsync(b => b.Id == id && b.CustomerId == uid);
        if (booking is null) return NotFound();

        if (!BookingRules.CustomerCanChange(booking))
        {
            TempData["Error"] = $"Lịch hẹn này không thể đổi giờ (chỉ đổi trước giờ hẹn {BookingRules.MinHoursBeforeChange} tiếng).";
            return RedirectToAction(nameof(Index));
        }
        return View(new RescheduleViewModel { Booking = booking, Days = BookingController.NextDays() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(int id, DateTime? newStartAt)
    {
        if (newStartAt is null)
        {
            TempData["Error"] = "Vui lòng chọn khung giờ mới.";
            return RedirectToAction(nameof(Reschedule), new { id });
        }

        var result = await bookingService.RescheduleAsync(id, userManager.GetUserId(User)!, newStartAt.Value);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Reschedule), new { id });
        }
        TempData["Success"] = $"Đã đổi lịch sang {Fmt.When(newStartAt.Value)}. Lịch hẹn đang chờ xác nhận lại.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        var result = await bookingService.CancelByCustomerAsync(id, userManager.GetUserId(User)!, reason);
        TempData[result.Success ? "Success" : "Error"] = result.Success ? "Đã hủy lịch hẹn." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
