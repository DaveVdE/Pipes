using System.Drawing;

namespace Pipes;

internal sealed class SettingsDialog : Form
{
    private readonly NumericUpDown _pipeCountInput;
    private readonly NumericUpDown _speedInput;
    private readonly CheckBox _shadowsCheckbox;

    public ScreensaverSettings Settings { get; }

    public SettingsDialog(ScreensaverSettings settings)
    {
        Settings = settings;

        Text = "3D Pipes Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(300, 170);

        var pipeCountLabel = new Label { Text = "Pipe count:", Location = new Point(16, 22), AutoSize = true };
        _pipeCountInput = new NumericUpDown
        {
            Minimum = 2,
            Maximum = 16,
            Value = Math.Clamp(settings.PipeCount, 2, 16),
            Location = new Point(160, 18),
            Width = 120,
        };

        var speedLabel = new Label { Text = "Growth speed (%):", Location = new Point(16, 54), AutoSize = true };
        _speedInput = new NumericUpDown
        {
            Minimum = 50,
            Maximum = 300,
            Increment = 10,
            Value = Math.Clamp(settings.GrowthSpeedPercent, 50, 300),
            Location = new Point(160, 50),
            Width = 120,
        };

        _shadowsCheckbox = new CheckBox
        {
            Text = "Enable shadows (uses more GPU)",
            Checked = settings.ShadowsEnabled,
            Location = new Point(16, 88),
            AutoSize = true,
        };

        var okButton = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(114, 130), Width = 80 };
        var cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(204, 130), Width = 80 };

        okButton.Click += (_, _) => ApplyToSettings();

        Controls.Add(pipeCountLabel);
        Controls.Add(_pipeCountInput);
        Controls.Add(speedLabel);
        Controls.Add(_speedInput);
        Controls.Add(_shadowsCheckbox);
        Controls.Add(okButton);
        Controls.Add(cancelButton);

        AcceptButton = okButton;
        CancelButton = cancelButton;
    }

    private void ApplyToSettings()
    {
        Settings.PipeCount = (int)_pipeCountInput.Value;
        Settings.GrowthSpeedPercent = (int)_speedInput.Value;
        Settings.ShadowsEnabled = _shadowsCheckbox.Checked;
    }
}
