using System.Drawing.Drawing2D;
using PentisGame.Core;

namespace PentisGame.UI.Rendering;

/// <summary>
/// Fundal spațial: planete pe laterale, stele care clipesc și comete rare.
/// </summary>
internal sealed class SpaceBackground : IGameBackground
{
    public const int EventIntervalMs = 7000;
    public const int CometShowMs = 2200;

    private readonly Image? _image;
    private readonly Random _random = new(31);
    private readonly SolidBrush _overlayBrush = new(Color.FromArgb(48, 2, 4, 14));
    private Star[] _stars = [];
    private double _eventWaitMs = 2500;
    private double _eventRemainingMs;
    private int _level = 1;
    private bool _cometActive;
    private float _cometX;
    private float _cometY;
    private float _cometVx;
    private float _cometVy;
    private bool _disposed;

    public SpaceBackground()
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

        UpdateStars(elapsedMs);

        if (_cometActive)
        {
            var dt = (float)(elapsedMs / 1000.0);
            _cometX += _cometVx * dt;
            _cometY += _cometVy * dt;
            _eventRemainingMs -= elapsedMs;
            if (_eventRemainingMs <= 0)
            {
                _eventRemainingMs = 0;
                _cometActive = false;
            }

            return;
        }

        _eventWaitMs -= elapsedMs;
        if (_eventWaitMs <= 0)
        {
            BeginComet();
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
        g.SmoothingMode = SmoothingMode.AntiAlias;
        DrawCover(g, _image, client);
        DrawStars(g, client);
        if (_cometActive)
        {
            DrawComet(g, client);
        }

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
        var count = 46 + level * 6;
        _stars = new Star[count];
        for (var i = 0; i < _stars.Length; i++)
        {
            _stars[i] = SpawnStar();
        }
    }

    private void BeginComet()
    {
        _cometActive = true;
        _eventRemainingMs = CometShowMs;
        _eventWaitMs = EventIntervalMs;

        var fromLeft = _random.Next(2) == 0;
        _cometX = fromLeft ? -0.08f : 1.08f;
        _cometY = 0.08f + (float)_random.NextDouble() * 0.28f;
        _cometVx = fromLeft ? 0.62f : -0.62f;
        _cometVy = 0.16f + (float)_random.NextDouble() * 0.12f;
    }

    private void UpdateStars(double elapsedMs)
    {
        var dt = (float)(elapsedMs / 1000.0);
        for (var i = 0; i < _stars.Length; i++)
        {
            var star = _stars[i];
            star.Phase += star.Speed * dt;
            _stars[i] = star;
        }
    }

    private void DrawStars(Graphics g, Rectangle client)
    {
        foreach (var star in _stars)
        {
            var twinkle = 0.35f + 0.65f * (0.5f + 0.5f * MathF.Sin(star.Phase));
            var alpha = (int)Math.Clamp(star.Alpha * twinkle, 24, 240);
            var x = client.X + star.X * client.Width;
            var y = client.Y + star.Y * client.Height;
            var size = star.Size;

            using var glow = new SolidBrush(Color.FromArgb(alpha / 3, 180, 210, 255));
            g.FillEllipse(glow, x - size, y - size, size * 2.4f, size * 2.4f);
            using var body = new SolidBrush(Color.FromArgb(alpha, 235, 242, 255));
            g.FillEllipse(body, x - size * 0.35f, y - size * 0.35f, size * 0.7f, size * 0.7f);

            if (star.Sparkle && twinkle > 0.72f)
            {
                using var ray = new Pen(Color.FromArgb(alpha / 2, 220, 232, 255), 1f);
                var arm = size * 1.8f;
                g.DrawLine(ray, x - arm, y, x + arm, y);
                g.DrawLine(ray, x, y - arm, x, y + arm);
            }
        }
    }

    private void DrawComet(Graphics g, Rectangle client)
    {
        var x = client.X + _cometX * client.Width;
        var y = client.Y + _cometY * client.Height;
        var dirX = MathF.Sign(_cometVx);
        var scale = Math.Max(0.85f, client.Width / 1400f);

        using var streak = new Pen(Color.FromArgb(150, 190, 220, 255), 2.4f * scale)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };
        g.DrawLine(streak, x - dirX * 78f * scale, y - 28f * scale, x, y);

        for (var i = 10; i >= 1; i--)
        {
            var tx = x - dirX * i * 9f * scale;
            var ty = y - i * 3.4f * scale;
            var alpha = 40 + (11 - i) * 16;
            var size = (4.2f + i * 0.85f) * scale;
            using var trail = new SolidBrush(Color.FromArgb(Math.Min(210, alpha), 180, 220, 255));
            g.FillEllipse(trail, tx - size / 2f, ty - size / 2f, size, size);
        }

        using var glow = new SolidBrush(Color.FromArgb(120, 190, 220, 255));
        g.FillEllipse(glow, x - 12f * scale, y - 12f * scale, 24f * scale, 24f * scale);
        using var head = new SolidBrush(Color.FromArgb(250, 250, 252, 255));
        g.FillEllipse(head, x - 4.6f * scale, y - 4.6f * scale, 9.2f * scale, 9.2f * scale);
    }

    private Star SpawnStar()
    {
        var sparkle = _random.NextDouble() < 0.18;
        return new Star(
            X: (float)_random.NextDouble(),
            Y: (float)_random.NextDouble(),
            Size: sparkle ? 2.4f + (float)_random.NextDouble() * 1.8f : 1.2f + (float)_random.NextDouble() * 1.6f,
            Phase: (float)_random.NextDouble() * MathF.Tau,
            Speed: 1.4f + (float)_random.NextDouble() * 2.4f,
            Alpha: 110 + _random.Next(0, 110),
            Sparkle: sparkle);
    }

    private static Image? LoadImage()
    {
        var dir = ResolveBackgroundDirectory();
        var path = Path.Combine(dir, "space.png");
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

    private struct Star(float X, float Y, float Size, float Phase, float Speed, int Alpha, bool Sparkle)
    {
        public float X = X;
        public float Y = Y;
        public float Size = Size;
        public float Phase = Phase;
        public float Speed = Speed;
        public int Alpha = Alpha;
        public bool Sparkle = Sparkle;
    }
}
