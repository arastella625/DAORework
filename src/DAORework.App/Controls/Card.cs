using Avalonia.Controls;

namespace DAORework.App.Controls;

/// <summary>
/// A card in its gilt frame (ADR-0067 §1). As <c>inner</c> it is a panel inside a card, with one rule so that it sits back,
/// and as <c>sheet</c> a preview in smith's iron. Its look is in Themes/Controls.axaml.
/// </summary>
public sealed class Card : ContentControl
{
    protected override Type StyleKeyOverride => typeof(Card);
}
