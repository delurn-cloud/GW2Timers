namespace GW2Timers.Timers;

/// <summary>
/// Developer preview states, selectable from the grip menu. These are static
/// sample data only: switching to a preview never starts, resets, clears or
/// otherwise mutates a live timer, and live timers keep advancing.
/// </summary>
public enum PreviewScenario
{
    Normal,
    NearCompletion,
    Completed,
    LongJade,
}

/// <summary>How a preview slot should be painted.</summary>
public enum PreviewState
{
    Idle,
    Running,
    NearCompletion,
    Expired,
    RttfReady,
}

public sealed record PreviewSample(PreviewState State, string Value);

public sealed record ScenarioPreview(
    string Name,
    PreviewSample Food,
    PreviewSample Utility,
    PreviewSample JadeOff,
    PreviewSample JadeDef,
    PreviewSample Rttf);

/// <summary>The four developer preview scenarios, in menu order.</summary>
public static class PreviewScenarios
{
    public static readonly ScenarioPreview[] All =
    [
        new(
            "Normal",
            new(PreviewState.Running, "24:18"),
            new(PreviewState.Running, "08:42"),
            new(PreviewState.Running, "1:22:10"),
            new(PreviewState.Idle, StripPresenter.JadeIdleText),
            new(PreviewState.Running, "03:16")),

        new(
            "Near completion",
            new(PreviewState.NearCompletion, "00:45"),
            new(PreviewState.Running, "08:42"),
            new(PreviewState.Running, "1:22:10"),
            new(PreviewState.Idle, StripPresenter.JadeIdleText),
            new(PreviewState.NearCompletion, "00:38")),

        new(
            "Completed",
            new(PreviewState.Expired, StripPresenter.ExpiredText),
            new(PreviewState.Expired, StripPresenter.ExpiredText),
            new(PreviewState.Expired, StripPresenter.ExpiredText),
            new(PreviewState.Idle, StripPresenter.JadeIdleText),
            new(PreviewState.RttfReady, StripPresenter.ReadyText)),

        new(
            "Long Jade durations",
            new(PreviewState.Running, "30:00"),
            new(PreviewState.Running, "30:00"),
            new(PreviewState.Running, "3:00:00"),
            new(PreviewState.Running, "2:15:00"),
            new(PreviewState.Running, "10:00")),
    ];

    public static string NameOf(PreviewScenario scenario) => All[(int)scenario].Name;
}