namespace DAORework.Application.Abstractions;

/// <summary>
/// One reading of the Library for a refresh of the window's panels (ADR-0059, P2.6-47): while a reading is open, the
/// panels the refresh reaches share the list of mods the first of them read, instead of each reading every
/// <c>mod.json</c> again.
/// </summary>
public interface ILibraryReading
{
    /// <summary>
    /// Opens a reading for the work that follows in this flow, until it is disposed. Inside one already open, it changes
    /// nothing. Work started elsewhere still reads the Library itself.
    /// </summary>
    IDisposable Begin();
}
