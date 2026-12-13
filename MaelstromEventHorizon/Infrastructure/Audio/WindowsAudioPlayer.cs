using System.Windows.Threading;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace MaelstromEventHorizon.Infrastructure.Audio;

internal sealed class WindowsAudioPlayer : IDisposable
{
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private MediaPlayer? player;
    private MediaSource? source;
    private string? path;
    private long playbackVersion;
    private double volume;
    private bool loop;

    public event Action? Ended;
    public event Action<Exception>? Failed;

    public double Volume
    {
        set
        {
            volume = value;
            if (player is not null)
            {
                player.Volume = value;
            }
        }
    }

    public bool Loop
    {
        set
        {
            loop = value;
            if (player is not null)
            {
                player.IsLoopingEnabled = value;
            }
        }
    }

    public void Open(string filePath)
    {
        if (string.Equals(path, filePath, StringComparison.OrdinalIgnoreCase))
        {
            Stop();
            return;
        }

        MediaPlayer media = player ??= CreatePlayer();
        MediaSource next = MediaSource.CreateFromUri(new Uri(filePath, UriKind.Absolute));
        Interlocked.Increment(ref playbackVersion);
        try
        {
            media.Source = next;
        }
        catch
        {
            next.Dispose();
            throw;
        }

        source?.Dispose();
        source = next;
        path = filePath;
    }

    public void Play()
    {
        if (source is not null)
        {
            player!.Play();
        }
    }

    public void Pause()
    {
        if (source is not null)
        {
            player!.Pause();
        }
    }

    public void Stop()
    {
        Interlocked.Increment(ref playbackVersion);
        if (source is not null)
        {
            player!.Pause();
            player.PlaybackSession.Position = TimeSpan.Zero;
        }
    }

    public void Close()
    {
        Interlocked.Increment(ref playbackVersion);
        if (source is not null)
        {
            player!.Source = null;
            source.Dispose();
            source = null;
            path = null;
        }
    }

    public void Dispose()
    {
        Interlocked.Increment(ref playbackVersion);
        player?.Dispose();
        source?.Dispose();
        player = null;
        source = null;
        path = null;
    }

    private MediaPlayer CreatePlayer()
    {
        MediaPlayer media = new();
        media.CommandManager.IsEnabled = false;
        media.Volume = volume;
        media.IsLoopingEnabled = loop;
        media.MediaEnded += (_, _) => DispatchPlaybackEvent(() => Ended?.Invoke());
        media.MediaFailed += (_, args) =>
        {
            var error = args.ExtendedErrorCode ?? new InvalidOperationException(args.ErrorMessage);
            DispatchPlaybackEvent(() => Failed?.Invoke(error));
        };
        return media;
    }

    private void DispatchPlaybackEvent(Action action)
    {
        // Playback callbacks arrive on a media thread. Applying them on the game
        // dispatcher keeps an earlier clip from releasing its replacement voice.
        long version = Volatile.Read(ref playbackVersion);
        _ = dispatcher.BeginInvoke(() =>
        {
            if (source is not null && version == Volatile.Read(ref playbackVersion))
            {
                action();
            }
        });
    }
}
