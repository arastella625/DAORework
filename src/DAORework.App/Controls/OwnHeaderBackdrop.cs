using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using DAORework.App.Themes;
using DAORework.Core.Headers;

namespace DAORework.App.Controls;

/// <summary>
/// The player's own picture behind the header, in place of the look's backdrop (ADR-0065). It keeps ADR-0058's rules: it
/// moves only where <see cref="Motion"/> is on, and eases to a stop while a clip plays, back on its first frame. With
/// motion off it is the still. A look that keeps its header plain has no <see cref="Look"/>, and nothing is drawn.
/// </summary>
public sealed class OwnHeaderBackdrop : Control
{
    public static readonly StyledProperty<HeaderPicture?> PictureProperty = AvaloniaProperty.Register<OwnHeaderBackdrop, HeaderPicture?>(nameof(Picture));

    public static readonly StyledProperty<HeaderLook?> LookProperty = AvaloniaProperty.Register<OwnHeaderBackdrop, HeaderLook?>(nameof(Look));

    /// <summary>Defines whether it is drawn in the look's colours, not its own.</summary>
    public static readonly StyledProperty<bool> InLookColoursProperty = AvaloniaProperty.Register<OwnHeaderBackdrop, bool>(nameof(InLookColours));

    /// <summary>Defines how far right the header's words go, a status line's included: it is faded up to there.</summary>
    public static readonly StyledProperty<double> WordsEndProperty = AvaloniaProperty.Register<OwnHeaderBackdrop, double>(nameof(WordsEnd));

    /// <summary>Defines whether a status line shows an error, whose red needs a fainter picture.</summary>
    public static readonly StyledProperty<bool> IsUnderErrorProperty = AvaloniaProperty.Register<OwnHeaderBackdrop, bool>(nameof(IsUnderError));

    private const double FadeWidth = 90; // From behind the words to as painted.

    private static readonly TimeSpan _longestStep = TimeSpan.FromMilliseconds(250); // After a stall it goes on from where it was.

    private static readonly TimeSpan _shortestTick = TimeSpan.FromMilliseconds(16); // About one screen refresh; shorter frames are passed over.

    private readonly OwnHeaderPlayer _player = new();
    private OwnHeaderBitmaps? _bitmaps;
    private DispatcherTimer? _timer;
    private long _lastTick;
    private bool _isShown;
    private (double Words, double Error) _strength = (1, 1);

