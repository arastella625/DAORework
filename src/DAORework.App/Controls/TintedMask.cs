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

    private IDisposable? _tint;
    private IDisposable? _plain;
    private bool _isPlainLook;
    private TopLevel? _topLevel;

    static TintedMask()
    {
        AffectsRender<TintedMask>(SourceProperty, BrushProperty, FlatProperty);
        IsHitTestVisibleProperty.OverrideDefaultValue<TintedMask>(false);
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

    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Source is not { } mask || Brush is not { } brush || mask.Size.Width <= 0 || mask.Size.Height <= 0)
        {
            return;
        }

        var target = Fit(mask.Size, Bounds.Size);
        using (context.PushOpacityMask(new ImageBrush(mask) { Stretch = Stretch.Fill }, target))
        {
            context.FillRectangle(brush, target);
            if (!Flat)
            {
                using (context.PushRenderOptions(new RenderOptions { BitmapBlendingMode = BitmapBlendingMode.HardLight }))
                {
                    context.DrawImage(mask, target);
                }
            }
        }
    }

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
            var scaling = _topLevel?.RenderScaling ?? 1;
            Source = Ornaments.Load(mark, Size, bare: _isPlainLook, twice: scaling > 1);
            Flat = _isPlainLook;
        }
    }
}
