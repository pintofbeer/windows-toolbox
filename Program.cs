using System.ComponentModel;
using System.Diagnostics;

namespace WindowsToolbox;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = new Mutex(true, @"Local\Pintofbeer.WindowsToolbox", out var firstInstance);
        if (!firstInstance)
            return;

        try
        {
            ApplicationConfiguration.Initialize();
            using var iconStream = typeof(Program).Assembly.GetManifestResourceStream("Toolbox.ico")
                ?? throw new InvalidOperationException("The toolbox icon resource is missing.");
            using var trayIcon = new Icon(iconStream);
            using var tray = new ToolboxTray(trayIcon);
            Application.Run(tray);
        }
        finally
        {
            instance.ReleaseMutex();
        }
    }
}

internal sealed class ToolboxTray : ApplicationContext
{
    private readonly ContextMenuStrip menu = new();
    private readonly NotifyIcon icon;

    public ToolboxTray(Icon trayIcon)
    {
        var amplifiers = new ToolStripMenuItem("Restart speaker amplifiers");
        // A placeholder lets WinForms open the submenu before its first refresh.
        amplifiers.DropDownItems.Add("Looking for speaker amplifiers…");
        amplifiers.DropDownOpening += (_, _) => PopulateAmplifiers(amplifiers);
        menu.Items.Add(amplifiers);
        menu.Items.Add("Restart audio services", null, async (_, _) => await RunRepairAsync(
            "Restart audio services", AudioRepairs.RestartServices, "Windows audio services restarted."));

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Settings…", null, (_, _) => OpenSettings());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        icon = new NotifyIcon
        {
            Icon = trayIcon,
            Text = "Windows Toolbox",
            ContextMenuStrip = menu,
            Visible = true
        };
    }

    private void PopulateAmplifiers(ToolStripMenuItem menuItem)
    {
        while (menuItem.DropDownItems.Count > 0)
            menuItem.DropDownItems[0].Dispose();

        SpeakerAmplifier[] devices;
        try
        {
            devices = SpeakerAmplifiers.Find();
        }
        catch (InvalidOperationException ex)
        {
            menuItem.DropDownItems.Add("Could not discover speaker amplifiers", null,
                (_, _) => ShowMessage(ex.Message, MessageBoxIcon.Error));
            return;
        }

        if (devices.Length == 0)
        {
            menuItem.DropDownItems.Add("No speaker amplifiers found").Enabled = false;
            return;
        }

        foreach (var device in devices)
        {
            var sameName = devices.Count(other => string.Equals(other.Name, device.Name, StringComparison.OrdinalIgnoreCase));
            var label = sameName > 1 ? $"{device.Name} ({device.InstanceId})" : device.Name;
            menuItem.DropDownItems.Add(label, null, async (_, _) => await RunRepairAsync(
                "Restart speaker amplifier", AudioRepairs.RestartAmplifiers([device]),
                "Device restart command finished. Resume playback to check the sound."));
        }

        if (devices.Length > 1)
        {
            menuItem.DropDownItems.Add(new ToolStripSeparator());
            menuItem.DropDownItems.Add("Restart all speaker amplifiers", null, async (_, _) => await RunRepairAsync(
                "Restart all speaker amplifiers", AudioRepairs.RestartAmplifiers(devices),
                "Device restart commands finished. Resume playback to check the sound."));
        }
    }

    private void OpenSettings()
    {
        try
        {
            using var settings = new SettingsWindow(icon.Icon!);
            settings.ShowDialog();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            ShowMessage($"Could not read your startup setting.\n\n{ex.Message}", MessageBoxIcon.Error);
        }
    }

    private async Task RunRepairAsync(string label, string script, string completionMessage)
    {
        // Keep the tray open and prevent another repair while an elevated command is in progress.
        foreach (ToolStripItem item in menu.Items)
            item.Enabled = false;

        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoProfile -NonInteractive -EncodedCommand " +
                    Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script)),
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            }) ?? throw new InvalidOperationException("Windows did not start the repair command.");

            await process.WaitForExitAsync();

            switch (process.ExitCode)
            {
                case 0:
                    icon.ShowBalloonTip(5000, "Windows Toolbox", completionMessage, ToolTipIcon.Info);
                    break;
                case 3010:
                    ShowMessage("Windows reported that a reboot is required to finish restarting an audio device.", MessageBoxIcon.Warning);
                    break;
                default:
                    ShowMessage($"Windows reported error {process.ExitCode} while running “{label}”.", MessageBoxIcon.Error);
                    break;
            }
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            icon.ShowBalloonTip(4000, "Windows Toolbox", "Repair cancelled.", ToolTipIcon.Info);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            ShowMessage($"Could not run “{label}”.\n\n{ex.Message}", MessageBoxIcon.Error);
        }
        finally
        {
            foreach (ToolStripItem item in menu.Items)
                item.Enabled = true;
        }
    }

    private static void ShowMessage(string message, MessageBoxIcon severity) =>
        MessageBox.Show(message, "Windows Toolbox", MessageBoxButtons.OK, severity);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            icon.Visible = false;
            icon.Dispose();
            menu.Dispose();
        }

        base.Dispose(disposing);
    }
}
