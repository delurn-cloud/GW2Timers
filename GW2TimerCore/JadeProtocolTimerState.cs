// ===========================================================================
// PROVENANCE - code copied from an existing GW2 timer project.
//
//   Source  : F:\GW2JadeProtocolTimer\Models\JadeProtocolTimerState.cs
//   Origin  : https://github.com/delurn-cloud/GW2JadeProtocolTimer
//   Commit  : a23f5d31433e05643fdd41bda3018d349b2f0420
//   SHA-256 : of the ORIGINAL upstream file, NOT of this file:
//             FF207EE3C1725C319C9018A9E1AEA82898FBE7D3A7D4D281AC15C7CABC602276
//   License : MIT, Copyright (c) 2026 Delurn Cloud - see ../LICENSE
//
// CHANGES MADE HERE, and nothing else:
//   1. this header, and
//   2. the namespace declaration below, moved from GW2JadeProtocolTimer.Models
//      to GW2TimerCore so the file can live in the shared class library.
// Everything after the namespace line is byte-identical to the original, so this
// file as a whole is NOT byte-identical to upstream. PROVENANCE.md records both
// the upstream hash and the hash of this file as committed.
//
// DO NOT ALTER the body. AddAmount (45m), MaxDuration (3h) and the additive
// AddTime/Tick semantics - including the fact that AddTime() calls Tick()
// first so elapsed time is always accounted for before time is added - are the
// audited behaviour of the original app and are preserved exactly.
// ===========================================================================
namespace GW2TimerCore;

public enum JadeProtocolTimerPhase
{
    Idle,
    Running,
    Ready,
}

public sealed class JadeProtocolTimerState
{
    public static readonly TimeSpan AddAmount = TimeSpan.FromMinutes(45);
    public static readonly TimeSpan MaxDuration = TimeSpan.FromHours(3);

    private TimeSpan _remaining;
    private DateTime _lastUpdatedUtc;

    public JadeProtocolTimerState(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public JadeProtocolTimerPhase Phase { get; private set; } = JadeProtocolTimerPhase.Idle;

    public bool IsIdle => Phase == JadeProtocolTimerPhase.Idle;

    public bool IsRunning => Phase == JadeProtocolTimerPhase.Running;

    public bool IsReady => Phase == JadeProtocolTimerPhase.Ready;

    public TimeSpan Remaining => _remaining;

    public void AddTime(DateTime nowUtc)
    {
        Tick(nowUtc);

        TimeSpan remaining = IsRunning ? _remaining : TimeSpan.Zero;
        _remaining = Min(remaining + AddAmount, MaxDuration);
        _lastUpdatedUtc = nowUtc;
        Phase = JadeProtocolTimerPhase.Running;
    }

    public void ResetToIdle()
    {
        _remaining = TimeSpan.Zero;
        Phase = JadeProtocolTimerPhase.Idle;
    }

    public bool Tick(DateTime nowUtc)
    {
        if (!IsRunning)
            return false;

        TimeSpan elapsed = nowUtc - _lastUpdatedUtc;
        if (elapsed <= TimeSpan.Zero)
            return false;

        _lastUpdatedUtc = nowUtc;
        _remaining -= elapsed;

        if (_remaining > TimeSpan.Zero)
            return false;

        _remaining = TimeSpan.Zero;
        Phase = JadeProtocolTimerPhase.Ready;
        return true;
    }

    public string DisplayText()
    {
        if (IsReady)
            return "READY";
        if (IsIdle)
            return "+45m";

        return FormatRemaining(_remaining);
    }

    private static TimeSpan Min(TimeSpan first, TimeSpan second) =>
        first <= second ? first : second;

    private static string FormatRemaining(TimeSpan remaining)
    {
        int totalSeconds = (int)Math.Ceiling(remaining.TotalSeconds);
        int hours = totalSeconds / 3600;
        int minutes = totalSeconds % 3600 / 60;
        int seconds = totalSeconds % 60;

        return hours > 0
            ? $"{hours}:{minutes:00}:{seconds:00}"
            : $"{minutes:00}:{seconds:00}";
    }
}
