using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace DAORework.App.Controls;

/// <summary>
/// Plays one strip of masks, a frame at a time, 12 a second (ADR-0057 §5). It holds the strip only while it plays: a
/// clip that ends, or is stopped, leaves the still to be drawn again.
/// </summary>
/// <param name="redraw">Draws the picture again, after each frame and once the still is back.</param>
/// <param name="playing">Told true as it starts to play from the still, and false once the still is back.</param>
public sealed class ClipPlayer(Action redraw, Action<bool> playing)
{
    public static readonly TimeSpan FrameTime = TimeSpan.FromSeconds(1 / 12d);

    private DispatcherTimer? _timer;
    private Size _size;
    private int _index;
    private int _count;
    private Action? _ended;

    /// <summary>Gets the strip playing now, or null while the still is shown.</summary>
    public Bitmap? Strip { get; private set; }

    /// <summary>Gets a value indicating whether it is turning frames.</summary>
    public bool IsPlaying => _timer is { IsEnabled: true };

    /// <summary>Gets the part of <see cref="Strip"/> that is the frame to draw.</summary>
    public Rect Frame => new(new Point(_index * _size.Width, 0), _size);

    /// <summary>Plays <paramref name="strip"/>, in place of whatever was playing.</summary>
    /// <param name="strip">The frames side by side, each as large as the still.</param>
    /// <param name="frame">The still's size, which is one frame's.</param>
    /// <param name="ended">What happens after the last frame, or null to play it again and again.</param>
    public void Play(Bitmap strip, Size frame, Action? ended)
    {
        Stop();
        (Strip, _size, _index, _ended) = (strip, frame, 0, ended);
        _count = (int)Math.Round(strip.Size.Width / frame.Width);
        _timer ??= new DispatcherTimer(FrameTime, DispatcherPriority.Render, (_, _) => Step());
        _timer.Start();
        playing(true);
        redraw();
    }

    /// <summary>Shows the next frame, as each tick does.</summary>
    public void Step()
    {
        if (Strip is null)
        {
            return;
        }

        _index++;
        if (_index < _count)
        {
            redraw();
        }
        else if (_ended is { } ended)
        {
            Stop();
            ended();
        }
        else
        {
            _index = 0;
            redraw();
        }
    }

    /// <summary>Goes back to the still.</summary>
    public void Stop()
    {
        if (Strip is not { } strip)
        {
            return;
        }

        _timer?.Stop();
        Strip = null;
        playing(false);
        redraw();
        strip.Dispose(); // Now, not when .NET next collects: a 2x loop is 7 MB. A frame still being drawn holds its own reference.
    }
}
