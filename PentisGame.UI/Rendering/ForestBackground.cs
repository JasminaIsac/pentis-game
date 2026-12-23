using System.Drawing.Drawing2D;
using PentisGame.Core;

namespace PentisGame.UI.Rendering;

/// <summary>
/// Fundal de pădure: o scenă de amurg, licurici plutitori, frunze și rafale rare.
/// </summary>
internal sealed class ForestBackground : IGameBackground
{
    public const int EventIntervalMs = 7000;
    public const int GustShowMs = 2000;

    private static readonly Color[] LeafColors =
    [
        Color.FromArgb(70, 140, 62),
        Color.FromArgb(130, 170, 55),
        Color.FromArgb(196, 150, 55),
        Color.FromArgb(176, 86, 42),
    ];

    private readonly Image? _image;
    private readonly Random _random = new(23);
    private readonly SolidBrush _overlayBrush = new(Color.FromArgb(54, 0, 10, 6));
    private Firefly[] _fireflies = [];
    private Leaf[] _leaves = [];
    private Leaf[] _gustLeaves = [];
    private double _eventWaitMs = 2500;
    private double _eventRemainingMs;
    private int _level = 1;
    private bool _gustActive;
    private bool _disposed;

    public ForestBackground()
    {
        _image = LoadImage();
        RebuildForLevel(1);
    }

    public bool HasImages => _image is not null;

    public void Update(double elapsedMs, bool animate, int level)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        level = Math.Clamp(level, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        if (level != _level)
        {
            RebuildForLevel(level);
        }

        if (!animate || elapsedMs <= 0)
        {
            return;
        }

        var gustBoost = GustBoost();
        UpdateFireflies(elapsedMs);
        UpdateLeaves(_leaves, elapsedMs, gustBoost);
        if (_gustActive)
        {
            UpdateLeaves(_gustLeaves, elapsedMs, gustBoost);
        }

        if (_gustActive)
        {
            _eventRemainingMs -= elapsedMs;
            if (_eventRemainingMs <= 0)
            {
                _eventRemainingMs = 0;
                _gustActive = false;
                _gustLeaves = [];
            }

            return;
        }

        _eventWaitMs -= elapsedMs;
        if (_eventWaitMs <= 0)
        {
            BeginGust();
        }
    }

    public void Draw(Graphics g, Rectangle client, int fromLevel, int toLevel, float fade)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _ = fromLevel;
        _ = fade;
        if (client.Width <= 0 || client.Height <= 0 || _image is null)
        {
            return;
        }

        var level = Math.Clamp(toLevel, GameConstants.StartLevelMin, GameConstants.StartLevelMax);
        if (level != _level)
        {
            RebuildForLevel(level);
        }

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        DrawCover(g, _image, client);
        DrawLeaves(g, client, _leaves);
        if (_gustActive)
        {
            DrawLeaves(g, client, _gustLeaves);
        }

