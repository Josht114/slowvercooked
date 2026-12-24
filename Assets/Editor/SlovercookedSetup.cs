using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Slovercooked.EditorTools
{
    /// <summary>
    /// Creates Assets/Scenes/Restaurant.unity and the materials in Assets/Resources/Materials. Runs by itself if the scene is missing.
    /// Rebuilding from the Slovercooked menu throws away changes made to the scene by hand.
    /// </summary>
    [InitializeOnLoad]
    public static class SlovercookedSetup
    {
        const string ScenePath = "Assets/Scenes/Restaurant.unity";
        const string MaterialFolder = "Assets/Resources/Materials";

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
            foreach (var folder in new[] { "Assets/Scenes", MaterialFolder }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            PlayerSettings.productName = "Slovercooked";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            MakeMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Kit.ClearCache();
            Kit.Spawn = (file, parent) => (GameObject)PrefabUtility.InstantiatePrefab(file, parent);
            try
            {
                var restaurant = Restaurant.Build();
                foreach (var r in restaurant.GetComponentsInChildren<MeshRenderer>(true)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);

                // Keep changes made to parts inside a model, such as the statue's raised arm
                foreach (var c in restaurant.GetComponentsInChildren<Component>(true))
                    if (PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);

                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = Kit.Hex("#ffe9c8");
                sun.intensity = .85f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .75f;
                sun.shadowResolution = LightShadowResolution.VeryHigh;
                sun.shadowBias = .03f;
                sun.shadowNormalBias = .25f;
                sun.transform.rotation = Quaternion.LookRotation(new Vector3(-8, -16, 9));
                RenderSettings.sun = sun;
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Kit.Hex("#b4b0a8");
                RenderSettings.ambientEquatorColor = Kit.Hex("#9a9486");
                RenderSettings.ambientGroundColor = Kit.Hex("#7d8a78");
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = MakeReflection();

                var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.gameObject.AddComponent<AudioListener>();
                cam.fieldOfView = 38;
                cam.nearClipPlane = 1;
                cam.farClipPlane = 120;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Kit.Hex("#a9d3c8");
                cam.transform.position = new Vector3(0, 17.1f, -12.7f);
                cam.transform.LookAt(new Vector3(0, 0, 2.1f));

                var game = new GameObject("Game").AddComponent<Game>();
                game.restaurant = restaurant;
                game.cam = cam;
            }
            finally
            {
                Kit.Spawn = null;
                Kit.ClearCache();
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Slovercooked scene saved to " + ScenePath + ". Press Play.");
        }

        [System.Serializable] class MaterialRow { public string name, texture, colour; public float metallic, smoothness, glow; }
        [System.Serializable] class MaterialList { public MaterialRow[] materials; }

        /// <summary>Makes one material for each row of materials.json, which BlenderSources/props.py writes.</summary>
        static void MakeMaterials()
        {
            var list = JsonUtility.FromJson<MaterialList>(File.ReadAllText("Assets/Editor/materials.json"));
            foreach (var row in list.materials)
            {
                string path = $"{MaterialFolder}/{row.name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Standard")), path);
                m.color = Kit.Hex(row.colour);
                m.SetFloat("_Metallic", row.metallic);
                m.SetFloat("_Glossiness", row.smoothness);
                if (row.texture != "")
                {
                    m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{row.texture}.png");
                    var bumps = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{row.texture}_n.png");
                    if (bumps) { m.SetTexture("_BumpMap", bumps); m.EnableKeyword("_NORMALMAP"); }
                    // The colour texture's alpha holds how shiny each spot is
                    m.SetFloat("_SmoothnessTextureChannel", 1);
                    m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                    m.SetFloat("_GlossMapScale", Mathf.Clamp01(row.smoothness));
                }
                if (row.glow > 0)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Kit.Hex(row.colour) * row.glow);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>A soft picture of a bright room for metal and glazed things to reflect.</summary>
        static Cubemap MakeReflection()
        {
            const string Path = "Assets/Textures/Reflection.asset";
            const int Size = 64;
            var cube = new Cubemap(Size, TextureFormat.RGBA32, true);
            Color floor = Kit.Hex("#6b5644"), wall = Kit.Hex("#a89c88"), sky = Kit.Hex("#dfe6e4");
            foreach (CubemapFace face in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ })
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + .5f) / Size * 2 - 1, v = 1 - (y + .5f) / Size * 2;
                        Color c;
                        if (face == CubemapFace.PositiveY) c = Mathf.Abs(u) < .45f && Mathf.Abs(v) < .7f ? Color.white : sky;
                        else if (face == CubemapFace.NegativeY) c = floor;
                        else
                        {
                            c = v < 0 ? Color.Lerp(wall, floor, -v * 1.4f) : Color.Lerp(wall, sky, v);
                            if (Mathf.Abs(Mathf.Abs(u) - .45f) < .22f && v > .05f && v < .75f) c = Color.white; // windows
                        }
                        cube.SetPixel(face, x, y, c);
                    }
            cube.Apply(true);
            cube.SmoothEdges(2);
            var old = AssetDatabase.LoadAssetAtPath<Cubemap>(Path);
            if (old) { EditorUtility.CopySerialized(cube, old); return old; }
            AssetDatabase.CreateAsset(cube, Path);
            return cube;
        }
    }
}
