// Builds the Windows standalone player from the bootstrap scene (Unity 4.5).
// Run via:  Unity.exe -quit -batchmode -projectPath <proj> -executeMethod PlayerBuild.BuildWindows -logFile <log>
//
// Two post/pre steps keep the replica pixel-exact on modern displays:
//  1. Sim artwork textures are re-imported uncompressed, no mipmaps, nearest
//     neighbour, no power-of-two resampling (otherwise the 240x180 art gets
//     resampled/filtered and goes soft).
//  2. The built player's embedded manifest gets <dpiAware>true</dpiAware>:
//     Unity 4.5 players are not DPI aware, so on a display scaled above 100%
//     the desktop compositor bitmap-stretches the whole window and every
//     pixel (text included) turns blurry. Declaring awareness makes Windows
//     render the window 1:1 at physical pixels.
using UnityEngine;
using UnityEditor;
using System.IO;

public class PlayerBuild
{
    public static void BuildWindows()
    {
        PlayerSettings.companyName = "LadderSim";
        // OS caption text matches the original window title
        PlayerSettings.productName = "TLP LogixPro Simulator";
        // Unity 4.5 shows a resolution/configuration dialog at startup by default; kill it.
        PlayerSettings.displayResolutionDialog = ResolutionDialogSetting.Disabled;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.defaultIsFullScreen = false;

        FixSimTextureImports();

        string[] scenes = new string[] { "Assets/Scenes/Main.unity" };
        string output = "Build/LadderSim.exe";

        Directory.CreateDirectory("Build");

        BuildPipeline.BuildPlayer(scenes, output, BuildTarget.StandaloneWindows, BuildOptions.None);

        if (File.Exists(output))
        {
            Debug.Log("PlayerBuild: built " + output + " (" + new FileInfo(output).Length + " bytes)");
            PatchManifestDpiAware(output);
        }
        else
        {
            Debug.LogError("PlayerBuild: output missing at " + output);
        }
    }

    // Pixel art must survive import untouched: no POT resample, no mips,
    // no DXT colour bleeding, nearest-neighbour sampling.
    static void FixSimTextureImports()
    {
        string[] paths = Directory.GetFiles("Assets/Resources/sim", "*.png");
        string ovDir = "Assets/Resources/sim/ov";
        if (Directory.Exists(ovDir))
        {
            string[] ov = Directory.GetFiles(ovDir, "*.png");
            string[] all = new string[paths.Length + ov.Length];
            paths.CopyTo(all, 0);
            ov.CopyTo(all, paths.Length);
            paths = all;
        }
        foreach (string path in paths)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning("PlayerBuild: no texture importer at " + path);
                continue;
            }
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.textureFormat = TextureImporterFormat.RGBA32;
            AssetDatabase.ImportAsset(path);
            Debug.Log("PlayerBuild: texture import fixed for " + path);
        }
        AssetDatabase.Refresh();
    }

    // Unity 4.5's stock player manifest (comctl32 v6 dependency included)
    // plus DPI awareness.
    const string ManifestXml =
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
        "<assembly xmlns=\"urn:schemas-microsoft-com:asm.v1\" manifestVersion=\"1.0\">\n" +
        "<assemblyIdentity version=\"1.0.0.0\" processorArchitecture=\"*\" name=\"UnityTechnologies.Unity.UnityPlayer\" type=\"win32\"/>\n" +
        "<description>Unity</description>\n" +
        "<dependency>\n" +
        "    <dependentAssembly>\n" +
        "        <assemblyIdentity\n" +
        "            type=\"win32\" name=\"Microsoft.Windows.Common-Controls\"\n" +
        "            version=\"6.0.0.0\" processorArchitecture=\"*\" publicKeyToken=\"6595b64144ccf1df\"\n" +
        "            language=\"*\"\n" +
        "        />\n" +
        "    </dependentAssembly>\n" +
        "</dependency>\n" +
        "<application xmlns=\"urn:schemas-microsoft-com:asm.v3\">\n" +
        "    <windowsSettings>\n" +
        "        <dpiAware xmlns=\"http://schemas.microsoft.com/SMI/2005/WindowsSettings\">true</dpiAware>\n" +
        "    </windowsSettings>\n" +
        "</application>\n" +
        "</assembly>\n";

    static void PatchManifestDpiAware(string exePath)
    {
        string mt = FindMtExe();
        if (mt == null)
        {
            Debug.LogWarning("PlayerBuild: mt.exe not found; player stays DPI-unaware and will be stretched on scaled displays");
            return;
        }

        string manifest = Path.GetFullPath("Build/player-dpi.manifest");
        File.WriteAllText(manifest, ManifestXml);

        string exe = Path.GetFullPath(exePath);
        // mt races transient file locks (AV scanning the freshly written
        // player); retry a couple of times before giving up.
        int exit = -1;
        string so = "", se = "";
        for (int attempt = 0; attempt < 4; attempt++)
        {
            System.Diagnostics.Process p = new System.Diagnostics.Process();
            p.StartInfo.FileName = mt;
            p.StartInfo.Arguments = "-nologo -manifest \"" + manifest + "\" -outputresource:\"" + exe + ";1\"";
            p.StartInfo.UseShellExecute = false;
            p.StartInfo.RedirectStandardOutput = true;
            p.StartInfo.RedirectStandardError = true;
            p.Start();
            so = p.StandardOutput.ReadToEnd();
            se = p.StandardError.ReadToEnd();
            p.WaitForExit();
            exit = p.ExitCode;
            if (exit == 0) break;
            System.Threading.Thread.Sleep(2500);
        }
        if (exit != 0)
            Debug.LogWarning("PlayerBuild: mt.exe exit " + exit + " : " + so + se);
        else
            Debug.Log("PlayerBuild: manifest patched with <dpiAware>true</dpiAware>");
    }

    static string FindMtExe()
    {
        string root = @"C:\Program Files (x86)\Windows Kits\10\bin";
        if (!Directory.Exists(root)) return null;
        string[] vers = Directory.GetDirectories(root);
        foreach (string ver in vers)
        {
            string x64 = Path.Combine(Path.Combine(ver, "x64"), "mt.exe");
            if (File.Exists(x64)) return x64;
        }
        foreach (string ver in vers)
        {
            string x86 = Path.Combine(Path.Combine(ver, "x86"), "mt.exe");
            if (File.Exists(x86)) return x86;
        }
        return null;
    }
}
