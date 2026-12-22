using System.Diagnostics;
using BookingPlatform.Data;
using BookingPlatform.Models;
using BookingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            Categories = await db.Categories
                .OrderBy(c => c.Id)
                .Select(c => new CategoryCard(c.Id, c.Name, c.Description, c.Services.Count(s => s.IsActive)))
                .ToListAsync(),
            FeaturedServices = await db.Services
                .Include(s => s.Category)
                .Where(s => s.IsActive)
                .OrderBy(s => s.Id)
                .Take(6)
                .ToListAsync(),
            ServiceCount = await db.Services.CountAsync(s => s.IsActive),
            SpecialistCount = await db.Specialists.CountAsync(s => s.IsActive),
            BookingCount = await db.Bookings.CountAsync()
        };
        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
