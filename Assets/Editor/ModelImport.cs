using UnityEditor;
using UnityEngine;

namespace Slovercooked.EditorTools
{
    /// <summary>Import settings for the files made by the scripts in BlenderSources.</summary>
    class ModelImport : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Resources/Models/")) return;
            var m = (ModelImporter)assetImporter;
            m.importAnimation = false;
            m.importCameras = m.importLights = m.importBlendShapes = false;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            // People need a rig, or Unity drops the link between skin and bones. Person.cs moves the bones.
            m.animationType = assetPath.Contains("/Characters/") ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            m.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        }

        void OnPostprocessModel(GameObject model)
        {
            var animator = model.GetComponent<Animator>();
            if (animator) Object.DestroyImmediate(animator);
        }

        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Textures/")) return;
            var t = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("_n.png")) t.textureType = TextureImporterType.NormalMap;
            t.alphaIsTransparency = false; // alpha is shininess
            t.anisoLevel = 8;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
