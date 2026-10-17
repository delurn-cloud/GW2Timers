using System.Windows;

namespace GW2Timers;

public partial class App : Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        // PHASE 2 MOCKUP.
        // Single-instance handling is deliberately deferred (see README "Deferred").
        new MainWindow().Show();
    }
}