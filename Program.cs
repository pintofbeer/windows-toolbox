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

internal sealed record RepairAction(string Label, string Executable, string Arguments, string SuccessMessage);

internal sealed class ToolboxTray : ApplicationContext
{
    private static readonly RepairAction[] Repairs =
    [
        new(
            "Restart speaker amplifier",
            "pnputil.exe",
            @"/restart-device ""ACPI\CSC3551\1""",
            "Reset command finished. Resume playback to check the sound.")
    ];

    private readonly ContextMenuStrip menu = new();
    private readonly NotifyIcon icon;

    public ToolboxTray(Icon trayIcon)
    {
        foreach (var repair in Repairs)
        {
            menu.Items.Add(repair.Label, null, async (_, _) => await RunRepairAsync(repair));
        }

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

    private async Task RunRepairAsync(RepairAction repair)
    {
        // Keep the tray open and prevent another repair while an elevated command is in progress.
        foreach (ToolStripItem item in menu.Items)
            item.Enabled = false;

        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, repair.Executable),
                Arguments = repair.Arguments,
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            }) ?? throw new InvalidOperationException("Windows did not start the repair command.");

            await process.WaitForExitAsync();

            switch (process.ExitCode)
            {
                case 0:
                    icon.ShowBalloonTip(5000, "Windows Toolbox", repair.SuccessMessage, ToolTipIcon.Info);
                    break;
                case 3010:
                    ShowMessage("Windows reported that a reboot is required to finish restarting the device.", MessageBoxIcon.Warning);
                    break;
                default:
                    ShowMessage($"Windows reported error {process.ExitCode} while running “{repair.Label}”.", MessageBoxIcon.Error);
                    break;
            }
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            icon.ShowBalloonTip(4000, "Windows Toolbox", "Repair cancelled.", ToolTipIcon.Info);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            ShowMessage($"Could not run “{repair.Label}”.\n\n{ex.Message}", MessageBoxIcon.Error);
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
