namespace PentisGame.UI.Forms;

/// <summary>
/// Meniu de pauză peste joc: Continuă, Setări, Ieșire.
/// </summary>
internal sealed class PauseMenuOverlay : UserControl
{
    private readonly Panel _card;
    private readonly Label _title;
    private readonly Button _resumeButton;
    private readonly Button _settingsButton;
    private readonly Button _exitButton;

    public event Action? ResumeRequested;
    public event Action? SettingsRequested;
    public event Action? ExitRequested;

    public PauseMenuOverlay()
    {
        Dock = DockStyle.Fill;
        TabStop = true;
        // Fundal opac: se vede doar meniul de pauză, nu alt ecran pe dedesubt.
        BackColor = Color.FromArgb(18, 18, 22);

        _card = new Panel
        {
            Size = new Size(280, 280),
            BackColor = Color.FromArgb(36, 36, 44),
        };
        Controls.Add(_card);

        _title = new Label
        {
            Text = "PAUZĂ",
            Bounds = new Rectangle(0, 24, 280, 40),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 22F, FontStyle.Bold),
            ForeColor = Color.White,
        };
        _card.Controls.Add(_title);

        _resumeButton = CreateButton("Continuă", 80, (_, _) => ResumeRequested?.Invoke());
        _settingsButton = CreateButton("Setări", 136, (_, _) => SettingsRequested?.Invoke());
        _exitButton = CreateButton("Ieșire", 192, (_, _) => ExitRequested?.Invoke());
        _card.Controls.Add(_resumeButton);
        _card.Controls.Add(_settingsButton);
        _card.Controls.Add(_exitButton);

        Resize += (_, _) => CenterCard();
        CenterCard();
    }

    public void FocusDefault()
    {
        _resumeButton.Focus();
    }

    private void CenterCard()
    {
        _card.Location = new Point(
            Math.Max(0, (ClientSize.Width - _card.Width) / 2),
            Math.Max(0, (ClientSize.Height - _card.Height) / 2));
    }

    private static Button CreateButton(string text, int top, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            Bounds = new Rectangle(40, top, 200, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F),
            UseVisualStyleBackColor = false,
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 100);
        button.Click += onClick;
        return button;
    }
}