        DrawFireflies(g, client);
        g.FillRectangle(_overlayBrush, client);
        DrawVignette(g, client);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _image?.Dispose();
        _overlayBrush.Dispose();
        _disposed = true;
    }

    private void RebuildForLevel(int level)
    {
        _level = level;
        var fireflyCount = 8 + level;
        _fireflies = new Firefly[fireflyCount];
        for (var i = 0; i < _fireflies.Length; i++)
        {
            _fireflies[i] = SpawnFirefly(i);
        }

        var leafCount = 12 + level * 2;
        _leaves = new Leaf[leafCount];
        for (var i = 0; i < _leaves.Length; i++)
        {
            _leaves[i] = SpawnLeaf(fullHeight: true);
        }

        if (_gustActive)
        {
            SpawnGustLeaves();
        }
    }

    private void BeginGust()
    {
        _gustActive = true;
        _eventRemainingMs = GustShowMs;
        _eventWaitMs = EventIntervalMs;
        SpawnGustLeaves();
    }

    private void SpawnGustLeaves()
    {
        var extra = 6 + _level;
        _gustLeaves = new Leaf[extra];
        for (var i = 0; i < _gustLeaves.Length; i++)
        {
            _gustLeaves[i] = SpawnLeaf(fullHeight: true);
        }
    }

    private float GustBoost()
    {
        if (!_gustActive || GustShowMs <= 0)
        {
            return 1f;
        }

        var t = 1.0 - Math.Max(0, _eventRemainingMs) / GustShowMs;
        return 1f + 1.6f * MathF.Sin((float)(Math.PI * Math.Clamp(t, 0, 1)));
    }

    private void UpdateFireflies(double elapsedMs)
    {
        var dt = (float)(elapsedMs / 1000.0);
        for (var i = 0; i < _fireflies.Length; i++)
        {
            var fly = _fireflies[i];
            fly.Phase += fly.BlinkSpeed * dt;
            fly.X += (fly.Vx + MathF.Sin(fly.Phase * 0.55f) * fly.Wobble) * dt;
            fly.Y += (fly.Vy + MathF.Cos(fly.Phase * 0.4f) * fly.Wobble * 0.7f) * dt;

            if (fly.X < 0.02f || fly.X > 0.98f)
            {
                fly.Vx = -fly.Vx;
                fly.X = Math.Clamp(fly.X, 0.02f, 0.98f);
            }

            if (fly.Y < 0.06f || fly.Y > 0.94f)
            {
                fly.Vy = -fly.Vy;
                fly.Y = Math.Clamp(fly.Y, 0.06f, 0.94f);
            }

            _fireflies[i] = fly;
        }
    }

    private void UpdateLeaves(Leaf[] leaves, double elapsedMs, float gustBoost)
    {
        var dt = (float)(elapsedMs / 1000.0);
        var speedBoost = (0.85f + _level * 0.04f) * gustBoost;
        for (var i = 0; i < leaves.Length; i++)
        {
            var leaf = leaves[i];
            leaf.Phase += leaf.Spin * dt;
            leaf.Y += leaf.Speed * speedBoost * dt;
            leaf.X += (leaf.Drift + MathF.Sin(leaf.Phase) * leaf.Sway) * speedBoost * dt;
            leaf.Angle += leaf.Spin * 28f * dt;
            if (leaf.Y > 1.06f || leaf.X < -0.06f || leaf.X > 1.06f)
            {
                leaves[i] = SpawnLeaf(fullHeight: false);
            }
            else
            {
                leaves[i] = leaf;
            }
        }
    }

    private void DrawFireflies(Graphics g, Rectangle client)
    {
        foreach (var fly in _fireflies)
        {
            var blink = 0.35f + 0.65f * (0.5f + 0.5f * MathF.Sin(fly.Phase));
            var centerFade = fly.X is > 0.28f and < 0.72f ? 0.48f : 1f;
            var alpha = (int)Math.Clamp(210 * blink * centerFade, 16, 230);
            var x = client.X + fly.X * client.Width;
            var y = client.Y + fly.Y * client.Height;
            using var glow = new SolidBrush(Color.FromArgb(alpha / 3, 200, 255, 110));
            g.FillEllipse(glow, x - 7f, y - 7f, 14f, 14f);
            using var body = new SolidBrush(Color.FromArgb(alpha, 232, 255, 150));
            g.FillEllipse(body, x - 2.1f, y - 2.1f, 4.2f, 4.2f);
        }
    }

    private void DrawLeaves(Graphics g, Rectangle client, Leaf[] leaves)
    {
        foreach (var leaf in leaves)
        {
            var x = client.X + leaf.X * client.Width;
            var y = client.Y + leaf.Y * client.Height;
            var color = LeafColors[leaf.Hue % LeafColors.Length];
            var state = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(leaf.Angle);
            using var fill = new SolidBrush(Color.FromArgb(leaf.Alpha, color.R, color.G, color.B));
            g.FillEllipse(fill, -leaf.Size * 0.55f, -leaf.Size * 0.28f, leaf.Size * 1.1f, leaf.Size * 0.56f);
            using var vein = new Pen(Color.FromArgb(Math.Min(220, leaf.Alpha + 20), 40, 60, 28), 1f);
            g.DrawLine(vein, -leaf.Size * 0.42f, 0f, leaf.Size * 0.42f, 0f);
            g.Restore(state);
        }
    }

    private Firefly SpawnFirefly(int index)
    {
        var onSide = index % 3 != 0;
        var left = index % 2 == 0;
        var x = onSide
            ? (left
                ? 0.04f + (float)_random.NextDouble() * 0.16f
                : 0.80f + (float)_random.NextDouble() * 0.16f)
            : 0.22f + (float)_random.NextDouble() * 0.56f;

        return new Firefly(
            X: x,
            Y: 0.10f + (float)_random.NextDouble() * 0.78f,
            Vx: ((float)_random.NextDouble() - 0.5f) * 0.04f,
            Vy: ((float)_random.NextDouble() - 0.5f) * 0.03f,
            Phase: (float)_random.NextDouble() * MathF.Tau,
            BlinkSpeed: 1.8f + (float)_random.NextDouble() * 1.8f,
            Wobble: 0.012f + (float)_random.NextDouble() * 0.018f);
    }

    private Leaf SpawnLeaf(bool fullHeight)
    {
        return new Leaf(
            X: (float)_random.NextDouble(),
            Y: fullHeight ? (float)_random.NextDouble() : -0.04f,
            Speed: 0.028f + (float)_random.NextDouble() * 0.05f,
            Drift: ((float)_random.NextDouble() - 0.5f) * 0.04f,
            Sway: 0.018f + (float)_random.NextDouble() * 0.03f,
            Phase: (float)_random.NextDouble() * MathF.Tau,
            Spin: 0.8f + (float)_random.NextDouble() * 1.6f,
            Angle: (float)_random.NextDouble() * 360f,
            Size: 7f + (float)_random.NextDouble() * 7f,
            Alpha: 140 + _random.Next(0, 80),
            Hue: _random.Next(LeafColors.Length));
    }

    private static Image? LoadImage()
    {
        var dir = ResolveBackgroundDirectory();
        var path = Path.Combine(dir, "forest.png");
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(path);
            using var temp = Image.FromStream(stream);
            return new Bitmap(temp);
        }
        catch (IOException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string ResolveBackgroundDirectory()
    {
        var output = Path.Combine(AppContext.BaseDirectory, "Assets", "Backgrounds");
        if (Directory.Exists(output))
        {
            return output;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var nested = Path.Combine(dir.FullName, "PentisGame.UI", "Assets", "Backgrounds");
            if (Directory.Exists(nested))
            {
                return nested;
            }

            dir = dir.Parent;
        }

        return output;
    }

    private static void DrawCover(Graphics g, Image image, Rectangle client)
    {
        var scale = Math.Max(
            client.Width / (float)image.Width,
            client.Height / (float)image.Height);
        var dw = image.Width * scale;
        var dh = image.Height * scale;
        var dx = client.X + (client.Width - dw) / 2f;
        var dy = client.Y + (client.Height - dh) / 2f;
        g.DrawImage(image, new RectangleF(dx, dy, dw, dh));
    }

    private static void DrawVignette(Graphics g, Rectangle client)
    {
        using var path = new GraphicsPath();
        path.AddRectangle(client);
        using var brush = new PathGradientBrush(path)
        {
            CenterColor = Color.FromArgb(0, 0, 0, 0),
            SurroundColors = [Color.FromArgb(80, 0, 0, 0)],
        };
        g.FillRectangle(brush, client);
    }

    private struct Firefly(float X, float Y, float Vx, float Vy, float Phase, float BlinkSpeed, float Wobble)
    {
        public float X = X;
        public float Y = Y;
        public float Vx = Vx;
        public float Vy = Vy;
        public float Phase = Phase;
        public float BlinkSpeed = BlinkSpeed;
        public float Wobble = Wobble;
    }

    private struct Leaf(
        float X,
        float Y,
        float Speed,
        float Drift,
        float Sway,
        float Phase,
        float Spin,
        float Angle,
        float Size,
        int Alpha,
        int Hue)
    {
        public float X = X;
        public float Y = Y;
        public float Speed = Speed;
        public float Drift = Drift;
        public float Sway = Sway;
        public float Phase = Phase;
        public float Spin = Spin;
        public float Angle = Angle;
        public float Size = Size;
        public int Alpha = Alpha;
        public int Hue = Hue;
    }
}
