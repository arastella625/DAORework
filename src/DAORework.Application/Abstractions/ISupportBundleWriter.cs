using DAORework.Core.Support;

namespace DAORework.Application.Abstractions;

/// <summary>
/// Writes a support bundle, with the recent logs added and everything redacted, as one zip: in the folder asked for, or
/// in the reports folder when none is asked for or that one can't be written.
/// </summary>
public interface ISupportBundleWriter
{
    /// <param name="bundle">What goes in it.</param>
    /// <param name="folder">The folder to put it in, such as the desktop, or null for the reports folder.</param>
    /// <param name="cancellationToken">Stops the write.</param>
    /// <returns>Where the zip is, and whether that's <paramref name="folder"/>.</returns>
    Task<SavedSupportBundle> WriteAsync(SupportBundle bundle, string? folder = null, CancellationToken cancellationToken = default);
}
