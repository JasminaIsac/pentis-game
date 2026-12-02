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
    private readonly NumericUpDown? _difficultyUpDown;
    private readonly Panel _content;

    /// <param name="onFinished">Apelat la Salvează / Înapoi.</param>
    /// <param name="allowPreGameOptions">
    /// True din meniul principal (greutate + tablă). False din pauză — doar opțiuni de partidă.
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
            Size = new Size(460, allowPreGameOptions ? 480 : 320),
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

            _content.Controls.Add(CreateLabel("Nivel de greutate (înainte de Joc nou)", 220));
            _difficultyUpDown = new NumericUpDown
            {
                Bounds = new Rectangle(40, 248, 120, 28),
                Minimum = GameConstants.StartLevelMin,
                Maximum = GameConstants.StartLevelMax,
                Value = _draft.StartLevel,
                BackColor = Color.FromArgb(48, 48, 56),
                ForeColor = Color.White,
            };
            _content.Controls.Add(_difficultyUpDown);

            var difficultyHint = new Label
            {
                Bounds = new Rectangle(40, 284, 380, 48),
                ForeColor = Color.FromArgb(180, 180, 190),
            };
            _content.Controls.Add(difficultyHint);
            void RefreshHint()
            {
                var level = (int)_difficultyUpDown.Value;
                var preset = BoardPresets[Math.Clamp(_boardSizeCombo.SelectedIndex, 0, BoardPresets.Length - 1)];
                var pieces = StartingBoardSeeder.PieceCountForLevel(level, preset.Width, preset.Height);
                difficultyHint.Text = pieces == 0
                    ? "Nivel 1: tablă goală, viteză normală."
                    : $"Nivel {level}: ~{pieces} piese pe tablă (scalate după mărime) + viteză mai mare.";
            }

            _difficultyUpDown.ValueChanged += (_, _) => RefreshHint();
            _boardSizeCombo.SelectedIndexChanged += (_, _) => RefreshHint();
            RefreshHint();

            var hint = new Label
            {
                Text = "Tabla și greutatea se aplică la următorul „Joc nou”.\nF11 comută ecranul complet în timpul partidei.",
                Bounds = new Rectangle(40, 340, 380, 48),
                ForeColor = Color.FromArgb(180, 180, 190),
            };
            _content.Controls.Add(hint);
            buttonsTop = 410;
        }
        else
        {
            var hint = new Label
            {
                Text = "Greutatea și dimensiunea tablei se aleg din meniu,\nînainte de „Joc nou”.\nF11 comută ecranul complet în partidă.",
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

        if (_allowPreGameOptions && _difficultyUpDown is not null && _boardSizeCombo is not null)
        {
            _draft.StartLevel = (int)_difficultyUpDown.Value;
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
}
