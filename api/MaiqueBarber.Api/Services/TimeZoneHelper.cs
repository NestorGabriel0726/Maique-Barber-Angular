namespace MaiqueBarber.Api.Services;

public static class TimeZoneHelper
{
    public static readonly TimeZoneInfo Bahia = ResolveBahia();

    private static TimeZoneInfo ResolveBahia()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Bahia"); }
        catch (TimeZoneNotFoundException)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time"); }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.CreateCustomTimeZone("America/Bahia", TimeSpan.FromHours(-3), "America/Bahia", "America/Bahia");
            }
        }
    }

    public static DateTimeOffset ToBahia(DateTimeOffset utc) =>
        TimeZoneInfo.ConvertTime(utc, Bahia);

    public static DateTimeOffset LocalDateTimeToUtc(DateOnly data, TimeOnly hora)
    {
        var local = DateTime.SpecifyKind(data.ToDateTime(hora), DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(local, Bahia);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }

    public static (string Data, string Horario) FormatLocal(DateTimeOffset utc)
    {
        var local = ToBahia(utc);
        return (local.ToString("yyyy-MM-dd"), local.ToString("HH:mm"));
    }
}
