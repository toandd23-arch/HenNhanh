namespace BookingPlatform.Models.Entities;

public enum BookingStatus
{
    Pending = 0,     // Chờ xác nhận
    Confirmed = 1,   // Đã xác nhận
    Completed = 2,   // Đã hoàn thành
    Cancelled = 3,   // Đã hủy
    NoShow = 4       // Khách không đến
}
