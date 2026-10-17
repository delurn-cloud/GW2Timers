using GW2Timers;
using GW2Timers.Timers;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace GW2Timers.Tests;

/// <summary>
/// Deterministic assertion harness. No NuGet packages, no test framework and -
/// crucially - no real-time acceleration mode in the production app: every timing
/// assertion drives the presenter with supplied timestamps and never waits for a
/// real duration to elapse.
/// </summary>
internal static class Program
{
    /// <summary>Fixed "now" for all tests. Nothing here depends on the wall clock.</summary>
    private static readonly DateTime T0 = new(2026, 10, 17, 12, 0, 0, DateTimeKind.Utc);

    private static readonly StringBuilder Log = new();
    private static int _pass;
    private static int _fail;

    [STAThread]
    private static int Main()
    {
        try
        {
            Test01_FoodUtilityLifecycle();
            Test02_IndependentFoodAndUtility();
            Test03_IndependentJadeTimers();
            Test04_JadeAdditionsAtSameTimestamp();
            Test05_JadeAccountsElapsedBeforeAdding();
            Test06_JadeClearAffectsOnlySelected();
            Test07_JadeAdditionAfterExpiryYields45();
            Test08_RttfLifecycle();
            Test09_TimeJumpBeyondDeadlines();
            Test10_CompletionNotifiesOncePerTransition();
            Test11_RestartPermitsNextCompletion();
            Test12_PreviewDoesNotMutateLiveTimers();
            Test13_Formatting();
            Test14_LayoutFitsApprovedGeometry();
        }
        catch (Exception ex)
        {
            Fail("HARNESS", $"unexpected exception: {ex}");
        }

        Log.AppendLine();
        Log.AppendLine(_fail == 0
            ? $"RESULT: ALL {_pass} ASSERTIONS PASSED"
            : $"RESULT: {_pass} passed, {_fail} FAILED");

        Console.WriteLine(Log.ToString());
        return _fail == 0 ? 0 : 1;
    }

    // ==================================================================
    // 1. Food / Utility: start, restart while running, expiry, restart after expiry
    // ==================================================================
    private static void Test01_FoodUtilityLifecycle()
    {
        Section("1. Food/Utility start, restart while running, expiry, restart after expiry");
        StripPresenter p = new();

        Eq(p.View(StripSlot.Food, T0).Value, "30m", "Food starts idle at 30m");

        p.StartOrRestart(StripSlot.Food, T0);
        Eq(p.View(StripSlot.Food, T0).Value, "30:00", "click starts a 30:00 countdown");

        p.Tick(T0.AddMinutes(10));
        Eq(p.View(StripSlot.Food, T0.AddMinutes(10)).Value, "20:00", "counts down");

        // Restart while running
        p.StartOrRestart(StripSlot.Food, T0.AddMinutes(10));
        Eq(p.View(StripSlot.Food, T0.AddMinutes(10)).Value, "30:00", "restart while running resets to full");
        Eq(p.View(StripSlot.Food, T0.AddMinutes(11)).Value, "29:00", "and counts down again from full");

        // Expiry
        p.Tick(T0.AddMinutes(40));
        Eq(p.View(StripSlot.Food, T0.AddMinutes(40)).Value, "EXPIRED", "completion shows EXPIRED");
        Eq(p.View(StripSlot.Food, T0.AddMinutes(40)).Alert, AlertKind.Expired, "completion alert is Expired");
        Eq(p.View(StripSlot.Food, T0.AddMinutes(60)).Value, "EXPIRED", "stays EXPIRED");

        // Restart after expiry
        p.StartOrRestart(StripSlot.Food, T0.AddMinutes(61));
        Eq(p.View(StripSlot.Food, T0.AddMinutes(61)).Value, "30:00", "restart after expiry works");
        Eq(p.View(StripSlot.Food, T0.AddMinutes(61)).Alert, AlertKind.None, "stale EXPIRED styling is gone");
    }

