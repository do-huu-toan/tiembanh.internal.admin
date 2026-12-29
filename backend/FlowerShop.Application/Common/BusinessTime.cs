namespace FlowerShop.Application.Common;

public static class BusinessTime
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public static DateTime GetVietnamNow()
    {
        return DateTimeOffset.UtcNow.ToOffset(VietnamOffset).DateTime;
    }

    public static DateTime GetVietnamToday()
    {
        return GetVietnamNow().Date;
    }

    public static DateTime GetVietnamDayStartUtc(DateTime vietnamDate)
    {
        return DateTime.SpecifyKind(vietnamDate.Date - VietnamOffset, DateTimeKind.Utc);
    }
}
