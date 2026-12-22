using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using PentisGame.Core;

namespace PentisGame.UI.Rendering;

/// <summary>
/// Fundal de Crăciun: o scenă de iarnă, ninsoare, luminițe, stea și sanie cu reni.
/// </summary>
internal sealed class ChristmasBackground : IGameBackground
{
    public const int EventIntervalMs = 7000;
    public const int StarShowMs = 1400;
    public const int SleighShowMs = 2800;

    private readonly Image? _image;
    private readonly Random _random = new(11);
    private readonly SolidBrush _overlayBrush = new(Color.FromArgb(58, 0, 8, 18));
    private Snowflake[] _snow = [];
    private LightDot[] _lights = [];
    private double _eventWaitMs = 2500;
    private double _eventRemainingMs;
    private double _eventDurationMs = StarShowMs;
    private XmasEvent _activeEvent = XmasEvent.None;
    private XmasEvent _nextEvent = XmasEvent.Star;
    private float _sleighX = -0.2f;
    private int _level = 1;
    private bool _disposed;

    public ChristmasBackground()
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

        UpdateSnow(elapsedMs);
        UpdateLights(elapsedMs);

        if (_activeEvent != XmasEvent.None)
        {
            _eventRemainingMs -= elapsedMs;
            if (_activeEvent == XmasEvent.Sleigh)
            {
                var progress = 1.0 - Math.Max(0, _eventRemainingMs) / _eventDurationMs;
                _sleighX = -0.22f + (float)progress * 1.44f;
            }

            if (_eventRemainingMs <= 0)
            {
                _eventRemainingMs = 0;
                _activeEvent = XmasEvent.None;
            }

            return;
        }

