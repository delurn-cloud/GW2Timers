using GW2Timers.Timers;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GW2Timers;

/// <summary>
/// The strip window. It owns WPF concerns only: a 250 ms repaint tick, button
/// events, and turning a <see cref="SlotView"/> into brushes and text. All timer
/// behaviour lives in <see cref="StripPresenter"/> and all timer arithmetic lives
/// in the copied GW2TimerCore classes.
/// </summary>
public partial class MainWindow : Window
{
    private static readonly TimeSpan AlertPulseDuration = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan UiTickInterval = TimeSpan.FromMilliseconds(250);

    private readonly DispatcherTimer _uiTimer;

    /// <summary>The named visual elements belonging to one strip slot.</summary>
    private sealed record SlotUi(
        Button Button,
        TextBlock Value,
        Border Underline,
        Border Pulse);

    public StripPresenter Presenter { get; } = new();

    private readonly Dictionary<StripSlot, SlotUi> _slots = [];

    public MainWindow()
    {
        InitializeComponent();

        _slots[StripSlot.Food] = new SlotUi(FoodButton, FoodValue, FoodUnderline, FoodPulse);
        _slots[StripSlot.Utility] = new SlotUi(UtilityButton, UtilityValue, UtilityUnderline, UtilityPulse);
        _slots[StripSlot.JadeOff] = new SlotUi(JadeOffButton, JadeOffValue, JadeOffUnderline, JadeOffPulse);
        _slots[StripSlot.JadeDef] = new SlotUi(JadeDefButton, JadeDefValue, JadeDefUnderline, JadeDefPulse);
        _slots[StripSlot.Rttf] = new SlotUi(RttfButton, RttfValue, RttfUnderline, RttfPulse);

        _uiTimer = new DispatcherTimer { Interval = UiTickInterval };
        _uiTimer.Tick += (_, _) => UiTick();

        Loaded += MainWindow_Loaded;
        Closed += (_, _) => _uiTimer.Stop();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Placed once. There is deliberately no StateChanged handler, so a window the
        // user dragged keeps its position when it is minimized and restored.
        PlaceInWorkArea();
        Refresh();
        _uiTimer.Start();
    }

    // ------------------------------------------------------------------
    // The single repaint tick
    // ------------------------------------------------------------------

    /// <summary>
    /// Advances the timers, fires a completion animation for anything that just
    /// finished, and repaints. The timers are deadline/elapsed based, so a dropped
    /// or delayed tick only affects how promptly the screen updates - never the
    /// resulting remaining time.
    /// </summary>
    private void UiTick()
    {
        DateTime now = DateTime.UtcNow;
        IReadOnlyList<StripSlot> completed = Presenter.Tick(now);

        foreach (StripSlot slot in completed)
        {
            // Runs at most once per completion transition, never on later ticks.
            FireCompletionAnimation(slot);
        }

        Refresh();
    }

    private void Refresh()
    {
        DateTime now = DateTime.UtcNow;

        foreach (StripSlot slot in Presenter.Slots)
        {
            Paint(_slots[slot], Presenter.View(slot, now));
        }

        UpdateMenuCheckState();
        UpdateTitle();
    }

    private void Paint(SlotUi ui, SlotView view)
    {
        Brush surface;
        Brush border;
        Brush valueBrush;
        FontWeight valueWeight;
        Brush underline;

        switch (view.Alert)
        {
            case AlertKind.NearCompletion:
                // Running, but inside the final minute.
                surface = Brush("Brush.Running");
                border = Brush("Brush.Muted");
                valueBrush = Brush("Brush.Text");
                valueWeight = FontWeights.SemiBold;
                underline = Brush("Brush.Alert");
                break;

            case AlertKind.Expired:
                surface = Brush("Brush.ExpiredSurface");
                border = Brush("Brush.Alert");
                valueBrush = Brush("Brush.Alert");
                valueWeight = FontWeights.Bold;
                underline = Brush("Brush.Alert");
                break;

            case AlertKind.RttfReady:
                surface = Brush("Brush.RttfReadySurface");
                border = Brush("Brush.RttfReady");
                valueBrush = Brush("Brush.RttfReady");
                valueWeight = FontWeights.Bold;
                underline = Brush("Brush.RttfReady");
                break;

            default:
                // Idle, or running with more than a minute left. Idle Jade slots use
                // the slightly lighter idle surface; everything else is "running".
                surface = view.Value == StripPresenter.JadeIdleText
                    ? Brush("Brush.Idle")
                    : Brush("Brush.Running");
                border = Brush("Brush.Muted");
                valueBrush = Brush("Brush.Muted");
                valueWeight = FontWeights.SemiBold;
                underline = Brushes.Transparent;
                break;
        }

        ui.Button.Background = surface;
        ui.Button.BorderBrush = border;
        ui.Value.Text = view.Value;
        ui.Value.Foreground = valueBrush;
        ui.Value.FontWeight = valueWeight;
        ui.Underline.Background = underline;
    }

    // ------------------------------------------------------------------
    // Completion animation
    // ------------------------------------------------------------------

