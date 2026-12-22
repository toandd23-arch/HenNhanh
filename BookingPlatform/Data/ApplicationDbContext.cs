using BookingPlatform.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialist> Specialists => Set<Specialist>();
    public DbSet<SpecialistService> SpecialistServices => Set<SpecialistService>();
    public DbSet<WorkingHour> WorkingHours => Set<WorkingHour>();
    public DbSet<TimeOff> TimeOffs => Set<TimeOff>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // bắt buộc để Identity tạo bảng AspNetUsers, AspNetRoles...

        b.Entity<Category>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Description).HasMaxLength(500);
        });

        b.Entity<Service>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.HasOne(x => x.Category).WithMany(c => c.Services)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Specialist>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.Property(x => x.Title).HasMaxLength(150);
            e.Property(x => x.Bio).HasMaxLength(1000);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<SpecialistService>(e =>
        {
            e.HasKey(x => new { x.SpecialistId, x.ServiceId });
            e.HasOne(x => x.Specialist).WithMany(s => s.SpecialistServices).HasForeignKey(x => x.SpecialistId);
            e.HasOne(x => x.Service).WithMany(s => s.SpecialistServices).HasForeignKey(x => x.ServiceId);
        });

        b.Entity<WorkingHour>(e =>
        {
            e.HasOne(x => x.Specialist).WithMany(s => s.WorkingHours).HasForeignKey(x => x.SpecialistId);
            e.HasIndex(x => new { x.SpecialistId, x.DayOfWeek });
        });

        b.Entity<TimeOff>(e =>
        {
            e.Property(x => x.Reason).HasMaxLength(300);
            e.HasOne(x => x.Specialist).WithMany(s => s.TimeOffs).HasForeignKey(x => x.SpecialistId);
            e.HasIndex(x => new { x.SpecialistId, x.StartAt });
        });

        b.Entity<Booking>(e =>
        {
            e.Property(x => x.Price).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.CancelReason).HasMaxLength(300);
            e.Property(x => x.RowVersion).IsRowVersion();

            e.HasIndex(x => new { x.SpecialistId, x.StartAt });   // kiểm tra trùng lịch
            e.HasIndex(x => new { x.CustomerId, x.StartAt });     // lịch sử của khách

            // Restrict: không cho xóa khách / chuyên viên / dịch vụ đã có lịch hẹn -> giữ lịch sử
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Specialist).WithMany().HasForeignKey(x => x.SpecialistId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
