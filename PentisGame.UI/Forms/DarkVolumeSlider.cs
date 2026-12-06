using System.ComponentModel;

namespace PentisGame.UI.Forms;

/// <summary>
/// Slider compact, stil întunecat, pentru volum în setări.
/// </summary>
internal sealed class DarkVolumeSlider : Control
{
    private int _value = 50;
    private bool _dragging;

    public DarkVolumeSlider()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);
        Size = new Size(400, 22);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    [DefaultValue(0)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Minimum { get; set; }

    [DefaultValue(100)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Maximum { get; set; } = 100;

    [DefaultValue(50)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            var next = Math.Clamp(value, Minimum, Maximum);
            if (_value == next)
            {
                return;
            }

            _value = next;
            ValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    public event EventHandler? ValueChanged;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var trackY = Height / 2;
        // Thumb radius; keep track flush to control edges for left/right alignment with combos.
        const int thumbR = 7;
        var trackLeft = 0;
        var trackRight = Width;
        var trackWidth = Math.Max(1, trackRight - trackLeft);
        var trackRect = new Rectangle(trackLeft, trackY - 3, trackWidth, 6);

        var trackBack = Enabled
            ? Color.FromArgb(55, 55, 64)
            : Color.FromArgb(40, 40, 46);
        var fill = Enabled
            ? Color.FromArgb(90, 150, 210)
            : Color.FromArgb(70, 90, 110);
        var thumb = Enabled
            ? Color.FromArgb(230, 230, 235)
            : Color.FromArgb(140, 140, 148);

        using (var backBrush = new SolidBrush(trackBack))
        using (var fillBrush = new SolidBrush(fill))
        using (var thumbBrush = new SolidBrush(thumb))
        {
            g.FillRectangle(backBrush, trackRect);

            var ratio = Maximum == Minimum ? 0f : (_value - Minimum) / (float)(Maximum - Minimum);
            var fillWidth = (int)(trackWidth * ratio);
            if (fillWidth > 0)
            {
                g.FillRectangle(fillBrush, trackLeft, trackY - 3, fillWidth, 6);
            }

            var thumbX = Math.Clamp(trackLeft + fillWidth, thumbR, Width - thumbR);
            g.FillEllipse(thumbBrush, thumbX - thumbR, trackY - thumbR, thumbR * 2, thumbR * 2);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        _dragging = true;
        Focus();
        SetValueFromX(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            SetValueFromX(e.X);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    private void SetValueFromX(int x)
    {
        var trackWidth = Math.Max(1, Width);
        var ratio = Math.Clamp(x / (float)trackWidth, 0f, 1f);
        Value = Minimum + (int)Math.Round(ratio * (Maximum - Minimum));
    }
}
