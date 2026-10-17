using GW2TimerCore;

namespace GW2Timers.Timers;

/// <summary>The five independent timers shown in the strip, left to right.</summary>
public enum StripSlot
{
    Food,
    Utility,
    JadeOff,
    JadeDef,
    Rttf,
}

/// <summary>How a slot should be styled. This is the only alert vocabulary.</summary>
public enum AlertKind
{
    /// <summary>Idle, or running with more than a minute left. No underline.</summary>
    None,

    /// <summary>Running with 60 seconds or less remaining. Thin amber underline.</summary>
    NearCompletion,

    /// <summary>Buff or Jade timer finished. Amber underline plus <c>EXPIRED</c>.</summary>
    Expired,

    /// <summary>RTTF cooldown finished, so the event is available. Green underline plus <c>READY</c>.</summary>
    RttfReady,
}

/// <summary>What a slot should display. Pure data - no WPF types.</summary>
public sealed record SlotView(string Value, AlertKind Alert);

/// <summary>
/// Owns the five live timers and answers "what should each slot show right now".
/// It performs no styling, no animation and no timing of its own: the caller
/// supplies the current time, which makes every behaviour deterministically
/// testable without waiting for real durations.
/// </summary>
public sealed class StripPresenter
{
    public static readonly TimeSpan BuffDuration = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan RttfDuration = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan NearCompletionWindow = TimeSpan.FromSeconds(60);

    public const string BuffIdleText = "30m";
    public const string JadeIdleText = "+45m";
    public const string RttfIdleText = "10m";
    public const string ExpiredText = "EXPIRED";
    public const string ReadyText = "READY";

    private readonly CountdownTimerState _food = new(BuffDuration);
    private readonly CountdownTimerState _utility = new(BuffDuration);
    private readonly CountdownTimerState _rttf = new(RttfDuration);
    private readonly JadeProtocolTimerState _jadeOff = new("Jade Off");
    private readonly JadeProtocolTimerState _jadeDef = new("Jade Def");

    private PreviewScenario? _preview;

    /// <summary>The live strip always shows, whether or not a preview is active.</summary>
    public StripSlot[] Slots { get; } =
        [StripSlot.Food, StripSlot.Utility, StripSlot.JadeOff, StripSlot.JadeDef, StripSlot.Rttf];

    public bool IsPreviewing => _preview is not null;

    public PreviewScenario? ActivePreview => _preview;

    // ------------------------------------------------------------------
    // Advancing time
    // ------------------------------------------------------------------

    /// <summary>
    /// Advances every timer to <paramref name="nowUtc"/> and returns the slots that
    /// newly completed on this call. A slot is reported only on the running ->
    /// completed transition, so this is the "notify exactly once" signal and it
    /// stays empty on every later tick until the timer is restarted.
    /// </summary>
    public IReadOnlyList<StripSlot> Tick(DateTime nowUtc)
    {
        var completed = new List<StripSlot>(2);

        if (_food.Tick(nowUtc))
            completed.Add(StripSlot.Food);
        if (_utility.Tick(nowUtc))
            completed.Add(StripSlot.Utility);
        if (_jadeOff.Tick(nowUtc))
            completed.Add(StripSlot.JadeOff);
        if (_jadeDef.Tick(nowUtc))
            completed.Add(StripSlot.JadeDef);
        if (_rttf.Tick(nowUtc))
            completed.Add(StripSlot.Rttf);

        return completed;
    }

    // ------------------------------------------------------------------
    // Actions
    // ------------------------------------------------------------------

