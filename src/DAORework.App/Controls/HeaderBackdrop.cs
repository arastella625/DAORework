using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using DAORework.App.Themes;

namespace DAORework.App.Controls;

/// <summary>
/// The look's world behind the header (ADR-0058): three tiles along the bottom, sliding slowly where
/// <see cref="Motion"/> is on. It is the one loop on screen, so it eases to a stop while a clip plays and drifts on
/// after. With motion off it is the still, every layer at its start.
/// </summary>
public sealed class HeaderBackdrop : Control
{
    public static readonly StyledProperty<HeaderScene?> SceneProperty = AvaloniaProperty.Register<HeaderBackdrop, HeaderScene?>(nameof(Scene));

    /// <summary>Defines whether a status line shows an error, which the band makes room for at once so it can be read.</summary>
    public static readonly StyledProperty<bool> IsUnderErrorProperty = AvaloniaProperty.Register<HeaderBackdrop, bool>(nameof(IsUnderError));

    public static readonly TimeSpan FrameTime = TimeSpan.FromMilliseconds(50);

    private const double SecondsToEase = 0.5;

    // Out at the top and in at the bottom, for what rises through the band.
    private static readonly LinearGradientBrush _rising = new()
    {
        StartPoint = RelativePoint.TopLeft,
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = [new(Colors.Transparent, 0), new(Colors.Black, 0.25), new(Colors.Black, 0.7), new(Colors.Transparent, 1)],
    };

    private readonly List<(HeaderLayer Layer, Bitmap Tile)> _tiles = [];
    private DispatcherTimer? _timer;
    private TopLevel? _topLevel;
    private double _pace;

    static HeaderBackdrop()
    {
        AffectsRender<HeaderBackdrop>(IsUnderErrorProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<HeaderBackdrop>(false);
        ClipToBoundsProperty.OverrideDefaultValue<HeaderBackdrop>(true);
    }

    public HeaderScene? Scene
    {
        get => GetValue(SceneProperty);
        set => SetValue(SceneProperty, value);
    }

    public bool IsUnderError
    {
        get => GetValue(IsUnderErrorProperty);
        set => SetValue(IsUnderErrorProperty, value);
    }

    /// <summary>Gets how long the layers have drifted, in seconds at full pace; 0 is the still.</summary>
    public double Drifted { get; private set; }

    /// <summary>Gets a value indicating whether it is moving, or about to.</summary>
    public bool IsDrifting => _timer is { IsEnabled: true };

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Scene is not { } scene)
        {
            return;
        }

        var kept = IsUnderError ? scene.StrengthUnderError : scene.Strength;
        var top = Bounds.Height - HeaderScene.BandHeight;
        var band = new Rect(0, Math.Max(0, top), Bounds.Width, Math.Min(HeaderScene.BandHeight, Bounds.Height));
        foreach (var (layer, tile) in _tiles)
        {
            // The drawing slides, not the brush: Avalonia moves a tiled brush's DestinationRect the opposite way.
            var slide = new Vector((layer.Drift.X * Drifted) % HeaderScene.TileWidth, top + ((layer.Drift.Y * Drifted) % HeaderScene.BandHeight));
            var tiles = new ImageBrush(tile)
            {
                TileMode = TileMode.Tile,
                Stretch = Stretch.Fill,
                DestinationRect = new RelativeRect(0, 0, HeaderScene.TileWidth, HeaderScene.BandHeight, RelativeUnit.Absolute),
            };
            using (context.PushOpacity(layer.Strength * kept))
            using (layer.Rises ? context.PushOpacityMask(_rising, band) : default(DrawingContext.PushedState?))
            using (context.PushTransform(Matrix.CreateTranslation(slide)))
            {
                context.FillRectangle(tiles, band.Translate(-slide));
            }
        }
    }

    /// <summary>Moves the layers on by one frame, as each tick does.</summary>
    public void Step()
    {
        var most = FrameTime.TotalSeconds / SecondsToEase;
        var wanted = Motion.GetClipsPlaying(this) > 0 ? 0 : 1;
        _pace = Math.Clamp(wanted, _pace - most, _pace + most);
        if (_pace <= 0)
        {
            _timer?.Stop(); // It holds until the clip ends.
            return;
        }

        Drifted += _pace * FrameTime.TotalSeconds;
        InvalidateVisual();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
        {
            _topLevel.ScalingChanged += OnScalingChanged;
        }

        Load();
        Move();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
        {
            _topLevel.ScalingChanged -= OnScalingChanged;
            _topLevel = null;
        }

        Load();
        Move();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == SceneProperty)
        {
            Load();
            Move();
        }
        else if (change.Property == Motion.IsOnProperty || change.Property == Motion.ClipsPlayingProperty)
        {
            Move();
        }
    }

    private void OnScalingChanged(object? sender, EventArgs e) => Load();

    // Only the shown look's tiles are kept, and only while the header is on screen.
    private void Load()
    {
        var old = _tiles.ConvertAll(layer => layer.Tile);
        _tiles.Clear();
        if (_topLevel is not null && Scene is { } scene)
        {
            foreach (var layer in scene.Layers)
            {
                if (HeaderTile.Draw(layer, twice: _topLevel.RenderScaling > 1) is { } tile)
                {
                    _tiles.Add((layer, tile.ToBitmap()));
                }
            }
        }

        InvalidateVisual();
        old.ForEach(tile => tile.Dispose()); // As ClipPlayer does with a strip: a frame still being drawn holds its own reference.
    }

    private void Move()
    {
        if (_tiles.Count > 0 && Motion.GetIsOn(this))
        {
            _timer ??= new DispatcherTimer(FrameTime, DispatcherPriority.Render, (_, _) => Step());
            _timer.Start();
            return;
        }

        _timer?.Stop();
        (Drifted, _pace) = (0, 0);
        InvalidateVisual();
    }
}
