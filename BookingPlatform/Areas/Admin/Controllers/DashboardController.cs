using BookingPlatform.Data;
using BookingPlatform.Models.Entities;
using BookingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = DbSeeder.RoleAdmin)]
public class DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    // Thống kê cơ bản. Biểu đồ (Chart.js) + tỷ lệ sử dụng chuyên viên: phần nâng cao, làm tiếp
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var nextMonth = monthStart.AddMonths(1);

        var monthDone = await db.Bookings.CountAsync(b => b.StartAt >= monthStart && b.StartAt < nextMonth
                                                          && b.Status == BookingStatus.Completed);
        var monthNoShow = await db.Bookings.CountAsync(b => b.StartAt >= monthStart && b.StartAt < nextMonth
                                                            && b.Status == BookingStatus.NoShow);

        var vm = new DashboardViewModel
        {
            TodayCount = await db.Bookings.CountAsync(b => b.StartAt >= today && b.StartAt < tomorrow
                                                           && b.Status != BookingStatus.Cancelled),
            PendingCount = await db.Bookings.CountAsync(b => b.Status == BookingStatus.Pending && b.StartAt >= DateTime.Now),
            Next7DaysCount = await db.Bookings.CountAsync(b => b.StartAt >= today && b.StartAt < today.AddDays(7)
                                                               && b.Status != BookingStatus.Cancelled),
            MonthRevenue = await db.Bookings
                .Where(b => b.StartAt >= monthStart && b.StartAt < nextMonth && b.Status == BookingStatus.Completed)
                .SumAsync(b => b.Price),
            MonthNoShowRate = monthDone + monthNoShow == 0 ? 0 : monthNoShow * 100.0 / (monthDone + monthNoShow),
            ServiceCount = await db.Services.CountAsync(s => s.IsActive),
            SpecialistCount = await db.Specialists.CountAsync(s => s.IsActive),
            CustomerCount = (await userManager.GetUsersInRoleAsync(DbSeeder.RoleCustomer)).Count,
            PendingBookings = await db.Bookings
                .Include(b => b.Customer).Include(b => b.Service).Include(b => b.Specialist).ThenInclude(s => s.User)
                .Where(b => b.Status == BookingStatus.Pending && b.StartAt >= DateTime.Now)
                .OrderBy(b => b.StartAt).Take(8).ToListAsync(),
            TodayBookings = await db.Bookings
                .Include(b => b.Customer).Include(b => b.Service).Include(b => b.Specialist).ThenInclude(s => s.User)
                .Where(b => b.StartAt >= today && b.StartAt < tomorrow && b.Status != BookingStatus.Cancelled)
                .OrderBy(b => b.StartAt).ToListAsync()
        };
        return View(vm);
    }
}
