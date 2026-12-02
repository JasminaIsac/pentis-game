using PentisGame.Data;
using PentisGame.Data.Models;

namespace PentisGame.UI.Forms;

/// <summary>
/// Fereastra unică a aplicației. Schimbă ecranele fără dialoguri separate.
/// </summary>
public sealed class MainForm : Form, IAppHost
{
    private readonly SettingsRepository _settingsRepository = new();
    private Control? _currentView;
    private bool _isFullscreen;
    private FormBorderStyle _windowedBorderStyle;
    private Rectangle _windowedBounds;

    /// <summary>
    /// Pornește aplicația pe meniul principal.
    /// </summary>
    public MainForm()
    {
        Text = "Pentis";
        Font = new Font("Segoe UI", 12F);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        KeyPreview = true;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(560, 520);
        Size = PreferredStartupSize();
        BackColor = Color.FromArgb(24, 24, 28);

        ShowMenu();
    }

    /// <inheritdoc />
    public Form Shell => this;

    /// <inheritdoc />
    public bool IsFullscreen => _isFullscreen;

    /// <inheritdoc />
    public void ShowMenu()
    {
        if (_isFullscreen)
        {
            SetFullscreen(false);
        }

        Text = "Pentis";
        SwapView(new MenuView(this));
    }

    /// <inheritdoc />
    public void ShowNameEntry()
    {
        Text = "Pentis — Nume";
        SwapView(new NameEntryView(this));
    }

    /// <inheritdoc />
    public void ShowContinue()
    {
        Text = "Pentis — Continuă";
        SwapView(new ContinueView(this));
    }

    /// <inheritdoc />
    public void ShowGame(string playerName, string keywordSaltHex, string keywordHashHex)
    {
        Text = "Pentis — Joc";
        var settings = _settingsRepository.Load();
        var game = new GameView(this, settings, playerName, keywordSaltHex, keywordHashHex);
        SwapView(game);
        game.Focus();

        if (settings.Fullscreen)
        {
            SetFullscreen(true);
        }
    }

    /// <inheritdoc />
    public void ShowGame(SavedGame savedGame)
    {
        Text = "Pentis — Continuă";
        var settings = _settingsRepository.Load();
        settings.BoardWidth = savedGame.BoardWidth;
        settings.BoardHeight = savedGame.BoardHeight;
        settings.DemoEnabled = false;
        var game = new GameView(
            this,
            settings,
            savedGame.Name,
            savedGame.KeywordSaltHex,
            savedGame.KeywordHashHex,
            savedGame);
        SwapView(game);
        game.Focus();

        if (settings.Fullscreen)
        {
            SetFullscreen(true);
        }
    }

    /// <inheritdoc />
    public void ShowHighScores()
    {
        Text = "Pentis — Clasament";
        SwapView(new HighScoresView(this));
    }

    /// <inheritdoc />
    public void ShowSettings()
    {
        Text = "Pentis — Setări";
        SwapView(new SettingsView(this, ShowMenu));
    }

    /// <inheritdoc />
    public void ShowAbout()
    {
        Text = "Pentis — Despre";
        SwapView(new AboutView(this));
    }

    /// <inheritdoc />
    public void SetFullscreen(bool enabled)
    {
        if (enabled == _isFullscreen)
        {
            return;
        }

        if (enabled)
        {
            _windowedBorderStyle = FormBorderStyle;
            _windowedBounds = Bounds;
            SuspendLayout();
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            Bounds = Screen.FromControl(this).Bounds;
            ResumeLayout(true);
            _isFullscreen = true;
        }
        else
        {
            SuspendLayout();
            WindowState = FormWindowState.Normal;
            FormBorderStyle = _windowedBorderStyle;
            Bounds = _windowedBounds;
            ResumeLayout(true);
            _isFullscreen = false;
        }

        BeginInvoke(() =>
        {
            if (_currentView is GameView game)
            {
                game.Relayout();
            }
        });
    }

    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_currentView is GameView game && game.HandleCommandKey(keyData))
        {
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (_currentView is GameView game)
        {
            game.HandleKeyUp(e);
        }

        base.OnKeyUp(e);
    }

    private void SwapView(Control next)
    {
        var previous = _currentView;
        _currentView = next;
        next.Dock = DockStyle.Fill;
        Controls.Add(next);
        next.BringToFront();
        next.Focus();

        if (previous is not null)
        {
            BeginInvoke(() =>
            {
                Controls.Remove(previous);
                previous.Dispose();
            });
        }
    }

    private static Size PreferredStartupSize()
    {
        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 900, 700);
        var width = Math.Clamp(work.Width * 3 / 4, 720, work.Width);
        var height = Math.Clamp(work.Height * 4 / 5, 600, work.Height);
        return new Size(width, height);
    }
}
