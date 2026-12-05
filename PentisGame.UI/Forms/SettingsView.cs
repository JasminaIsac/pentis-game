using PentisGame.Core;
using PentisGame.Data;
using PentisGame.Data.Models;

namespace PentisGame.UI.Forms;

/// <summary>
/// Ecranul de setări în fereastra unică.
/// </summary>
internal sealed class SettingsView : UserControl
{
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
    private readonly ComboBox? _boardSizeCombo;
    private readonly ComboBox? _fillCombo;
    private readonly NumericUpDown? _difficultyUpDown;
    private readonly Panel _content;

    /// <param name="onFinished">Apelat la Salvează / Înapoi.</param>
    /// <param name="allowPreGameOptions">
    /// True din meniul principal (greutate, umplere, tablă). False din pauză / continuare.
    /// </param>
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
        Font = new Font("Segoe UI", 12F);

        _content = new Panel
        {
            Size = new Size(460, allowPreGameOptions ? 560 : 320),
            BackColor = Color.FromArgb(24, 24, 28),
        };
        Controls.Add(_content);

        var title = new Label
        {
            Text = "Setări",
            Bounds = new Rectangle(0, 16, 460, 32),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 16F, FontStyle.Bold),
            ForeColor = Color.White,
        };
        _content.Controls.Add(title);

        _fullscreenCheck = CreateCheck("Ecran complet la startul jocului (F11 în partidă)", 60, _draft.Fullscreen);
        _demoCheck = CreateCheck("Tutorial Demo la începutul partidei", 100, _draft.DemoEnabled);

        var buttonsTop = 250;
        if (allowPreGameOptions)
        {
            _content.Controls.Add(CreateLabel("Dimensiunea tablei", 148));
            _boardSizeCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Bounds = new Rectangle(40, 176, 380, 28),
                BackColor = Color.FromArgb(48, 48, 56),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
            };
            foreach (var preset in BoardPresets)
            {
                _boardSizeCombo.Items.Add(preset.Label);
            }

            _boardSizeCombo.SelectedIndex = IndexOfPreset(_draft.BoardWidth, _draft.BoardHeight);
            _content.Controls.Add(_boardSizeCombo);

            _content.Controls.Add(CreateLabel("Umplerea tablei la Joc nou", 220));
            _fillCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Bounds = new Rectangle(40, 248, 380, 28),
                BackColor = Color.FromArgb(48, 48, 56),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
            };
            foreach (var percent in GameConstants.BoardFillPercentOptions)
            {
                _fillCombo.Items.Add($"{percent}%");
            }

            _fillCombo.SelectedIndex = IndexOfFill(_draft.BoardFillPercent);
            _content.Controls.Add(_fillCombo);

            var fillHint = new Label
            {
                Bounds = new Rectangle(40, 284, 380, 40),
                ForeColor = Color.FromArgb(180, 180, 190),
            };
            _content.Controls.Add(fillHint);

            _content.Controls.Add(CreateLabel("Nivel de greutate (viteză inițială)", 332));
            _difficultyUpDown = new NumericUpDown
            {
                Bounds = new Rectangle(40, 360, 120, 28),
                Minimum = GameConstants.StartLevelMin,
                Maximum = GameConstants.StartLevelMax,
                Value = _draft.StartLevel,
                BackColor = Color.FromArgb(48, 48, 56),
                ForeColor = Color.White,
            };
            _content.Controls.Add(_difficultyUpDown);

            var difficultyHint = new Label
            {
                Bounds = new Rectangle(40, 396, 380, 40),
                ForeColor = Color.FromArgb(180, 180, 190),
                Text = "Nivelul de start setează viteza. Progresul pe scor pornește de aici\n(nu primești avantaj față de cineva ajuns aici din nivel 1).",
            };
            _content.Controls.Add(difficultyHint);

            void RefreshFillHint()
            {
                var percent = GameConstants.BoardFillPercentOptions[
                    Math.Clamp(_fillCombo.SelectedIndex, 0, GameConstants.BoardFillPercentOptions.Count - 1)];
                var preset = BoardPresets[Math.Clamp(_boardSizeCombo.SelectedIndex, 0, BoardPresets.Length - 1)];
                var rows = StartingBoardSeeder.TargetFillRows(percent, preset.Height);
                fillHint.Text = percent == 0
                    ? "Tabla începe goală."
                    : $"~{percent}% din înălțime (~{rows} din {preset.Height} rânduri pe {preset.Width}×{preset.Height}).";
            }

            _fillCombo.SelectedIndexChanged += (_, _) => RefreshFillHint();
            _boardSizeCombo.SelectedIndexChanged += (_, _) => RefreshFillHint();
            RefreshFillHint();

            var hint = new Label
            {
                Text = "Tabla, umplerea și greutatea se aplică doar la „Joc nou”.\nNu pot fi schimbate la Continua / în timpul partidei.",
                Bounds = new Rectangle(40, 444, 380, 48),
                ForeColor = Color.FromArgb(180, 180, 190),
            };
            _content.Controls.Add(hint);
            buttonsTop = 500;
        }
        else
        {
            var hint = new Label
            {
                Text = "Umplerea, greutatea și dimensiunea tablei se aleg din meniu,\nînainte de „Joc nou”.\nF11 comută ecranul complet în partidă.",
                Bounds = new Rectangle(40, 148, 380, 64),
                ForeColor = Color.FromArgb(180, 180, 190),
            };
            _content.Controls.Add(hint);
            buttonsTop = 240;
        }

        _content.Controls.Add(CreateButton("Salvează", 40, buttonsTop, (_, _) => SaveAndBack()));
        _content.Controls.Add(CreateButton("Înapoi", 240, buttonsTop, (_, _) => _onFinished()));

        Resize += (_, _) => CenterContent();
        CenterContent();
    }

    private void CenterContent()
    {
        _content.Location = new Point(
            Math.Max(0, (ClientSize.Width - _content.Width) / 2),
            Math.Max(0, (ClientSize.Height - _content.Height) / 2));
    }

    private CheckBox CreateCheck(string text, int top, bool isChecked)
    {
        var box = new CheckBox
        {
            Text = text,
            Bounds = new Rectangle(40, top, 380, 28),
            Checked = isChecked,
            ForeColor = Color.White,
            AutoSize = false,
        };
        _content.Controls.Add(box);
        return box;
    }

    private static Label CreateLabel(string text, int top) => new()
    {
        Text = text,
        Bounds = new Rectangle(40, top, 380, 24),
        ForeColor = Color.White,
    };

    private static Button CreateButton(string text, int left, int top, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            Bounds = new Rectangle(left, top, 160, 40),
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
