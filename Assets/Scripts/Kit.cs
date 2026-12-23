using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>
    /// Loads the models and materials. The models are made by the scripts in BlenderSources; each of their
    /// materials is called MAT_ plus the name of a material in Resources/Materials.
    /// </summary>
    public static class Kit
    {
        /// <summary>Set by the scene builder so models stay linked to their files.</summary>
        public static Func<GameObject, Transform, GameObject> Spawn;

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCache() => Mats.Clear();

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        /// <summary>A material by name, optionally recoloured.</summary>
        public static Material Mat(string name, string tint = null)
        {
            string key = name + tint;
            if (Mats.TryGetValue(key, out var m) && m) return m;
            m = Resources.Load<Material>("Materials/" + name);
            if (!m) { Debug.LogError("Missing material " + name); return null; }
            if (tint != null) m = new Material(m) { name = key, color = Hex(tint) };
            return Mats[key] = m;
        }

        public static Transform Group(string name, Transform parent, float x = 0, float y = 0, float z = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, z);
            return t;
        }

        /// <summary>
        /// Adds a model. Models face +z when they arrive; turn is how far to rotate them.
        /// Scenery and furniture use 180, so their fronts face the camera.
        /// </summary>
        public static Transform Model(string name, Transform parent, float x = 0, float y = 0, float z = 0, float turn = 180, Func<string, string> tint = null)
        {
            var file = Resources.Load<GameObject>("Models/" + name);
            var t = (Spawn != null ? Spawn(file, parent) : UnityEngine.Object.Instantiate(file, parent)).transform;
            t.name = file.name;
            t.localPosition = new Vector3(x, y, z);
            t.localRotation = Quaternion.Euler(0, turn, 0) * file.transform.localRotation;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string material = mats[i].name.Substring("MAT_".Length);
                    mats[i] = Mat(material, tint?.Invoke(material));
                }
                r.sharedMaterials = mats;
            }
            return t;
        }

        public static GameObject DishModel(Dish dish, Transform parent, float x = 0, float y = 0, float z = 0)
            => Model(dish.ToString(), parent, x, y, z).gameObject;
    }
}
