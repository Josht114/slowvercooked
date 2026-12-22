using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Slovercooked.EditorTools
{
    /// <summary>
    /// Creates Assets/Scenes/Restaurant.unity and its materials. Runs by itself if the scene is missing.
    /// Rebuilding from the Slovercooked menu throws away changes made to the scene by hand.
    /// </summary>
    [InitializeOnLoad]
    public static class SlovercookedSetup
    {
        const string ScenePath = "Assets/Scenes/Restaurant.unity";

        static SlovercookedSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () => { if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode) BuildScene(); };
        }

        [MenuItem("Slovercooked/Rebuild Scene")]
        static void RebuildFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Stop the game first, then rebuild the scene."); return; }
            if (!EditorUtility.DisplayDialog("Rebuild the scene?", "Changes you made to Restaurant.unity by hand will be lost.", "Rebuild", "Cancel")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildScene();
        }

        public static void BuildScene()
        {
            foreach (var folder in new[] { "Assets/Scenes", "Assets/Materials", "Assets/Resources" }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            PlayerSettings.productName = "Slovercooked";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            BaseMaterial("Base", false);
            BaseMaterial("Glow", true);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Kit.ClearCache();
            Kit.SaveMaterial = SaveMaterial;
            try
            {
                var restaurant = Restaurant.Build();
                foreach (var r in restaurant.GetComponentsInChildren<Renderer>(true)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);

                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = Kit.Hex("#ffe9c8");
                sun.intensity = .85f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .7f;
                sun.transform.rotation = Quaternion.LookRotation(new Vector3(-8, -16, 9));
                RenderSettings.sun = sun;
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Kit.Hex("#b4b0a8");
                RenderSettings.ambientEquatorColor = Kit.Hex("#9a9486");
                RenderSettings.ambientGroundColor = Kit.Hex("#7d8a78");
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

                var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.gameObject.AddComponent<AudioListener>();
                cam.fieldOfView = 38;
                cam.nearClipPlane = 1;
                cam.farClipPlane = 120;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Kit.Hex("#a9d3c8");
                cam.transform.position = new Vector3(0, 15.5f, -14.6f);
                cam.transform.LookAt(new Vector3(0, 0, -.3f));

                var game = new GameObject("Game").AddComponent<Game>();
                game.restaurant = restaurant;
                game.cam = cam;
            }
            finally
            {
                Kit.SaveMaterial = null;
                Kit.ClearCache();
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Slovercooked scene saved to " + ScenePath + ". Press Play.");
        }

        /// <summary>The materials that colours made during play are copied from, kept in Resources so builds include them.</summary>
        static void BaseMaterial(string name, bool glow)
        {
            string path = $"Assets/Resources/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
            var m = new Material(Shader.Find("Standard"));
            m.SetFloat("_Glossiness", .15f);
            if (glow)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.gray);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            AssetDatabase.CreateAsset(m, path);
        }

        static Material SaveMaterial(string name, Material made)
        {
            string path = $"Assets/Materials/{name}.mat";
            var old = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!old) { AssetDatabase.CreateAsset(made, path); return made; }
            old.CopyPropertiesFromMaterial(made);
            EditorUtility.SetDirty(old);
            return old;
        }
    }
}
