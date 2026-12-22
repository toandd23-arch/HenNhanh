using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace BookingPlatform.Models.Entities;

public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
    [StringLength(100)]
    [Display(Name = "Tên danh mục")]
    public string Name { get; set; } = "";

    [StringLength(500)]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [ValidateNever]
    public ICollection<Service> Services { get; set; } = new List<Service>();
}
