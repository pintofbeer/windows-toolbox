using Microsoft.Win32;
using System.Security;

namespace WindowsToolbox;

internal sealed class SettingsWindow : Form
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupEntry = "Pintofbeer.WindowsToolbox";

    private readonly CheckBox launchAtSignIn = new()
    {
        Text = "Launch Windows Toolbox when I sign in",
        AutoSize = true
    };

    public SettingsWindow(Icon icon)
    {
        Text = "Windows Toolbox Settings";
        Icon = icon;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var save = new Button { Text = "Save", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        save.Click += (_, _) => SaveStartupSetting();
        AcceptButton = save;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 12, 0, 0)
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(save);

        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(16)
        };
        layout.Controls.Add(launchAtSignIn, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        Controls.Add(layout);

        using var run = Registry.CurrentUser.OpenSubKey(RunKey);
        launchAtSignIn.Checked = run?.GetValue(StartupEntry) is string;
    }

    private void SaveStartupSetting()
    {
        try
        {
            if (launchAtSignIn.Checked)
            {
                using var run = Registry.CurrentUser.CreateSubKey(RunKey);
                run.SetValue(StartupEntry, $"\"{Application.ExecutablePath}\"", RegistryValueKind.String);
            }
            else
            {
                using var run = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
                run?.DeleteValue(StartupEntry, throwOnMissingValue: false);
            }

            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException)
        {
            MessageBox.Show(this, $"Could not save your startup setting.\n\n{ex.Message}",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
