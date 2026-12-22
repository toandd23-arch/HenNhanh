using Microsoft.AspNetCore.Html;

namespace BookingPlatform.Helpers;

// Bộ icon SVG nét mảnh dùng chung trong View: @Icons.Get("calendar")
public static class Icons
{
    private static readonly Dictionary<string, string> Paths = new()
    {
        ["clinic"] = "<circle cx=\"12\" cy=\"12\" r=\"9\"/><path d=\"M12 8v8M8 12h8\"/>",
        ["beauty"] = "<path d=\"M12 3l1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z\"/><path d=\"M18.5 15l.7 1.8 1.8.7-1.8.7-.7 1.8-.7-1.8-1.8-.7 1.8-.7z\"/>",
        ["fitness"] = "<path d=\"M6.5 7v10M17.5 7v10M3.5 9.5v5M20.5 9.5v5M6.5 12h11\"/>",
        ["education"] = "<path d=\"M3 8l9-4 9 4-9 4z\"/><path d=\"M7 10v5c0 1.5 2.2 3 5 3s5-1.5 5-3v-5\"/><path d=\"M21 8v5\"/>",
        ["calendar"] = "<rect x=\"3.5\" y=\"5\" width=\"17\" height=\"15.5\" rx=\"2.5\"/><path d=\"M3.5 10h17M8 3v4M16 3v4\"/>",
        ["clock"] = "<circle cx=\"12\" cy=\"12\" r=\"8.5\"/><path d=\"M12 7.5V12l3 2\"/>",
        ["check"] = "<path d=\"M5 12.5l4.5 4.5L19 7.5\"/>",
        ["search"] = "<circle cx=\"11\" cy=\"11\" r=\"6.5\"/><path d=\"M20 20l-4.2-4.2\"/>",
        ["user"] = "<circle cx=\"12\" cy=\"8.5\" r=\"3.8\"/><path d=\"M4.5 20c1.2-3.6 4.1-5.5 7.5-5.5s6.3 1.9 7.5 5.5\"/>",
        ["users"] = "<circle cx=\"9\" cy=\"9\" r=\"3.3\"/><path d=\"M3 19c.9-3 3.2-4.6 6-4.6s5.1 1.6 6 4.6\"/><path d=\"M15.5 5.8a3.3 3.3 0 0 1 0 6.4M17.5 14.6c1.7.6 3 2 3.5 4.4\"/>",
        ["bell"] = "<path d=\"M6 16V11a6 6 0 0 1 12 0v5l1.5 2h-15z\"/><path d=\"M10 20.5a2 2 0 0 0 4 0\"/>",
        ["shield"] = "<path d=\"M12 3l7.5 3v5.5c0 4.6-3.2 8.2-7.5 9.5-4.3-1.3-7.5-4.9-7.5-9.5V6z\"/><path d=\"M8.8 12l2.2 2.2 4.3-4.4\"/>",
        ["chart"] = "<path d=\"M4 20h16\"/><path d=\"M7 16v-4M12 16V7M17 16v-7\"/>",
        ["list"] = "<path d=\"M9 6.5h11M9 12h11M9 17.5h11\"/><circle cx=\"5\" cy=\"6.5\" r=\"1\"/><circle cx=\"5\" cy=\"12\" r=\"1\"/><circle cx=\"5\" cy=\"17.5\" r=\"1\"/>",
        ["tag"] = "<path d=\"M3.5 12.5V4.5a1 1 0 0 1 1-1h8l8 8-9 9z\"/><circle cx=\"8.5\" cy=\"8.5\" r=\"1.4\"/>",
        ["home"] = "<path d=\"M4 10.5L12 4l8 6.5V20H4z\"/><path d=\"M9.5 20v-6h5v6\"/>",
        ["grid"] = "<rect x=\"4\" y=\"4\" width=\"6.5\" height=\"6.5\" rx=\"1.5\"/><rect x=\"13.5\" y=\"4\" width=\"6.5\" height=\"6.5\" rx=\"1.5\"/><rect x=\"4\" y=\"13.5\" width=\"6.5\" height=\"6.5\" rx=\"1.5\"/><rect x=\"13.5\" y=\"13.5\" width=\"6.5\" height=\"6.5\" rx=\"1.5\"/>",
        ["logout"] = "<path d=\"M14 4.5h4.5a1 1 0 0 1 1 1v13a1 1 0 0 1-1 1H14\"/><path d=\"M10 8l-4 4 4 4M6 12h9\"/>",
        ["phone"] = "<path d=\"M6.5 3.5h3l1.5 4-2 1.3a10 10 0 0 0 6.2 6.2l1.3-2 4 1.5v3a2 2 0 0 1-2.2 2A16.5 16.5 0 0 1 4.5 5.7a2 2 0 0 1 2-2.2z\"/>",
        ["mail"] = "<rect x=\"3.5\" y=\"5.5\" width=\"17\" height=\"13\" rx=\"2\"/><path d=\"M4 7l8 6 8-6\"/>",
        ["arrow"] = "<path d=\"M5 12h14M13 6l6 6-6 6\"/>",
    };

    public static IHtmlContent Get(string name, string cssClass = "icon") =>
        new HtmlString(
            $"<svg class=\"{cssClass}\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.8\" " +
            $"stroke-linecap=\"round\" stroke-linejoin=\"round\" aria-hidden=\"true\">{(Paths.TryGetValue(name, out var p) ? p : Paths["calendar"])}</svg>");

    // Chọn icon theo tên danh mục
    public static string ForCategory(string? name)
    {
        var n = (name ?? "").ToLowerInvariant();
        if (n.Contains("khám") || n.Contains("y tế") || n.Contains("nha")) return "clinic";
        if (n.Contains("thẩm mỹ") || n.Contains("spa") || n.Contains("làm đẹp")) return "beauty";
        if (n.Contains("thể hình") || n.Contains("gym") || n.Contains("yoga")) return "fitness";
        if (n.Contains("đào tạo") || n.Contains("học") || n.Contains("giáo dục")) return "education";
        return "calendar";
    }

    // Mỗi danh mục một tông màu nhẹ, xoay vòng 4 tông
    public static string Tone(int categoryId) => "tone-" + (((categoryId - 1) % 4 + 4) % 4 + 1);
}
