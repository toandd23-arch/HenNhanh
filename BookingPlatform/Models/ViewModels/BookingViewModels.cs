using BookingPlatform.Models.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookingPlatform.Models.ViewModels;

public record CategoryCard(int Id, string Name, string? Description, int ServiceCount);

public class HomeViewModel
{
    public List<CategoryCard> Categories { get; set; } = [];
    public List<Service> FeaturedServices { get; set; } = [];
    public int ServiceCount { get; set; }
    public int SpecialistCount { get; set; }
    public int BookingCount { get; set; }
}

public class ServiceListViewModel
{
    public string? Q { get; set; }
    public int? CategoryId { get; set; }
    public List<Category> Categories { get; set; } = [];
    public List<Service> Services { get; set; } = [];
}

public class ChooseSpecialistViewModel
{
    public Service Service { get; set; } = null!;
    public List<Specialist> Specialists { get; set; } = [];
}

public class ChooseTimeViewModel
{
    public Service Service { get; set; } = null!;
    public Specialist Specialist { get; set; } = null!;
    public List<DateOnly> Days { get; set; } = [];
}

public class ConfirmBookingViewModel
{
    public int ServiceId { get; set; }
    public int SpecialistId { get; set; }
    public DateTime StartAt { get; set; }
    public string? Note { get; set; }

    [ValidateNever] public Service? Service { get; set; }
    [ValidateNever] public Specialist? Specialist { get; set; }
}

public class RescheduleViewModel
{
    public Booking Booking { get; set; } = null!;
    public List<DateOnly> Days { get; set; } = [];
}

// ===== Lọc + phân trang lịch sử đặt hẹn (dùng chung cho khách, chuyên viên, admin) =====
public class BookingFilterViewModel
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int? ServiceId { get; set; }
    public int? SpecialistId { get; set; }
    public BookingStatus? Status { get; set; }
    public string? Keyword { get; set; }   // tên / email / SĐT khách (admin, chuyên viên)
    public int Page { get; set; } = 1;
}

public interface IPagedResult
{
    int Page { get; }
    int TotalPages { get; }
    int Total { get; }
}

public class PagedResult<T> : IPagedResult
{
    public List<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int Total { get; init; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

public class BookingListViewModel
{
    public BookingFilterViewModel Filter { get; set; } = new();
    public PagedResult<Booking> Result { get; set; } = new();
    public List<SelectListItem> ServiceOptions { get; set; } = [];
    public List<SelectListItem> SpecialistOptions { get; set; } = [];
    public bool ShowSpecialistFilter { get; set; } = true;
    public bool ShowKeyword { get; set; }
}
