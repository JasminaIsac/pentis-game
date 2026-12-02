using System.Diagnostics;
using PentisGame.Core;
using PentisGame.Data;
using PentisGame.Data.Models;
using PentisGame.UI.Demo;
using PentisGame.UI.Rendering;

namespace PentisGame.UI.Forms;

/// <summary>
/// Ecranul de joc în fereastra unică: buclă de timp, taste, demo și panoul lateral.
/// </summary>
internal sealed class GameView : UserControl
{
    private readonly IAppHost _host;
    private readonly GameEngine _engine;
    private readonly BoardRenderer _renderer;
    private readonly Theme _theme;
    private readonly GameSettings _settings;
    private readonly string _playerName;
    private readonly string _keywordSaltHex;
    private readonly string _keywordHashHex;
    private readonly SavedGame? _resume;
    private readonly GameSaveRepository _saves = new();
    private readonly DemoDirector _demo;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Font _titleFont;
    private readonly Font _labelFont;
    private readonly Font _valueFont;
    private readonly Font _overlayFont;
    private readonly Font _demoFont;
    private readonly SolidBrush _textBrush;
    private readonly SolidBrush _panelBrush;
    private readonly SolidBrush _overlayBrush;
    private readonly SolidBrush _demoBannerBrush;
    private readonly Pen _panelBorderPen;

    private Rectangle _boardArea = new(20, 60, 300, 600);
    private Rectangle _panelArea = new(340, 60, 240, 600);

    private long _lastTimestamp;
    private bool _leftHeld;
    private bool _rightHeld;
    private bool _softDropHeld;
    private double _leftRepeatTimer;
    private double _rightRepeatTimer;
    private double _softDropRepeatTimer;
    private bool _leftInitialDelayDone;
    private bool _rightInitialDelayDone;

    private int _displayScore;
    private int _displayLevel = 1;
    private int _displayLines;
    private readonly HashSet<Keys> _oneShotKeysDown = [];
    private bool _demoActive;
    private PauseMenuOverlay? _pauseMenu;
    private SettingsView? _settingsOverlay;

    public GameView(
        IAppHost host,
        GameSettings settings,
        string playerName,
        string keywordSaltHex,
        string keywordHashHex,
        SavedGame? resume = null)
    {
        _host = host;
        _settings = settings.Clone();
        _settings.Clamp();
        _playerName = SavedGame.SanitizeName(playerName);
        _keywordSaltHex = keywordSaltHex;
        _keywordHashHex = keywordHashHex;
        _resume = resume;

        Dock = DockStyle.Fill;
        TabStop = true;
        BackColor = Color.FromArgb(24, 24, 28);
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.Selectable,
            true);
        UpdateStyles();

        _theme = Theme.Dark;
        _renderer = new BoardRenderer(_theme);
        _engine = new GameEngine(
            boardWidth: _settings.BoardWidth,
            boardHeight: _settings.BoardHeight);
        _demo = new DemoDirector(_engine, _settings.StartLevel);
        _titleFont = new Font("Segoe UI", 18F, FontStyle.Bold);
        _labelFont = new Font("Segoe UI", 12F, FontStyle.Bold);
        _valueFont = new Font("Segoe UI", 14F, FontStyle.Bold);
        _overlayFont = new Font("Segoe UI", 28F, FontStyle.Bold);
        _demoFont = new Font("Segoe UI", 14F, FontStyle.Bold);
        _textBrush = new SolidBrush(_theme.Text);
        _panelBrush = new SolidBrush(Color.FromArgb(32, 32, 40));
        _overlayBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
        _demoBannerBrush = new SolidBrush(Color.FromArgb(210, 10, 10, 16));
        _panelBorderPen = new Pen(Color.FromArgb(70, 70, 80));

        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += OnTimerTick;

        _engine.ScoreChanged += OnScoreChanged;
        _engine.LevelChanged += OnLevelChanged;
        _engine.LinesCleared += OnLinesCleared;
        _engine.PieceLocked += RequestRedraw;
        _engine.StateChanged += RequestRedraw;
        _engine.GameOver += RequestRedraw;

