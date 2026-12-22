using System.Globalization;

namespace BookingPlatform.Helpers;

// Định dạng hiển thị kiểu Việt Nam, dùng trong View
public static class Fmt
{
    private static readonly CultureInfo Vi = new("vi-VN");

    public static string Money(decimal value) => value.ToString("N0", Vi) + " đ";

    public static string Date(DateTime d) => d.ToString("dd/MM/yyyy", Vi);
    public static string Date(DateOnly d) => d.ToString("dd/MM/yyyy", Vi);
    public static string Time(DateTime d) => d.ToString("HH:mm", Vi);
    public static string Time(TimeOnly t) => t.ToString("HH:mm", Vi);
    public static string When(DateTime d) => d.ToString("HH:mm, dd/MM/yyyy", Vi);
    public static string Range(DateTime start, DateTime end) => $"{Time(start)} - {Time(end)}, {Date(start)}";

    public static string Duration(int minutes) =>
        minutes < 60 ? $"{minutes} phút"
        : minutes % 60 == 0 ? $"{minutes / 60} giờ"
        : $"{minutes / 60} giờ {minutes % 60} phút";

    public static string Day(DayOfWeek d) => d switch
    {
        DayOfWeek.Monday => "Thứ Hai",
        DayOfWeek.Tuesday => "Thứ Ba",
        DayOfWeek.Wednesday => "Thứ Tư",
        DayOfWeek.Thursday => "Thứ Năm",
        DayOfWeek.Friday => "Thứ Sáu",
        DayOfWeek.Saturday => "Thứ Bảy",
        _ => "Chủ nhật"
    };

    public static string DayShort(DayOfWeek d) => d == DayOfWeek.Sunday ? "CN" : "T" + ((int)d + 1);

    // Thứ tự hiển thị trong tuần: Thứ Hai trước, Chủ nhật cuối
    public static readonly DayOfWeek[] WeekOrder =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1
            ? parts[0][..1].ToUpper()
            : (parts[^2][..1] + parts[^1][..1]).ToUpper();
    }

    public static string Short(string? text, int max)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Length <= max ? text : text[..max].TrimEnd() + "…";
    }
}
