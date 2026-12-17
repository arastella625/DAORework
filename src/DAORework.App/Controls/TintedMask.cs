using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Reactive;
using DAORework.App.Themes;

namespace DAORework.App.Controls;

/// <summary>
/// Draws one of DAORework's own masks in a theme brush (ADR-0052 §3): the mask's alpha is the shape, filled with the
/// brush, and its grey is laid over that fill with hard light, so 50% grey leaves the theme's colour as it is, lighter
/// lightens it and darker darkens it. Name a mask with <see cref="Mark"/>, <see cref="Size"/> and <see cref="Tint"/>,
/// and it follows the theme: the 2x copy on a scaled screen, and in a plain look (<c>OrnamentOpacity</c> 0, such as
/// <i>Korcari</i>) the bare mark, flat (ADR-0052 §6). <see cref="Source"/> and <see cref="Brush"/> draw any mask.
/// One that <see cref="Moves"/> plays its clips where <see cref="Motion"/> is on (ADR-0057): its arrival once for each new
/// mark, then its loop if it has one; <see cref="Arrival"/> names another clip to arrive with. A plain look, and anywhere motion is off, shows the still.
/// </summary>
public sealed class TintedMask : Control
{
    public static readonly StyledProperty<Bitmap?> SourceProperty = AvaloniaProperty.Register<TintedMask, Bitmap?>(nameof(Source));

    public static readonly StyledProperty<IBrush?> BrushProperty = AvaloniaProperty.Register<TintedMask, IBrush?>(nameof(Brush));

    /// <summary>
    /// Defines whether the mask is drawn flat: its shape in the brush, with no light and shade. A mask named with
    /// <see cref="Mark"/> sets this itself, from the look.
    /// </summary>
    public static readonly StyledProperty<bool> FlatProperty = AvaloniaProperty.Register<TintedMask, bool>(nameof(Flat));

    /// <summary>Defines the mask by its name in <c>Assets/Ornaments</c>, such as <c>mark-shield-ready-lantern</c>.</summary>
    public static readonly StyledProperty<string?> MarkProperty = AvaloniaProperty.Register<TintedMask, string?>(nameof(Mark));

    /// <summary>Defines the size the mask was drawn for, in device-independent pixels (the <c>@96</c> in its name).</summary>
    public static readonly StyledProperty<int> SizeProperty = AvaloniaProperty.Register<TintedMask, int>(nameof(Size));

    /// <summary>Defines the theme token that tints a named mask, such as <c>Success</c> for <c>SuccessBrush</c>.</summary>
    public static readonly StyledProperty<string?> TintProperty = AvaloniaProperty.Register<TintedMask, string?>(nameof(Tint));

    /// <summary>Defines whether a named mask plays its clips, where motion is on.</summary>
    public static readonly StyledProperty<bool> MovesProperty = AvaloniaProperty.Register<TintedMask, bool>(nameof(Moves));

    /// <summary>Defines the clip a new mark arrives with: <c>arrive</c>, or <c>undo</c> for the bar that lifts off the doors.</summary>
    public static readonly StyledProperty<string> ArrivalProperty = AvaloniaProperty.Register<TintedMask, string>(nameof(Arrival), "arrive");

    private readonly ClipPlayer _clip;
    private string? _arrived;
    private IDisposable? _tint;
    private IDisposable? _plain;
    private bool _isPlainLook;
    private TopLevel? _topLevel;
    private TopLevel? _countedOn;

