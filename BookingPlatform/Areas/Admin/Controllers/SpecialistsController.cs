using BookingPlatform.Data;
using BookingPlatform.Models.Entities;
using BookingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = DbSeeder.RoleAdmin)]
public class SpecialistsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.Specialists
            .Include(s => s.User)
            .Include(s => s.SpecialistServices).ThenInclude(x => x.Service)
            .Include(s => s.WorkingHours)
            .OrderBy(s => s.User.FullName)
            .ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Create() =>
        View(new SpecialistCreateViewModel { AllServices = await AllServicesAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SpecialistCreateViewModel vm)
    {
        if (await userManager.FindByEmailAsync(vm.Email.Trim()) is not null)
            ModelState.AddModelError(nameof(vm.Email), "Email đã được sử dụng");

        if (!ModelState.IsValid)
        {
            vm.AllServices = await AllServicesAsync();
            return View(vm);
        }

        var user = new ApplicationUser
        {
            UserName = vm.Email.Trim(),
            Email = vm.Email.Trim(),
            FullName = vm.FullName.Trim(),
            PhoneNumber = vm.Phone,
            EmailConfirmed = true
        };
        var created = await userManager.CreateAsync(user, vm.Password);
        if (!created.Succeeded)
        {
            foreach (var e in created.Errors) ModelState.AddModelError("", e.Description);
            vm.AllServices = await AllServicesAsync();
            return View(vm);
        }
        await userManager.AddToRoleAsync(user, DbSeeder.RoleSpecialist);

        var specialist = new Specialist
        {
            UserId = user.Id,
            Title = vm.Title,
            Bio = vm.Bio,
            SpecialistServices = vm.SelectedServiceIds.Distinct()
                .Select(id => new SpecialistService { ServiceId = id }).ToList()
        };
        db.Specialists.Add(specialist);
        await db.SaveChangesAsync();

        TempData["Success"] = $"Đã tạo chuyên viên {user.FullName}. Chuyên viên đăng nhập để tự thiết lập lịch làm việc.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var s = await db.Specialists.Include(x => x.User).Include(x => x.SpecialistServices)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (s is null) return NotFound();

        return View(new SpecialistEditViewModel
        {
            Id = s.Id,
            FullName = s.User.FullName,
            Email = s.User.Email ?? "",
            Phone = s.User.PhoneNumber,
            Title = s.Title,
            Bio = s.Bio,
            IsActive = s.IsActive,
            SelectedServiceIds = s.SpecialistServices.Select(x => x.ServiceId).ToList(),
            AllServices = await AllServicesAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SpecialistEditViewModel vm)
    {
        var s = await db.Specialists.Include(x => x.User).Include(x => x.SpecialistServices)
            .FirstOrDefaultAsync(x => x.Id == vm.Id);
        if (s is null) return NotFound();

        if (!ModelState.IsValid)
        {
            vm.Email = s.User.Email ?? "";
            vm.AllServices = await AllServicesAsync();
            return View(vm);
        }

        s.User.FullName = vm.FullName.Trim();
        s.User.PhoneNumber = vm.Phone;
        s.Title = vm.Title;
        s.Bio = vm.Bio;
        s.IsActive = vm.IsActive;

        // Cập nhật phân công dịch vụ theo kiểu so sánh khác biệt (thêm cái mới, bỏ cái không chọn)
        var selected = vm.SelectedServiceIds.Distinct().ToHashSet();
        foreach (var link in s.SpecialistServices.Where(x => !selected.Contains(x.ServiceId)).ToList())
            s.SpecialistServices.Remove(link);
        foreach (var serviceId in selected.Where(id => s.SpecialistServices.All(x => x.ServiceId != id)))
            s.SpecialistServices.Add(new SpecialistService { SpecialistId = s.Id, ServiceId = serviceId });

        await db.SaveChangesAsync();
        TempData["Success"] = "Đã cập nhật chuyên viên.";
        return RedirectToAction(nameof(Index));
    }

    private Task<List<Service>> AllServicesAsync() =>
        db.Services.Include(s => s.Category).Where(s => s.IsActive)
            .OrderBy(s => s.Category.Name).ThenBy(s => s.Name).ToListAsync();
}
