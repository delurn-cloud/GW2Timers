// ===========================================================================
// PROVENANCE - code copied verbatim from an existing GW2 timer project.
//
//   Source  : F:\GW2RTTFTimer\GW2TimerCore\CountdownTimerState.cs
//   Origin  : https://github.com/delurn-cloud/GW2RTTFTimer
//   Commit  : 31ab919ea44c3765f2e3326c9307866619b19a81
//   SHA-256 : of the ORIGINAL upstream file, NOT of this file:
//             A3D7638FD32A4B0052039BF9930154189B343D2A093576D974F25C82A31CB94A
//   License : MIT, Copyright (c) 2026 Delurn Cloud - see ../LICENSE
//
// CHANGE MADE HERE: this header, and nothing else. Everything from the
// `namespace` line to end-of-file is byte-identical to the original, so this
// file as a whole is NOT byte-identical to upstream. PROVENANCE.md records both
// the upstream hash and the hash of this file as committed.
//
// DO NOT ALTER. Food, Utility and RTTF all depend on its exact deadline-based
// semantics: Remaining() is derived from (start + duration) rather than being
// decremented per tick, which is what lets every timer stay accurate across
// sleep/wake and long UI stalls.
// ===========================================================================
namespace GW2TimerCore;

public enum CountdownPhase
{
    Idle,
    Running,
    Ready,
}

public sealed class CountdownTimerState
{
    private DateTime _startedUtc;
    private DateTime? _readySinceUtc;

    public CountdownTimerState(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");

        Duration = duration;
    }

    public TimeSpan Duration { get; }

    public CountdownPhase Phase { get; private set; } = CountdownPhase.Idle;

    public bool IsRunning => Phase == CountdownPhase.Running;

    public bool IsReady => Phase == CountdownPhase.Ready;

    public DateTime? ReadySinceUtc => _readySinceUtc;

    public bool IsInFinalWindow(DateTime nowUtc, TimeSpan finalWindow) =>
        IsRunning && Remaining(nowUtc) <= finalWindow;

    public void StartOrReset(DateTime nowUtc)
    {
        _startedUtc = nowUtc;
        _readySinceUtc = null;
        Phase = CountdownPhase.Running;
    }

    public void ResetToIdle()
    {
        Phase = CountdownPhase.Idle;
        _readySinceUtc = null;
    }

    public TimeSpan Remaining(DateTime nowUtc)
    {
        if (!IsRunning)
            return TimeSpan.Zero;

        TimeSpan remaining = Duration - (nowUtc - _startedUtc);
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    public double Progress(DateTime nowUtc)
    {
        if (IsReady || !IsRunning)
            return 1;

        double remaining = Remaining(nowUtc).TotalMilliseconds;
        return Math.Clamp(remaining / Duration.TotalMilliseconds, 0, 1);
    }

    public string DisplayText(DateTime nowUtc)
    {
        if (IsReady)
            return "READY";
        if (!IsRunning)
            return FormatDuration(Duration);

        TimeSpan remaining = Remaining(nowUtc);
        int totalSeconds = (int)Math.Ceiling(remaining.TotalSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        return $"{minutes:00}:{seconds:00}";
    }

    public bool Tick(DateTime nowUtc)
    {
        if (!IsRunning || Remaining(nowUtc) > TimeSpan.Zero)
            return false;

        Phase = CountdownPhase.Ready;
        _readySinceUtc = nowUtc;
        return true;
    }

    private static string FormatDuration(TimeSpan duration)
    {
        int totalSeconds = (int)Math.Ceiling(duration.TotalSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        return $"{minutes:00}:{seconds:00}";
    }
}