    // ==================================================================
    // 2. Food and Utility are independent
    // ==================================================================
    private static void Test02_IndependentFoodAndUtility()
    {
        Section("2. Food and Utility are independent");
        StripPresenter p = new();

        // Food starts a minute before Utility, so their deadlines differ by a minute.
        p.StartOrRestart(StripSlot.Food, T0);
        p.StartOrRestart(StripSlot.Utility, T0.AddMinutes(1));

        p.Tick(T0.AddMinutes(20));
        Eq(p.View(StripSlot.Food, T0.AddMinutes(20)).Value, "10:00", "Food is 20 min in, so 10:00 left");
        Eq(p.View(StripSlot.Utility, T0.AddMinutes(20)).Value, "11:00", "Utility is 19 min in, so 11:00 left");

        // Food (deadline T0+30) expires; Utility (deadline T0+31) has one minute left.
        p.Tick(T0.AddMinutes(30));
        Eq(p.View(StripSlot.Food, T0.AddMinutes(30)).Value, "EXPIRED", "Food expired on its own deadline");
        Eq(p.View(StripSlot.Utility, T0.AddMinutes(30)).Value, "01:00", "Utility still running, unaffected");
        Eq(p.View(StripSlot.Utility, T0.AddMinutes(30)).Alert, AlertKind.NearCompletion, "Utility is in its final minute");

        p.Tick(T0.AddMinutes(31));
        Eq(p.View(StripSlot.Utility, T0.AddMinutes(31)).Value, "EXPIRED", "Utility expired a minute later");

        // Restarting Utility must not touch Food.
        p.StartOrRestart(StripSlot.Utility, T0.AddMinutes(32));
        Eq(p.View(StripSlot.Utility, T0.AddMinutes(32)).Value, "30:00", "Utility restarted");
        Eq(p.View(StripSlot.Food, T0.AddMinutes(32)).Value, "EXPIRED", "Food untouched by Utility restart");
    }

