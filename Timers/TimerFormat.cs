using System.Globalization;

namespace GW2Timers.Timers;

/// <summary>
/// Formats a remaining duration for display.
/// </summary>
/// <remarks>
/// This reproduces the formatting used by the original
/// <c>JadeProtocolTimerState.FormatRemaining</c> so that Jade and the plain
/// countdowns read identically. <c>CountdownTimerState.DisplayText</c> is
/// deliberately NOT used: it can only render <c>MM:SS</c> and would show
/// "90:00" rather than "1:30:00" for a one-hour-plus countdown.
/// </remarks>
public static class TimerFormat
{
    /// <summary>
    /// Formats <paramref name="remaining"/> as <c>MM:SS</c> below one hour and
    /// <c>H:MM:SS</c> at or above one hour. Negative input is clamped to zero.
    /// </summary>
    public static string Format(TimeSpan remaining)
    {
        if (remaining < TimeSpan.Zero)
            remaining = TimeSpan.Zero;

        int totalSeconds = (int)Math.Ceiling(remaining.TotalSeconds);
        if (totalSeconds < 0)
            totalSeconds = 0;

        int hours = totalSeconds / 3600;
        int minutes = totalSeconds % 3600 / 60;
        int seconds = totalSeconds % 60;

        return hours > 0
            ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", hours, minutes, seconds)
            : string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", minutes, seconds);
    }
}