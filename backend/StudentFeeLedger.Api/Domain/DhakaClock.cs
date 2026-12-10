// Domain/DhakaClock.cs
// ONE place for time. All code uses this, never DateTime.Now.

namespace StudentFeeLedger.Api.Domain;

public static class DhakaClock
{
    // "Asia/Dhaka" = Bangladesh timezone. UTC+6, no daylight saving.
    // On Windows, the name is "Bangladesh Standard Time".
    // On Linux/Docker, the name is "Asia/Dhaka".
    // This code tries both, so it works on your PC AND in Docker.
    private static TimeZoneInfo GetDhakaZone()
    {
        try
        {
            // Linux / Docker
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");
        }
        catch
        {
            // Windows
            return TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time");
        }
    }

    // Now in Dhaka. Use this when you need "what time is it for the cashier?"
    // Example: showing receivedAt in UI, or "today" for collection report.
    public static DateTime NowInDhaka()
    {
        // Step 1: Get UTC now (always safe, never depends on server location)
        // Step 2: Convert UTC -> Dhaka
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, GetDhakaZone());
    }

    // Today in Dhaka, date only, no time. Using this for "Daily Collection for 2026-12-10"
    // Example: if UTC is 2026-12-09 20:00, Dhaka is 2026-12-10 02:00 -> Today = 2026-12-10
    public static DateOnly TodayInDhaka()
    {
        return DateOnly.FromDateTime(NowInDhaka());
    }

    // Convert a UTC time stored in DB -> Dhaka time to show to cashier
    // Example: DB has 2026-12-09 20:00 UTC, cashier sees 2026-12-10 02:00 Dhaka
    public static DateTime ToDhaka(DateTime utcTime)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(utcTime, GetDhakaZone());
    }

    // Check: Is this receivedAt in the future? Spec wise it cannot be.
    // We compare in Dhaka time, because cashier thinks in Dhaka time.
    public static bool IsInFuture(DateTime receivedAtUtc)
    {
        // Allow 1 minute clock skew - computers' clocks are never perfectly in sync
        return receivedAtUtc > DateTime.UtcNow.AddMinutes(1);
    }
}