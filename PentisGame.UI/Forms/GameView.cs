using System.Diagnostics;
using PentisGame.Core;
using PentisGame.Data;
using PentisGame.Data.Models;
using PentisGame.UI.Audio;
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
    private IGameBackground _background;
    private readonly Theme _theme;
    private readonly GameSettings _settings;
    private string _playerName;
    private string _keywordSaltHex;
    private string _keywordHashHex;
    private readonly SavedGame? _resume;
    private readonly GameSaveRepository _saves = new();
    private readonly DemoDirector _demo;
    private readonly GameAudio _audio = new();
    private readonly SettingsRepository _settingsRepository = new();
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
    private int _displayPointsToNext = ScoreManager.PointsToAdvanceFrom(1);
    private readonly HashSet<Keys> _oneShotKeysDown = [];
    private bool _demoActive;
    private PauseMenuOverlay? _pauseMenu;
    private SettingsView? _settingsOverlay;
    private NameEntryView? _nameEntryOverlay;
    private readonly Button _helpButton;

    private LevelAtmosphere _atmosphereFrom;
    private LevelAtmosphere _atmosphereTo;
    private double _levelTransitionRemainingMs;
    private bool _levelTransitionActive;
    private int _transitionLevelAnnounce;
    private int _bgFromLevel = 1;
    private int _bgToLevel = 1;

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
        // Jocul nou pornește fără identitate; nume/parolă se cer doar la salvare.
        _playerName = string.IsNullOrWhiteSpace(playerName) ? "" : SavedGame.SanitizeName(playerName);
        _keywordSaltHex = keywordSaltHex ?? "";
        _keywordHashHex = keywordHashHex ?? "";
        _resume = resume;

        Dock = DockStyle.Fill;
        TabStop = true;
        BackColor = Theme.Dark.WindowBackground;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.Selectable,
            true);
        UpdateStyles();

        _theme = Theme.Dark;
        _renderer = new BoardRenderer(_theme);
        _background = CreateBackground(_settings.Theme);
        _bgFromLevel = _settings.StartLevel;
        _bgToLevel = _settings.StartLevel;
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
        var initialAtmosphere = _theme.GetAtmosphere(_settings.StartLevel);
        _panelBrush = new SolidBrush(initialAtmosphere.Panel);
        _overlayBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
        _demoBannerBrush = new SolidBrush(Color.FromArgb(210, 10, 10, 16));
        _panelBorderPen = new Pen(Color.FromArgb(70, 70, 80));
        _atmosphereFrom = initialAtmosphere;
        _atmosphereTo = initialAtmosphere;
        ApplyAtmosphere(initialAtmosphere);

        _timer = new System.Windows.Forms.Timer { Interval = 16 };
        _timer.Tick += OnTimerTick;

        _helpButton = new Button
        {
            Text = "Ajutor (2)",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 72, 88),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            UseVisualStyleBackColor = false,
            TabStop = false,
        };
        _helpButton.FlatAppearance.BorderColor = Color.FromArgb(100, 140, 160);
        _helpButton.Click += (_, _) => TryActivateAutoHelpFromUi();
        Controls.Add(_helpButton);

        _engine.ScoreChanged += OnScoreChanged;
        _engine.LevelChanged += OnLevelChanged;
        _engine.LinesCleared += OnLinesCleared;
        _engine.PieceLocking += OnPieceLocking;
        _engine.PieceLocked += OnPieceLocked;
        _engine.StateChanged += RequestRedraw;
        _engine.GameOver += OnGameOver;
        _audio.ApplySettings(
            _settings.MusicEnabled,
            _settings.SfxEnabled,
            _settings.MusicVolume,
            _settings.SfxVolume);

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
                StartFreshGame();
                SyncHudFromEngine();
            }

            _lastTimestamp = Stopwatch.GetTimestamp();
            _timer.Start();
            _audio.StartMusic();
            Focus();
        };

        Disposed += (_, _) =>
        {
            _timer.Stop();
            _timer.Dispose();
            _audio.Dispose();
            _renderer.Dispose();
            _background.Dispose();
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
        // În demo, rezervăm o bandă deasupra tablei pentru explicații (nu acoperă piesa).
        var demoCaptionReserve = _demoActive ? Math.Clamp(client.Height / 10, 56, 88) : 0;

        var availableWidth = Math.Max(100, client.Width - marginX * 2 - panelWidth - gap);
        var availableHeight = Math.Max(100, client.Height - marginY * 2 - demoCaptionReserve);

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
        var contentTop = marginY + demoCaptionReserve;
        var originY = Math.Max(contentTop, (client.Height - boardH + demoCaptionReserve) / 2);

        _boardArea = new Rectangle(originX, originY, boardW, boardH);
        _panelArea = new Rectangle(originX + boardW + gap, originY, panelWidth, boardH);

        var pad = Math.Max(12, _panelArea.Width / 14);
        var btnW = Math.Max(40, _panelArea.Width - pad * 2);
        var btnH = Math.Clamp(_panelArea.Height / 16, 32, 44);
        _helpButton.Bounds = new Rectangle(
            _panelArea.Left + pad,
            _panelArea.Bottom - pad - btnH - 28,
            btnW,
            btnH);
        UpdateHelpButton();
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

        // Overlay-urile de setări / autentificare își gestionează singure inputul.
        if (_settingsOverlay is not null || _nameEntryOverlay is not null)
        {
            return false;
        }

        if (_demoActive)
        {
            return HandleDemoKey(key);
        }

        if (_pauseMenu is not null)
        {
            if (key is Keys.M)
            {
                if (IsOneShotKey(key) && !_oneShotKeysDown.Add(key))
                {
                    return true;
                }

                ToggleAudioMute();
                return true;
            }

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

            if (key is Keys.M)
            {
                ToggleAudioMute();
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

        // În Ajutor: doar pauză (Esc/P) și mute (M); restul e blocat.
        if (_engine.IsAutoHelpActive)
        {
            if (IsOneShotKey(key) && !_oneShotKeysDown.Add(key))
            {
                return true;
            }

            if (key is Keys.M)
            {
                ToggleAudioMute();
                return true;
            }

            if (key is Keys.Escape or Keys.P)
            {
                OpenPauseMenu();
                return true;
            }

            return true;
        }

        if (IsOneShotKey(key) && !_oneShotKeysDown.Add(key))
        {
            return true;
        }

        switch (key)
        {
            case Keys.M:
                ToggleAudioMute();
                return true;

            case Keys.H:
                TryActivateAutoHelpFromUi();
                return true;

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
        var atmosphere = CurrentAtmosphere();
        ApplyAtmosphere(atmosphere);

        var g = e.Graphics;
        g.Clear(atmosphere.Window);
        DrawGameBackground(g);

        _renderer.Draw(g, _engine, _boardArea);
        DrawSidePanel(g);
        DrawOverlays(g);
        if (_levelTransitionActive && !_demoActive)
        {
            DrawLevelUpBanner(g, atmosphere);
        }
    }

    private LevelAtmosphere CurrentAtmosphere()
    {
        if (!_levelTransitionActive)
        {
            return _atmosphereTo;
        }

        var t = 1.0 - (_levelTransitionRemainingMs / GameConstants.LevelTransitionMs);
        var eased = EaseInOut(Math.Clamp(t, 0.0, 1.0));
        return LevelAtmosphere.Lerp(_atmosphereFrom, _atmosphereTo, (float)eased);
    }

    private static double EaseInOut(double t) =>
        t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;

    private void ApplyAtmosphere(LevelAtmosphere atmosphere)
    {
        BackColor = atmosphere.Window;
        _panelBrush.Color = atmosphere.Panel;
        _renderer.ApplyAtmosphere(atmosphere);
        var border = atmosphere.Grid;
        _panelBorderPen.Color = Color.FromArgb(
            Math.Min(255, border.R + 30),
            Math.Min(255, border.G + 30),
            Math.Min(255, border.B + 30));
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
        Relayout();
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
        Relayout();
        StartFreshGame();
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
            if (!_engine.IsClearingLines && !_engine.IsAutoHelpActive)
            {
                HandleHeldKeys(elapsedMs);
            }

            _engine.Update(elapsedMs);
        }

        AdvanceLevelTransition(elapsedMs);
        var animateBackground = _demoActive || _engine.State == GameState.Playing;
        _background.Update(elapsedMs, animateBackground, _displayLevel);
        UpdateHelpButton();
        Invalidate();
    }

    private void AdvanceLevelTransition(double elapsedMs)
    {
        if (!_levelTransitionActive)
        {
            return;
        }

        _levelTransitionRemainingMs -= elapsedMs;
        if (_levelTransitionRemainingMs <= 0)
        {
            _levelTransitionRemainingMs = 0;
            _levelTransitionActive = false;
            _atmosphereFrom = _atmosphereTo;
            ApplyAtmosphere(_atmosphereTo);
        }
    }

    private void HandleHeldKeys(double elapsedMs)
    {
        if (_engine.State != GameState.Playing || _engine.IsAutoHelpActive)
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

        g.DrawString("PIESA URMĂTOARE", _labelFont, _textBrush, x, y);
        y += 22;
        var nextBox = new Rectangle(x, y, width, previewSize);
        g.DrawRectangle(_panelBorderPen, nextBox);
        var next = _engine.PeekNext(1);
        if (next.Count > 0)
        {
            _renderer.DrawPreview(g, nextBox, next[0]);
        }

        y += previewSize + blockGap;
        g.DrawString("REZERVĂ", _labelFont, _textBrush, x, y);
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
        g.DrawString("PUNCTE RĂMASE", _labelFont, _textBrush, x, y);
        y += 22;
        g.DrawString(
            _displayLevel >= GameConstants.StartLevelMax ? "MAX" : _displayPointsToNext.ToString(),
            _valueFont,
            _textBrush,
            x,
            y);

        y += 28 + blockGap;
        g.DrawString("LINII", _labelFont, _textBrush, x, y);
        y += 22;
        g.DrawString(_displayLines.ToString(), _valueFont, _textBrush, x, y);

        y += 28 + blockGap;
        g.DrawString("AJUTOR", _labelFont, _textBrush, x, y);
        y += 22;
        if (_engine.IsAutoHelpActive)
        {
            var secs = Math.Ceiling(_engine.AutoHelpRemainingMs / 1000.0);
            g.DrawString($"{secs:0}s", _valueFont, _textBrush, x, y);
        }
        else
        {
            g.DrawString(
                $"{_engine.AutoHelpUsesRemaining}/{GameConstants.AutoHelpMaxUses}",
                _valueFont,
                _textBrush,
                x,
                y);
        }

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
        if (_pauseMenu is not null || _settingsOverlay is not null || _nameEntryOverlay is not null)
        {
            return;
        }

        if (_engine.IsAutoHelpActive)
        {
            var banner = new Rectangle(
                _boardArea.Left,
                Math.Max(0, _boardArea.Top - 40),
                _boardArea.Width,
                36);
            g.FillRectangle(_demoBannerBrush, banner);
            var secs = Math.Ceiling(_engine.AutoHelpRemainingMs / 1000.0);
            var autoText = $"AJUTOR — {secs:0}s  ·  fără control";
            var autoSize = g.MeasureString(autoText, _labelFont);
            g.DrawString(
                autoText,
                _labelFont,
                _textBrush,
                banner.Left + (banner.Width - autoSize.Width) / 2,
                banner.Top + (banner.Height - autoSize.Height) / 2);
            return;
        }

        if (_engine.State == GameState.GameOver)
        {
            g.FillRectangle(_overlayBrush, _boardArea);
            DrawCenteredOverlay(g, "JOC TERMINAT");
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

    private void TryActivateAutoHelpFromUi()
    {
        if (_demoActive ||
            _pauseMenu is not null ||
            _settingsOverlay is not null ||
            _nameEntryOverlay is not null ||
            _engine.State != GameState.Playing)
        {
            return;
        }

        if (!_engine.TryActivateAutoHelp())
        {
            return;
        }

        ClearHeldKeys();
        UpdateHelpButton();
        SyncHudFromEngine();
        Invalidate();
    }

    private void UpdateHelpButton()
    {
        if (_helpButton.IsDisposed)
        {
            return;
        }

        var canUse = !_demoActive &&
                     _pauseMenu is null &&
                     _settingsOverlay is null &&
                     _nameEntryOverlay is null &&
                     _engine.State == GameState.Playing &&
                     !_engine.IsAutoHelpActive &&
                     _engine.AutoHelpUsesRemaining > 0;

        _helpButton.Enabled = canUse;
        _helpButton.Visible = !_demoActive;

        if (_engine.IsAutoHelpActive)
        {
            var secs = Math.Ceiling(_engine.AutoHelpRemainingMs / 1000.0);
            _helpButton.Text = $"Ajutor… {secs:0}s";
        }
        else
        {
            _helpButton.Text = $"Ajutor ({_engine.AutoHelpUsesRemaining}) · H";
        }
    }

    private void ToggleAudioMute()
    {
        _audio.ToggleSessionMute();
        Invalidate();
    }

    private void OpenPauseMenu()
    {
        if (_pauseMenu is not null ||
            _settingsOverlay is not null ||
            _nameEntryOverlay is not null ||
            _engine.State == GameState.GameOver)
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
            ReloadLiveSettings();
            ClearOverlays();
            if (_engine.State != GameState.Paused)
            {
                _engine.Pause();
            }

            ShowPauseOverlay();
        });
    }

    private void ReloadLiveSettings()
    {
        var latest = _settingsRepository.Load();
        _settings.MusicEnabled = latest.MusicEnabled;
        _settings.SfxEnabled = latest.SfxEnabled;
        _settings.MusicVolume = latest.MusicVolume;
        _settings.SfxVolume = latest.SfxVolume;
        _audio.ApplySettings(
            _settings.MusicEnabled,
            _settings.SfxEnabled,
            _settings.MusicVolume,
            _settings.SfxVolume);

        var theme = GameSettings.NormalizeTheme(latest.Theme);
        if (!string.Equals(_settings.Theme, theme, StringComparison.Ordinal))
        {
            _settings.Theme = theme;
            _background.Dispose();
            _background = CreateBackground(theme);
        }
    }

    private static IGameBackground CreateBackground(string theme) =>
        GameSettings.NormalizeTheme(theme) == GameSettings.ThemeChristmas
            ? new ChristmasBackground()
            : new CrystalCaveBackground();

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

        if (_nameEntryOverlay is not null)
        {
            Controls.Remove(_nameEntryOverlay);
            _nameEntryOverlay.Dispose();
            _nameEntryOverlay = null;
        }
    }

    private void ExitFromPauseMenu()
    {
        OfferSaveAndLeave(finished: false);
    }

    private void LeaveGame(Action navigate)
    {
        _timer.Stop();
        _audio.StopMusic();
        if (_host.IsFullscreen)
        {
            _host.SetFullscreen(false);
        }

        navigate();
    }

    private bool HasSaveIdentity =>
        !string.IsNullOrWhiteSpace(_playerName) &&
        !string.IsNullOrWhiteSpace(_keywordSaltHex) &&
        !string.IsNullOrWhiteSpace(_keywordHashHex);

    private void OfferSaveAndLeave(bool finished)
    {
        if (_demoActive)
        {
            LeaveGame(_host.ShowMenu);
            return;
        }

        var prompt = finished
            ? HasSaveIdentity
                ? $"Salvezi rezultatul lui {_playerName} în clasament?\nDacă alegi Nu, înregistrarea va fi ștearsă."
                : "Salvezi rezultatul în clasament?\nDacă alegi Nu, partida nu va fi înregistrată."
            : HasSaveIdentity
                ? $"Salvezi progresul lui {_playerName}? Vei putea continua mai târziu."
                : "Salvezi progresul? Vei putea continua mai târziu.";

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
            if (HasSaveIdentity)
            {
                TryPersistAndLeave(finished);
                return;
            }

            // Joc nou fără autentificare: ecranul nume/parolă apare doar acum.
            ShowNameEntryForSave(finished);
            return;
        }

        if (result == DialogResult.No &&
            (finished || _engine.State == GameState.GameOver) &&
            HasSaveIdentity)
        {
            // Refuzul clasamentului după game over șterge înregistrarea existentă.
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

    private void ShowNameEntryForSave(bool finished)
    {
        BeginInvoke(() =>
        {
            ClearOverlays();
            ClearHeldKeys();
            if (_engine.State == GameState.Playing)
            {
                _engine.Pause();
            }

            _nameEntryOverlay = new NameEntryView(
                _host.Shell,
                _saves,
                onCancel: () => CancelNameEntry(finished),
                onConfirmed: (name, salt, hash) =>
                {
                    _playerName = name;
                    _keywordSaltHex = salt;
                    _keywordHashHex = hash;
                    TryPersistAndLeave(finished);
                });
            Controls.Add(_nameEntryOverlay);
            _nameEntryOverlay.BringToFront();
            _nameEntryOverlay.Focus();
            Invalidate();
        });
    }

    private void CancelNameEntry(bool finished)
    {
        BeginInvoke(() =>
        {
            ClearOverlays();
            if (finished || _engine.State == GameState.GameOver)
            {
                Focus();
                Invalidate();
                return;
            }

            if (_engine.State != GameState.Paused)
            {
                _engine.Pause();
            }

            ShowPauseOverlay();
        });
    }

    private void TryPersistAndLeave(bool finished)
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
        // Explicațiile stau deasupra tablei, ca să nu acopere piesa.
        var padX = Math.Max(8, _boardArea.Width / 20);
        var maxWidth = Math.Max(40, _boardArea.Width - padX * 2);
        var caption = _demo.Caption;
        var captionSize = g.MeasureString(caption, _demoFont, maxWidth);
        var boxHeight = Math.Max(44, captionSize.Height + 20);
        var gap = 8;
        var boxTop = Math.Max(4, _boardArea.Top - (int)boxHeight - gap);
        var box = new Rectangle(
            _boardArea.Left + padX,
            boxTop,
            maxWidth,
            (int)boxHeight);

        g.FillRectangle(_demoBannerBrush, box);
        g.DrawRectangle(_panelBorderPen, box);

        var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
        g.DrawString(caption, _demoFont, _textBrush, box, format);

        var hint = _demo.IsFinished
            ? "Enter — începe jocul   ·   Esc — meniu"
            : "Esc — meniu";
        var hintSize = g.MeasureString(hint, _labelFont);
        var hintY = Math.Min(
            ClientSize.Height - hintSize.Height - 4,
            _boardArea.Bottom + 6);
        g.DrawString(
            hint,
            _labelFont,
            _textBrush,
            _boardArea.Left + (_boardArea.Width - hintSize.Width) / 2,
            hintY);
    }

    private void DrawCenteredOverlay(Graphics g, string text)
    {
        var size = g.MeasureString(text, _overlayFont);
        var maxWidth = _boardArea.Width * 0.92f;
        if (size.Width <= maxWidth)
        {
            DrawOverlayText(g, text, _overlayFont, size);
            return;
        }

        // Textul nu încape pe lățimea puțului: se micșorează fontul proporțional.
        using var smaller = new Font(_overlayFont.FontFamily, _overlayFont.Size * maxWidth / size.Width, _overlayFont.Style);
        DrawOverlayText(g, text, smaller, g.MeasureString(text, smaller));
    }

    private void DrawOverlayText(Graphics g, string text, Font font, SizeF size)
    {
        g.DrawString(
            text,
            font,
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

        StartFreshGame();
        SyncHudFromEngine();
        if (_settings.DemoEnabled)
        {
            BeginDemo();
        }

        _audio.StartMusic();
        Invalidate();
    }

    private void StartFreshGame() =>
        _engine.StartNewGame(_settings.StartLevel, _settings.BoardFillPercent);

    private void OnScoreChanged()
    {
        _displayScore = _engine.Score.Score;
        _displayPointsToNext = _engine.Score.PointsToNextLevel;
        _displayLevel = _engine.Score.Level;
        RequestRedraw();
    }

    private void OnLevelChanged()
    {
        _displayLevel = _engine.Score.Level;
        _displayPointsToNext = _engine.Score.PointsToNextLevel;
        BeginLevelTransition(_displayLevel);
        RequestRedraw();
    }

    private void BeginLevelTransition(int newLevel)
    {
        // Pornește de la nuanța curentă (inclusiv pe mijlocul unei tranziții).
        _atmosphereFrom = CurrentAtmosphere();
        _atmosphereTo = _theme.GetAtmosphere(newLevel);
        _bgFromLevel = _bgToLevel;
        _bgToLevel = newLevel;
        _levelTransitionRemainingMs = GameConstants.LevelTransitionMs;
        _levelTransitionActive = true;
        _transitionLevelAnnounce = newLevel;
        _audio.PlayNewLevel();
    }

    private void SnapAtmosphere(int level)
    {
        var atmosphere = _theme.GetAtmosphere(level);
        _atmosphereFrom = atmosphere;
        _atmosphereTo = atmosphere;
        _bgFromLevel = level;
        _bgToLevel = level;
        _levelTransitionRemainingMs = 0;
        _levelTransitionActive = false;
        ApplyAtmosphere(atmosphere);
    }

    private void DrawGameBackground(Graphics g)
    {
        if (!_background.HasImages)
        {
            return;
        }

        var fade = 1f;
        if (_levelTransitionActive)
        {
            var t = 1.0 - (_levelTransitionRemainingMs / GameConstants.LevelTransitionMs);
            fade = (float)EaseInOut(Math.Clamp(t, 0.0, 1.0));
        }

        _background.Draw(g, ClientRectangle, _bgFromLevel, _bgToLevel, fade);
    }

    private void DrawLevelUpBanner(Graphics g, LevelAtmosphere atmosphere)
    {
        var progress = 1.0 - (_levelTransitionRemainingMs / GameConstants.LevelTransitionMs);
        progress = Math.Clamp(progress, 0.0, 1.0);

        // Apară rapid, stă, dispare — fără să blocheze jocul.
        double alpha;
        if (progress < 0.2)
        {
            alpha = progress / 0.2;
        }
        else if (progress > 0.75)
        {
            alpha = (1.0 - progress) / 0.25;
        }
        else
        {
            alpha = 1.0;
        }

        alpha = Math.Clamp(alpha, 0.0, 1.0);
        if (alpha <= 0.01)
        {
            return;
        }

        var text = $"NIVEL {_transitionLevelAnnounce}";
        var size = g.MeasureString(text, _overlayFont);
        var padX = 28;
        var padY = 14;
        var box = new Rectangle(
            (int)(_boardArea.Left + (_boardArea.Width - size.Width) / 2 - padX),
            (int)(_boardArea.Top + _boardArea.Height * 0.28f - size.Height / 2 - padY),
            (int)(size.Width + padX * 2),
            (int)(size.Height + padY * 2));

        using var back = new SolidBrush(Color.FromArgb((int)(180 * alpha), 8, 8, 12));
        using var accent = new Pen(Color.FromArgb((int)(220 * alpha), atmosphere.Accent), 2f);
        using var textBrush = new SolidBrush(Color.FromArgb((int)(255 * alpha), 255, 255, 255));
        g.FillRectangle(back, box);
        g.DrawRectangle(accent, box);
        g.DrawString(text, _overlayFont, textBrush, box.Left + padX, box.Top + padY);
    }

    private void OnPieceLocking()
    {
        _audio.PlayPieceLock();
    }

    private void OnPieceLocked()
    {
        RequestRedraw();
    }

    private void OnGameOver()
    {
        _audio.StopMusic();
        _audio.PlayGameOver();
        RequestRedraw();
    }

    private void OnLinesCleared(int _)
    {
        _audio.PlayLineClear();
        _displayLines = _engine.Score.TotalLines;
        _displayScore = _engine.Score.Score;
        _displayLevel = _engine.Score.Level;
        _displayPointsToNext = _engine.Score.PointsToNextLevel;
        RequestRedraw();
    }

    private void SyncHudFromEngine()
    {
        _displayScore = _engine.Score.Score;
        _displayLevel = _engine.Score.Level;
        _displayLines = _engine.Score.TotalLines;
        _displayPointsToNext = _engine.Score.PointsToNextLevel;
        if (!_levelTransitionActive)
        {
            SnapAtmosphere(_displayLevel);
        }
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
        Keys.P or Keys.Escape or Keys.R or Keys.H or Keys.M;

    private static StringFormat Centered() => new()
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
    };
}
