using BookingPlatform.Data;
using BookingPlatform.Helpers;
using BookingPlatform.Models.Entities;
using BookingPlatform.Models.ViewModels;
using BookingPlatform.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = DbSeeder.RoleAdmin)]
public class BookingsController(ApplicationDbContext db, IBookingService bookingService) : Controller
{
    public async Task<IActionResult> Index(BookingFilterViewModel filter)
    {
        var query = db.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Service)
            .Include(b => b.Specialist).ThenInclude(s => s.User)
            .ApplyFilter(filter)
            .OrderByDescending(b => b.StartAt);

        var vm = new BookingListViewModel
        {
            Filter = filter,
            Result = await query.ToPagedAsync(filter.Page, 15),
            ShowKeyword = true,
            ServiceOptions = await db.Services.OrderBy(s => s.Name)
                .Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToListAsync(),
            SpecialistOptions = await db.Specialists.OrderBy(s => s.User.FullName)
                .Select(s => new SelectListItem(s.User.FullName, s.Id.ToString())).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, BookingStatus status, string? returnUrl)
    {
        var result = await bookingService.ChangeStatusAsync(id, status);
        TempData[result.Success ? "Success" : "Error"] = result.Success
            ? $"Lịch #{id}: {BookingRules.Label(status)}."
            : result.Error;

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }
}
