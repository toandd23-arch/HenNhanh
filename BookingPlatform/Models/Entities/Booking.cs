namespace BookingPlatform.Models.Entities;

public class Booking
{
    public int Id { get; set; }

    public string CustomerId { get; set; } = "";
    public ApplicationUser Customer { get; set; } = null!;

    public int SpecialistId { get; set; }
    public Specialist Specialist { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }          // = StartAt + thời lượng dịch vụ
    public decimal Price { get; set; }           // chốt giá tại thời điểm đặt
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }

    // Optimistic concurrency: 2 người cùng sửa 1 lịch hẹn thì người sau bị báo lỗi
    public byte[] RowVersion { get; set; } = null!;
}
