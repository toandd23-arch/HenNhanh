using BookingPlatform.Models.Entities;

namespace BookingPlatform.Helpers;

// Quy tắc nghiệp vụ của lịch hẹn: chuyển trạng thái, thời hạn đổi/hủy, nhãn hiển thị
public static class BookingRules
{
    // Khách chỉ được đổi giờ / hủy trước giờ hẹn tối thiểu bao nhiêu tiếng
    public const int MinHoursBeforeChange = 2;

    // Sơ đồ chuyển trạng thái hợp lệ
    //   Pending   -> Confirmed | Cancelled
    //   Confirmed -> Completed | NoShow | Cancelled
    //   Completed, Cancelled, NoShow: trạng thái kết thúc
    private static readonly Dictionary<BookingStatus, BookingStatus[]> Transitions = new()
    {
        [BookingStatus.Pending] = [BookingStatus.Confirmed, BookingStatus.Cancelled],
        [BookingStatus.Confirmed] = [BookingStatus.Completed, BookingStatus.NoShow, BookingStatus.Cancelled],
    };

    public static BookingStatus[] NextStatuses(BookingStatus current) =>
        Transitions.TryGetValue(current, out var next) ? next : [];

    public static bool CanTransition(BookingStatus from, BookingStatus to) => NextStatuses(from).Contains(to);

    // Hoàn thành / Không đến chỉ được ghi nhận khi giờ hẹn đã bắt đầu
    public static bool RequiresStarted(BookingStatus to) => to is BookingStatus.Completed or BookingStatus.NoShow;

    public static bool CustomerCanChange(Booking b) =>
        (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed)
        && b.StartAt > DateTime.Now.AddHours(MinHoursBeforeChange);

    public static string Label(BookingStatus s) => s switch
    {
        BookingStatus.Pending => "Chờ xác nhận",
        BookingStatus.Confirmed => "Đã xác nhận",
        BookingStatus.Completed => "Đã hoàn thành",
        BookingStatus.Cancelled => "Đã hủy",
        BookingStatus.NoShow => "Khách không đến",
        _ => s.ToString()
    };

    public static string ActionLabel(BookingStatus target) => target switch
    {
        BookingStatus.Confirmed => "Xác nhận",
        BookingStatus.Completed => "Hoàn thành",
        BookingStatus.NoShow => "Không đến",
        BookingStatus.Cancelled => "Hủy lịch",
        _ => Label(target)
    };

    public static string BadgeClass(BookingStatus s) => s switch
    {
        BookingStatus.Pending => "status status-pending",
        BookingStatus.Confirmed => "status status-confirmed",
        BookingStatus.Completed => "status status-completed",
        BookingStatus.Cancelled => "status status-cancelled",
        BookingStatus.NoShow => "status status-noshow",
        _ => "status"
    };

    public static string ButtonClass(BookingStatus target) => target switch
    {
        BookingStatus.Confirmed => "btn btn-sm btn-primary",
        BookingStatus.Completed => "btn btn-sm btn-outline-success",
        BookingStatus.NoShow => "btn btn-sm btn-outline-warning",
        BookingStatus.Cancelled => "btn btn-sm btn-outline-danger",
        _ => "btn btn-sm btn-outline-secondary"
    };
}
