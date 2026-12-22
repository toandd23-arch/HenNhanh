using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BookingPlatform.Models.Entities;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên dịch vụ")]
    [StringLength(150)]
    [Display(Name = "Tên dịch vụ")]
    public string Name { get; set; } = "";

    [StringLength(1000)]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Range(5, 600, ErrorMessage = "Thời lượng từ 5 đến 600 phút")]
    [Display(Name = "Thời lượng (phút)")]
    public int DurationMinutes { get; set; } = 60;

    [Range(0, 1_000_000_000, ErrorMessage = "Giá không hợp lệ")]
    [Display(Name = "Giá (VNĐ)")]
    public decimal Price { get; set; }

    [Display(Name = "Đang hoạt động")]
    public bool IsActive { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục")]
    [Display(Name = "Danh mục")]
    public int CategoryId { get; set; }

    [ValidateNever]
    public Category Category { get; set; } = null!;

    [ValidateNever]
    public ICollection<SpecialistService> SpecialistServices { get; set; } = new List<SpecialistService>();
}
