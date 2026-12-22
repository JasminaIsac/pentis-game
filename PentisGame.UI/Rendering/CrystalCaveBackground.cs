using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using PentisGame.Core;

namespace PentisGame.UI.Rendering;

/// <summary>
/// Fundal peșteră cu cristale: imagine pe nivel, crossfade, praf și evenimente laterale.
/// </summary>
internal sealed class CrystalCaveBackground : IGameBackground
{
    public const int EventIntervalMs = 7000;
    public const int CrystalSparkleMs = 1000;
    public const int FireflyShowMs = 1800;
    public const int CrystalHueShiftMs = 1400;

    private static readonly Color[] LevelAccents =
    [
        Color.FromArgb(140, 240, 255),
        Color.FromArgb(110, 245, 220),
        Color.FromArgb(170, 255, 150),
        Color.FromArgb(255, 235, 130),
        Color.FromArgb(255, 215, 100),
        Color.FromArgb(255, 185, 90),
        Color.FromArgb(255, 150, 125),
        Color.FromArgb(255, 160, 235),
        Color.FromArgb(210, 180, 255),
        Color.FromArgb(170, 210, 255),
    ];

    /// <summary>Poziții normalizate ale cristalelor de pe laterale (stânga / dreapta).</summary>
    private static readonly PointF[] CrystalSlots =
    [
        new(0.055f, 0.20f),
        new(0.078f, 0.39f),
        new(0.048f, 0.58f),
        new(0.070f, 0.80f),
        new(0.105f, 0.92f),
        new(0.945f, 0.18f),
        new(0.912f, 0.37f),
        new(0.952f, 0.56f),
        new(0.905f, 0.78f),
        new(0.888f, 0.91f),
    ];

    private readonly Image?[] _images = new Image?[GameConstants.StartLevelMax + 1];
    private readonly DustMote[] _dust;
    private readonly Firefly[] _fireflies = new Firefly[6];
    private readonly int[] _sparkleSlots = new int[3];
    private readonly Random _random = new(42);
    private readonly SolidBrush _overlayBrush = new(Color.FromArgb(62, 0, 0, 0));
    private double _eventWaitMs = 2500;
    private double _eventRemainingMs;
    private double _eventDurationMs = CrystalSparkleMs;
    private AmbientEvent _activeEvent = AmbientEvent.None;
    private AmbientEvent _nextEvent = AmbientEvent.CrystalSparkle;
    private bool _disposed;

    public CrystalCaveBackground()
    {
        LoadImages();
        _dust = new DustMote[48];
        for (var i = 0; i < _dust.Length; i++)
        {
            _dust[i] = SpawnDust(fullHeight: true);
        }
    }

    public bool HasImages => _images[1] is not null;

    /// <summary>Avansul animației. Când <paramref name="animate"/> e false, totul îngheață.</summary>
    public void Update(double elapsedMs, bool animate, int level)
    {
        _ = level;
        Update(elapsedMs, animate);
    }

