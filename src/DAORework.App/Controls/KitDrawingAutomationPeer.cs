using Avalonia.Automation;
using Avalonia.Automation.Peers;

namespace DAORework.App.Controls;

/// <summary>
/// A drawing given a name, such as a check mark that says <i>found</i> or <i>Done</i>, is a picture a screen reader reads
/// after the words beside it (ADR-0066 §9). One without a name is decoration, and stays out of its way.
/// </summary>
internal sealed class KitDrawingAutomationPeer(KitDrawing owner) : ControlAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

    protected override bool IsContentElementCore() => IsNamed() && base.IsContentElementCore();

    protected override bool IsControlElementCore() => IsNamed() && base.IsControlElementCore();

    private bool IsNamed() => !string.IsNullOrWhiteSpace(AutomationProperties.GetName(Owner));
}
