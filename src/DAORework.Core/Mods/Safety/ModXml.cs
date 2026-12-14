using System.Xml;

namespace DAORework.Core.Mods.Safety;

/// <summary>
/// How DAORework reads XML that came with a mod, which is untrusted (ADR-0018): no DTD, so declared entities can't grow
/// the text, and no external resources, so a mod's file can never make DAORework read anything else. A refused DTD throws
/// <see cref="XmlException"/>, as malformed XML does.
/// </summary>
public static class ModXml
{
    /// <summary>Why a manifest with a DOCTYPE is refused, the same wherever it is read.</summary>
    public const string DoctypeReason = "has a DOCTYPE, which add-ins made with the game's toolset never have";

    /// <summary>A new set of reader settings for a mod's XML; a caller may add its own limits to it.</summary>
    public static XmlReaderSettings Settings() => new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };

    /// <summary>True when <paramref name="xml"/> declares a document type, which add-ins made with the game's toolset never do.</summary>
    public static bool HasDoctype(string xml) => xml.Contains("<!DOCTYPE", StringComparison.OrdinalIgnoreCase);
}
