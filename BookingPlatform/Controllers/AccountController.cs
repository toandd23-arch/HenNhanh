using BookingPlatform.Data;
using BookingPlatform.Models.Entities;
using BookingPlatform.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookingPlatform.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    // ===== Đăng ký (chỉ dành cho khách hàng; chuyên viên do Admin tạo) =====
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);

        var user = new ApplicationUser
        {
            UserName = vm.Email.Trim(),
            Email = vm.Email.Trim(),
            FullName = vm.FullName.Trim(),
            PhoneNumber = vm.Phone
        };

        var result = await userManager.CreateAsync(user, vm.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError("", TranslateIdentityError(e));
            return View(vm);
        }

        await userManager.AddToRoleAsync(user, DbSeeder.RoleCustomer);
        await signInManager.SignInAsync(user, isPersistent: false);
        TempData["Success"] = "Tạo tài khoản thành công. Chào mừng bạn!";
        return LocalRedirectOrHome(returnUrl);
    }

    // ===== Đăng nhập =====
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);

        var result = await signInManager.PasswordSignInAsync(vm.Email.Trim(), vm.Password, vm.RememberMe, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            ModelState.AddModelError("", "Tài khoản tạm khóa do đăng nhập sai nhiều lần. Thử lại sau 5 phút.");
            return View(vm);
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
            return View(vm);
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        var user = await userManager.FindByEmailAsync(vm.Email.Trim());
        if (user is not null && await userManager.IsInRoleAsync(user, DbSeeder.RoleAdmin))
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        if (user is not null && await userManager.IsInRoleAsync(user, DbSeeder.RoleSpecialist))
            return RedirectToAction("Index", "Appointments", new { area = "Specialist" });

        return RedirectToAction("Index", "Home");
    }

    // ===== Đăng xuất =====
    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ===== Hồ sơ cá nhân =====
    [HttpGet, Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        return View(new ProfileViewModel { FullName = user.FullName, Email = user.Email ?? "", Phone = user.PhoneNumber });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Profile(ProfileViewModel vm)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        vm.Email = user.Email ?? "";
        if (!ModelState.IsValid) return View(vm);

        user.FullName = vm.FullName.Trim();
        user.PhoneNumber = vm.Phone;
        await userManager.UpdateAsync(user);
        await signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Đã cập nhật hồ sơ.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet, Authorize]
    public IActionResult ChangePassword() => View();

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await userManager.ChangePasswordAsync(user, vm.CurrentPassword, vm.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError("", TranslateIdentityError(e));
            return View(vm);
        }
        await signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Đổi mật khẩu thành công.";
        return RedirectToAction(nameof(Profile));
    }

    public IActionResult AccessDenied() => View();

    // ===== Helpers =====
    private IActionResult LocalRedirectOrHome(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");

    private static string TranslateIdentityError(IdentityError e) => e.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Email này đã được đăng ký.",
        "PasswordMismatch" => "Mật khẩu hiện tại không đúng.",
        "PasswordTooShort" => "Mật khẩu quá ngắn.",
        "PasswordRequiresDigit" => "Mật khẩu phải có ít nhất 1 chữ số.",
        "InvalidEmail" => "Email không hợp lệ.",
        _ => e.Description
    };
}
