namespace DAORework.App.ViewModels;

/// <content><i>Arrange</i>'s own list, which follows the order as it is planned again (ADR-0066 §3).</content>
public sealed partial class ModsTabViewModel
{
    private ArrangeList? _arrange;

    /// <summary>Gets the mods <i>Arrange</i> lists: those that share files, and the rest a click away.</summary>
    public ArrangeList Arrange => _arrange ??= new ArrangeList(LoadOrder, Library.Mods);
}
