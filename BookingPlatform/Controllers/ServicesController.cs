using BookingPlatform.Data;
using BookingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Controllers;

// Trang tìm kiếm dịch vụ công khai
public class ServicesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int? categoryId)
    {
        var query = db.Services.Include(s => s.Category).Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var k = q.Trim();
            query = query.Where(s => s.Name.Contains(k)
                                  || (s.Description != null && s.Description.Contains(k))
                                  || s.Category.Name.Contains(k));
        }
        if (categoryId is int cid)
            query = query.Where(s => s.CategoryId == cid);

        var vm = new ServiceListViewModel
        {
            Q = q,
            CategoryId = categoryId,
            Categories = await db.Categories.OrderBy(c => c.Id).ToListAsync(),
            Services = await query.OrderBy(s => s.Category.Name).ThenBy(s => s.Name).ToListAsync()
        };
        return View(vm);
    }
}
