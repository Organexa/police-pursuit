using System.IO;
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
class TextSetup : IPreprocessBuildWithReport
{
    const string Settings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    public const string Folder = "Assets/Resources/UIFonts";
    public static readonly string[] Fonts = { "Orbitron", "Rajdhani-SemiBold" }; // in Assets/Resources/Fonts/*.ttf
    const string Shader = "TextMeshPro/Mobile/Distance Field";

    // Right after the essentials are imported their shader may not be loadable yet: then try again on the next editor tick.
    static TextSetup()
    {
        if (!Apply()) EditorApplication.delayCall += () => Apply();
    }

    public int callbackOrder => int.MinValue + 1; // right after RenderSetup

    public void OnPreprocessBuild(BuildReport report)
    {
        if (!Apply()) throw new BuildFailedException("The UI font assets could not be made in " + Folder);
    }

    static string AssetPath(string font) => Folder + "/" + font + " SDF.asset";

    // True once every font asset exists.
    public static bool Apply()
    {
        if (!File.Exists(Settings))
        {
            TMP_PackageResourceImporter.ImportResources(true, false, false); // silent
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
        // Font assets need both TMP's shader and its settings asset loadable, which can take a reload after the import.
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
}