    static TintedMask()
    {
        AffectsRender<TintedMask>(SourceProperty, BrushProperty, FlatProperty);
        AffectsMeasure<TintedMask>(SourceProperty, SizeProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<TintedMask>(false);
    }

    public TintedMask()
    {
        _clip = new ClipPlayer(InvalidateVisual, Count);
    }

    public Bitmap? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public IBrush? Brush
    {
        get => GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public bool Flat
    {
        get => GetValue(FlatProperty);
        set => SetValue(FlatProperty, value);
    }

    public string? Mark
    {
        get => GetValue(MarkProperty);
        set => SetValue(MarkProperty, value);
    }

    public int Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public string? Tint
    {
        get => GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    public bool Moves
    {
        get => GetValue(MovesProperty);
        set => SetValue(MovesProperty, value);
    }

    public string Arrival
    {
        get => GetValue(ArrivalProperty);
        set => SetValue(ArrivalProperty, value);
    }

    /// <summary>Gets what plays its clips, for the tests to step through.</summary>
    public ClipPlayer Player => _clip;

    // A scaled screen's copy, which a mark shown larger than it was drawn takes too.
    private bool Twice => _topLevel?.RenderScaling > 1 || Width > Size;

    private bool MayMove => Moves && !_isPlainLook && _topLevel is not null && Motion.GetIsOn(this);

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Source is not { } still || Brush is not { } brush || still.Size.Width <= 0 || still.Size.Height <= 0)
        {
            return;
        }

        var (mask, frame) = _clip.Strip is { } strip ? (strip, _clip.Frame) : (still, new Rect(still.Size));
        var target = Fit(frame.Size, Bounds.Size);

        // As a part of the whole, not in pixels: on a scaled screen Avalonia draws a brush cut in pixels too small (its #22894).
        var part = new Rect(frame.X / mask.Size.Width, frame.Y / mask.Size.Height, frame.Width / mask.Size.Width, frame.Height / mask.Size.Height);
        using (context.PushOpacityMask(new ImageBrush(mask) { Stretch = Stretch.Fill, SourceRect = new RelativeRect(part, RelativeUnit.Relative) }, target))
        {
            context.FillRectangle(brush, target);
            if (!Flat)
            {
                using (context.PushRenderOptions(new RenderOptions { BitmapBlendingMode = BitmapBlendingMode.HardLight }))
                {
                    context.DrawImage(mask, frame, target);
                }
            }
        }
    }

    /// <summary>
    /// Without a width and height of its own, a mask is as big as it was drawn, and one the look doesn't carry, such as
    /// a picture in a plain look (ADR-0052 §6), takes no room, so the words close up.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize) => Source is null ? default : new Size(Size, Size);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
        {
            _topLevel.ScalingChanged += OnScalingChanged;
        }

        _plain = this.GetResourceObservable(GildedResources.OrnamentOpacity).Subscribe(new AnonymousObserver<object?>(value =>
        {
            _isPlainLook = value is double opacity && opacity <= 0;
            Pick();
        }));
        WatchTint();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
        {
            _topLevel.ScalingChanged -= OnScalingChanged;
            _topLevel = null;
        }

        _plain?.Dispose();
        _plain = null;
        _tint?.Dispose();
        _tint = null;
        _clip.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == MarkProperty && string.IsNullOrEmpty(Mark))
        {
            Source = null; // Here and not in Pick, which also runs on attach and would clear a Source set by itself.
        }
        else if (change.Property == MarkProperty || change.Property == SizeProperty)
        {
            Pick();
        }
        else if (change.Property == TintProperty && _plain is not null)
        {
            WatchTint();
        }
        else if (change.Property == SourceProperty)
        {
            _clip.Stop(); // Another mark, size or look.
        }
        else if (change.Property == MovesProperty || change.Property == Motion.IsOnProperty)
        {
            Move();
        }
    }

    // The mask is drawn as large as fits, keeping its shape, in the middle of the control.
    private static Rect Fit(Size mask, Size space)
    {
        var scale = Math.Min(space.Width / mask.Width, space.Height / mask.Height);
        var size = new Size(mask.Width * scale, mask.Height * scale);
        return new Rect(new Point((space.Width - size.Width) / 2, (space.Height - size.Height) / 2), size);
    }

    private void OnScalingChanged(object? sender, EventArgs e) => Pick();

    private void WatchTint()
    {
        _tint?.Dispose();
        _tint = Tint is { Length: > 0 } token
            ? this.GetResourceObservable(ThemeTokens.BrushKey(token)).Subscribe(new AnonymousObserver<object?>(value => Brush = value as IBrush))
            : null;
    }

    private void Pick()
    {
        if (Mark is { Length: > 0 } mark && Size > 0)
        {
            Source = Ornaments.Load(mark, Size, bare: _isPlainLook, Twice);
            Flat = _isPlainLook;
            Move();
        }
    }

    // The window it counted itself on, as the clip may stop after the mark has left it.
    private void Count(bool playing)
    {
        _countedOn = playing ? _topLevel : _countedOn;
        if (_countedOn is { } window)
        {
            Motion.SetClipsPlaying(window, Motion.GetClipsPlaying(window) + (playing ? 1 : -1));
        }
    }

    private void Move()
    {
        if (!MayMove || Mark is not { Length: > 0 } mark || Source is not { } still)
        {
            _clip.Stop();
        }
        else if (_clip.Strip is null && !Arrive(mark, still.Size) && LoadClip(mark, "idle") is { } loop)
        {
            _clip.Play(loop, still.Size, ended: null);
        }
    }

    // It waits for the mark to be somewhere it may move, then plays once: Home shown again is not a new headline.
    private bool Arrive(string mark, Size frame)
    {
        if (_arrived == mark)
        {
            return false;
        }

        _arrived = mark;
        if (LoadClip(mark, Arrival) is not { } arrival)
        {
            return false;
        }

        _clip.Play(arrival, frame, ended: Move);
        return true;
    }

    private Bitmap? LoadClip(string mark, string clip) => Ornaments.LoadClip(mark, Size, clip, Twice);
}
