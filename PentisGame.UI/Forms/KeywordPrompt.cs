namespace PentisGame.UI.Forms;

/// <summary>
/// Dialog simplu pentru introducerea parolei.
/// </summary>
internal static class KeywordPrompt
{
    /// <summary>
    /// Cere o parolă. Întoarce null dacă utilizatorul anulează.
    /// </summary>
    public static string? Ask(IWin32Window owner, string title, string message, bool confirm = false)
    {
        using var form = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(400, confirm ? 220 : 170),
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            BackColor = Color.FromArgb(24, 24, 28),
            Font = new Font("Segoe UI", 11F),
        };

        var label = new Label
        {
            Text = message,
            Bounds = new Rectangle(16, 16, 368, 40),
            ForeColor = Color.White,
        };
        form.Controls.Add(label);

        var box = new TextBox
        {
            Bounds = new Rectangle(16, 64, 368, 28),
            UseSystemPasswordChar = true,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
        };
        form.Controls.Add(box);

        TextBox? confirmBox = null;
        if (confirm)
        {
            form.Controls.Add(new Label
            {
                Text = "Confirmă parola:",
                Bounds = new Rectangle(16, 100, 368, 24),
                ForeColor = Color.FromArgb(180, 180, 190),
            });
            confirmBox = new TextBox
            {
                Bounds = new Rectangle(16, 128, 368, 28),
                UseSystemPasswordChar = true,
                BackColor = Color.FromArgb(48, 48, 56),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
            };
            form.Controls.Add(confirmBox);
        }

        var okTop = confirm ? 168 : 110;
        var ok = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.None,
            Bounds = new Rectangle(176, okTop, 96, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
        };
        ok.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 100);
        var cancel = new Button
        {
            Text = "Anulează",
            DialogResult = DialogResult.Cancel,
            Bounds = new Rectangle(280, okTop, 104, 32),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 48, 56),
            ForeColor = Color.White,
        };
        cancel.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 100);

        string? accepted = null;
        ok.Click += (_, _) =>
        {
            var value = box.Text;
            if (string.IsNullOrWhiteSpace(value))
            {
                MessageBox.Show(form, "Introdu o parolă.", title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (confirmBox is not null && value != confirmBox.Text)
            {
                MessageBox.Show(form, "Parolele nu coincid.", title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            accepted = value;
            form.DialogResult = DialogResult.OK;
            form.Close();
        };

        form.Controls.Add(ok);
        form.Controls.Add(cancel);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        form.Shown += (_, _) => box.Focus();

        return form.ShowDialog(owner) == DialogResult.OK ? accepted : null;
    }
}
