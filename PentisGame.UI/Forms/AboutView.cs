namespace PentisGame.UI.Forms;

/// <summary>
/// Ecranul Despre în fereastra unică.
/// </summary>
internal sealed class AboutView : UserControl
{
    public AboutView(IAppHost host)
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(24, 24, 28);
        Font = new Font("Segoe UI", 12F);

        var title = new Label
        {
            Text = "Despre",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            ForeColor = Color.White,
        };
        Controls.Add(title);

        var back = CreateBackButton((_, _) => host.ShowMenu());
        Controls.Add(back);
        back.BringToFront();

        Resize += (_, _) =>
        {
            back.Location = new Point((ClientSize.Width - back.Width) / 2, ClientSize.Height - 72);
        };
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