        _eventWaitMs -= elapsedMs;
        if (_eventWaitMs <= 0)
        {
            BeginNextEvent();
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
        DrawLights(g, client);
        DrawSnow(g, client);
        DrawEvent(g, client);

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

    private void BeginNextEvent()
    {
        _activeEvent = _nextEvent;
        _eventDurationMs = _activeEvent == XmasEvent.Sleigh ? SleighShowMs : StarShowMs;
        _eventRemainingMs = _eventDurationMs;
        _eventWaitMs = EventIntervalMs;
        _nextEvent = _activeEvent == XmasEvent.Star ? XmasEvent.Sleigh : XmasEvent.Star;
        if (_activeEvent == XmasEvent.Sleigh)
        {
            _sleighX = -0.22f;
        }
    }

    private void RebuildForLevel(int level)
    {
        _level = level;
        var snowCount = 28 + level * 8;
        _snow = new Snowflake[snowCount];
        for (var i = 0; i < _snow.Length; i++)
        {
            _snow[i] = SpawnFlake(fullHeight: true);
        }

        var lightCount = 8 + level;
        _lights = new LightDot[lightCount];
        for (var i = 0; i < _lights.Length; i++)
        {
            var left = i % 2 == 0;
            _lights[i] = new LightDot(
                X: left
                    ? 0.04f + (float)_random.NextDouble() * 0.12f
                    : 0.84f + (float)_random.NextDouble() * 0.12f,
                Y: 0.18f + (float)_random.NextDouble() * 0.62f,
                Phase: (float)_random.NextDouble() * MathF.Tau,
                Speed: 1.6f + (float)_random.NextDouble() * 1.8f,
                Hue: i % 3);
        }
    }

    private void UpdateSnow(double elapsedMs)
    {
        var dt = (float)(elapsedMs / 1000.0);
        var speedBoost = 0.85f + _level * 0.06f;
        for (var i = 0; i < _snow.Length; i++)
        {
            var flake = _snow[i];
            flake.Y += flake.Speed * speedBoost * dt;
            flake.X += flake.Drift * dt;
            if (flake.Y > 1.05f || flake.X < -0.04f || flake.X > 1.04f)
            {
                _snow[i] = SpawnFlake(fullHeight: false);
            }
            else
            {
                _snow[i] = flake;
            }
        }
    }

    private void UpdateLights(double elapsedMs)
    {
        var dt = (float)(elapsedMs / 1000.0);
        for (var i = 0; i < _lights.Length; i++)
        {
            var light = _lights[i];
            light.Phase += light.Speed * dt;
            _lights[i] = light;
        }
    }

    private void DrawSnow(Graphics g, Rectangle client)
    {
        foreach (var flake in _snow)
        {
            var x = client.X + flake.X * client.Width;
            var y = client.Y + flake.Y * client.Height;
            using var brush = new SolidBrush(Color.FromArgb(flake.Alpha, 245, 250, 255));
            g.FillEllipse(brush, x, y, flake.Size, flake.Size);
        }
    }

    private void DrawLights(Graphics g, Rectangle client)
    {
        var boost = 0.7f + _level * 0.03f;
        foreach (var light in _lights)
        {
            var blink = 0.35f + 0.65f * (0.5f + 0.5f * MathF.Sin(light.Phase));
            var alpha = (int)Math.Clamp(210 * blink * boost, 20, 230);
            var color = light.Hue switch
            {
                0 => Color.FromArgb(alpha, 255, 70, 70),
                1 => Color.FromArgb(alpha, 70, 220, 110),
                _ => Color.FromArgb(alpha, 255, 210, 80),
            };
            var x = client.X + light.X * client.Width;
            var y = client.Y + light.Y * client.Height;
            using var glow = new SolidBrush(Color.FromArgb(alpha / 3, color.R, color.G, color.B));
            g.FillEllipse(glow, x - 5f, y - 5f, 12f, 12f);
            using var body = new SolidBrush(color);
            g.FillEllipse(body, x - 2.2f, y - 2.2f, 4.4f, 4.4f);
        }
    }

    private void DrawEvent(Graphics g, Rectangle client)
    {
        if (_activeEvent == XmasEvent.None || _eventDurationMs <= 0)
        {
            return;
        }

        var t = 1.0 - (_eventRemainingMs / _eventDurationMs);
        if (_activeEvent == XmasEvent.Star)
        {
            var envelope = t < 0.25 ? t / 0.25 : t > 0.7 ? (1.0 - t) / 0.3 : 1.0;
            envelope = Math.Clamp(envelope, 0, 1);
            DrawStar(g, client, (float)envelope);
        }
        else if (_activeEvent == XmasEvent.Sleigh)
        {
            DrawSleigh(g, client);
        }
    }

    private static void DrawStar(Graphics g, Rectangle client, float envelope)
    {
        var cx = client.X + client.Width * 0.18f;
        var cy = client.Y + client.Height * 0.14f;
        var r = 10f + 8f * envelope;
        using var glow = new SolidBrush(Color.FromArgb((int)(90 * envelope), 255, 240, 160));
        g.FillEllipse(glow, cx - r * 1.8f, cy - r * 1.8f, r * 3.6f, r * 3.6f);

        var pts = new PointF[10];
        for (var i = 0; i < 10; i++)
        {
            var ang = -MathF.PI / 2 + i * MathF.PI / 5;
            var rad = i % 2 == 0 ? r : r * 0.42f;
            pts[i] = new PointF(cx + MathF.Cos(ang) * rad, cy + MathF.Sin(ang) * rad);
        }

        using var star = new SolidBrush(Color.FromArgb((int)(230 * envelope), 255, 236, 140));
        g.FillPolygon(star, pts);
    }

    private void DrawSleigh(Graphics g, Rectangle client)
    {
        var x = client.X + _sleighX * client.Width;
        var y = client.Y + client.Height * 0.16f;
        var scale = Math.Max(0.85f, client.Width / 1400f);

        using var deer = new SolidBrush(Color.FromArgb(230, 92, 58, 36));
        using var antler = new Pen(Color.FromArgb(230, 70, 44, 28), 1.6f * scale);
        for (var i = 0; i < 3; i++)
        {
            var dx = x + i * 22f * scale;
            g.FillEllipse(deer, dx, y + 6f * scale, 16f * scale, 10f * scale);
            g.FillEllipse(deer, dx + 12f * scale, y + 2f * scale, 8f * scale, 8f * scale);
            g.DrawLine(antler, dx + 16f * scale, y + 3f * scale, dx + 14f * scale, y - 6f * scale);
            g.DrawLine(antler, dx + 16f * scale, y + 3f * scale, dx + 20f * scale, y - 5f * scale);
        }

        using var rein = new Pen(Color.FromArgb(180, 220, 200, 140), 1.2f * scale);
        g.DrawLine(rein, x + 58f * scale, y + 8f * scale, x + 78f * scale, y + 10f * scale);

        using var sleigh = new SolidBrush(Color.FromArgb(235, 170, 28, 36));
        g.FillRectangle(sleigh, x + 78f * scale, y + 6f * scale, 36f * scale, 12f * scale);
        g.FillPie(sleigh, x + 100f * scale, y + 2f * scale, 20f * scale, 18f * scale, 200, 160);
        using var runner = new Pen(Color.FromArgb(230, 220, 220, 230), 2f * scale);
        g.DrawLine(runner, x + 76f * scale, y + 20f * scale, x + 116f * scale, y + 20f * scale);

        using var santa = new SolidBrush(Color.FromArgb(235, 200, 30, 40));
        g.FillEllipse(santa, x + 86f * scale, y - 2f * scale, 12f * scale, 12f * scale);
    }

    private static Image? LoadImage()
    {
        var dir = ResolveBackgroundDirectory();
        var path = Path.Combine(dir, "christmas.png");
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

    private Snowflake SpawnFlake(bool fullHeight)
    {
        return new Snowflake(
            X: (float)_random.NextDouble(),
            Y: fullHeight ? (float)_random.NextDouble() : -0.03f,
            Speed: 0.04f + (float)_random.NextDouble() * 0.08f,
            Drift: ((float)_random.NextDouble() - 0.5f) * 0.03f,
            Size: 1.6f + (float)_random.NextDouble() * 2.6f,
            Alpha: 120 + _random.Next(0, 100));
    }

    private enum XmasEvent
    {
        None,
        Star,
        Sleigh,
    }

    private struct Snowflake(float X, float Y, float Speed, float Drift, float Size, int Alpha)
    {
        public float X = X;
        public float Y = Y;
        public float Speed = Speed;
        public float Drift = Drift;
        public float Size = Size;
        public int Alpha = Alpha;
    }

    private struct LightDot(float X, float Y, float Phase, float Speed, int Hue)
    {
        public float X = X;
        public float Y = Y;
        public float Phase = Phase;
        public float Speed = Speed;
        public int Hue = Hue;
    }
}
