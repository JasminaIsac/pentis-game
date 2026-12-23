using PentisGame.Core;
using PentisGame.Data;
using PentisGame.Data.Models;

namespace PentisGame.UI.Forms;

/// <summary>
/// Ecranul de setări în fereastra unică.
/// </summary>
internal sealed class SettingsView : UserControl
{
    private const int ContentWidth = 520;
    /// <summary>Marginea stângă comună — checkbox-ul WinForms are ~1px inset intern, deci -1.</summary>
    private const int ContentPad = 24;
    private const int CheckBoxPad = ContentPad - 1;
    private const int ContentInnerWidth = ContentWidth - ContentPad * 2; // 472
    private const int ButtonWidth = 160;
    private const int ButtonGap = 16;

    private static readonly (int Width, int Height, string Label)[] BoardPresets =
    [
        (10, 20, "10 × 20 (minim)"),
        (12, 24, "12 × 24"),
        (14, 28, "14 × 28"),
        (16, 32, "16 × 32 (maxim)"),
    ];

    private readonly Form _owner;
    private readonly Action _onFinished;
    private readonly bool _allowPreGameOptions;
    private readonly SettingsRepository _repository;
    private readonly GameSettings _draft;
    private readonly CheckBox _fullscreenCheck;
    private readonly CheckBox _demoCheck;
    private readonly ComboBox _musicTrackCombo;
    private readonly CheckBox _musicCheck;
    private readonly CheckBox _sfxCheck;
    private readonly DarkVolumeSlider _musicVolumeBar;
    private readonly TextBox _musicVolumeValue;
    private readonly DarkVolumeSlider _sfxVolumeBar;
    private readonly TextBox _sfxVolumeValue;
    private readonly ComboBox _themeCombo;
    private readonly ComboBox? _boardSizeCombo;
    private readonly ComboBox? _fillCombo;
    private readonly Label? _fillHint;
    private readonly NumericUpDown? _difficultyUpDown;
    private readonly Panel _scrollHost;
    private readonly Panel _content;
    private readonly Button _saveButton;
    private readonly Button _backButton;

    public SettingsView(Form owner, Action onFinished, bool allowPreGameOptions = true)
    {
        _owner = owner;
        _onFinished = onFinished;
        _allowPreGameOptions = allowPreGameOptions;
        _repository = new SettingsRepository();
        _draft = _repository.Load().Clone();

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(24, 24, 28);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 11F);

        _scrollHost = new Panel
        {
            AutoScroll = true,
            BackColor = Color.FromArgb(24, 24, 28),
        };
        Controls.Add(_scrollHost);

        _content = new Panel
        {
            Width = ContentWidth,
            BackColor = Color.FromArgb(24, 24, 28),
        };
        _scrollHost.Controls.Add(_content);

        var y = 8;

        AddCenteredTitle("Setări", ref y);
        y += 8;

        AddSection("General", ref y);
        _fullscreenCheck = AddCheck("Ecran complet la start (F11 în joc)", ref y, _draft.Fullscreen);
        _demoCheck = AddCheck("Tutorial Demo la începutul partidei", ref y, _draft.DemoEnabled);

        AddFieldLabel("Temă fundal", ref y);
        _themeCombo = AddCombo(ref y);
        _themeCombo.Items.Add("Peșteră");
        _themeCombo.Items.Add("Crăciun");
        _themeCombo.Items.Add("Pădure");
        _themeCombo.Items.Add("Spațiu");
        _themeCombo.SelectedIndex = ThemeToComboIndex(_draft.Theme);
        y += 12;

        AddSection("Audio", ref y);
        AddFieldLabel("Piesă", ref y);
        _musicTrackCombo = AddCombo(ref y);
        foreach (var track in MusicTracks.All)
        {
            _musicTrackCombo.Items.Add(track.Label);
        }

        _musicTrackCombo.SelectedIndex = MusicTracks.IndexOf(_draft.MusicTrack);
        (_musicCheck, _sfxCheck) = AddCheckPair(
            "Muzică de fundal",
            _draft.MusicEnabled,
            "Efecte sonore",
            _draft.SfxEnabled,
            ref y);
        (_musicVolumeBar, _musicVolumeValue) = AddVolume("Volum muzică", ref y, _draft.MusicVolume);
        BindEnable(_musicCheck, _musicVolumeBar, _musicVolumeValue);

        (_sfxVolumeBar, _sfxVolumeValue) = AddVolume("Volum efecte", ref y, _draft.SfxVolume);
        BindEnable(_sfxCheck, _sfxVolumeBar, _sfxVolumeValue);
        y += 12;

