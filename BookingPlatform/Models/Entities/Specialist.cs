namespace BookingPlatform.Models.Entities;

// Chuyên viên = 1 tài khoản (role Specialist) + hồ sơ nghề nghiệp
public class Specialist
{
    public int Id { get; set; }

    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;

    public string? Title { get; set; }   // VD: "Bác sĩ da liễu", "Huấn luyện viên cá nhân"
    public string? Bio { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<SpecialistService> SpecialistServices { get; set; } = new List<SpecialistService>();
    public ICollection<WorkingHour> WorkingHours { get; set; } = new List<WorkingHour>();
    public ICollection<TimeOff> TimeOffs { get; set; } = new List<TimeOff>();
}

// Bảng trung gian n-n: chuyên viên được phân công dịch vụ nào
public class SpecialistService
{
    public int SpecialistId { get; set; }
    public Specialist Specialist { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
}