    static OwnHeaderBackdrop()
    {
        AffectsRender<OwnHeaderBackdrop>(WordsEndProperty, IsUnderErrorProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<OwnHeaderBackdrop>(false);
        ClipToBoundsProperty.OverrideDefaultValue<OwnHeaderBackdrop>(true);
    }

    public OwnHeaderBackdrop()
    {
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None); // Its pixels stay square.
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased); // No line where a repeat meets the next.
    }

    public HeaderPicture? Picture
    {
        get => GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    public HeaderLook? Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    public bool InLookColours
    {
        get => GetValue(InLookColoursProperty);
        set => SetValue(InLookColoursProperty, value);
    }

    public double WordsEnd
    {
        get => GetValue(WordsEndProperty);
        set => SetValue(WordsEndProperty, value);
    }

    public bool IsUnderError
    {
        get => GetValue(IsUnderErrorProperty);
        set => SetValue(IsUnderErrorProperty, value);
    }

    /// <summary>Gets the frame shown; 0 is the still's.</summary>
    public int Frame => _player.Frame;

    /// <summary>Gets how long the layers have drifted, in seconds at full pace; 0 is the still.</summary>
    public double Drifted => _player.Drifted;

    /// <summary>Gets a value indicating whether it is moving, or about to.</summary>
    public bool IsMoving => _timer is { IsEnabled: true };

    /// <summary>Gets how strongly it is drawn behind the words, 0 to 1.</summary>
    public double Strength => IsUnderError ? _strength.Error : _strength.Words;

    // Drawn larger by whole numbers only (ADR-0065 §2).
    private int Zoom => Picture is { } picture ? Math.Max(1, HeaderScene.BandHeight / picture.Height) : 1;

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Picture is not { } picture || _bitmaps is not { } bitmaps)
        {
            return;
        }

        using (Strength < 1 ? context.PushOpacityMask(Fade(), new Rect(Bounds.Size)) : default(DrawingContext.PushedState?))
        {
            foreach (var layer in picture.Layers)
            {
                if (layer.Frames[Frame] is { } drawn)
                {
                    Draw(context, picture, layer.Place, bitmaps.Of(drawn));
                }
            }
        }
    }

    /// <summary>Moves it on by <paramref name="elapsed"/>, as each tick does by the time since the last.</summary>
    public void Step(TimeSpan elapsed)
    {
        if (Picture is not { } picture)
        {
            return;
        }

        var before = Showing(picture);
        if (!_player.Step(picture, elapsed, holds: Motion.GetClipsPlaying(this) > 0))
        {
            _timer?.Stop(); // It holds until the clip ends.
        }

        if (Showing(picture) != before)
        {
            InvalidateVisual();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _isShown = true;
        Dress();
        Move();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isShown = false;
        Dress();
        Move();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == PictureProperty || change.Property == LookProperty || change.Property == InLookColoursProperty)
        {
            if (change.Property == PictureProperty)
            {
                _player.Rest(); // Another picture starts at its own first frame.
            }

            Dress();
            Move();
        }
        else if (change.Property == Motion.IsOnProperty || change.Property == Motion.ClipsPlayingProperty)
        {
            Move();
        }
    }

    // Only the shown picture's bitmaps are kept, and only while the header is on screen.
    private void Dress()
    {
        var old = _bitmaps;
        _bitmaps = null;
        if (_isShown && Look is { } look && Picture is { } picture)
        {
            var tint = new HeaderTint(InLookColours ? ThemeResources.ColorOf(look.Colors, "Heading") : null);
            _strength = HeaderReadability.Measure(new OwnHeaderBrightness(picture, tint).Over, look.Colors);
            _bitmaps = new OwnHeaderBitmaps(picture, tint);
        }

        InvalidateVisual();
        old?.Clear();
    }

    private void Move()
    {
        if (_bitmaps is not null && Motion.GetIsOn(this) && Picture is { } picture && OwnHeaderPlayer.Moves(picture))
        {
            _timer ??= new DispatcherTimer(HeaderBackdrop.FrameTime, DispatcherPriority.Render, (_, _) => Tick());
            if (!_timer.IsEnabled)
            {
                _lastTick = Stopwatch.GetTimestamp();
                _timer.Start();
            }

            return;
        }

        _timer?.Stop();
        _player.Rest();
        InvalidateVisual();
    }

    // By the clock, not by counting ticks, so a frame of 70 ms takes 70 ms.
    private void Tick()
    {
        var now = Stopwatch.GetTimestamp();
        var elapsed = Stopwatch.GetElapsedTime(_lastTick, now);
        _lastTick = now;
        Step(elapsed < _longestStep ? elapsed : _longestStep);
        if (_timer is { IsEnabled: true } timer && Picture is { } picture)
        {
            timer.Interval = TimeSpan.FromTicks(Math.Clamp(_player.Left(picture).Ticks, _shortestTick.Ticks, HeaderBackdrop.FrameTime.Ticks));
        }
    }

    // What a step can change: the frame, and how many of its own pixels each speed has gone.
    private (int Frame, int Far, int Near, int Air) Showing(HeaderPicture picture)
    {
        int Gone(HeaderLayerPlace place) => picture.Layers.Any(layer => layer.Place == place) ? Slid(place) : 0;
        return (Frame, Gone(HeaderLayerPlace.Far), Gone(HeaderLayerPlace.Near), Gone(HeaderLayerPlace.Air));
    }

    private int Slid(HeaderLayerPlace place) => (int)(Drifted * OwnHeaderPlayer.SpeedOf(place) / Zoom);

    private void Draw(DrawingContext context, HeaderPicture picture, HeaderLayerPlace place, Bitmap bitmap)
    {
        var size = new Size(picture.Width * Zoom, picture.Height * Zoom);
        var (left, top) = (Math.Floor((Bounds.Width - size.Width) / 2), Bounds.Height - size.Height);
        if (place == HeaderLayerPlace.Middle)
        {
            context.DrawImage(bitmap, new Rect(new Point(left, top), size));
            return;
        }

        left -= (Slid(place) % picture.Width) * Zoom;
        for (left -= Math.Ceiling(left / size.Width) * size.Width; left < Bounds.Width; left += size.Width)
        {
            context.DrawImage(bitmap, new Rect(new Point(left, top), size));
        }
    }

    private LinearGradientBrush Fade() => new()
    {
        StartPoint = new RelativePoint(WordsEnd, 0, RelativeUnit.Absolute),
        EndPoint = new RelativePoint(WordsEnd + FadeWidth, 0, RelativeUnit.Absolute),
        GradientStops = [new(Color.FromArgb((byte)(Strength * 255), 0, 0, 0), 0), new(Colors.Black, 1)],
    };
}
