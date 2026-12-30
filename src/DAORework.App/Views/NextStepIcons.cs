using Avalonia.Data.Converters;
using DAORework.App.ViewModels;

namespace DAORework.App.Views;

/// <summary>The icon of each row in <i>Worth a look</i> (ADR-0066 §2), one of the window's own (ADR-0067 §9), and the one class that colours it.</summary>
public static class NextStepIcons
{
    public static IReadOnlyDictionary<NextStepKind, (string Mask, string Class)> All { get; } = new Dictionary<NextStepKind, (string Mask, string Class)>
    {
        [NextStepKind.ApplyLargeAddressAware] = ("icon-info@20", "Info"),
        [NextStepKind.InstallDxvk] = ("icon-info@20", "Info"),
        [NextStepKind.MoveFromVortex] = ("icon-warning@20", "Warning"),
        [NextStepKind.ChooseGameDocumentsFolder] = ("icon-warning@20", "Warning"),
        [NextStepKind.SeeNewDownloads] = ("icon-folder@20", "Muted"),
        [NextStepKind.FindProblemMod] = ("icon-search@20", "Muted"),
    };

    public static FuncValueConverter<NextStepKind, string?> Mask { get; } = new(kind => All.GetValueOrDefault(kind).Mask);

    /// <summary>Gets whether a row's icon has the class given as the parameter.</summary>
    public static FuncValueConverter<NextStepKind, string, bool> Has { get; } = new((kind, name) => All.GetValueOrDefault(kind).Class == name);
}