    // ==================================================================
    // 3. Jade Off and Jade Def are independent
    // ==================================================================
    private static void Test03_IndependentJadeTimers()
    {
        Section("3. Jade Off and Jade Def are independent");
        StripPresenter p = new();

        Eq(p.View(StripSlot.JadeOff, T0).Value, "+45m", "Jade Off idle label");
        Eq(p.View(StripSlot.JadeDef, T0).Value, "+45m", "Jade Def idle label");

        p.AddJade(StripSlot.JadeOff, T0);
        Eq(p.View(StripSlot.JadeOff, T0).Value, "45:00", "Jade Off got 45:00");
        Eq(p.View(StripSlot.JadeDef, T0).Value, "+45m", "Jade Def still idle");

        p.Tick(T0.AddMinutes(10));
        p.AddJade(StripSlot.JadeDef, T0.AddMinutes(10));
        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(10)).Value, "35:00", "Jade Off decayed to 35:00");
        Eq(p.View(StripSlot.JadeDef, T0.AddMinutes(10)).Value, "45:00", "Jade Def got its own 45:00");
    }

    // ==================================================================
    // 4. Jade additions at the SAME timestamp
    // ==================================================================
    private static void Test04_JadeAdditionsAtSameTimestamp()
    {
        Section("4. Jade additions at the same timestamp (45m / 2h15m / 3h cap / stays 3h)");
        StripPresenter p = new();

        p.AddJade(StripSlot.JadeOff, T0);
        Eq(p.View(StripSlot.JadeOff, T0).Value, "45:00", "one addition = 45:00");

        p.AddJade(StripSlot.JadeOff, T0);
        Eq(p.View(StripSlot.JadeOff, T0).Value, "1:30:00", "two additions = 1:30:00");

        p.AddJade(StripSlot.JadeOff, T0);
        Eq(p.View(StripSlot.JadeOff, T0).Value, "2:15:00", "three additions = 2:15:00");

        p.AddJade(StripSlot.JadeOff, T0);
        Eq(p.View(StripSlot.JadeOff, T0).Value, "3:00:00", "four additions clamp to the 3 hour cap");

        p.AddJade(StripSlot.JadeOff, T0);
        Eq(p.View(StripSlot.JadeOff, T0).Value, "3:00:00", "fifth addition stays at 3:00:00");
    }

    // ==================================================================
    // 5. Elapsed time is accounted for before adding
    // ==================================================================
    private static void Test05_JadeAccountsElapsedBeforeAdding()
    {
        Section("5. Jade accounts for elapsed time before adding");
        StripPresenter p = new();

        p.AddJade(StripSlot.JadeOff, T0);
        p.Tick(T0.AddMinutes(10));                 // 45:00 -> 35:00
        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(10)).Value, "35:00", "10 minutes elapsed");

        p.AddJade(StripSlot.JadeOff, T0.AddMinutes(10));
        // If elapsed were ignored this would be 90:00. It must be 35:00 + 45:00.
        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(10)).Value, "1:20:00", "added to the DECAYED value, not the original");
    }

    // ==================================================================
    // 6. Right-click clear affects only the selected timer
    // ==================================================================
    private static void Test06_JadeClearAffectsOnlySelected()
    {
        Section("6. Jade clear affects only the selected timer");
        StripPresenter p = new();

        p.AddJade(StripSlot.JadeOff, T0);
        p.AddJade(StripSlot.JadeDef, T0);
        p.Tick(T0.AddMinutes(5));

        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(5)).Value, "40:00", "both at 40:00");

        p.ClearJade(StripSlot.JadeOff);
        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(5)).Value, "+45m", "cleared Jade Off is idle again");
        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(5)).Alert, AlertKind.None, "cleared Jade Off is neutral");
        Eq(p.View(StripSlot.JadeDef, T0.AddMinutes(5)).Value, "40:00", "Jade Def untouched");

        p.ClearJade(StripSlot.JadeDef);
        Eq(p.View(StripSlot.JadeDef, T0.AddMinutes(5)).Value, "+45m", "cleared Jade Def is idle too");
    }

    // ==================================================================
    // 7. Jade addition after expiry yields exactly 45:00
    // ==================================================================
    private static void Test07_JadeAdditionAfterExpiryYields45()
    {
        Section("7. Jade addition after expiry yields 45:00");
        StripPresenter p = new();

        p.AddJade(StripSlot.JadeOff, T0);
        p.Tick(T0.AddMinutes(45));
        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(45)).Value, "EXPIRED", "Jade expired");

        p.AddJade(StripSlot.JadeOff, T0.AddMinutes(45));
        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(45)).Value, "45:00", "adding after expiry starts a fresh 45:00");
        Eq(p.View(StripSlot.JadeOff, T0.AddMinutes(45)).Alert, AlertKind.None, "stale EXPIRED styling is gone");
    }

    // ==================================================================
    // 8. RTTF: start/restart, final-minute boundary, sticky READY
    // ==================================================================
    private static void Test08_RttfLifecycle()
    {
        Section("8. RTTF start/restart, final-minute boundary, sticky READY");
        StripPresenter p = new();

        Eq(p.View(StripSlot.Rttf, T0).Value, "10m", "RTTF idle label");

        p.StartOrRestart(StripSlot.Rttf, T0);
        Eq(p.View(StripSlot.Rttf, T0).Value, "10:00", "click starts 10:00");

        // Restart a couple of minutes in: the new deadline is T0+12, not T0+10.
        p.StartOrRestart(StripSlot.Rttf, T0.AddMinutes(2));
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(2)).Value, "10:00", "restart resets to a full 10:00");

        // Final-minute boundary: 1:01 outside, exactly 1:00 inside.
        p.Tick(T0.AddMinutes(10).AddSeconds(59));
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(10).AddSeconds(59)).Value, "01:01", "01:01 remaining");
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(10).AddSeconds(59)).Alert, AlertKind.None,
            "61s is outside the 60s final-minute window");

        p.Tick(T0.AddMinutes(11));
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(11)).Value, "01:00", "exactly 60s remaining");
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(11)).Alert, AlertKind.NearCompletion,
            "exactly 60s triggers the final minute");

        p.Tick(T0.AddMinutes(11).AddSeconds(59));
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(11).AddSeconds(59)).Value, "00:01", "00:01 remaining");

        p.Tick(T0.AddMinutes(12));
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(12)).Value, "READY", "completion shows READY");
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(12)).Alert, AlertKind.RttfReady, "RTTF uses its own alert kind");

        // Must NOT auto-clear, unlike the original standalone RTTF app.
        p.Tick(T0.AddMinutes(22));
        Eq(p.View(StripSlot.Rttf, T0.AddMinutes(22)).Value, "READY", "still READY 10 minutes later");
        p.Tick(T0.AddHours(5));
        Eq(p.View(StripSlot.Rttf, T0.AddHours(5)).Value, "READY", "still READY 5 hours later");

        p.StartOrRestart(StripSlot.Rttf, T0.AddHours(5));
        Eq(p.View(StripSlot.Rttf, T0.AddHours(5)).Value, "10:00", "restart clears READY");
        Eq(p.View(StripSlot.Rttf, T0.AddHours(5)).Alert, AlertKind.None, "stale READY styling is gone");
    }

    // ==================================================================
    // 9. Simulated time jump beyond every deadline
    // ==================================================================
    private static void Test09_TimeJumpBeyondDeadlines()
    {
        Section("9. Simulated time jump beyond deadlines gives correct completion");
        StripPresenter p = new();

        p.StartOrRestart(StripSlot.Food, T0);
        p.StartOrRestart(StripSlot.Utility, T0);
        p.StartOrRestart(StripSlot.Rttf, T0);
        p.AddJade(StripSlot.JadeOff, T0);
        p.AddJade(StripSlot.JadeDef, T0);

        DateTime far = T0.AddHours(5);
        IReadOnlyList<StripSlot> completed = p.Tick(far);

        True(completed.Count == 5, "all five timers reported completed on the jump", completed.Count.ToString());
        Eq(p.View(StripSlot.Food, far).Value, "EXPIRED", "Food EXPIRED");
        Eq(p.View(StripSlot.Utility, far).Value, "EXPIRED", "Utility EXPIRED");
        Eq(p.View(StripSlot.JadeOff, far).Value, "EXPIRED", "Jade Off EXPIRED");
        Eq(p.View(StripSlot.JadeDef, far).Value, "EXPIRED", "Jade Def EXPIRED");
        Eq(p.View(StripSlot.Rttf, far).Value, "READY", "RTTF READY");

        True(p.Tick(far.AddMinutes(1)).Count == 0, "no second notification on the next tick");
    }

    // ==================================================================
    // 10. Completion notification fires only once per transition
    // ==================================================================
    private static void Test10_CompletionNotifiesOncePerTransition()
    {
        Section("10. Completion notification fires only once per transition");
        StripPresenter p = new();

        p.StartOrRestart(StripSlot.Food, T0);
        p.StartOrRestart(StripSlot.Utility, T0);
        p.AddJade(StripSlot.JadeOff, T0);

        True(p.Tick(T0.AddMinutes(29)).Count == 0, "nothing completed before the deadline");

        IReadOnlyList<StripSlot> first = p.Tick(T0.AddMinutes(30));
        Eq(string.Join(",", first), "Food,Utility", "both countdowns reported once");

        for (int i = 1; i <= 5; i++)
        {
            True(p.Tick(T0.AddMinutes(30 + i)).Count == 0, $"no repeat notification on tick {i}");
        }

        // Jade runs on its own deadline (45 minutes).
        IReadOnlyList<StripSlot> jade = p.Tick(T0.AddMinutes(45));
        Eq(string.Join(",", jade), "JadeOff", "Jade reported once at its own deadline");
        True(p.Tick(T0.AddMinutes(46)).Count == 0, "Jade does not repeat");
    }

    // ==================================================================
    // 11. Restarting a completed timer permits the next notification
    // ==================================================================
    private static void Test11_RestartPermitsNextCompletion()
    {
        Section("11. Restarting a completed timer permits its next completion");
        StripPresenter p = new();

        p.StartOrRestart(StripSlot.Food, T0);
        Eq(string.Join(",", p.Tick(T0.AddMinutes(30))), "Food", "first completion");

        p.StartOrRestart(StripSlot.Food, T0.AddMinutes(31));
        True(p.Tick(T0.AddMinutes(40)).Count == 0, "no notification mid-run after restart");
        Eq(string.Join(",", p.Tick(T0.AddMinutes(61))), "Food", "second completion reported after restart");

        // Jade: clear then re-add must re-arm too.
        StripPresenter j = new();
        j.AddJade(StripSlot.JadeDef, T0);
        Eq(string.Join(",", j.Tick(T0.AddMinutes(45))), "JadeDef", "Jade first completion");
        j.ClearJade(StripSlot.JadeDef);
        j.AddJade(StripSlot.JadeDef, T0.AddMinutes(46));
        Eq(string.Join(",", j.Tick(T0.AddMinutes(91))), "JadeDef", "Jade completion again after clear and re-add");
    }

    // ==================================================================
    // 12. Preview must not mutate live timers
    // ==================================================================
    private static void Test12_PreviewDoesNotMutateLiveTimers()
    {
        Section("12. Preview scenarios do not mutate live timers");
        StripPresenter p = new();

        p.StartOrRestart(StripSlot.Food, T0);
        p.StartOrRestart(StripSlot.Utility, T0);
        p.AddJade(StripSlot.JadeOff, T0);
        p.AddJade(StripSlot.JadeDef, T0);
        p.StartOrRestart(StripSlot.Rttf, T0);

        DateTime t = T0.AddMinutes(7);
        p.Tick(t);
        var before = LiveSnapshot(p, t);

        foreach (PreviewScenario scenario in Enum.GetValues<PreviewScenario>())
        {
            p.ApplyPreview(scenario);
            True(p.IsPreviewing, $"{scenario}: preview flag set");
            Eq(p.ActivePreview, scenario, $"{scenario}: active preview reported");

            // Live state must be untouched while the preview is displayed.
            var after = LiveSnapshot(p, t);
            foreach (StripSlot slot in p.Slots)
            {
                Eq(after[slot].Value, before[slot].Value,
                    $"{scenario}: live {slot} value unmutated by previewing");
                Eq(after[slot].Alert, before[slot].Alert,
                    $"{scenario}: live {slot} alert unmutated by previewing");
            }
        }

        // The displayed values must be the static samples, not live data.
        p.ApplyPreview(PreviewScenario.Normal);
        Eq(p.View(StripSlot.Food, t).Value, "24:18", "preview shows the sample Food value");
        Eq(p.View(StripSlot.JadeDef, t).Value, "+45m", "preview shows the sample Jade Def value");
        Eq(p.View(StripSlot.Rttf, t).Value, "03:16", "preview shows the sample RTTF value");

        // Live timers must keep advancing while a preview is displayed.
        DateTime later = T0.AddMinutes(8);
        p.Tick(later);
        True(p.IsPreviewing, "still previewing after live timers advanced");
        var advanced = LiveSnapshot(p, later);
        Eq(advanced[StripSlot.Food].Value, "22:00", "live Food advanced from 23:00 to 22:00 during preview");
        Eq(advanced[StripSlot.Utility].Value, "22:00", "live Utility advanced during preview");
        Eq(advanced[StripSlot.JadeDef].Value, "37:00", "live Jade Def advanced during preview");
        Eq(p.View(StripSlot.Food, later).Value, "24:18", "display still shows the preview sample");

        p.ShowLiveTimers();
        True(!p.IsPreviewing, "preview flag cleared");
        Eq(p.View(StripSlot.Food, later).Value, "22:00", "returning to live shows the real value");
        Eq(p.View(StripSlot.JadeDef, later).Value, "37:00", "returning to live shows the real Jade value");
    }

    // ==================================================================
    // 13. Display formatting
    // ==================================================================
    private static void Test13_Formatting()
    {
        Section("13. Display formatting: MM:SS / H:MM:SS, never negative");

        Eq(TimerFormat.Format(TimeSpan.FromSeconds(59)), "00:59", "59s is MM:SS");
        Eq(TimerFormat.Format(TimeSpan.FromSeconds(60)), "01:00", "60s is MM:SS");
        Eq(TimerFormat.Format(TimeSpan.FromMinutes(30)), "30:00", "30m is MM:SS");
        Eq(TimerFormat.Format(TimeSpan.FromMinutes(59) + TimeSpan.FromSeconds(59)), "59:59", "just under an hour");
        Eq(TimerFormat.Format(TimeSpan.FromHours(1)), "1:00:00", "exactly 1h switches to H:MM:SS");
        Eq(TimerFormat.Format(TimeSpan.FromHours(2) + TimeSpan.FromMinutes(15)), "2:15:00", "2h15m");
        Eq(TimerFormat.Format(TimeSpan.FromHours(3)), "3:00:00", "the 3h Jade cap");
        Eq(TimerFormat.Format(TimeSpan.FromHours(10) + TimeSpan.FromSeconds(5)), "10:00:05", "double digit hours");

        Eq(TimerFormat.Format(TimeSpan.FromSeconds(-5)), "00:00", "negative clamps to zero");
        Eq(TimerFormat.Format(TimeSpan.FromHours(-2)), "00:00", "large negative clamps to zero");
        Eq(TimerFormat.Format(TimeSpan.Zero), "00:00", "zero");

        Eq(StripPresenter.ExpiredText, "EXPIRED", "expired label");
        Eq(StripPresenter.ReadyText, "READY", "RTTF ready label");
    }

    // ==================================================================
    // 14. Long values and completion labels fit the approved layout
    // ==================================================================
    private static void Test14_LayoutFitsApprovedGeometry()
    {
        Section("14. Long countdowns and completion labels fit the approved layout");

        MainWindow window = new();
        window.Show();
        Pump();

        StripPresenter p = window.Presenter;

        // Worst case A: everything completed.
        DateTime baseTime = DateTime.UtcNow;
        p.StartOrRestart(StripSlot.Food, baseTime);
        p.StartOrRestart(StripSlot.Utility, baseTime);
        p.StartOrRestart(StripSlot.Rttf, baseTime);
        p.AddJade(StripSlot.JadeOff, baseTime);
        p.AddJade(StripSlot.JadeDef, baseTime);
        p.Tick(baseTime.AddHours(9));
        Settle();

        Measure(window, "all-completed");
        Eq(window.Title, "GW2 Timers", "live title carries no mockup wording");

        // Worst case B: longest possible live values, including the 3h Jade cap.
        DateTime longBase = DateTime.UtcNow;
        p.StartOrRestart(StripSlot.Food, longBase);
        p.StartOrRestart(StripSlot.Utility, longBase);
        p.StartOrRestart(StripSlot.Rttf, longBase);
        for (int i = 0; i < 4; i++)
        {
            p.AddJade(StripSlot.JadeOff, longBase);
            p.AddJade(StripSlot.JadeDef, longBase);
        }
        Settle();

        Eq(Find(window, "JadeOffValue").Text, "3:00:00", "Jade Off shows the 3 hour cap");
        Eq(Find(window, "JadeDefValue").Text, "3:00:00", "Jade Def shows the 3 hour cap");
        Measure(window, "max-durations");

        // Worst case C: mixed state - Jade at the 3h cap with only 30s left,
        // while the short timers have already completed.
        DateTime nearBase = DateTime.UtcNow;
        for (int i = 0; i < 4; i++)
        {
            p.AddJade(StripSlot.JadeOff, nearBase);
            p.AddJade(StripSlot.JadeDef, nearBase);
        }
        p.StartOrRestart(StripSlot.Food, nearBase);
        p.StartOrRestart(StripSlot.Utility, nearBase);
        p.StartOrRestart(StripSlot.Rttf, nearBase);
        p.Tick(nearBase.AddHours(3).AddSeconds(-30));
        Settle();

        Eq(Find(window, "JadeOffValue").Text, "00:30", "Jade Off is in its final minute");
        Eq(Find(window, "FoodValue").Text, "EXPIRED", "Food completed while Jade is still counting");
        Eq(Find(window, "RttfValue").Text, "READY", "RTTF completed while Jade is still counting");
        Measure(window, "final-minute");

        // Preview scenarios must not change the geometry.
        double[] basePos = Positions(window);
        foreach (PreviewScenario scenario in Enum.GetValues<PreviewScenario>())
        {
            p.ApplyPreview(scenario);
            Settle();
            Measure(window, $"preview-{scenario}");
        }
        p.ShowLiveTimers();
        Settle();

        double[] afterPos = Positions(window);
        for (int i = 0; i < basePos.Length; i++)
        {
            True(Math.Abs(basePos[i] - afterPos[i]) < 0.01,
                $"button {i} returned to the same X offset after previewing");
        }

        window.Close();
    }

    // ==================================================================
    // Layout helpers
    // ==================================================================

    private static readonly (string Button, string Label, string Value, double Width)[] Slots =
    [
        ("FoodButton", "FoodLabel", "FoodValue", 134),
        ("UtilityButton", "UtilityLabel", "UtilityValue", 141),
        ("JadeOffButton", "JadeOffLabel", "JadeOffValue", 160),
        ("JadeDefButton", "JadeDefLabel", "JadeDefValue", 162),
        ("RttfButton", "RttfLabel", "RttfValue", 134),
    ];

    private static void Measure(MainWindow window, string context)
    {
        Eq(window.ActualWidth, 863, $"{context}: strip width unchanged");
        Eq(window.ActualHeight, 62, $"{context}: strip height unchanged");

        foreach ((string buttonName, string labelName, string valueName, double width) in Slots)
        {
            var button = (Button)window.FindName(buttonName);
            var label = (TextBlock)window.FindName(labelName);
            var value = (TextBlock)window.FindName(valueName);

            Eq(button.ActualWidth, width, $"{context}: {buttonName} width fixed");
            Eq(button.ActualHeight, 34, $"{context}: {buttonName} height fixed");

            True(label.DesiredSize.Width <= label.ActualWidth + 0.01,
                $"{context}: {buttonName} label '{label.Text}' not clipped",
                $"desired {label.DesiredSize.Width:F2} > actual {label.ActualWidth:F2}");

            True(value.DesiredSize.Width <= value.ActualWidth + 0.01,
                $"{context}: {buttonName} value '{value.Text}' not clipped",
                $"desired {value.DesiredSize.Width:F2} > actual {value.ActualWidth:F2}");
        }
    }

    private static double[] Positions(MainWindow window) =>
        [.. Slots.Select(s => ((Button)window.FindName(s.Button))
            .TranslatePoint(new Point(0, 0), window).X)];

    // ==================================================================
    // Small helpers
    // ==================================================================

    private static Dictionary<StripSlot, SlotView> LiveSnapshot(StripPresenter p, DateTime now) =>
        p.Slots.ToDictionary(s => s, s => p.LiveView(s, now));

    private static TextBlock Find(MainWindow window, string name) => (TextBlock)window.FindName(name);

    private static void Settle()
    {
        // Let the window's own 250 ms repaint tick run, then pump the dispatcher.
        Thread.Sleep(700);
        Pump();
    }

    private static void Pump()
    {
        for (int i = 0; i < 4; i++)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.Background, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }
    }

    private static void Section(string title) => Log.AppendLine().AppendLine($"--- {title} ---");

    private static void Eq<T>(T actual, T expected, string what)
    {
        bool ok = EqualityComparer<T>.Default.Equals(actual, expected);
        if (ok) { _pass++; Log.AppendLine($"  [PASS] {what}"); }
        else { _fail++; Log.AppendLine($"  [FAIL] {what}  (expected '{expected}', got '{actual}')"); }
    }

    private static void True(bool ok, string what, string detail = "")
    {
        if (ok) { _pass++; Log.AppendLine($"  [PASS] {what}"); }
        else { _fail++; Log.AppendLine($"  [FAIL] {what}{(detail.Length > 0 ? "  (" + detail + ")" : "")}"); }
    }

    private static void Fail(string section, string message)
    {
        _fail++;
        Log.AppendLine($"  [FAIL] {section}: {message}");
    }
}