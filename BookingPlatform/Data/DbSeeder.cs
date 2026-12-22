using BookingPlatform.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Data;

public static class DbSeeder
{
    public const string RoleAdmin = "Admin";
    public const string RoleSpecialist = "Specialist";
    public const string RoleCustomer = "Customer";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        foreach (var role in new[] { RoleAdmin, RoleSpecialist, RoleCustomer })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await EnsureUserAsync(userManager, "admin@booking.local", "Quản trị viên", "0900000000", "Admin@123", RoleAdmin);
        await EnsureUserAsync(userManager, "khachhang@booking.local", "Nguyễn Minh Anh", "0912345678", "Customer@123", RoleCustomer);

        if (await db.Categories.AnyAsync()) return; // đã có dữ liệu mẫu

        // ===== Danh mục + dịch vụ mẫu (4 nhóm theo đề bài) =====
        var clinic = new Category { Name = "Phòng khám", Description = "Khám tổng quát, nha khoa, da liễu" };
        var beauty = new Category { Name = "Thẩm mỹ & Spa", Description = "Chăm sóc da, massage, làm tóc" };
        var fitness = new Category { Name = "Thể hình", Description = "Huấn luyện cá nhân, yoga, pilates" };
        var training = new Category { Name = "Đào tạo", Description = "Gia sư, luyện thi, kỹ năng" };
        db.Categories.AddRange(clinic, beauty, fitness, training);

        var serviceList = new List<Service>
        {
            new() { Category = clinic,   Name = "Khám da liễu",               DurationMinutes = 30, Price = 250000, Description = "Bác sĩ thăm khám, soi da và tư vấn phác đồ điều trị." },
            new() { Category = clinic,   Name = "Lấy cao răng và đánh bóng",  DurationMinutes = 45, Price = 300000, Description = "Làm sạch mảng bám, đánh bóng bề mặt răng." },
            new() { Category = beauty,   Name = "Chăm sóc da mặt cơ bản",     DurationMinutes = 60, Price = 450000, Description = "Làm sạch sâu, tẩy tế bào chết, đắp mặt nạ dưỡng ẩm." },
            new() { Category = beauty,   Name = "Massage body đá nóng",       DurationMinutes = 90, Price = 650000, Description = "Thư giãn cơ, giảm căng thẳng sau ngày làm việc." },
            new() { Category = fitness,  Name = "PT 1 kèm 1",                 DurationMinutes = 60, Price = 400000, Description = "Buổi tập cá nhân theo giáo án riêng, đo chỉ số trước và sau." },
            new() { Category = fitness,  Name = "Yoga trị liệu",              DurationMinutes = 60, Price = 300000, Description = "Cải thiện tư thế, giảm đau lưng và cổ vai gáy." },
            new() { Category = training, Name = "Luyện thi IELTS Speaking",   DurationMinutes = 60, Price = 350000, Description = "Luyện nói 1-1 với giáo viên, chấm theo tiêu chí band." },
            new() { Category = training, Name = "Tư vấn hướng nghiệp IT",     DurationMinutes = 45, Price = 200000, Description = "Định hướng lộ trình học, review CV và portfolio." },
        };
        db.Services.AddRange(serviceList);
        await db.SaveChangesAsync();

        // ===== Chuyên viên mẫu =====
        var specialistSeeds = new[]
        {
            ("bs.lan@booking.local",   "Trần Thị Lan",    "Bác sĩ da liễu",           "8 năm kinh nghiệm điều trị mụn và nám.", clinic),
            ("ktv.hoa@booking.local",  "Lê Thu Hòa",      "Kỹ thuật viên spa",        "Chứng chỉ chăm sóc da quốc tế CIDESCO.", beauty),
            ("pt.nam@booking.local",   "Phạm Hoàng Nam",  "Huấn luyện viên cá nhân",  "Chuyên giảm mỡ, tăng cơ cho người mới.", fitness),
            ("gv.trang@booking.local", "Đỗ Quỳnh Trang",  "Giảng viên IELTS 8.5",     "5 năm luyện thi IELTS và giao tiếp.", training),
        };

        foreach (var (email, name, title, bio, category) in specialistSeeds)
        {
            var user = await EnsureUserAsync(userManager, email, name, null, "Specialist@123", RoleSpecialist);
            var specialist = new Specialist { UserId = user.Id, Title = title, Bio = bio };

            foreach (var s in serviceList.Where(x => x.CategoryId == category.Id))
                specialist.SpecialistServices.Add(new SpecialistService { ServiceId = s.Id });

            // Thứ 2 -> Thứ 7: 08:00-12:00 và 13:30-17:30
            for (var d = DayOfWeek.Monday; d <= DayOfWeek.Saturday; d++)
            {
                specialist.WorkingHours.Add(new WorkingHour { DayOfWeek = d, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(12, 0) });
                specialist.WorkingHours.Add(new WorkingHour { DayOfWeek = d, StartTime = new TimeOnly(13, 30), EndTime = new TimeOnly(17, 30) });
            }
            db.Specialists.Add(specialist);
        }
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager,
        string email, string fullName, string? phone, string password, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                PhoneNumber = phone,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
