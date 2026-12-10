using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PentisGame.UI.Audio;

/// <summary>
/// Redare MCI pentru fișiere audio (mp3/m4a/wav). Deschide o dată, reia fără reopen
/// (open/close pe UI thread la fiecare Space bloca aplicația).
/// </summary>
internal sealed class MciPlayer : IDisposable
{
    private static readonly object MciGate = new();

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

    /// <summary>Deschide fișierul o dată (ideal la pornire, în afara UI).</summary>
    public void WarmUp()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        lock (MciGate)
        {
            EnsureOpen_NoLock();
        }
    }

    public void Play(bool loop, int volumePercent = 100)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!File.Exists(_path))
        {
            return;
        }

        lock (MciGate)
        {
            if (!EnsureOpen_NoLock())
            {
                return;
            }

            Send($"stop {_alias}");
            // "seek to start" pe mp3/mpegvideo poate bloca lung — preferăm play from 0.
            Send($"play {_alias} from 0" + (loop ? " repeat" : string.Empty));
            var vol = Math.Clamp(volumePercent, 0, 100) * 10; // MCI: 0–1000
            Send($"setaudio {_alias} volume to {vol}");
        }
    }

    public void Stop()
    {
        if (_disposed)
        {
            return;
        }

        lock (MciGate)
        {
            if (!_open)
            {
                return;
            }

            Send($"stop {_alias}");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (MciGate)
        {
            Close_NoLock();
        }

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

    private bool EnsureOpen_NoLock()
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

    private void Close_NoLock()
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