    private void Update(double elapsedMs, bool animate)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!animate || elapsedMs <= 0)
        {
            return;
        }

        UpdateDust(elapsedMs);

        if (_activeEvent != AmbientEvent.None)
        {
            _eventRemainingMs -= elapsedMs;
            if (_activeEvent == AmbientEvent.Fireflies)
            {
                UpdateFireflies(elapsedMs);
            }

            if (_eventRemainingMs <= 0)
            {
                _eventRemainingMs = 0;
                _activeEvent = AmbientEvent.None;
            }

            return;
        }

        _eventWaitMs -= elapsedMs;
        if (_eventWaitMs <= 0)
        {
            BeginNextEvent();
        }
    }

    /// <summary>
    /// Desenează fundalul pe tot clientul. <paramref name="fade"/> 0 = from, 1 = to.
    /// </summary>
    public void Draw(Graphics g, Rectangle client, int fromLevel, int toLevel, float fade)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (client.Width <= 0 || client.Height <= 0)
        {
            return;
        }

        fromLevel = ClampLevel(fromLevel);
        toLevel = ClampLevel(toLevel);
        fade = Math.Clamp(fade, 0f, 1f);

        var from = _images[fromLevel];
        var to = _images[toLevel];
        if (from is null && to is null)
        {
            return;
        }

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        if (from is not null)
        {
            DrawCover(g, from, client, 1f);
        }

        if (to is not null && toLevel != fromLevel && fade > 0.001f)
        {
            DrawCover(g, to, client, fade);
        }
        else if (from is null && to is not null)
        {
            DrawCover(g, to, client, 1f);
        }

        var accent = LevelAccents[toLevel - 1];
        DrawDust(g, client, accent);
        DrawAmbientEvent(g, client, accent, toLevel);

        g.FillRectangle(_overlayBrush, client);
        DrawVignette(g, client);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        foreach (var image in _images)
        {
            image?.Dispose();
        }

        _overlayBrush.Dispose();
        _disposed = true;
    }

    private void BeginNextEvent()
    {
        _activeEvent = _nextEvent;
        _eventDurationMs = _activeEvent switch
        {
            AmbientEvent.Fireflies => FireflyShowMs,
            AmbientEvent.CrystalHueShift => CrystalHueShiftMs,
            _ => CrystalSparkleMs,
        };
        _eventRemainingMs = _eventDurationMs;
        _eventWaitMs = EventIntervalMs;
        _nextEvent = _activeEvent switch
        {
            AmbientEvent.CrystalSparkle => AmbientEvent.Fireflies,
            AmbientEvent.Fireflies => AmbientEvent.CrystalHueShift,
            _ => AmbientEvent.CrystalSparkle,
        };

        if (_activeEvent == AmbientEvent.CrystalSparkle)
        {
            PickSparkleSlots();
        }
        else if (_activeEvent == AmbientEvent.Fireflies)
        {
            SpawnFireflies();
        }
    }

    private void PickSparkleSlots()
    {
        var used = new HashSet<int>();
        for (var i = 0; i < _sparkleSlots.Length; i++)
        {
            int slot;
            do
            {
                slot = _random.Next(CrystalSlots.Length);
            }
            while (!used.Add(slot));

            _sparkleSlots[i] = slot;
        }
    }

    private void SpawnFireflies()
    {
        for (var i = 0; i < _fireflies.Length; i++)
        {
            var left = i < _fireflies.Length / 2;
            _fireflies[i] = new Firefly(
                X: left
                    ? 0.03f + (float)_random.NextDouble() * 0.12f
                    : 0.85f + (float)_random.NextDouble() * 0.12f,
                Y: 0.12f + (float)_random.NextDouble() * 0.76f,
                Vx: ((float)_random.NextDouble() - 0.5f) * 0.035f,
                Vy: ((float)_random.NextDouble() - 0.5f) * 0.04f,
                Phase: (float)_random.NextDouble() * MathF.Tau,
                BlinkSpeed: 2.2f + (float)_random.NextDouble() * 1.6f);
        }
    }

    private void UpdateDust(double elapsedMs)
    {
        for (var i = 0; i < _dust.Length; i++)
        {
            var mote = _dust[i];
            mote.Y -= mote.Speed * (float)(elapsedMs / 1000.0);
            mote.X += mote.Drift * (float)(elapsedMs / 1000.0);
            if (mote.Y < -0.04f || mote.X < -0.05f || mote.X > 1.05f)
            {
                _dust[i] = SpawnDust(fullHeight: false);
            }
            else
            {
                _dust[i] = mote;
            }
        }
    }

    private void UpdateFireflies(double elapsedMs)
    {
        var dt = (float)(elapsedMs / 1000.0);
        for (var i = 0; i < _fireflies.Length; i++)
        {
            var fly = _fireflies[i];
            fly.X += fly.Vx * dt;
            fly.Y += fly.Vy * dt;
            fly.Phase += fly.BlinkSpeed * dt;

            var left = i < _fireflies.Length / 2;
            fly.X = left
                ? Math.Clamp(fly.X, 0.02f, 0.16f)
                : Math.Clamp(fly.X, 0.84f, 0.98f);
            fly.Y = Math.Clamp(fly.Y, 0.08f, 0.92f);
            _fireflies[i] = fly;
        }
    }

    private void LoadImages()
    {
        var dir = ResolveBackgroundDirectory();
        for (var level = GameConstants.StartLevelMin; level <= GameConstants.StartLevelMax; level++)
        {
            var path = Path.Combine(dir, $"level-{level:00}.png");
            if (!File.Exists(path))
            {
                continue;
            }

            try
            {
                using var stream = File.OpenRead(path);
                using var temp = Image.FromStream(stream);
                _images[level] = new Bitmap(temp);
            }
            catch (IOException)
            {
            }
            catch (ArgumentException)
            {
            }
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

            var local = Path.Combine(dir.FullName, "Assets", "Backgrounds");
            if (Directory.Exists(local))
            {
                return local;
            }

            dir = dir.Parent;
        }

        return output;
    }

    private static void DrawCover(Graphics g, Image image, Rectangle client, float alpha)
    {
        var scale = Math.Max(
            client.Width / (float)image.Width,
            client.Height / (float)image.Height);
        var dw = image.Width * scale;
        var dh = image.Height * scale;
        var dx = client.X + (client.Width - dw) / 2f;
        var dy = client.Y + (client.Height - dh) / 2f;
        var dest = new RectangleF(dx, dy, dw, dh);

        if (alpha >= 0.999f)
        {
            g.DrawImage(image, dest);
            return;
        }

        var matrix = new ColorMatrix { Matrix33 = alpha };
        using var attrs = new ImageAttributes();
        attrs.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
        g.DrawImage(
            image,
            Rectangle.Round(dest),
            0,
            0,
            image.Width,
            image.Height,
            GraphicsUnit.Pixel,
            attrs);
    }

    private void DrawDust(Graphics g, Rectangle client, Color accent)
    {
        foreach (var mote in _dust)
        {
            var x = client.X + mote.X * client.Width;
            var y = client.Y + mote.Y * client.Height;
            using var brush = new SolidBrush(Color.FromArgb(mote.Alpha, accent.R, accent.G, accent.B));
            g.FillEllipse(brush, x, y, mote.Size, mote.Size);
        }
    }

    private void DrawAmbientEvent(Graphics g, Rectangle client, Color accent, int toLevel)
    {
        if (_activeEvent == AmbientEvent.None || _eventDurationMs <= 0)
        {
            return;
        }

        var t = 1.0 - (_eventRemainingMs / _eventDurationMs);
        var envelope = t < 0.28
            ? t / 0.28
            : t > 0.72
                ? (1.0 - t) / 0.28
                : 1.0;
        envelope = Math.Clamp(envelope, 0, 1);

        if (_activeEvent == AmbientEvent.CrystalSparkle)
        {
            DrawCrystalSparkles(g, client, accent, (float)envelope);
        }
        else if (_activeEvent == AmbientEvent.Fireflies)
        {
            DrawFireflies(g, client, (float)envelope);
        }
        else if (_activeEvent == AmbientEvent.CrystalHueShift)
        {
            DrawCrystalHueShift(g, client, accent, toLevel, (float)envelope);
        }
    }

    private void DrawCrystalSparkles(Graphics g, Rectangle client, Color accent, float envelope)
    {
        foreach (var slot in _sparkleSlots)
        {
            var p = CrystalSlots[slot];
            var x = client.X + p.X * client.Width;
            var y = client.Y + p.Y * client.Height;
            var glow = 18f + 10f * envelope;
            using var halo = new SolidBrush(Color.FromArgb((int)(70 * envelope), accent.R, accent.G, accent.B));
            g.FillEllipse(halo, x - glow / 2f, y - glow / 2f, glow, glow);
            using var core = new SolidBrush(Color.FromArgb((int)(150 * envelope), 255, 255, 255));
            g.FillEllipse(core, x - 2.2f, y - 2.2f, 4.4f, 4.4f);
        }
    }

    private void DrawCrystalHueShift(Graphics g, Rectangle client, Color accent, int toLevel, float envelope)
    {
        var other = LevelAccents[toLevel % LevelAccents.Length];
        var tint = Color.FromArgb(
            (int)(accent.R + (other.R - accent.R) * envelope),
            (int)(accent.G + (other.G - accent.G) * envelope),
            (int)(accent.B + (other.B - accent.B) * envelope));

        foreach (var p in CrystalSlots)
        {
            var x = client.X + p.X * client.Width;
            var y = client.Y + p.Y * client.Height;
            var glowW = 22f + 16f * envelope;
            var glowH = 36f + 22f * envelope;
            using var halo = new SolidBrush(Color.FromArgb((int)(95 * envelope), tint.R, tint.G, tint.B));
            g.FillEllipse(halo, x - glowW / 2f, y - glowH / 2f, glowW, glowH);
            using var core = new SolidBrush(Color.FromArgb((int)(120 * envelope), tint.R, tint.G, tint.B));
            g.FillEllipse(core, x - 5f, y - 9f, 10f, 18f);
        }
    }

    private void DrawFireflies(Graphics g, Rectangle client, float envelope)
    {
        foreach (var fly in _fireflies)
        {
            var blink = 0.35f + 0.65f * (0.5f + 0.5f * MathF.Sin(fly.Phase));
            var alpha = (int)(200 * envelope * blink);
            if (alpha < 8)
            {
                continue;
            }

            var x = client.X + fly.X * client.Width;
            var y = client.Y + fly.Y * client.Height;
            using var glow = new SolidBrush(Color.FromArgb(alpha / 3, 210, 255, 120));
            g.FillEllipse(glow, x - 6f, y - 6f, 12f, 12f);
            using var body = new SolidBrush(Color.FromArgb(alpha, 230, 255, 150));
            g.FillEllipse(body, x - 2f, y - 2f, 4f, 4f);
        }
    }

    private static void DrawVignette(Graphics g, Rectangle client)
    {
        using var path = new GraphicsPath();
        path.AddRectangle(client);
        using var brush = new PathGradientBrush(path)
        {
            CenterColor = Color.FromArgb(0, 0, 0, 0),
            SurroundColors = [Color.FromArgb(88, 0, 0, 0)],
        };
        g.FillRectangle(brush, client);
    }

    private DustMote SpawnDust(bool fullHeight)
    {
        return new DustMote(
            X: (float)_random.NextDouble(),
            Y: fullHeight ? (float)_random.NextDouble() : 1.02f,
            Speed: 0.012f + (float)_random.NextDouble() * 0.028f,
            Drift: ((float)_random.NextDouble() - 0.5f) * 0.02f,
            Size: 1.4f + (float)_random.NextDouble() * 2.2f,
            Alpha: 50 + _random.Next(0, 90));
    }

    private static int ClampLevel(int level) =>
        Math.Clamp(level, GameConstants.StartLevelMin, GameConstants.StartLevelMax);

    private enum AmbientEvent
    {
        None,
        CrystalSparkle,
        Fireflies,
        CrystalHueShift,
    }

    private struct DustMote(float X, float Y, float Speed, float Drift, float Size, int Alpha)
    {
        public float X = X;
        public float Y = Y;
        public float Speed = Speed;
        public float Drift = Drift;
        public float Size = Size;
        public int Alpha = Alpha;
    }

    private struct Firefly(float X, float Y, float Vx, float Vy, float Phase, float BlinkSpeed)
    {
        public float X = X;
        public float Y = Y;
        public float Vx = Vx;
        public float Vy = Vy;
        public float Phase = Phase;
        public float BlinkSpeed = BlinkSpeed;
    }
}