        if (allowPreGameOptions)
        {
            AddSection("Partidă nouă", ref y);
            AddMuted("Aceste opțiuni se aplică doar la „Joc nou”.", ref y, height: 28);
            y += 4;

            AddFieldLabel("Dimensiunea tablei", ref y);
            _boardSizeCombo = AddCombo(ref y);
            foreach (var preset in BoardPresets)
            {
                _boardSizeCombo.Items.Add(preset.Label);
            }

            _boardSizeCombo.SelectedIndex = IndexOfPreset(_draft.BoardWidth, _draft.BoardHeight);

            AddFieldLabel("Umplerea tablei", ref y);
            _fillCombo = AddCombo(ref y);
            foreach (var percent in GameConstants.BoardFillPercentOptions)
            {
                _fillCombo.Items.Add($"{percent}%");
            }

            _fillCombo.SelectedIndex = IndexOfFill(_draft.BoardFillPercent);
            _fillHint = AddMuted(" ", ref y, height: 28);

            AddFieldLabel("Nivel de greutate (viteză inițială)", ref y);
            _difficultyUpDown = new NumericUpDown
            {
                Location = new Point(ContentPad, y),
                Size = new Size(96, 28),
                Minimum = GameConstants.StartLevelMin,
                Maximum = GameConstants.StartLevelMax,
                Value = _draft.StartLevel,
                BackColor = Color.FromArgb(48, 48, 56),
                ForeColor = Color.White,
            };
            _content.Controls.Add(_difficultyUpDown);
            y += 40;

            AddMuted("Nivelul de start setează viteza. Progresul pe scor pornește de aici.", ref y, height: 40);

            void RefreshFillHint()
            {
                var percent = GameConstants.BoardFillPercentOptions[
                    Math.Clamp(_fillCombo.SelectedIndex, 0, GameConstants.BoardFillPercentOptions.Count - 1)];
                var preset = BoardPresets[Math.Clamp(_boardSizeCombo.SelectedIndex, 0, BoardPresets.Length - 1)];
                var rows = StartingBoardSeeder.TargetFillRows(percent, preset.Height);
                _fillHint.Text = percent == 0
                    ? "Tabla începe goală."
                    : $"Aprox. {percent}% din înălțime (~{rows} din {preset.Height} rânduri).";
            }

            _fillCombo.SelectedIndexChanged += (_, _) => RefreshFillHint();
            _boardSizeCombo.SelectedIndexChanged += (_, _) => RefreshFillHint();
            RefreshFillHint();
        }
        else
        {
            AddSection("În timpul jocului", ref y);
            AddMuted("Tabla, umplerea și greutatea se aleg din meniu, înainte de „Joc nou”.", ref y, height: 48);
            AddMuted("Muzica, efectele, tema și ecranul complet se pot schimba oricând.", ref y, height: 48);
        }

        y += 16;
        var buttonsWidth = ButtonWidth * 2 + ButtonGap;
        var buttonsLeft = (ContentWidth - buttonsWidth) / 2;
        _saveButton = CreateButton("Salvează", buttonsLeft, y, (_, _) => SaveAndBack());
        _backButton = CreateButton("Înapoi", buttonsLeft + ButtonWidth + ButtonGap, y, (_, _) => _onFinished());
        _content.Controls.Add(_saveButton);
        _content.Controls.Add(_backButton);
        y += 56;

