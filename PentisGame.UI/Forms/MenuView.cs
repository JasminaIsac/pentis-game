using PentisGame.Data;

namespace PentisGame.UI.Forms;

/// <summary>
/// Meniul principal în fereastra unică.
/// </summary>
internal sealed class MenuView : UserControl
{
    private readonly IAppHost _host;
    private readonly Label _title;
    private readonly List<Button> _buttons = [];

    public MenuView(IAppHost host)
    {
        _host = host;
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(24, 24, 28);
        Font = new Font("Segoe UI", 12F);

        _title = new Label
        {
            Text = "Pentis",
            Size = new Size(300, 48),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 22F, FontStyle.Bold),
            ForeColor = Color.White,
        };
        Controls.Add(_title);

        _buttons.Add(CreateButton("Joc nou", (_, _) => _host.ShowNameEntry()));

        var hasContinuable = new GameSaveRepository().LoadContinuable().Count > 0;
        if (hasContinuable)
        {
            _buttons.Add(CreateButton("Continuă", (_, _) => _host.ShowContinue()));
        }

        _buttons.Add(CreateButton("Clasament", (_, _) => _host.ShowHighScores()));
        _buttons.Add(CreateButton("Setări", (_, _) => _host.ShowSettings()));
        _buttons.Add(CreateButton("Despre", (_, _) => _host.ShowAbout()));
        _buttons.Add(CreateButton("Ieșire", (_, _) => _host.Shell.Close()));
        foreach (var button in _buttons)
        {
            Controls.Add(button);
        }

        Resize += (_, _) => LayoutMenu();
        LayoutMenu();
    }

    private void LayoutMenu()
    {
        var buttonWidth = Math.Clamp(ClientSize.Width / 2, 220, 320);
        var left = (ClientSize.Width - buttonWidth) / 2;
        var startY = Math.Max(100, ClientSize.Height / 5);

        _title.Size = new Size(Math.Min(ClientSize.Width - 40, 400), 48);
        _title.Location = new Point((ClientSize.Width - _title.Width) / 2, Math.Max(24, startY - 70));

        var top = startY;
        foreach (var button in _buttons)
        {
            button.Size = new Size(buttonWidth, 44);
            button.Location = new Point(left, top);
            top += 56;
        }
    }

    private static Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
            UseVisualStyleBackColor = false,
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 100);
        button.Click += onClick;
        return button;
    }
}
