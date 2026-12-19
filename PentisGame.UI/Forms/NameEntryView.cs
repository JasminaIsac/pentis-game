using PentisGame.Core;
using PentisGame.Data;
using PentisGame.Data.Models;

namespace PentisGame.UI.Forms;

/// <summary>
/// Colectează nume + parolă înainte de salvare (nu la startul partidei).
/// </summary>
internal sealed class NameEntryView : UserControl
{
    private readonly Form _shell;
    private readonly GameSaveRepository _saves;
    private readonly Action _onCancel;
    private readonly Action<string, string, string> _onConfirmed;
    private readonly Panel _content;
    private readonly TextBox _nameBox;
    private readonly TextBox _keywordBox;
    private readonly TextBox _confirmBox;

    public NameEntryView(
        Form shell,
        GameSaveRepository saves,
        Action onCancel,
        Action<string, string, string> onConfirmed)
    {
        _shell = shell;
        _saves = saves;
        _onCancel = onCancel;
        _onConfirmed = onConfirmed;

        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(24, 24, 28);
        Font = new Font("Segoe UI", 12F);

        _content = new Panel
        {
            Size = new Size(420, 380),
            BackColor = Color.FromArgb(24, 24, 28),
        };
        Controls.Add(_content);

        _content.Controls.Add(new Label
        {
            Text = "Salvare",
            Bounds = new Rectangle(0, 16, 420, 36),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = Color.White,
        });

        _content.Controls.Add(new Label
        {
            Text = "Nume jucător:",
            Bounds = new Rectangle(40, 64, 340, 24),
            ForeColor = Color.FromArgb(180, 180, 190),
        });

        _nameBox = new TextBox
        {
            Bounds = new Rectangle(40, 92, 340, 32),
            MaxLength = GameConstants.MaxNameLength,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
        };
        _content.Controls.Add(_nameBox);

        _content.Controls.Add(new Label
        {
            Text = "Parolă:",
            Bounds = new Rectangle(40, 140, 340, 24),
            ForeColor = Color.FromArgb(180, 180, 190),
        });

        _keywordBox = new TextBox
        {
            Bounds = new Rectangle(40, 168, 340, 32),
            UseSystemPasswordChar = true,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
        };
        _content.Controls.Add(_keywordBox);

        _content.Controls.Add(new Label
        {
            Text = "Confirmă parola:",
            Bounds = new Rectangle(40, 212, 340, 24),
            ForeColor = Color.FromArgb(180, 180, 190),
        });

        _confirmBox = new TextBox
        {
            Bounds = new Rectangle(40, 240, 340, 32),
            UseSystemPasswordChar = true,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
        };
        _confirmBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Confirm();
            }
        };
        _content.Controls.Add(_confirmBox);

        _content.Controls.Add(CreateButton("Salvează", 40, 300, (_, _) => Confirm()));
        _content.Controls.Add(CreateButton("Înapoi", 220, 300, (_, _) => _onCancel()));

        Resize += (_, _) => CenterContent();
        Load += (_, _) =>
        {
            CenterContent();
            _nameBox.Focus();
        };
        CenterContent();
    }

    private void Confirm()
    {
        var name = _nameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(
                _shell,
                "Introdu un nume pentru salvare.",
                "Nume",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            _nameBox.Focus();
            return;
        }

        var keyword = _keywordBox.Text;
        if (string.IsNullOrWhiteSpace(keyword))
        {
            MessageBox.Show(
                _shell,
                "Introdu o parolă.",
                "Parolă",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            _keywordBox.Focus();
            return;
        }

        if (keyword != _confirmBox.Text)
        {
            MessageBox.Show(
                _shell,
                "Parolele nu coincid.",
                "Parolă",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _confirmBox.Focus();
            return;
        }

        var cleanName = SavedGame.SanitizeName(name);
        switch (_saves.CheckNameClaim(cleanName, keyword))
        {
            case NameClaimResult.Taken:
                MessageBox.Show(
                    _shell,
                    $"Numele „{cleanName}” este deja folosit.\n" +
                    "Dacă salvarea este a ta, introdu parola ei. Altfel, alege alt nume.",
                    "Nume",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                _nameBox.Focus();
                _nameBox.SelectAll();
                return;

            case NameClaimResult.Owned:
                var overwrite = MessageBox.Show(
                    _shell,
                    $"Există deja o salvare pentru „{cleanName}”.\n" +
                    "Ea va fi înlocuită cu partida curentă. Continui?",
                    "Salvare",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (overwrite != DialogResult.Yes)
                {
                    return;
                }

                break;
        }

        var (salt, hash) = KeywordProtector.HashKeyword(keyword);
        _onConfirmed(cleanName, salt, hash);
    }

    private void CenterContent()
    {
        _content.Location = new Point(
            Math.Max(0, (ClientSize.Width - _content.Width) / 2),
            Math.Max(0, (ClientSize.Height - _content.Height) / 2));
    }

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
}
