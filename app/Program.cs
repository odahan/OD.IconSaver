using OD.GitHubUpdater;

namespace IconSaver;

internal static class Program
{
    /// <summary>Handles the updater handoff before starting the normal WPF application.</summary>
    [STAThread]
    public static int Main(string[] args)
    {
        if (GitHubUpdater.TryHandleUpdateMode(args, null))
        {
            UpdateDiagnostic? diagnostic = GitHubUpdater.ApplyUpdateModeAsync(showFailureMessage: false)
                .GetAwaiter().GetResult();
            if (diagnostic is null)
                return 0;

            var errorApp = new App();
            errorApp.InitializeComponent();
            string title = diagnostic.Code == UpdateErrorCode.NoPendingUpdate ? "No update pending" : "Update failed";
            AppDialog.ShowUpdateMessage(null, title, diagnostic.Message);
            return 1;
        }

        var app = new App();
        app.InitializeComponent();
        app.Startup += app.StartNormal;
        return app.Run();
    }
}
