namespace DAORework.Core.Mods.Library;

/// <summary>
/// The names of Windows' own DLLs that a mod ships to be loaded in their place from <c>bin_ship</c> (ADR-0033 §1a). One
/// of these is a loader or a wrapper, never a plugin for DAO Lib, whatever its folder is called. The one list lives here.
/// </summary>
public static class ProxyDlls
{
    private static readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase)
    {
        "d3d8.dll", "d3d9.dll", "d3d10.dll", "d3d11.dll", "d3d12.dll", "ddraw.dll", "dinput.dll", "dinput8.dll", "dsound.dll",
        "dxgi.dll", "msacm32.dll", "opengl32.dll", "version.dll", "wininet.dll", "winhttp.dll", "winmm.dll", "ws2_32.dll",
        "xinput1_1.dll", "xinput1_2.dll", "xinput1_3.dll", "xinput1_4.dll", "xinput9_1_0.dll",
    };

    public static bool Contains(string fileName) => _names.Contains(fileName);
}
