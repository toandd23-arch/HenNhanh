using System.ComponentModel.DataAnnotations;
using BookingPlatform.Models.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BookingPlatform.Models.ViewModels;

public class DashboardViewModel
{
    public int TodayCount { get; set; }
    public int PendingCount { get; set; }
    public int Next7DaysCount { get; set; }
    public decimal MonthRevenue { get; set; }
    public double MonthNoShowRate { get; set; }
    public int ServiceCount { get; set; }
    public int SpecialistCount { get; set; }
    public int CustomerCount { get; set; }
    public List<Booking> PendingBookings { get; set; } = [];
    public List<Booking> TodayBookings { get; set; } = [];
}

public class SpecialistCreateViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [Display(Name = "Email đăng nhập")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    [Display(Name = "Mật khẩu ban đầu")]
    public string Password { get; set; } = "";

    [Display(Name = "Chức danh")]
    public string? Title { get; set; }

    [Display(Name = "Giới thiệu")]
    public string? Bio { get; set; }

    public List<int> SelectedServiceIds { get; set; } = [];

    [ValidateNever] public List<Service> AllServices { get; set; } = [];
}

public class SpecialistEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = "";

    [Display(Name = "Email đăng nhập")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    [Display(Name = "Số điện thoại")]
    public string? Phone { get; set; }

    [Display(Name = "Chức danh")]
    public string? Title { get; set; }

    [Display(Name = "Giới thiệu")]
    public string? Bio { get; set; }

    [Display(Name = "Đang nhận lịch")]
    public bool IsActive { get; set; }

    public List<int> SelectedServiceIds { get; set; } = [];

    [ValidateNever] public List<Service> AllServices { get; set; } = [];
}

public record ServiceChecklistModel(List<Service> All, List<int> Selected);

public class ScheduleViewModel
{
    public Specialist Specialist { get; set; } = null!;
    public List<WorkingHour> WorkingHours { get; set; } = [];
    public List<TimeOff> TimeOffs { get; set; } = [];
}
