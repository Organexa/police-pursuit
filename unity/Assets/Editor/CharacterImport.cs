using UnityEditor;

// Animated characters in Assets/Resources/Characters (Quaternius "Ultimate Modular Men", CC0): each FBX gets a generic
// rig made from its own skeleton, and its movement clips (Idle..., Walk, Run...) loop. Strikes, rolls and Death play
// once and hold their last frame. The repository keeps no .meta files, so these settings are applied on every import.
class CharacterImport : AssetPostprocessor
{
    public const string Root = "Assets/Resources/Characters";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root)) return;
        var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Generic;
        m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        m.importCameras = m.importLights = false;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Root)) return;
        var m = (ModelImporter)assetImporter;
        var clips = m.defaultClipAnimations;
        foreach (var c in clips)
        {
            var name = PolicePursuit.Gameplay.CharacterModel.Short(c.name);
            c.loopTime = name.StartsWith("Idle") || name == "Walk" || name.StartsWith("Run");
        }
        m.clipAnimations = clips;
    }
}
