namespace PentisGame.UI.Forms;

/// <summary>
/// Ecranul Despre: descrierea jocului și regulile de bază.
/// </summary>
internal sealed class AboutView : UserControl
{
    private readonly Panel _card;
    private readonly Button _back;

    public AboutView(IAppHost host)
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(24, 24, 28);
        Font = new Font("Segoe UI", 12F);

        _card = new Panel
        {
            Size = new Size(540, 540),
            BackColor = Color.FromArgb(32, 32, 40),
        };
        Controls.Add(_card);

        var title = new Label
        {
            Text = "Despre Pentis",
            Bounds = new Rectangle(28, 20, 484, 36),
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = Color.White,
        };
        _card.Controls.Add(title);

        var intro = new Label
        {
            Text =
                "Pentis este un joc de tip puzzle în care piese din câte 5 pătrate (pentomino) " +
                "cad pe o tablă. Scopul este să le așezi astfel încât să completezi linii orizontale. " +
                "Liniile complete dispar și îți aduc puncte.",
            Bounds = new Rectangle(28, 64, 484, 72),
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font(Font.FontFamily, 11F),
        };
        _card.Controls.Add(intro);

        var rulesTitle = new Label
        {
            Text = "Reguli de joc",
            Bounds = new Rectangle(28, 148, 484, 28),
            Font = new Font(Font.FontFamily, 13F, FontStyle.Bold),
            ForeColor = Color.White,
        };
        _card.Controls.Add(rulesTitle);

        var rules = new Label
        {
            Text =
                "• Mută piesa cu ← →, rotește cu ↑ / X sau Z, coboară mai repede cu ↓.\n" +
                "• Spațiu fixează imediat piesa (hard drop).\n" +
                "• C păstrează piesa curentă în HOLD (o dată până se fixează alta).\n" +
                "• O linie plină se elimină; 2–5 linii odată aduc bonus (5 linii = Pentis).\n" +
                "• Scorul crește nivelul (1–10); viteza de cădere crește odată cu nivelul.\n" +
                "• Plasarea unei piese dă 10 puncte; săgețile adaugă +1, Spațiul +2.\n" +
                "• Partida se termină când o piesă nouă nu mai are loc pe tablă.\n\n" +
                "P / Esc — pauză · F11 — ecran complet · R — repornire",
            Bounds = new Rectangle(28, 184, 484, 320),
            ForeColor = Color.FromArgb(220, 220, 228),
            Font = new Font(Font.FontFamily, 11F),
        };
        _card.Controls.Add(rules);

        _back = CreateBackButton((_, _) => host.ShowMenu());
        Controls.Add(_back);

        Resize += (_, _) => LayoutAbout();
        LayoutAbout();
    }

    private void LayoutAbout()
    {
        _card.Location = new Point(
            Math.Max(16, (ClientSize.Width - _card.Width) / 2),
            Math.Max(16, (ClientSize.Height - _card.Height - 72) / 2));
        _back.Location = new Point(
            (ClientSize.Width - _back.Width) / 2,
            Math.Min(ClientSize.Height - 56, _card.Bottom + 16));
    }

    private static Button CreateBackButton(EventHandler onClick)
    {
        var button = new Button
        {
            Text = "Înapoi",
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
