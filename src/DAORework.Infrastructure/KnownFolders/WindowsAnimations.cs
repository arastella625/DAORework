using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using DAORework.Application.Abstractions;

namespace DAORework.Infrastructure.KnownFolders;

/// <summary>
/// Windows' <i>Animation effects</i> (Settings › Accessibility › Visual effects), or <i>Show animations in Windows</i> on
/// Windows 10. On is what Windows ships with, so it is also the answer when Windows gives none, and off Windows until
/// Linux has its own reading, after 1.0 (ADR-0057).
/// </summary>
[SuppressMessage(
    "Interoperability",
    "SYSLIB1054:Use 'LibraryImportAttribute' instead of 'DllImportAttribute' to generate P/Invoke marshalling code at compile time",
    Justification = "LibraryImport needs AllowUnsafeBlocks, which Infrastructure keeps off; as for AMSI (P2.5-35).")]
public sealed class WindowsAnimations : ISystemAnimations
{
    private const uint GetClientAreaAnimation = 0x1042; // SPI_GETCLIENTAREAANIMATION

    public bool AreOn => !OperatingSystem.IsWindows() || !TryRead(out var on) || on;

    /// <returns>Whether Windows gave an answer. Only Windows can be asked.</returns>
    public static bool TryRead(out bool on) => SystemParametersInfoW(GetClientAreaAnimation, 0, out on, 0);

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfoW(uint action, uint parameter, [MarshalAs(UnmanagedType.Bool)] out bool value, uint update);
}