        Resize += (_, _) =>
        {
            Relayout();
            Invalidate();
        };

        Load += (_, _) =>
        {
            Relayout();
            if (_resume is not null)
            {
                _engine.RestoreSnapshot(_resume.ToSnapshot());
                SyncHudFromEngine();
            }
            else if (_settings.DemoEnabled)
            {
                BeginDemo();
            }
            else
            {
                _engine.StartNewGame(_settings.StartLevel);
                SyncHudFromEngine();
            }

            _lastTimestamp = Stopwatch.GetTimestamp();
            _timer.Start();
            Focus();
        };

        Disposed += (_, _) =>
        {
            _timer.Stop();
            _timer.Dispose();
            _renderer.Dispose();
            _titleFont.Dispose();
            _labelFont.Dispose();
            _valueFont.Dispose();
            _overlayFont.Dispose();
            _demoFont.Dispose();
            _textBrush.Dispose();
            _panelBrush.Dispose();
            _overlayBrush.Dispose();
            _demoBannerBrush.Dispose();
            _panelBorderPen.Dispose();
        };
    }

    /// <summary>
    /// Rearanjează tabla și panoul după redimensionare / fullscreen.
    /// </summary>
    public void Relayout()
    {
        var client = ClientSize;
        if (client.Width < 200 || client.Height < 200)
        {
            return;
        }

        var marginX = Math.Max(16, client.Width / 40);
        var marginY = Math.Max(16, client.Height / 30);
        var gap = Math.Max(16, client.Width / 64);
        var panelWidth = Math.Clamp(client.Width / 5, 220, 420);

        var availableWidth = Math.Max(100, client.Width - marginX * 2 - panelWidth - gap);
        var availableHeight = Math.Max(100, client.Height - marginY * 2);

        var boardRatio = _settings.BoardWidth / (float)_settings.BoardHeight;
        int boardW;
        int boardH;
        if (availableWidth / (float)availableHeight > boardRatio)
        {
            boardH = availableHeight;
            boardW = Math.Max(1, (int)(boardH * boardRatio));
        }
        else
        {
            boardW = availableWidth;
            boardH = Math.Max(1, (int)(boardW / boardRatio));
        }

        var cell = Math.Max(1, Math.Min(boardW / _settings.BoardWidth, boardH / _settings.BoardHeight));
        boardW = cell * _settings.BoardWidth;
        boardH = cell * _settings.BoardHeight;

        var totalWidth = boardW + gap + panelWidth;
        var originX = Math.Max(marginX, (client.Width - totalWidth) / 2);
        var originY = Math.Max(marginY, (client.Height - boardH) / 2);

        _boardArea = new Rectangle(originX, originY, boardW, boardH);
        _panelArea = new Rectangle(originX + boardW + gap, originY, panelWidth, boardH);
        Invalidate();
    }

    /// <summary>
    /// Procesează tastele de joc din fereastra-gazdă.
    /// </summary>
    public bool HandleCommandKey(Keys keyData)
    {
        var key = keyData & Keys.KeyCode;
        if (key == Keys.None)
        {
            return false;
        }

        if (key == Keys.F11)
        {
            _host.SetFullscreen(!_host.IsFullscreen);
            return true;
        }

        // Setările din pauză își gestionează singure inputul.
        if (_settingsOverlay is not null)
        {
            return false;
        }

        if (_demoActive)
        {
            return HandleDemoKey(key);
        }

        if (_pauseMenu is not null)
        {
            if (key is Keys.Escape or Keys.P)
            {
                if (IsOneShotKey(key) && !_oneShotKeysDown.Add(key))
                {
                    return true;
                }

                ResumeFromPauseMenu();
                return true;
            }

            return true;
        }

        if (_engine.State == GameState.GameOver)
        {
            if (IsOneShotKey(key) && !_oneShotKeysDown.Add(key))
            {
                return true;
            }

            if (key is Keys.Escape)
            {
                RequestReturnToMenu(confirm: false);
                return true;
            }

            if (key is Keys.R)
            {
                RequestRestart();
                return true;
            }

            return false;
        }

        if (IsOneShotKey(key) && !_oneShotKeysDown.Add(key))
        {
            return true;
        }

        switch (key)
        {
            case Keys.Left:
                if (!_leftHeld)
                {
                    _engine.MoveLeft();
                    Invalidate();
                    _leftHeld = true;
                    _leftInitialDelayDone = false;
                    _leftRepeatTimer = 0;
                }

                return true;

            case Keys.Right:
                if (!_rightHeld)
                {
                    _engine.MoveRight();
                    Invalidate();
                    _rightHeld = true;
                    _rightInitialDelayDone = false;
                    _rightRepeatTimer = 0;
                }

                return true;

            case Keys.Down:
                if (!_softDropHeld)
                {
                    _engine.SoftDrop();
                    SyncHudFromEngine();
                    Invalidate();
                    _softDropHeld = true;
                    _softDropRepeatTimer = 0;
                }

                return true;

            case Keys.Up:
            case Keys.X:
                _engine.RotateClockwise();
                Invalidate();
                return true;

            case Keys.Z:
                _engine.RotateCounterClockwise();
                Invalidate();
                return true;

            case Keys.Space:
                _engine.HardDrop();
                SyncHudFromEngine();
                Invalidate();
                return true;

            case Keys.C:
            case Keys.ShiftKey:
            case Keys.LShiftKey:
            case Keys.RShiftKey:
                _engine.Hold();
                Invalidate();
                return true;

            case Keys.P:
            case Keys.Escape:
                OpenPauseMenu();
                return true;

            case Keys.R:
                RequestRestart();
                return true;
        }

        return false;
    }

    /// <summary>
    /// Eliberează tastele ținute apăsate.
    /// </summary>
    public void HandleKeyUp(KeyEventArgs e)
    {
        _oneShotKeysDown.Remove(e.KeyCode);
        switch (e.KeyCode)
        {
            case Keys.Left:
                _leftHeld = false;
                break;
            case Keys.Right:
                _rightHeld = false;
                break;
            case Keys.Down:
                _softDropHeld = false;
                break;
        }
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.Clear(_theme.WindowBackground);

        _renderer.Draw(g, _engine, _boardArea);
        DrawSidePanel(g);
        DrawOverlays(g);
    }

    /// <inheritdoc />
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Desenăm totul în OnPaint (double-buffer).
    }

    private bool HandleDemoKey(Keys key)
    {
        if (key is Keys.Enter or Keys.Space)
        {
            EndDemo();
            return true;
        }

        if (key is Keys.Escape)
        {
            RequestReturnToMenu(confirm: false);
            return true;
        }

        return false;
    }

    private void BeginDemo()
    {
        _demoActive = true;
        _demo.Start();
        SyncHudFromEngine();
        Invalidate();
    }

    private void EndDemo()
    {
        if (!_demoActive)
        {
            return;
        }

        _demoActive = false;
        _engine.StartNewGame(_settings.StartLevel);
        SyncHudFromEngine();
        Invalidate();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var now = Stopwatch.GetTimestamp();
        var elapsedMs = Stopwatch.GetElapsedTime(_lastTimestamp, now).TotalMilliseconds;
        _lastTimestamp = now;

        if (_demoActive)
        {
            _demo.Update(elapsedMs);
            SyncHudFromEngine();
        }
        else
        {
            HandleHeldKeys(elapsedMs);
            _engine.Update(elapsedMs);
        }

        Invalidate();
    }

    private void HandleHeldKeys(double elapsedMs)
    {
        if (_engine.State != GameState.Playing)
        {
            return;
        }

        if (_leftHeld)
        {
            _leftRepeatTimer += elapsedMs;
            var threshold = _leftInitialDelayDone ? GameConstants.DasRepeatMs : GameConstants.DasDelayMs;
            if (_leftRepeatTimer >= threshold)
            {
                _engine.MoveLeft();
                _leftRepeatTimer = 0;
                _leftInitialDelayDone = true;
            }
        }

        if (_rightHeld)
        {
            _rightRepeatTimer += elapsedMs;
            var threshold = _rightInitialDelayDone ? GameConstants.DasRepeatMs : GameConstants.DasDelayMs;
            if (_rightRepeatTimer >= threshold)
            {
                _engine.MoveRight();
                _rightRepeatTimer = 0;
                _rightInitialDelayDone = true;
            }
        }

        if (_softDropHeld)
        {
            _softDropRepeatTimer += elapsedMs;
            if (_softDropRepeatTimer >= GameConstants.DasRepeatMs)
            {
                _engine.SoftDrop();
                SyncHudFromEngine();
                _softDropRepeatTimer = 0;
            }
        }
    }

    private void DrawSidePanel(Graphics g)
    {
        g.FillRectangle(_panelBrush, _panelArea);
        g.DrawRectangle(_panelBorderPen, _panelArea);

        var pad = Math.Max(12, _panelArea.Width / 14);
        var x = _panelArea.Left + pad;
        var width = Math.Max(40, _panelArea.Width - pad * 2);
        var previewSize = Math.Clamp(_panelArea.Height / 7, 64, 120);
        var blockGap = Math.Max(12, _panelArea.Height / 48);

        var y = _panelArea.Top + pad;
        g.DrawString("PENTIS", _titleFont, _textBrush, new RectangleF(x, y, width, 36), Centered());
        y += 36 + blockGap;

        g.DrawString("NEXT", _labelFont, _textBrush, x, y);
        y += 22;
        var nextBox = new Rectangle(x, y, width, previewSize);
        g.DrawRectangle(_panelBorderPen, nextBox);
        var next = _engine.PeekNext(1);
        if (next.Count > 0)
        {
            _renderer.DrawPreview(g, nextBox, next[0]);
        }

        y += previewSize + blockGap;
        g.DrawString("HOLD", _labelFont, _textBrush, x, y);
        y += 22;
        var holdBox = new Rectangle(x, y, width, previewSize);
        g.DrawRectangle(_panelBorderPen, holdBox);
        _renderer.DrawPreview(g, holdBox, _engine.HeldPiece, dimmed: !_engine.CanHold);

        y += previewSize + blockGap * 2;
        g.DrawString("SCOR", _labelFont, _textBrush, x, y);
        y += 22;
        g.DrawString(_displayScore.ToString("D6"), _valueFont, _textBrush, x, y);

        y += 28 + blockGap;
        g.DrawString("NIVEL", _labelFont, _textBrush, x, y);
        y += 22;
        g.DrawString(_displayLevel.ToString(), _valueFont, _textBrush, x, y);

        y += 28 + blockGap;
        g.DrawString("LINII", _labelFont, _textBrush, x, y);
        y += 22;
        g.DrawString(_displayLines.ToString(), _valueFont, _textBrush, x, y);

        var sizeText = $"{_settings.BoardWidth}×{_settings.BoardHeight}";
        var sizeSize = g.MeasureString(sizeText, _labelFont);
        g.DrawString(
            sizeText,
            _labelFont,
            _textBrush,
            x,
            _panelArea.Bottom - pad - sizeSize.Height);
    }

    private void DrawOverlays(Graphics g)
    {
        if (_demoActive)
        {
            DrawDemoBanner(g);
            return;
        }

        // Overlay-urile UI acoperă ecranul; nu mai desenăm textul vechi de pauză.
        if (_pauseMenu is not null || _settingsOverlay is not null)
        {
            return;
        }

        if (_engine.State == GameState.GameOver)
        {
            g.FillRectangle(_overlayBrush, _boardArea);
            DrawCenteredOverlay(g, "GAME OVER");
            var scoreText = $"Scor: {_displayScore}   Nivel: {_displayLevel}";
            var size = g.MeasureString(scoreText, _labelFont);
            g.DrawString(
                scoreText,
                _labelFont,
                _textBrush,
                _boardArea.Left + (_boardArea.Width - size.Width) / 2,
                _boardArea.Top + _boardArea.Height / 2f + 28);
            DrawHint(g, "Esc — meniu   ·   R — repornire");
        }
    }

    private void OpenPauseMenu()
    {
        if (_pauseMenu is not null || _settingsOverlay is not null || _engine.State == GameState.GameOver)
        {
            return;
        }

        ClearHeldKeys();
        _engine.Pause();
        ShowPauseOverlay();
    }

    private void ResumeFromPauseMenu()
    {
        // Dispose după click — altfel overlay-ul rămâne vizibil greșit.
        BeginInvoke(() =>
        {
            ClearOverlays();
            _engine.Resume();
            ClearHeldKeys();
            Focus();
            Invalidate();
        });
    }

    private void OpenSettingsFromPause()
    {
        BeginInvoke(() =>
        {
            ClearOverlays();
            _settingsOverlay = new SettingsView(_host.Shell, CloseSettingsFromPause, allowPreGameOptions: false);
            Controls.Add(_settingsOverlay);
            _settingsOverlay.BringToFront();
            _settingsOverlay.Focus();
            Invalidate();
        });
    }

    private void CloseSettingsFromPause()
    {
        BeginInvoke(() =>
        {
            ClearOverlays();
            if (_engine.State != GameState.Paused)
            {
                _engine.Pause();
            }

            ShowPauseOverlay();
        });
    }

    private void ShowPauseOverlay()
    {
        ClearOverlays();
        _pauseMenu = new PauseMenuOverlay();
        _pauseMenu.ResumeRequested += ResumeFromPauseMenu;
        _pauseMenu.SettingsRequested += OpenSettingsFromPause;
        _pauseMenu.ExitRequested += ExitFromPauseMenu;
        Controls.Add(_pauseMenu);
        _pauseMenu.BringToFront();
        _pauseMenu.FocusDefault();
        Invalidate();
    }

    private void ClearOverlays()
    {
        if (_pauseMenu is not null)
        {
            Controls.Remove(_pauseMenu);
            _pauseMenu.Dispose();
            _pauseMenu = null;
        }

        if (_settingsOverlay is not null)
        {
            Controls.Remove(_settingsOverlay);
            _settingsOverlay.Dispose();
            _settingsOverlay = null;
        }
    }

    private void ExitFromPauseMenu()
    {
        OfferSaveAndLeave(finished: false);
    }

    private void LeaveGame(Action navigate)
    {
        _timer.Stop();
        if (_host.IsFullscreen)
        {
            _host.SetFullscreen(false);
        }

        navigate();
    }

    private void OfferSaveAndLeave(bool finished)
    {
        if (_demoActive)
        {
            LeaveGame(_host.ShowMenu);
            return;
        }

        var prompt = finished
            ? $"Salvezi rezultatul lui {_playerName} în clasament?\nDacă alegi Nu, înregistrarea va fi ștearsă."
            : $"Salvezi progresul lui {_playerName}? Vei putea continua mai târziu.";

        var result = MessageBox.Show(
            _host.Shell,
            prompt,
            "Salvare",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question);

        if (result == DialogResult.Cancel)
        {
            if (_engine.State != GameState.GameOver && _pauseMenu is null)
            {
                ShowPauseOverlay();
            }
            else
            {
                _pauseMenu?.FocusDefault();
            }

            return;
        }

        if (result == DialogResult.Yes)
        {
            try
            {
                var snapshot = _engine.CreateSnapshot();
                var isFinished = finished || snapshot.IsGameOver;
                var record = SavedGame.FromSnapshot(_playerName, snapshot, isFinished);
                record.KeywordSaltHex = _keywordSaltHex;
                record.KeywordHashHex = _keywordHashHex;
                _saves.Upsert(record);
            }
            catch (IOException ex)
            {
                MessageBox.Show(
                    _host.Shell,
                    $"Nu am putut salva.\n{ex.Message}",
                    "Salvare",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
        else if (result == DialogResult.No && (finished || _engine.State == GameState.GameOver))
        {
            // Refuzul clasamentului după game over șterge complet înregistrarea jucătorului.
            try
            {
                _saves.DeleteByName(_playerName);
            }
            catch (IOException ex)
            {
                MessageBox.Show(
                    _host.Shell,
                    $"Nu am putut șterge înregistrarea.\n{ex.Message}",
                    "Salvare",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        LeaveGame(_host.ShowMenu);
    }

    private void ClearHeldKeys()
    {
        _leftHeld = false;
        _rightHeld = false;
        _softDropHeld = false;
        _oneShotKeysDown.Clear();
    }

    private void DrawDemoBanner(Graphics g)
    {
        var bannerHeight = Math.Clamp(_boardArea.Height / 6, 64, 100);
        var banner = new Rectangle(
            _boardArea.Left,
            _boardArea.Bottom - bannerHeight,
            _boardArea.Width,
            bannerHeight);
        g.FillRectangle(_demoBannerBrush, banner);

        var caption = _demo.Caption;
        var size = g.MeasureString(caption, _demoFont);
        g.DrawString(
            caption,
            _demoFont,
            _textBrush,
            banner.Left + (banner.Width - size.Width) / 2,
            banner.Top + 10);

        var hint = _demo.IsFinished
            ? "Enter — începe jocul   ·   Esc — meniu"
            : "Urmărește piesa pe tablă  ·  Esc — meniu";
        var hintSize = g.MeasureString(hint, _labelFont);
        g.DrawString(
            hint,
            _labelFont,
            _textBrush,
            banner.Left + (banner.Width - hintSize.Width) / 2,
            banner.Bottom - hintSize.Height - 8);
    }

    private void DrawCenteredOverlay(Graphics g, string text)
    {
        var size = g.MeasureString(text, _overlayFont);
        g.DrawString(
            text,
            _overlayFont,
            _textBrush,
            _boardArea.Left + (_boardArea.Width - size.Width) / 2,
            _boardArea.Top + (_boardArea.Height - size.Height) / 2);
    }

    private void DrawHint(Graphics g, string text)
    {
        var size = g.MeasureString(text, _labelFont);
        g.DrawString(
            text,
            _labelFont,
            _textBrush,
            _boardArea.Left + (_boardArea.Width - size.Width) / 2,
            _boardArea.Bottom - size.Height - 16);
    }

    private void RequestReturnToMenu(bool confirm = true)
    {
        if (_demoActive)
        {
            LeaveGame(_host.ShowMenu);
            return;
        }

        if (_engine.State == GameState.GameOver)
        {
            OfferSaveAndLeave(finished: true);
            return;
        }

        if (confirm && _engine.State is GameState.Playing or GameState.Paused)
        {
            if (_engine.State == GameState.Playing)
            {
                _engine.Pause();
                Invalidate();
            }

            OfferSaveAndLeave(finished: false);
            return;
        }

        LeaveGame(_host.ShowMenu);
    }

    private void RequestRestart()
    {
        var result = MessageBox.Show(
            _host.Shell,
            "Repornești partida curentă?",
            "Repornire",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result != DialogResult.Yes)
        {
            return;
        }

        _engine.StartNewGame(_settings.StartLevel);
        SyncHudFromEngine();
        if (_settings.DemoEnabled)
        {
            BeginDemo();
        }

        Invalidate();
    }

    private void OnScoreChanged()
    {
        _displayScore = _engine.Score.Score;
        RequestRedraw();
    }

    private void OnLevelChanged()
    {
        _displayLevel = _engine.Score.Level;
        RequestRedraw();
    }

    private void OnLinesCleared(int _)
    {
        _displayLines = _engine.Score.TotalLines;
        _displayScore = _engine.Score.Score;
        _displayLevel = _engine.Score.Level;
        RequestRedraw();
    }

    private void SyncHudFromEngine()
    {
        _displayScore = _engine.Score.Score;
        _displayLevel = _engine.Score.Level;
        _displayLines = _engine.Score.TotalLines;
    }

    private void RequestRedraw()
    {
        if (!IsHandleCreated || IsDisposed)
        {
            return;
        }

        BeginInvoke(Invalidate);
    }

    private static bool IsOneShotKey(Keys key) => key is
        Keys.Up or Keys.X or Keys.Z or Keys.Space or Keys.C or
        Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey or
        Keys.P or Keys.Escape or Keys.R;

    private static StringFormat Centered() => new()
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
    };
}
