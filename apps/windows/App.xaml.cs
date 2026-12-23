using System;
using System.IO;
using System.Windows;
using System.Threading;

namespace SnapSlot;

public partial class App : Application
{
    private Mutex? instance;
    private RailWindow? rail;
    public static string SessionDirectory { get; private set; } = "";
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        bool smoke = e.Args.Length > 1 && e.Args[0] == "--smoke-test";
        instance = new Mutex(true, smoke ? @"Local\SnapSlot.SmokeTest" : @"Local\SnapSlot", out bool first);
        if (!first) { Shutdown(); return; }
        var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SnapSlot");
        var root = Path.Combine(appData, smoke ? "SmokeSessions" : "Sessions");
        var preferences = smoke ? null : new PreferencesStore(Path.Combine(appData, "preferences.json"), !File.Exists(Path.Combine(appData, "image-intake-off")));
        var session = new SessionStorage(root, preferences?.Value.RetainNotes == true);
        SessionDirectory = session.DirectoryPath;
        if (smoke) appData = Path.Combine(SessionDirectory, "Settings");
        preferences ??= new PreferencesStore(Path.Combine(appData, "preferences.json"));
        MainWindow = rail = new RailWindow(appData, preferences, session, smoke);
        MainWindow.Show();
        if (smoke)
        {
            var output = Path.GetFullPath(e.Args[1]);
            MainWindow.Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    await ((RailWindow)MainWindow).RunSmokeTest(output);
                    Shutdown(0);
                }
                catch (Exception ex)
                {
                    Directory.CreateDirectory(output);
                    File.WriteAllText(Path.Combine(output, "desktop-error.txt"), ex.ToString());
                    Shutdown(1);
                }
            });
        }
    }
    protected override void OnExit(ExitEventArgs e)
    {
        rail?.CleanupSession();
        instance?.Dispose();
        base.OnExit(e);
    }
}
