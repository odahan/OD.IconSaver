using System.Reflection;
using System.Windows;
using OD.GitHubUpdater;

namespace IconSaver;

internal static class AppUpdate
{
    private static readonly GitHubUpdater Updater = new(new UpdateOptions
    {
        Owner = "odahan",
        Repository = "OD.IconSaver",
        AssetName = "IconSaver.exe",
    });

    /// <summary>Checks GitHub on demand and prepares the update after the user approves it.</summary>
    internal static async Task CheckAsync(Window owner, Func<bool> canClose)
    {
        const string checkTitle = "Check for updates";
        CheckResult check;
        try
        {
            check = await AppDialog.RunUpdateOperationAsync(owner, checkTitle, "Checking GitHub for updates…", null,
                (token, _) => Updater.CheckAsync(force: true, cancellationToken: token));
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (check.Status == CheckStatus.Failed)
        {
            AppDialog.ShowUpdateMessage(owner, "Update check failed", check.Diagnostic!.Message);
            return;
        }

        if (check.Update is not { } update)
        {
            AppDialog.ShowUpdateMessage(owner, checkTitle, "No newer release of Icon Saver was found.");
            return;
        }

        bool supportsInPlaceUpdates = typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Any(attribute => attribute.Key == "SupportsInPlaceUpdates" && attribute.Value == "true");
        if (!supportsInPlaceUpdates)
        {
            AppDialog.ShowUpdateMessage(owner, "Update available",
                "Install updates from the standalone IconSaver.exe release.");
            return;
        }

        string version = update.RemoteVersion.ToString(update.RemoteVersion.Revision == 0 ? 3 : 4);
        if (!AppDialog.ConfirmUpdate(owner, version))
            return;

        if (!canClose())
        {
            AppDialog.ShowUpdateMessage(owner, "Update postponed", "Try again after the current layout operation finishes.");
            return;
        }

        InstallResult install = await AppDialog.RunUpdateOperationAsync(owner, "Install update",
            $"Downloading Icon Saver {version}…", update.AssetSize,
            (token, progress) => Updater.InstallAsync(update, () => owner.Dispatcher.Invoke(canClose), progress, token));

        if (install.Status == InstallStatus.ReadyToExit)
            Application.Current.Shutdown();
        else if (install.Status == InstallStatus.Failed)
            AppDialog.ShowUpdateMessage(owner, "Update failed", install.Diagnostic!.Message);
    }
}
