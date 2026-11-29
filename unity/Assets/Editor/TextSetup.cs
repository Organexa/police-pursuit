using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// TextMeshPro for the UI (GUI master prompt section 3). Like RenderSetup, everything is made on load and gitignored, so a
// clean CI machine sets it up with its own editor's TMP version and nothing is committed from a newer local editor:
// the TMP Essential Resources (shaders, settings) and one dynamic SDF font asset per font in Resources/Fonts.
[InitializeOnLoad]
public class TextSetup : IPreprocessBuildWithReport
{
    const string Settings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    public const string Folder = "Assets/Resources/UIFonts";
    public static readonly string[] Fonts = { "Orbitron", "Rajdhani-SemiBold" }; // in Assets/Resources/Fonts/*.ttf
    const string Shader = "TextMeshPro/Mobile/Distance Field";

    static TextSetup()
    {
        if (!Apply()) EditorApplication.delayCall += () => Apply();
    }

    public int callbackOrder => int.MinValue + 1; // right after RenderSetup

    public void OnPreprocessBuild(BuildReport report) => EnsureForBuild();

    // Also callable with -executeMethod TextSetup.EnsureForBuild to check a clean checkout the way the build sees it.
    public static void EnsureForBuild()
    {
        if (!Apply()) throw new BuildFailedException("The UI font assets could not be made in " + Folder);
    }

    static string AssetPath(string font) => Folder + "/" + font + " SDF.asset";

    // True once every font asset exists.
    public static bool Apply()
    {
        if (!File.Exists(Settings))
        {
            // Unpacked by hand, not with TMP's importer: a package import is queued until the editor's next update,
            // which a one-shot batch build never reaches.
            int written = UnpackEssentials();
            Debug.Log("TextSetup: unpacked " + written + " TMP essential files");
            if (written == 0) TMP_PackageResourceImporter.ImportResources(true, false, false); // queued, but better than nothing
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
        // Font assets need both TMP's shader and its settings asset loadable.
        if (UnityEngine.Shader.Find(Shader) == null || AssetDatabase.LoadAssetAtPath<TMP_Settings>(Settings) == null)
        {
            Debug.Log("TextSetup: TMP essentials not loaded yet");
            return false;
        }
        bool all = true;
        foreach (var name in Fonts)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath(name)) != null) continue;
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/" + name + ".ttf");
            if (font == null) { all = false; continue; }
            // Dynamic: glyphs are added to the atlas as text needs them, so any character the game shows works.
            var asset = TMP_FontAsset.CreateFontAsset(font, 64, 6, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic);
            if (asset == null) { all = false; continue; }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Resources", "UIFonts");
            asset.name = name + " SDF";
            AssetDatabase.CreateAsset(asset, AssetPath(name));
            asset.atlasTexture.name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            Debug.Log("TextSetup: made " + AssetPath(name));
        }
        AssetDatabase.SaveAssets();
        return all;
    }

    // A .unitypackage is a gzipped tar with one folder per asset: "pathname" (where it goes), "asset" (the file) and
    // "asset.meta" (kept, so the GUIDs the shaders and settings use to find each other stay the same).
    // Returns how many files it wrote.
    static int UnpackEssentials()
    {
        // Found the way TMP's own importer finds it: Unity maps "Packages/..." to the package's real folder.
        var package = Path.GetFullPath("Packages/com.unity.ugui") + "/Package Resources/TMP Essential Resources.unitypackage";
        if (!File.Exists(package))
        {
            Debug.Log("TextSetup: no TMP package at " + package);
            return 0;
        }
        int written = 0;
        var entries = new Dictionary<string, Dictionary<string, byte[]>>();
        var seen = new List<string>(); // the first entry names, logged if nothing could be used
        using (var gz = new GZipStream(File.OpenRead(package), CompressionMode.Decompress))
        {
            var header = new byte[512];
            while (ReadFully(gz, header) && header[0] != 0)
            {
                string name = Encoding.ASCII.GetString(header, 0, 100).TrimEnd('\0');
                long size = System.Convert.ToInt64(Encoding.ASCII.GetString(header, 124, 12).Trim('\0', ' '), 8);
                var data = new byte[size];
                ReadFully(gz, data);
                ReadFully(gz, new byte[(512 - size % 512) % 512]); // padding to the next block
                if (seen.Count < 4) seen.Add(name);
                if (header[156] != '0' && header[156] != 0) continue; // only plain files
                // "guid/part", sometimes written as "./guid/part" by older packages.
                var bits = name.Split(new[] { '/' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (bits.Length < 2) continue;
                string guid = bits[bits.Length - 2], part = bits[bits.Length - 1];
                if (!entries.TryGetValue(guid, out var parts)) entries[guid] = parts = new Dictionary<string, byte[]>();
                parts[part] = data;
            }
        }
        foreach (var parts in entries.Values)
        {
            if (!parts.TryGetValue("pathname", out var where)) continue;
            string path = Encoding.UTF8.GetString(where).Split('\n')[0].Trim().Replace('\\', '/');
            if (!path.StartsWith("Assets/TextMesh Pro")) continue; // never write anywhere else
            if (parts.TryGetValue("asset", out var asset))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, asset);
                written++;
            }
            else Directory.CreateDirectory(path); // a folder
            if (parts.TryGetValue("asset.meta", out var meta)) File.WriteAllBytes(path + ".meta", meta);
        }
        if (written == 0) Debug.Log("TextSetup: package entries start " + string.Join(", ", seen) + "; " + entries.Count + " assets");
        return written;
    }

    static bool ReadFully(Stream s, byte[] buffer)
    {
        int read = 0;
        while (read < buffer.Length)
        {
            int n = s.Read(buffer, read, buffer.Length - read);
            if (n == 0) return false;
            read += n;
        }
        return true;
    }
}