        _content.Height = y;
        Resize += (_, _) => LayoutSettings();
        LayoutSettings();
    }

    private void LayoutSettings()
    {
        var hostWidth = Math.Max(280, ClientSize.Width);
        var hostHeight = Math.Max(200, ClientSize.Height);
        _scrollHost.SetBounds(0, 0, hostWidth, hostHeight);

        var contentLeft = Math.Max(0, (hostWidth - _content.Width) / 2);
        // AutoScroll needs room; keep content at top when taller than viewport.
        _content.Location = new Point(contentLeft, 0);
        _content.Width = ContentWidth;
    }

    private void AddCenteredTitle(string text, ref int y)
    {
        var label = new Label
        {
            Text = text,
            Location = new Point(0, y),
            Size = new Size(ContentWidth, 40),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = Color.White,
        };
        _content.Controls.Add(label);
        y += 48;
    }

    private void AddSection(string text, ref int y)
    {
        var label = new Label
        {
            Text = text.ToUpperInvariant(),
            Location = new Point(ContentPad, y),
            AutoSize = true,
            Font = new Font(Font.FontFamily, 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(140, 180, 220),
        };
        _content.Controls.Add(label);
        y = label.Bottom + 8;
    }

    private void AddLabel(string text, ref int y)
    {
        var label = CreateTextLabel(text, ContentPad, y, Font, Color.White);
        _content.Controls.Add(label);
        y = label.Bottom + 4;
    }

    /// <summary>Etichetă deasupra combo / numeric — AutoSize ca să nu taie codițele (g, p).</summary>
    private void AddFieldLabel(string text, ref int y)
    {
        var label = CreateTextLabel(text, ContentPad, y, Font, Color.White);
        _content.Controls.Add(label);
        y = label.Bottom + 5;
    }

    private Label AddMuted(string text, ref int y, int height)
    {
        var font = new Font(Font.FontFamily, 9.5F);
        var label = CreateTextLabel(text, ContentPad, y, font, Color.FromArgb(168, 168, 178));
        // AutoSize + wrap taie uneori ultimul rând; măsurăm explicit și lăsăm padding.
        var measured = TextRenderer.MeasureText(
            string.IsNullOrEmpty(text) ? " " : text,
            font,
            new Size(ContentInnerWidth, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        var needed = Math.Max(height, measured.Height + 6);
        label.AutoSize = false;
        label.Size = new Size(ContentInnerWidth, needed);

        _content.Controls.Add(label);
        y = label.Bottom + 4;
        return label;
    }

    private static Label CreateTextLabel(string text, int x, int y, Font font, Color foreColor)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            MaximumSize = new Size(ContentInnerWidth, 0),
            Font = font,
            ForeColor = foreColor,
            // GDI TextRenderer taie uneori descender-ele în Label cu Height fix.
            UseCompatibleTextRendering = true,
        };
    }

    private CheckBox AddCheck(string text, ref int y, bool isChecked)
    {
        // -1 compensează inset-ul temei ca patratul să stea pe aceeași linie cu label/combo.
        var box = CreateCheck(
            text,
            CheckBoxPad,
            y,
            ContentInnerWidth + (ContentPad - CheckBoxPad),
            isChecked);
        _content.Controls.Add(box);
        y += 34;
        return box;
    }

    private (CheckBox Left, CheckBox Right) AddCheckPair(
        string leftText,
        bool leftChecked,
        string rightText,
        bool rightChecked,
        ref int y)
    {
        y += 6;
        var half = ContentInnerWidth / 2;
        var left = CreateCheck(leftText, CheckBoxPad, y, half, leftChecked);
        var right = CreateCheck(rightText, ContentPad + half, y, ContentInnerWidth - half, rightChecked);
        _content.Controls.Add(left);
        _content.Controls.Add(right);
        y += 40;
        return (left, right);
    }

    private CheckBox CreateCheck(string text, int x, int y, int width, bool isChecked)
    {
        return new CheckBox
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, 28),
            Checked = isChecked,
            ForeColor = Color.White,
            AutoSize = false,
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            UseVisualStyleBackColor = false,
            FlatStyle = FlatStyle.Standard,
            TextAlign = ContentAlignment.MiddleLeft,
            CheckAlign = ContentAlignment.MiddleLeft,
        };
    }

    private (DarkVolumeSlider Bar, TextBox Value) AddVolume(string caption, ref int y, int value)
    {
        AddLabel(caption, ref y);

        // Slider + "100%" pe aceeași linie dreaptă ca dropdown-urile (ContentPad .. ContentPad+Inner).
        const int valueWidth = 64;
        const int gap = 12;
        var rowRight = ContentPad + ContentInnerWidth;
        var valueLeft = rowRight - valueWidth;
        var barWidth = valueLeft - ContentPad - gap;

        var bar = new DarkVolumeSlider
        {
            Location = new Point(ContentPad, y),
            Size = new Size(barWidth, 22),
            Minimum = 0,
            Maximum = 100,
            Value = Math.Clamp(value, 0, 100),
        };
        var idleBack = Color.FromArgb(24, 24, 28);
        var editBack = Color.White;
        var valueBox = new TextBox
        {
            Location = new Point(valueLeft, y - 1),
            Size = new Size(valueWidth, 24),
            Text = $"{bar.Value}%",
            TextAlign = HorizontalAlignment.Right,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = idleBack,
            ForeColor = Color.White,
            MaxLength = 4,
        };

        void WriteBoxFromBar() => valueBox.Text = $"{bar.Value}%";

        void ApplyBoxToBar()
        {
            var raw = valueBox.Text.Trim().TrimEnd('%').Trim();
            if (!int.TryParse(raw, out var parsed))
            {
                WriteBoxFromBar();
                return;
            }

            bar.Value = Math.Clamp(parsed, 0, 100);
            WriteBoxFromBar();
        }

        void SetIdleLook()
        {
            valueBox.BackColor = idleBack;
            valueBox.ForeColor = valueBox.Enabled ? Color.White : Color.FromArgb(120, 120, 128);
            valueBox.BorderStyle = BorderStyle.None;
        }

        void SetEditLook()
        {
            valueBox.BackColor = editBack;
            valueBox.ForeColor = Color.Black;
            valueBox.BorderStyle = BorderStyle.FixedSingle;
        }

        bar.ValueChanged += (_, _) =>
        {
            if (!valueBox.Focused)
            {
                WriteBoxFromBar();
            }
        };

        valueBox.Enter += (_, _) =>
        {
            SetEditLook();
            valueBox.Text = bar.Value.ToString();
            valueBox.SelectAll();
        };
        valueBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyBoxToBar();
                _content.Focus();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                WriteBoxFromBar();
                _content.Focus();
            }
        };
        valueBox.KeyPress += (_, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        };
        valueBox.Leave += (_, _) =>
        {
            ApplyBoxToBar();
            SetIdleLook();
        };
        SetIdleLook();

        _content.Controls.Add(bar);
        _content.Controls.Add(valueBox);
        y += 32;
        return (bar, valueBox);
    }

    private static void BindEnable(CheckBox toggle, DarkVolumeSlider bar, TextBox valueBox)
    {
        void Sync()
        {
            bar.Enabled = toggle.Checked;
            valueBox.Enabled = toggle.Checked;
            valueBox.ForeColor = toggle.Checked
                ? Color.White
                : Color.FromArgb(120, 120, 128);
        }

        toggle.CheckedChanged += (_, _) => Sync();
        Sync();
    }

    private ComboBox AddCombo(ref int y)
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(ContentPad, y),
            Size = new Size(ContentInnerWidth, 28),
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
        };
        _content.Controls.Add(combo);
        y += 40;
        return combo;
    }

    private static Button CreateButton(string text, int left, int top, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            Location = new Point(left, top),
            Size = new Size(ButtonWidth, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
            UseVisualStyleBackColor = false,
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 100);
        button.Click += onClick;
        return button;
    }

    private void SaveAndBack()
    {
        _draft.Fullscreen = _fullscreenCheck.Checked;
        _draft.DemoEnabled = _demoCheck.Checked;
        _draft.MusicEnabled = _musicCheck.Checked;
        _draft.MusicVolume = _musicVolumeBar.Value;
        _draft.MusicTrack = MusicTracks.All[
            Math.Clamp(_musicTrackCombo.SelectedIndex, 0, MusicTracks.All.Length - 1)].Id;
        _draft.SfxEnabled = _sfxCheck.Checked;
        _draft.SfxVolume = _sfxVolumeBar.Value;
        _draft.Theme = ComboIndexToTheme(_themeCombo.SelectedIndex);

        if (_allowPreGameOptions &&
            _difficultyUpDown is not null &&
            _boardSizeCombo is not null &&
            _fillCombo is not null)
        {
            _draft.StartLevel = (int)_difficultyUpDown.Value;
            _draft.BoardFillPercent = GameConstants.BoardFillPercentOptions[
                Math.Clamp(_fillCombo.SelectedIndex, 0, GameConstants.BoardFillPercentOptions.Count - 1)];
            var preset = BoardPresets[Math.Clamp(_boardSizeCombo.SelectedIndex, 0, BoardPresets.Length - 1)];
            _draft.BoardWidth = preset.Width;
            _draft.BoardHeight = preset.Height;
        }

        _draft.Clamp();

        try
        {
            _repository.Save(_draft);
        }
        catch (IOException ex)
        {
            MessageBox.Show(
                _owner,
                $"Nu am putut salva setările.\n{ex.Message}",
                "Setări",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        _onFinished();
    }

    private static int ThemeToComboIndex(string? theme) =>
        GameSettings.NormalizeTheme(theme) switch
        {
            GameSettings.ThemeChristmas => 1,
            GameSettings.ThemeForest => 2,
            GameSettings.ThemeSpace => 3,
            _ => 0,
        };

    private static string ComboIndexToTheme(int index) => index switch
    {
        1 => GameSettings.ThemeChristmas,
        2 => GameSettings.ThemeForest,
        3 => GameSettings.ThemeSpace,
        _ => GameSettings.ThemeCave,
    };

    private static int IndexOfPreset(int width, int height)
    {
        for (var i = 0; i < BoardPresets.Length; i++)
        {
            if (BoardPresets[i].Width == width && BoardPresets[i].Height == height)
            {
                return i;
            }
        }

        return 0;
    }

    private static int IndexOfFill(int percent)
    {
        var clamped = StartingBoardSeeder.ClampFillPercent(percent);
        for (var i = 0; i < GameConstants.BoardFillPercentOptions.Count; i++)
        {
            if (GameConstants.BoardFillPercentOptions[i] == clamped)
            {
                return i;
            }
        }

        return 0;
    }
}
