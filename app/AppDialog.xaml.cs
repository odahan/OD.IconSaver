using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace IconSaver;

public partial class AppDialog : Window
{
    private const string DonationUrl = "https://buymeacoffee.com/knhsynths";
    private bool exactMatchesOnly;

    private AppDialog(Window? owner, string title, string template)
    {
        InitializeComponent();
        if (owner is null)
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ShowInTaskbar = true;
        }
        else
        {
            Owner = owner;
            Icon = owner.Icon;
        }
        Title = title;
        DialogContent.ContentTemplate = (DataTemplate)FindResource(template);
    }

    /// <summary>Returns the approved description, or null when the user cancels.</summary>
    internal static string? RequestDescription(Window owner)
    {
        var dialog = new AppDialog(owner, "Save current layout", "DescriptionContent");
        var input = new DescriptionInput();
        dialog.DialogContent.Content = input;
        dialog.AcceptButton.Content = "_Save";
        dialog.AcceptButton.IsDefault = true;
        return dialog.ShowDialog() == true ? input.Description.Trim() : null;
    }

    /// <summary>Asks for explicit approval before removing the selected layout.</summary>
    internal static bool ConfirmDeletion(Window owner, SavedLayout layout)
    {
        var dialog = new AppDialog(owner, "Delete saved layout", "DeleteContent");
        dialog.DialogContent.Content = layout;
        dialog.AcceptButton.Content = "_Delete";
        dialog.FocusCancel();
        return dialog.ShowDialog() == true;
    }

    /// <summary>Returns the chosen match policy, or null when the user cancels the restore.</summary>
    internal static bool? ConfirmLegacyMatches(Window owner, LegacyLabelMatch[] matches)
    {
        var dialog = new AppDialog(owner, "Restore older layout", "LegacyMatchesContent") { Width = 480 };
        dialog.DialogContent.Content = matches;
        dialog.ExactMatchesButton.Visibility = Visibility.Visible;
        dialog.AcceptButton.Content = "Restore by _name";
        dialog.FocusCancel();
        return dialog.ShowDialog() == true ? !dialog.exactMatchesOnly : null;
    }

    /// <summary>Confirms whether to restore the recovery copy or start an empty history.</summary>
    internal static bool ConfirmRecovery(Window owner, bool backupAvailable)
    {
        var dialog = new AppDialog(owner, "Recover layout history", "RecoveryContent");
        dialog.DialogContent.Content = new RecoveryDetails(backupAvailable
            ? "The layout history is unreadable. Recover your saved layouts from the recovery copy?"
            : "The layout history is unreadable and there is no usable recovery copy. Start a new, empty history?");
        dialog.AcceptButton.Content = backupAvailable ? "_Recover layouts" : "_Start new history";
        dialog.FocusCancel();
        return dialog.ShowDialog() == true;
    }

    /// <summary>Shows a screen-related restore refusal or asks for approval of a partial restore.</summary>
    internal static bool ShowScreenRestoreNotice(Window owner, ScreenRestoreNotice notice)
    {
        var dialog = new AppDialog(owner, notice.Title, "ScreenRestoreContent") { Width = 480 };
        dialog.DialogContent.Content = notice;
        if (notice.CanConfirm)
            dialog.AcceptButton.Content = "_Restore active screens";
        else
        {
            dialog.CancelButton.Content = "_Close";
            dialog.AcceptButton.Visibility = Visibility.Collapsed;
        }
        dialog.FocusCancel();
        return dialog.ShowDialog() == true;
    }

    /// <summary>Shows app information and returns whether the user requested an update check.</summary>
    internal static bool ShowAbout(Window owner)
    {
        var dialog = new AppDialog(owner, $"About {App.DisplayName}", "AboutContent");
        dialog.DialogContent.Content = new AboutDetails(App.DisplayName, owner.Icon, App.DisplayVersion);
        dialog.AcceptButton.Content = "Check for _updates";
        dialog.CancelButton.Content = "_Close";
        dialog.FocusCancel();
        return dialog.ShowDialog() == true;
    }

    /// <summary>Shows an update result using the application theme, including in auxiliary mode.</summary>
    internal static void ShowUpdateMessage(Window? owner, string title, string message)
    {
        var dialog = new AppDialog(owner, title, "UpdateMessageContent");
        dialog.DialogContent.Content = message;
        dialog.AcceptButton.Visibility = Visibility.Collapsed;
        dialog.CancelButton.Content = "_Close";
        dialog.FocusCancel();
        dialog.ShowDialog();
    }

    /// <summary>Asks for permission to download the new version and restart Icon Saver.</summary>
    internal static bool ConfirmUpdate(Window owner, string version)
    {
        var dialog = new AppDialog(owner, "Update available", "UpdateMessageContent");
        dialog.DialogContent.Content = $"Icon Saver {version} is available. If you update, Icon Saver will close and restart once the download is ready.";
        dialog.AcceptButton.Content = "_Update";
        dialog.CancelButton.Content = "_Later";
        dialog.FocusCancel();
        return dialog.ShowDialog() == true;
    }

    /// <summary>Displays progress and keeps the owner disabled until the operation completes or cancels.</summary>
    internal static async Task<T> RunUpdateOperationAsync<T>(Window owner, string title, string message,
        long? totalBytes, Func<CancellationToken, IProgress<long>, Task<T>> operation)
    {
        using var cancellation = new CancellationTokenSource();
        var details = new UpdateProgress(message, totalBytes);
        var dialog = new AppDialog(owner, title, "UpdateProgressContent");
        dialog.DialogContent.Content = details;
        dialog.AcceptButton.Visibility = Visibility.Collapsed;
        dialog.FocusCancel();

        bool completed = false;
        dialog.Closing += (_, e) =>
        {
            if (completed)
                return;

            e.Cancel = true;
            if (cancellation.IsCancellationRequested)
                return;

            dialog.CancelButton.IsEnabled = false;
            details.Message = "Canceling…";
            cancellation.Cancel();
        };

        Task<T>? pending = null;
        async Task<T> StartAsync() => await operation(cancellation.Token, new Progress<long>(received =>
        {
            if (!cancellation.IsCancellationRequested)
                details.Report(received);
        }));

        dialog.ContentRendered += async (_, _) =>
        {
            if (pending is not null)
                return;

            pending = StartAsync();
            await Task.WhenAny(pending);
            completed = true;
            dialog.Close();
        };
        dialog.ShowDialog();
        return await pending!;
    }

    private void FocusDescription(object sender, RoutedEventArgs e) => ((UIElement)sender).Focus();

    private void FocusCancel()
    {
        CancelButton.IsDefault = true;
        Loaded += (_, _) => CancelButton.Focus();
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => Close();

    private void Accept(object sender, RoutedEventArgs e) => DialogResult = true;

    private void AcceptExactMatches(object sender, RoutedEventArgs e)
    {
        exactMatchesOnly = true;
        DialogResult = true;
    }

    private void OpenDonationPage(object sender, RoutedEventArgs e)
    {
        try
        {
            using Process? browser = Process.Start(new ProcessStartInfo(DonationUrl) { UseShellExecute = true });
            DonationError.Visibility = Visibility.Collapsed;
        }
        catch (Win32Exception)
        {
            DonationError.Visibility = Visibility.Visible;
        }
    }

    private sealed class DescriptionInput
    {
        public string Description { get; set; } = "";
    }

    private sealed record AboutDetails(string Name, ImageSource Icon, string? Version);

    private sealed record RecoveryDetails(string Message);

    private sealed class UpdateProgress(string message, long? totalBytes) : ObservableObject
    {
        private string currentMessage = message;
        private double percentage;
        private bool isIndeterminate = totalBytes is null or <= 0;

        public string Message
        {
            get => currentMessage;
            set => SetProperty(ref currentMessage, value);
        }

        public double Percentage
        {
            get => percentage;
            private set => SetProperty(ref percentage, value);
        }

        public bool IsIndeterminate
        {
            get => isIndeterminate;
            private set => SetProperty(ref isIndeterminate, value);
        }

        /// <summary>Reports downloaded bytes and switches to indeterminate progress during verification.</summary>
        internal void Report(long received)
        {
            if (totalBytes is not > 0)
                return;

            Percentage = Math.Clamp(100d * received / totalBytes.Value, 0, 100);
            if (Percentage >= 100)
            {
                Message = "Verifying the update…";
                IsIndeterminate = true;
            }
        }
    }
}