    private void FireCompletionAnimation(StripSlot slot)
    {
        AlertKind alert = Presenter.View(slot, DateTime.UtcNow).Alert;
        RunCompletionAnimation(_slots[slot], BrightBrushFor(alert));
    }

    private static Brush? BrightBrushFor(AlertKind alert) => alert switch
    {
        AlertKind.Expired => BrushFromKey("Brush.AlertBright"),
        AlertKind.RttfReady => BrushFromKey("Brush.RttfReadyBright"),
        _ => null,
    };

    private static Brush? BrushFromKey(string key) => Application.Current?.TryFindResource(key) as Brush;

    /// <summary>
    /// Runs the gentle border-brighten-and-fade once. Any in-flight animation is
    /// cancelled first, so this never stacks and a restart immediately removes a
    /// leftover animation.
    /// </summary>
    private static void RunCompletionAnimation(SlotUi ui, Brush? bright)
    {
        ui.Pulse.BeginAnimation(UIElement.OpacityProperty, null);

        if (bright is null)
        {
            ui.Pulse.Opacity = 0;
            ui.Pulse.BorderBrush = Brushes.Transparent;
            return;
        }

        ui.Pulse.BorderBrush = bright;

        var animation = new DoubleAnimation(0.9, 0.0, new Duration(AlertPulseDuration))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.HoldEnd,
        };

        ui.Pulse.BeginAnimation(UIElement.OpacityProperty, animation);
    }

    private Brush Brush(string key) => (Brush)FindResource(key);

    // ------------------------------------------------------------------
    // Timer actions
    // ------------------------------------------------------------------

    private void OnStartOrRestart(StripSlot slot)
    {
        Presenter.StartOrRestart(slot, DateTime.UtcNow);
        AfterAction(slot);
    }

    private void OnAddJade(StripSlot slot)
    {
        Presenter.AddJade(slot, DateTime.UtcNow);
        AfterAction(slot);
    }

    private void OnClearJade(StripSlot slot)
    {
        Presenter.ClearJade(slot);
        AfterAction(slot);
    }

    /// <summary>
    /// Immediately repaints and drops any stale completion styling or leftover
    /// animation for the slot that was just acted on.
    /// </summary>
    private void AfterAction(StripSlot slot)
    {
        RunCompletionAnimation(_slots[slot], null);
        Refresh();
    }

    private void FoodButton_Click(object sender, RoutedEventArgs e) => OnStartOrRestart(StripSlot.Food);

    private void UtilityButton_Click(object sender, RoutedEventArgs e) => OnStartOrRestart(StripSlot.Utility);

    private void RttfButton_Click(object sender, RoutedEventArgs e) => OnStartOrRestart(StripSlot.Rttf);

    private void JadeOffButton_Click(object sender, RoutedEventArgs e) => OnAddJade(StripSlot.JadeOff);

    private void JadeDefButton_Click(object sender, RoutedEventArgs e) => OnAddJade(StripSlot.JadeDef);

    private void JadeOffButton_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        OnClearJade(StripSlot.JadeOff);
    }

    private void JadeDefButton_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        OnClearJade(StripSlot.JadeDef);
    }

    // ------------------------------------------------------------------
    // Developer preview
    // ------------------------------------------------------------------

    private void PreviewMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string tag })
            return;

        // Clear any animation left over from whatever was on screen.
        foreach (SlotUi ui in _slots.Values)
        {
            RunCompletionAnimation(ui, null);
        }

        if (tag == "Live")
        {
            Presenter.ShowLiveTimers();
        }
        else if (Enum.TryParse<PreviewScenario>(tag, out PreviewScenario scenario))
        {
            Presenter.ApplyPreview(scenario);
        }

        Refresh();

        // The "Completed" sample exists to demonstrate the one-shot animation.
        if (Presenter.ActivePreview == PreviewScenario.Completed)
        {
            foreach (StripSlot slot in Presenter.Slots)
            {
                FireCompletionAnimation(slot);
            }
        }
    }

    private void UpdateMenuCheckState()
    {
        if (DragGrip.ContextMenu is not ContextMenu menu)
            return;

        foreach (object item in menu.Items)
        {
            if (item is not MenuItem { IsCheckable: true, Tag: string tag })
                continue;

            bool isPreview = Presenter.IsPreviewing
                && Enum.TryParse<PreviewScenario>(tag, out PreviewScenario scenario)
                && scenario == Presenter.ActivePreview;

            ((MenuItem)item).IsChecked = isPreview;
        }
    }

    private void UpdateTitle()
    {
        Title = Presenter.IsPreviewing
            ? $"GW2 Timers - PREVIEW: {PreviewScenarios.NameOf(Presenter.ActivePreview!.Value)}"
            : "GW2 Timers";
    }

    // ------------------------------------------------------------------
    // Window chrome
    // ------------------------------------------------------------------

    private void PlaceInWorkArea()
    {
        const double margin = 28;
        Rect workArea = SystemParameters.WorkArea;

        Left = Math.Max(0, workArea.Right - Width - margin);
        Top = Math.Max(0, workArea.Bottom - Height - margin);
    }

    private void DragGrip_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // The grip is a plain Border, never a Button, so starting a drag here can
        // never activate a timer button underneath.
        if (e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void QuitButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}