    /// <summary>Starts or restarts a fixed-duration timer (Food, Utility, RTTF).</summary>
    public void StartOrRestart(StripSlot slot, DateTime nowUtc)
    {
        switch (slot)
        {
            case StripSlot.Food:
                _food.StartOrReset(nowUtc);
                break;
            case StripSlot.Utility:
                _utility.StartOrReset(nowUtc);
                break;
            case StripSlot.Rttf:
                _rttf.StartOrReset(nowUtc);
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(slot), slot, "Jade timers are additive; use AddJade instead.");
        }
    }

    /// <summary>
    /// Adds the Jade Protocol duration to one Jade timer. The underlying state
    /// accounts for elapsed time first and clamps the result to its own 3 hour cap.
    /// </summary>
    public void AddJade(StripSlot slot, DateTime nowUtc)
    {
        switch (slot)
        {
            case StripSlot.JadeOff:
                _jadeOff.AddTime(nowUtc);
                break;
            case StripSlot.JadeDef:
                _jadeDef.AddTime(nowUtc);
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(slot), slot, "Only Jade timers are additive; use StartOrRestart instead.");
        }
    }

    /// <summary>Clears a single Jade timer back to Idle. No other timer is touched.</summary>
    public void ClearJade(StripSlot slot)
    {
        switch (slot)
        {
            case StripSlot.JadeOff:
                _jadeOff.ResetToIdle();
                break;
            case StripSlot.JadeDef:
                _jadeDef.ResetToIdle();
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(slot), slot, "Only Jade timers can be cleared.");
        }
    }

    // ------------------------------------------------------------------
    // Developer preview
    // ------------------------------------------------------------------

    /// <summary>
    /// Shows static sample data instead of live values. Purely a display override:
    /// it never touches a live timer, and the live timers keep advancing.
    /// </summary>
    public void ApplyPreview(PreviewScenario scenario) => _preview = scenario;

    /// <summary>Stops previewing and shows the live timers again.</summary>
    public void ShowLiveTimers() => _preview = null;

    // ------------------------------------------------------------------
    // Views
    // ------------------------------------------------------------------

    /// <summary>What the given slot should currently display.</summary>
    public SlotView View(StripSlot slot, DateTime nowUtc) =>
        _preview is { } scenario
            ? PreviewView(PreviewScenarios.All[(int)scenario], slot)
            : LiveView(slot, nowUtc);

    /// <summary>
    /// What the slot's live timer says, ignoring any active developer preview.
    /// This is what <see cref="View"/> returns in live mode, exposed separately so
    /// that "preview never mutates live timers" can be asserted directly.
    /// </summary>
    public SlotView LiveView(StripSlot slot, DateTime nowUtc) => slot switch
    {
        StripSlot.Food => CountdownView(_food, BuffIdleText, nowUtc, isRttf: false),
        StripSlot.Utility => CountdownView(_utility, BuffIdleText, nowUtc, isRttf: false),
        StripSlot.Rttf => CountdownView(_rttf, RttfIdleText, nowUtc, isRttf: true),
        StripSlot.JadeOff => JadeView(_jadeOff),
        StripSlot.JadeDef => JadeView(_jadeDef),
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, null),
    };

    private static SlotView CountdownView(
        CountdownTimerState timer, string idleText, DateTime nowUtc, bool isRttf)
    {
        // RTTF is deliberately sticky: it stays READY until the user restarts it.
        if (timer.IsReady)
        {
            return isRttf
                ? new SlotView(ReadyText, AlertKind.RttfReady)
                : new SlotView(ExpiredText, AlertKind.Expired);
        }

        if (!timer.IsRunning)
            return new SlotView(idleText, AlertKind.None);

        TimeSpan remaining = timer.Remaining(nowUtc);
        AlertKind alert = timer.IsInFinalWindow(nowUtc, NearCompletionWindow)
            ? AlertKind.NearCompletion
            : AlertKind.None;

        return new SlotView(TimerFormat.Format(remaining), alert);
    }

    private static SlotView JadeView(JadeProtocolTimerState timer)
    {
        if (timer.IsReady)
            return new SlotView(ExpiredText, AlertKind.Expired);

        if (timer.IsIdle)
            return new SlotView(JadeIdleText, AlertKind.None);

        TimeSpan remaining = timer.Remaining;
        AlertKind alert = remaining > TimeSpan.Zero && remaining <= NearCompletionWindow
            ? AlertKind.NearCompletion
            : AlertKind.None;

        return new SlotView(TimerFormat.Format(remaining), alert);
    }

    private static SlotView PreviewView(ScenarioPreview preview, StripSlot slot)
    {
        PreviewSample sample = slot switch
        {
            StripSlot.Food => preview.Food,
            StripSlot.Utility => preview.Utility,
            StripSlot.JadeOff => preview.JadeOff,
            StripSlot.JadeDef => preview.JadeDef,
            _ => preview.Rttf,
        };

        AlertKind alert = sample.State switch
        {
            PreviewState.NearCompletion => AlertKind.NearCompletion,
            PreviewState.Expired => AlertKind.Expired,
            PreviewState.RttfReady => AlertKind.RttfReady,
            _ => AlertKind.None,
        };

        return new SlotView(sample.Value, alert);
    }
}