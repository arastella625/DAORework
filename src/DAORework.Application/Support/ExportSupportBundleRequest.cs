namespace DAORework.Application.Support;

/// <summary>Makes a support bundle for <paramref name="ProfileName"/>, on the desktop when <paramref name="ToDesktop"/>, else in the reports folder.</summary>
public sealed record ExportSupportBundleRequest(string ProfileName, bool ToDesktop = false);
