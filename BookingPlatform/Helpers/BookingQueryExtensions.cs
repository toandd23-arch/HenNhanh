using BookingPlatform.Models.Entities;
using BookingPlatform.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BookingPlatform.Helpers;

public static class BookingQueryExtensions
{
    // Áp bộ lọc lịch sử: theo ngày, dịch vụ, chuyên viên, trạng thái, từ khóa khách hàng
    public static IQueryable<Booking> ApplyFilter(this IQueryable<Booking> query, BookingFilterViewModel f)
    {
        if (f.FromDate is DateOnly from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue);
            query = query.Where(b => b.StartAt >= start);
        }
        if (f.ToDate is DateOnly to)
        {
            var end = to.ToDateTime(TimeOnly.MinValue).AddDays(1);
            query = query.Where(b => b.StartAt < end);
        }
        if (f.ServiceId is int serviceId)
            query = query.Where(b => b.ServiceId == serviceId);
        if (f.SpecialistId is int specialistId)
            query = query.Where(b => b.SpecialistId == specialistId);
        if (f.Status is BookingStatus status)
            query = query.Where(b => b.Status == status);
        if (!string.IsNullOrWhiteSpace(f.Keyword))
        {
            var k = f.Keyword.Trim();
            query = query.Where(b => b.Customer.FullName.Contains(k)
                                  || (b.Customer.Email != null && b.Customer.Email.Contains(k))
                                  || (b.Customer.PhoneNumber != null && b.Customer.PhoneNumber.Contains(k)));
        }
        return query;
    }

    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, int page, int pageSize = 10)
    {
        if (page < 1) page = 1;
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<T> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }
}
