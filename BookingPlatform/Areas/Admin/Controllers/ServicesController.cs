using BookingPlatform.Data;
using BookingPlatform.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = DbSeeder.RoleAdmin)]
public class ServicesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int? categoryId)
    {
        var query = db.Services.Include(s => s.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(s => s.Name.Contains(q.Trim()));
        if (categoryId is int cid) query = query.Where(s => s.CategoryId == cid);

        ViewBag.Q = q;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = new SelectList(await db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId);
        return View(await query.OrderBy(s => s.Category.Name).ThenBy(s => s.Name).ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await LoadCategoriesAsync();
        return View("Form", new Service());
    }

    public async Task<IActionResult> Edit(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null) return NotFound();
        await LoadCategoriesAsync();
        return View("Form", service);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Service model)
    {
        if (!ModelState.IsValid)
        {
            await LoadCategoriesAsync();
            return View("Form", model);
        }

        if (model.Id == 0)
        {
            db.Services.Add(model);
        }
        else
        {
            var existing = await db.Services.FindAsync(model.Id);
            if (existing is null) return NotFound();
            existing.Name = model.Name;
            existing.Description = model.Description;
            existing.DurationMinutes = model.DurationMinutes;
            existing.Price = model.Price;            // lịch hẹn cũ giữ giá đã chốt (Booking.Price)
            existing.CategoryId = model.CategoryId;
            existing.IsActive = model.IsActive;
        }
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã lưu dịch vụ.";
        return RedirectToAction(nameof(Index));
    }

    // Không xóa cứng dịch vụ (để giữ lịch sử đặt hẹn), chỉ bật / tắt
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service is null) return NotFound();
        service.IsActive = !service.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = service.IsActive ? $"Đã mở lại \"{service.Name}\"." : $"Đã ngừng \"{service.Name}\".";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCategoriesAsync() =>
        ViewBag.Categories = new SelectList(await db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
}
