using System.Xml;
using System.Xml.Linq;
using DAORework.Core.Common;
using DAORework.Core.Diagnostics;
using DAORework.Core.Mods.Safety;

namespace DAORework.Core.Mods.Library;

/// <summary>
/// What DAORework takes from a <c>.dazip</c>'s <c>Manifest.xml</c>: the add-in's UID and a name to show, and the
/// description and publisher its page shows (ADR-0049 §3), as plain text.
/// </summary>
public sealed record AddInManifest(string Uid, string Name, string? Description = null, string? Author = null)
{
    public static Result<AddInManifest> Parse(string xml)
    {
        XElement? item;
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml), ModXml.Settings());
            item = XDocument.Load(reader).Descendants("AddInItem").FirstOrDefault();
        }
        catch (XmlException) when (ModXml.HasDoctype(xml))
        {
            // .NET's own words for a refused DTD tell a developer which setting to change, so a player gets these.
            return Invalid($"its Manifest.xml {ModXml.DoctypeReason}.");
        }
        catch (XmlException exception)
        {
            return Invalid($"its Manifest.xml is not valid XML ({exception.Message}).");
        }

        var uid = (string?)item?.Attribute("UID");
        if (item is null || string.IsNullOrWhiteSpace(uid))
        {
            return Invalid("its Manifest.xml has no AddInItem with a UID.");
        }

        var name = TextOf(item.Element("Title")) ?? (string?)item.Attribute("Name");
        return Result.Success(new AddInManifest(
            uid,
            string.IsNullOrWhiteSpace(name) ? uid : name,
            TextOf(item.Element("Description")) is { } description ? ModWords.FirstParagraph(description) : null,
            TextOf(item.Element("Publisher")) is { } publisher ? ModWords.FirstParagraph(publisher) : null));
    }

    // A manifest's text is an attribute of its element, or of a LocalizedString inside it.
    private static string? TextOf(XElement? element) =>
        (string?)element?.Attribute("DefaultText") ?? (string?)element?.Element("LocalizedString")?.Attribute("DefaultText");

    private static Result<AddInManifest> Invalid(string reason) =>
        Result.Failure<AddInManifest>(new Error(DiagnosticCodes.ModImportInvalid, $"This is not a usable .dazip: {reason}"));
}
