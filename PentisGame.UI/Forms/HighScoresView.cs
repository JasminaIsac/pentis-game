using PentisGame.Data;
using PentisGame.Data.Models;

namespace PentisGame.UI.Forms;

/// <summary>
/// Clasament: partidele terminate cu culoare distinctă, cele neterminate simple.
/// </summary>
internal sealed class HighScoresView : UserControl
{
    private static readonly Color FinishedColor = Color.FromArgb(120, 220, 160);
    private static readonly Color UnfinishedColor = Color.FromArgb(200, 200, 210);

    private readonly IAppHost _host;
    private readonly GameSaveRepository _saves = new();
    private readonly ListBox _list;
    private readonly List<SavedGame> _games = [];
    private readonly Button _delete;
    private readonly Button _back;
    private readonly Label _legend;

    public HighScoresView(IAppHost host)
    {
        _host = host;

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(24, 24, 28);
        Font = new Font("Segoe UI", 12F);

        var title = new Label
        {
            Text = "Clasament",
            Dock = DockStyle.Top,
            Height = 56,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = Color.White,
        };
        Controls.Add(title);

        _legend = new Label
        {
            Text = "Verde = joc terminat   ·   Gri = salvat / neterminat",
            Dock = DockStyle.Top,
            Height = 28,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(160, 160, 170),
        };
        Controls.Add(_legend);

        _list = new ListBox
        {
            BackColor = Color.FromArgb(36, 36, 44),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 32,
            Font = new Font("Consolas", 12F),
        };
        _list.DrawItem += OnDrawItem;
        Controls.Add(_list);

        _delete = CreateButton("Șterge", (_, _) => DeleteSelected());
        _back = CreateButton("Înapoi", (_, _) => _host.ShowMenu());
        Controls.Add(_delete);
        Controls.Add(_back);

        Resize += (_, _) => LayoutUi();
        ReloadList();
        LayoutUi();
    }

    private void ReloadList()
    {
        _games.Clear();
        _games.AddRange(_saves.LoadLeaderboard());
        _list.Items.Clear();

        if (_games.Count == 0)
        {
            _list.Items.Add("Niciun scor încă");
            _delete.Enabled = false;
            return;
        }

        _delete.Enabled = true;
        for (var i = 0; i < _games.Count; i++)
        {
            var g = _games[i];
            var status = g.IsFinished ? "terminat" : "salvat";
            _list.Items.Add($"{i + 1,2}.  {g.Name,-12}  {g.Score,6}  Niv. {g.Level,2}  ({status})");
        }

        _list.SelectedIndex = 0;
    }

    private void DeleteSelected()
    {
        if (_games.Count == 0 || _list.SelectedIndex < 0 || _list.SelectedIndex >= _games.Count)
        {
            MessageBox.Show(
                _host.Shell,
                "Alege o înregistrare din listă.",
                "Șterge",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        var game = _games[_list.SelectedIndex];

        if (!game.HasKeyword)
        {
            MessageBox.Show(
                _host.Shell,
                "Această înregistrare nu are parolă și nu poate fi ștearsă astfel.",
                "Șterge",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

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
                "Șterge",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(
            _host.Shell,
            $"Ștergi definitiv înregistrarea lui {game.Name}?",
            "Șterge",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _saves.DeleteByName(game.Name);
            ReloadList();
            LayoutUi();
        }
        catch (IOException ex)
        {
            MessageBox.Show(
                _host.Shell,
                $"Nu am putut șterge.\n{ex.Message}",
                "Șterge",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void LayoutUi()
    {
        var width = Math.Clamp(ClientSize.Width - 80, 360, 640);
        var left = (ClientSize.Width - width) / 2;
        _list.Bounds = new Rectangle(left, 100, width, Math.Max(120, ClientSize.Height - 200));
        _delete.Location = new Point(left, ClientSize.Height - 72);
        _back.Location = new Point(left + width - _back.Width, ClientSize.Height - 72);
    }

    private void OnDrawItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0 || e.Index >= _list.Items.Count)
        {
            return;
        }

        var text = _list.Items[e.Index]?.ToString() ?? "";
        var color = UnfinishedColor;
        if (_games.Count > 0 && e.Index < _games.Count && _games[e.Index].IsFinished)
        {
            color = FinishedColor;
        }

        using var brush = new SolidBrush(color);
        e.Graphics.DrawString(text, e.Font ?? Font, brush, e.Bounds.Location);
        e.DrawFocusRectangle();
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
