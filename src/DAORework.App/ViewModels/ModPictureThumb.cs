using Avalonia.Media.Imaging;

namespace DAORework.App.ViewModels;

/// <summary>One of a mod's pictures under the lead one on its page: picking it makes it lead (ADR-0049 §4).</summary>
public sealed record ModPictureThumb(string ModId, string Path, Bitmap Picture, int Number, bool IsLead)
{
    /// <summary>Gets what a screen reader says for it.</summary>
    public string Name => IsLead ? $"Picture {Number}, shown first" : $"Picture {Number}. Show it first";
}
