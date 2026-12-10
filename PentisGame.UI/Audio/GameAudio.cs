using System.IO;
using System.Windows.Media;

namespace PentisGame.UI.Audio;

/// <summary>
/// Muzică (MediaPlayer, buclă + volum) și SFX din fișiere / procedural.
/// </summary>
internal sealed class GameAudio : IDisposable
{
    /// <summary>Factor global: muzica rămâne sub efecte.</summary>
    private const double MusicMasterScale = 0.55;

    private readonly MediaPlayer _music = new();
    private readonly MciPlayer _blockFall;
    private readonly MciPlayer _newLevel;
    private readonly MciPlayer _gameOver;
    private readonly MciPlayer _lineClear;
    private readonly string _musicPath;
    private bool _musicEnabled = true;
    private bool _sfxEnabled = true;
    private double _musicVolume = 0.45;
    private int _sfxVolumePercent = 100;
    private bool _musicWanted;
    private bool _disposed;
    private bool _musicOpened;

    public GameAudio()
    {
        var effects = ResolveEffectsDirectory();
        _musicPath = Path.Combine(effects, "unity-bgm.m4a");
        _blockFall = new MciPlayer(Path.Combine(effects, "block-fall.mp3"), "pentis_fall");
        _newLevel = new MciPlayer(Path.Combine(effects, "new-level.mp3"), "pentis_level");
        _gameOver = new MciPlayer(Path.Combine(effects, "game-over.mp3"), "pentis_over");

        var lineClearPath = Path.Combine(Path.GetTempPath(), $"pentis-lineclear-{Guid.NewGuid():N}.wav");
        using (var wav = CreateLineClearSfx())
        using (var file = File.Create(lineClearPath))
        {
            wav.CopyTo(file);
        }

        _lineClear = new MciPlayer(lineClearPath, "pentis_line", ownsFile: true);

        _music.MediaEnded += OnMusicEnded;
        _music.MediaFailed += (_, _) => { };

        // Deschide SFX o dată în fundal — primul Space nu mai așteaptă open MCI pe UI.
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                _blockFall.WarmUp();
                _newLevel.WarmUp();
                _gameOver.WarmUp();
                _lineClear.WarmUp();
            }
            catch (InvalidOperationException)
            {
            }
        });
    }

    public void ApplySettings(bool musicEnabled, bool sfxEnabled, int musicVolumePercent, int sfxVolumePercent)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _sfxEnabled = sfxEnabled;
        _sfxVolumePercent = Math.Clamp(sfxVolumePercent, 0, 100);
        _musicVolume = Math.Clamp(musicVolumePercent, 0, 100) / 100.0;

        if (_musicEnabled != musicEnabled)
        {
            _musicEnabled = musicEnabled;
            if (_musicEnabled && _musicWanted)
            {
                StartMusic();
            }
            else if (!_musicEnabled)
            {
                _music.Pause();
                _music.Volume = 0;
            }
        }
        else
        {
            ApplyMusicVolume();
        }
    }

    public void StartMusic()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _musicWanted = true;
        if (!_musicEnabled || !File.Exists(_musicPath))
        {
            return;
        }

        try
        {
            if (!_musicOpened)
            {
                _music.Open(new Uri(_musicPath, UriKind.Absolute));
                _musicOpened = true;
            }

            ApplyMusicVolume();
            _music.Position = TimeSpan.Zero;
            _music.Play();
        }
        catch (InvalidOperationException)
        {
        }
        catch (Exception)
        {
        }
    }

    public void StopMusic()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _musicWanted = false;
        try
        {
            _music.Stop();
        }
        catch (InvalidOperationException)
        {
        }
    }

    public void PlayPieceLock() => PlayFile(_blockFall);

    public void PlayNewLevel() => PlayFile(_newLevel);

    public void PlayLineClear() => PlayFile(_lineClear);

    public void PlayGameOver() => PlayFile(_gameOver);

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _music.MediaEnded -= OnMusicEnded;
        StopMusic();
        _music.Close();
        _blockFall.Dispose();
        _newLevel.Dispose();
        _gameOver.Dispose();
        _lineClear.Dispose();
        _disposed = true;
    }

    private void ApplyMusicVolume()
    {
        _music.Volume = _musicEnabled ? _musicVolume * MusicMasterScale : 0;
    }

    private void OnMusicEnded(object? sender, EventArgs e)
    {
        if (_disposed || !_musicWanted || !_musicEnabled)
        {
            return;
        }

        try
        {
            _music.Position = TimeSpan.Zero;
            _music.Play();
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void PlayFile(MciPlayer player)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_sfxEnabled)
        {
            return;
        }

        // MCI pe UI thread blochează Space câteva sute de ms–secunde.
        var volume = _sfxVolumePercent;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            if (_disposed || !_sfxEnabled)
            {
                return;
            }

            try
            {
                player.Play(loop: false, volumePercent: volume);
            }
            catch (InvalidOperationException)
            {
            }
        });
    }

    private static string ResolveEffectsDirectory()
    {
        var output = Path.Combine(AppContext.BaseDirectory, "Audio", "Effects");
        if (Directory.Exists(output))
        {
            return output;
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "Audio effects");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            var nested = Path.Combine(dir.FullName, "PentisGame.UI", "Audio", "Effects");
            if (Directory.Exists(nested))
            {
                return nested;
            }

            dir = dir.Parent;
        }

        return output;
    }

    private static Stream CreateLineClearSfx() =>
        WavTone.Build(
        [
            (523.25f, 55, 0.40f),
            (659.25f, 55, 0.42f),
            (783.99f, 70, 0.45f),
            (1046.5f, 110, 0.35f),
        ]);
}
