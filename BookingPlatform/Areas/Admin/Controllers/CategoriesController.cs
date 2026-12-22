using BookingPlatform.Data;
using BookingPlatform.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = DbSeeder.RoleAdmin)]
public class CategoriesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.Categories.Include(c => c.Services).OrderBy(c => c.Name).ToListAsync();
        return View(list);
    }

    public IActionResult Create() => View("Form", new Category());

    public async Task<IActionResult> Edit(int id)
    {
        var category = await db.Categories.FindAsync(id);
        return category is null ? NotFound() : View("Form", category);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Category model)
    {
        if (await db.Categories.AnyAsync(c => c.Name == model.Name && c.Id != model.Id))
            ModelState.AddModelError(nameof(model.Name), "Tên danh mục đã tồn tại");
        if (!ModelState.IsValid) return View("Form", model);

        if (model.Id == 0)
        {
            db.Categories.Add(model);
        }
        else
        {
            var existing = await db.Categories.FindAsync(model.Id);
            if (existing is null) return NotFound();
            existing.Name = model.Name;
            existing.Description = model.Description;
        }
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã lưu danh mục.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.Include(c => c.Services).FirstOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound();
        if (category.Services.Count > 0)
        {
            TempData["Error"] = "Danh mục đang có dịch vụ, không thể xóa.";
            return RedirectToAction(nameof(Index));
        }
        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa danh mục.";
        return RedirectToAction(nameof(Index));
    }
}
