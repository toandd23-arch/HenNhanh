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

// Lưu ý: namespace đặt là SpecialistPanel để không trùng tên với class entity "Specialist".
// Tên area vẫn là "Specialist" (khớp thư mục Areas/Specialist).
namespace BookingPlatform.Areas.SpecialistPanel.Controllers;

[Area("Specialist"), Authorize(Roles = DbSeeder.RoleSpecialist)]
public class AppointmentsController(
    ApplicationDbContext db,
    IBookingService bookingService,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(BookingFilterViewModel filter)
    {
        var me = await CurrentSpecialistAsync();
        if (me is null) return Forbid();

        // Mở trang lần đầu: mặc định xem từ hôm nay trở đi
        if (Request.Query.Count == 0) filter.FromDate = DateOnly.FromDateTime(DateTime.Today);

        var query = db.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Service)
            .Where(b => b.SpecialistId == me.Id)
            .ApplyFilter(filter)
            .OrderBy(b => b.StartAt);

        var vm = new BookingListViewModel
        {
            Filter = filter,
            Result = await query.ToPagedAsync(filter.Page, 15),
            ShowSpecialistFilter = false,
            ShowKeyword = true,
            ServiceOptions = await db.SpecialistServices.Where(x => x.SpecialistId == me.Id)
                .OrderBy(x => x.Service.Name)
                .Select(x => new SelectListItem(x.Service.Name, x.ServiceId.ToString())).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, BookingStatus status, string? returnUrl)
    {
        var me = await CurrentSpecialistAsync();
        if (me is null) return Forbid();

        // truyền me.Id để service chặn việc sửa lịch của chuyên viên khác
        var result = await bookingService.ChangeStatusAsync(id, status, me.Id);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? $"Lịch #{id}: {BookingRules.Label(status)}."
            : result.Error;

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    private Task<Models.Entities.Specialist?> CurrentSpecialistAsync()
    {
        var uid = userManager.GetUserId(User);
        return db.Specialists.FirstOrDefaultAsync(s => s.UserId == uid);
    }
}
