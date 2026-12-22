using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PentisGame.UI.Audio;

/// <summary>
/// Redare MCI pentru fișiere audio (mp3/m4a/wav), cu alias unic și volum 0–100.
/// Dispozitivul rămâne deschis între redări; MCI trebuie apelat pe thread-ul UI.
/// </summary>
internal sealed class MciPlayer : IDisposable
{
    private readonly string _alias;
    private readonly string _path;
    private readonly bool _ownsFile;
    private bool _open;
    private bool _disposed;

    public MciPlayer(string path, string alias, bool ownsFile = false)
    {
        _path = path;
        _alias = alias;
        _ownsFile = ownsFile;
    }

    /// <summary>Deschide fișierul o dată, ca primul SFX să nu aștepte load-ul.</summary>
    public void WarmUp()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        EnsureOpen();
    }

    public void Play(bool loop, int volumePercent = 100)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!EnsureOpen())
        {
            return;
        }

        Send($"stop {_alias}");
        var vol = Math.Clamp(volumePercent, 0, 100) * 10; // MCI: 0–1000
        Send($"setaudio {_alias} volume to {vol}");
        if (Send($"seek {_alias} to start") != 0)
        {
            // Unele drivere mpeg refuză seek; play from 0 rămâne fallback.
            Send(loop ? $"play {_alias} from 0 repeat" : $"play {_alias} from 0");
        }
        else
        {
            Send(loop ? $"play {_alias} repeat" : $"play {_alias}");
        }
    }

    public void Stop()
    {
        if (_disposed || !_open)
        {
            return;
        }

        Send($"stop {_alias}");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Close();
        if (_ownsFile)
        {
            try
            {
                if (File.Exists(_path))
                {
                    File.Delete(_path);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        _disposed = true;
    }

    private bool EnsureOpen()
    {
        if (_open)
        {
            return true;
        }

        if (!File.Exists(_path))
        {
            return false;
        }

        var quoted = _path.Replace("\"", "");
        if (Send($"open \"{quoted}\" type mpegvideo alias {_alias}") != 0)
        {
            if (Send($"open \"{quoted}\" alias {_alias}") != 0)
            {
                return false;
            }
        }

        _open = true;
        return true;
    }

    private void Close()
    {
        if (!_open)
        {
            return;
        }

        Send($"stop {_alias}");
        Send($"close {_alias}");
        _open = false;
    }

    private static int Send(string command)
    {
        var buffer = new StringBuilder(256);
        return mciSendString(command, buffer, buffer.Capacity, IntPtr.Zero);
    }

    [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "mciSendStringW")]
    private static extern int mciSendString(
        string lpszCommand,
        StringBuilder? lpszReturnString,
        int cchReturn,
        IntPtr hwndCallback);
}
