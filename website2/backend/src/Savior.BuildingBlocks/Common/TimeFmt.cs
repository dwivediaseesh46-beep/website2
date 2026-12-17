namespace Savior.BuildingBlocks.Common;

public static class TimeFmt
{
    public static string Rfc3339(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ");

    public static string Rfc3339(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc).ToString("yyyy-MM-ddTHH:mm:ssZ");

    public static string NowRfc3339() => Rfc3339(DateTimeOffset.UtcNow);

    public static string UnixToRfc3339(long unixSeconds) =>
        DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ");
}
