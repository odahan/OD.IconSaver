using System.IO;
using System.Windows;

namespace IconSaver;

public partial class App : Application
{
    internal const string DisplayName = "Icon Saver";

    /// <summary>Gets the application version shown in the interface.</summary>
    internal static string? DisplayVersion { get; } = typeof(App).Assembly.GetName().Version?.ToString(3);

    private readonly DesktopIcons desktop = new();

    /// <summary>Starts the regular window or the screenshot session.</summary>
    internal void StartNormal(object sender, StartupEventArgs e)
    {
        string? screenshotPath = null;
        string[] args = e.Args;
        if (args.Length != 0)
        {
            if (args.Length != 2 || args[0] != "--screenshot" ||
                !string.Equals(Path.GetExtension(args[1]), ".png", StringComparison.OrdinalIgnoreCase))
            {
                Shutdown(2);
                return;
            }

            screenshotPath = args[1];
        }

        string dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IconSaver");
        MainWindow = new MainWindow(new LayoutStore(dataFolder), desktop, screenshotPath);
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        desktop.Dispose();
        base.OnExit(e);
    }
}
