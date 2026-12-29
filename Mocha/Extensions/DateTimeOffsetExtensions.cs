// Copyright (c) 2026 SynesthesiaDev <synesthesiadev@proton.me>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Globalization;

namespace Mocha.Extensions;

public static class DateTimeOffsetExtensions
{
    public static DateOnly ToDateOnly(this DateTimeOffset instant)
    {
        var local = TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague"));
        return DateOnly.FromDateTime(local.DateTime);
    }

    public static (DateOnly Start, DateOnly End) GetWeekRange(int weeksAgo)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thisMonday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var start = thisMonday.AddDays(-7 * weeksAgo);

        return (start, start.AddDays(7));
    }

    public static int GetWeekOfYear(this DateTimeOffset date) => CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(date.DateTime, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
}
