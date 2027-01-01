using Avalonia.Controls.Primitives;

namespace DAORework.App.Controls;

/// <summary>The fine gilt rule with a knot of two rings that sits under a page title (ADR-0067 §1).</summary>
public sealed class KnotDivider : TemplatedControl
{
    protected override Type StyleKeyOverride => typeof(KnotDivider);
}
