namespace BookingPlatform.Models.Entities;

// Ca làm việc lặp lại hằng tuần. Một ngày có thể có nhiều ca (sáng, chiều)
public class WorkingHour
{
    public int Id { get; set; }
    public int SpecialistId { get; set; }
    public Specialist Specialist { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

// Ngày nghỉ / khoảng thời gian bận đột xuất -> không sinh khung giờ đặt lịch
public class TimeOff
{
    public int Id { get; set; }
    public int SpecialistId { get; set; }
    public Specialist Specialist { get; set; } = null!;

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string? Reason { get; set; }
}
