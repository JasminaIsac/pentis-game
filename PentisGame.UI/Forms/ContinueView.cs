using PentisGame.Data;
using PentisGame.Data.Models;

namespace PentisGame.UI.Forms;

/// <summary>
/// Alegerea unei partide neterminate pentru continuare.
/// </summary>
internal sealed class ContinueView : UserControl
{
    private readonly IAppHost _host;
    private readonly ListBox _list;
    private readonly List<SavedGame> _games;

    public ContinueView(IAppHost host)
    {
        _host = host;
        _games = new GameSaveRepository().LoadContinuable().ToList();

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(24, 24, 28);
        Font = new Font("Segoe UI", 12F);

        var title = new Label
        {
            Text = "Continuă",
            Bounds = new Rectangle(0, 24, 10, 40),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Top,
            Height = 56,
        };
        Controls.Add(title);

        _list = new ListBox
        {
            BackColor = Color.FromArgb(36, 36, 44),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 12F),
        };
        foreach (var game in _games)
        {
            _list.Items.Add($"{game.Name}  —  scor {game.Score}  ·  nivel {game.Level}");
        }

        if (_games.Count > 0)
        {
            _list.SelectedIndex = 0;
        }

        _list.DoubleClick += (_, _) => ContinueSelected();
        Controls.Add(_list);

        var play = CreateButton("Continuă", (_, _) => ContinueSelected());
        var back = CreateButton("Înapoi", (_, _) => _host.ShowMenu());
        Controls.Add(play);
        Controls.Add(back);

        Resize += (_, _) =>
        {
            var width = Math.Clamp(ClientSize.Width - 80, 320, 560);
            var left = (ClientSize.Width - width) / 2;
            _list.Bounds = new Rectangle(left, 80, width, Math.Max(120, ClientSize.Height - 200));
            play.Location = new Point(left, ClientSize.Height - 72);
            back.Location = new Point(left + width - back.Width, ClientSize.Height - 72);
        };

        OnResize(EventArgs.Empty);
    }

    private void ContinueSelected()
    {
        if (_list.SelectedIndex < 0 || _list.SelectedIndex >= _games.Count)
        {
            MessageBox.Show(
                _host.Shell,
                "Alege un jucător din listă.",
                "Continuă",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var game = _games[_list.SelectedIndex];
        if (game.HasKeyword)
        {
            var keyword = KeywordPrompt.Ask(
                _host.Shell,
                "Parolă",
                $"Introdu parola pentru „{game.Name}”:",
                confirm: false);

            if (keyword is null)
            {
                return;
            }

            if (!KeywordProtector.Verify(keyword, game.KeywordSaltHex, game.KeywordHashHex))
            {
                MessageBox.Show(
                    _host.Shell,
                    "Parolă greșită.",
                    "Continuă",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }
        }

        _host.ShowGame(game);
    }

    private static Button CreateButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            Size = new Size(160, 40),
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
