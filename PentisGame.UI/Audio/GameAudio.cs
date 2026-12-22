using System.IO;
using System.Windows.Media;
using PentisGame.Data.Models;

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
    private readonly string _effectsDirectory;
    private string _musicPath;
    private string _musicTrack = MusicTracks.Unity;
    private bool _musicEnabled = true;
    private bool _sfxEnabled = true;
    private double _musicVolume = 0.45;
    private int _sfxVolumePercent = 100;
    private bool _musicWanted;
    private bool _sessionMuted;
    private bool _disposed;
    private bool _musicOpened;

    public GameAudio()
    {
        var effects = ResolveEffectsDirectory();
        _effectsDirectory = effects;
        _musicPath = Path.Combine(effects, MusicTracks.FileName(_musicTrack));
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
        _music.MediaOpened += OnMusicOpened;
        _music.MediaFailed += (_, _) => { };

        // MCI e legat de thread-ul care deschide; UI-ul are message pump, ThreadPool nu.
        WarmUpSfx();
    }

    private void WarmUpSfx()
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
    }

    /// <summary>True când M a stins tot audio-ul pentru sesiunea curentă.</summary>
    public bool IsSessionMuted => _sessionMuted;

    public void ApplySettings(
        bool musicEnabled,
        bool sfxEnabled,
        int musicVolumePercent,
        int sfxVolumePercent,
        string? musicTrack = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _sfxEnabled = sfxEnabled;
        _sfxVolumePercent = Math.Clamp(sfxVolumePercent, 0, 100);
        _musicVolume = Math.Clamp(musicVolumePercent, 0, 100) / 100.0;

        var nextTrack = MusicTracks.Normalize(musicTrack ?? _musicTrack);
        var trackChanged = !string.Equals(_musicTrack, nextTrack, StringComparison.Ordinal);
        if (trackChanged)
        {
            SwitchMusicTrack(nextTrack);
        }

        if (_musicEnabled != musicEnabled)
        {
            _musicEnabled = musicEnabled;
            SyncMusicPlayback();
        }
        else if (!trackChanged)
        {
            ApplyMusicVolume();
        }
        else
        {
            SyncMusicPlayback();
        }
    }

    private void SwitchMusicTrack(string track)
    {
        _musicTrack = track;
        _musicPath = Path.Combine(_effectsDirectory, MusicTracks.FileName(track));
        try
        {
            _music.Stop();
            _music.Close();
        }
        catch (InvalidOperationException)
        {
        }
        catch (Exception)
        {
        }

        _musicOpened = false;
    }

    /// <summary>
    /// Comută mute global (muzică + SFX). La unmute revine la setările de dinainte.
    /// </summary>
    public void ToggleSessionMute()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _sessionMuted = !_sessionMuted;
        SyncMusicPlayback();
    }

    public void StartMusic()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _musicWanted = true;
        if (!MusicEffectivelyEnabled || !File.Exists(_musicPath))
        {
            ApplyMusicVolume();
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
        _music.MediaOpened -= OnMusicOpened;
        StopMusic();
        _music.Close();
        _blockFall.Dispose();
        _newLevel.Dispose();
        _gameOver.Dispose();
        _lineClear.Dispose();
        _disposed = true;
    }

    private bool MusicEffectivelyEnabled => _musicEnabled && !_sessionMuted;

    private bool SfxEffectivelyEnabled => _sfxEnabled && !_sessionMuted;

    private void SyncMusicPlayback()
    {
        if (!_musicWanted)
        {
            ApplyMusicVolume();
            return;
        }

        if (MusicEffectivelyEnabled)
        {
            try
            {
                if (!_musicOpened && File.Exists(_musicPath))
                {
                    _music.Open(new Uri(_musicPath, UriKind.Absolute));
                    _musicOpened = true;
                }

                ApplyMusicVolume();
                _music.Play();
            }
            catch (InvalidOperationException)
            {
            }
            catch (Exception)
            {
            }
        }
        else
        {
            try
            {
                _music.Pause();
            }
            catch (InvalidOperationException)
            {
            }

            _music.Volume = 0;
        }
    }

    private void ApplyMusicVolume()
    {
        _music.Volume = MusicEffectivelyEnabled ? _musicVolume * MusicMasterScale : 0;
    }

    private void OnMusicOpened(object? sender, EventArgs e)
    {
        if (_disposed || !_musicWanted || !MusicEffectivelyEnabled)
        {
            return;
        }

        try
        {
            ApplyMusicVolume();
            _music.Position = TimeSpan.Zero;
            _music.Play();
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void OnMusicEnded(object? sender, EventArgs e)
    {
        if (_disposed || !_musicWanted || !MusicEffectivelyEnabled)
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
        if (!SfxEffectivelyEnabled)
        {
            return;
        }

        try
        {
            player.Play(loop: false, volumePercent: _sfxVolumePercent);
        }
        catch (InvalidOperationException)
        {
        }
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
