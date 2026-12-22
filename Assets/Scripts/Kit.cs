using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>Builds everything in the game out of Unity's simple shapes and flat colours.</summary>
    public static class Kit
    {
        /// <summary>Set by the scene builder so materials are saved as assets.</summary>
        public static Func<string, Material, Material> SaveMaterial;

        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static readonly Dictionary<PrimitiveType, Mesh> Meshes = new Dictionary<PrimitiveType, Mesh>();

        // CreatePrimitive needs these in a build, so keep them from being stripped out
#pragma warning disable 0169
        static BoxCollider keepBox; static SphereCollider keepSphere; static CapsuleCollider keepCapsule;
#pragma warning restore 0169

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearCache() { Mats.Clear(); Meshes.Clear(); }

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static Material Mat(string hex, bool glow = false)
        {
            string key = (glow ? "Glow " : "Colour ") + hex.TrimStart('#');
            return Make(key, glow ? "Glow" : "Base", m =>
            {
                m.color = Hex(hex);
                if (glow) m.SetColor("_EmissionColor", Hex(hex) * .8f);
            });
        }

        public static Material Gold() => Make("Gold", "Glow", m =>
        {
            m.color = Hex("#f0b429");
            m.SetColor("_EmissionColor", Hex("#5a3600"));
            m.SetFloat("_Metallic", .4f);
            m.SetFloat("_Glossiness", .7f);
        });

        static Material Make(string key, string source, Action<Material> set)
        {
            if (Mats.TryGetValue(key, out var m) && m) return m;
            m = new Material(Resources.Load<Material>(source)) { name = key };
            set(m);
            if (SaveMaterial != null) m = SaveMaterial(key, m);
            return Mats[key] = m;
        }

        static Mesh GetMesh(PrimitiveType type)
        {
            if (Meshes.TryGetValue(type, out var mesh) && mesh) return mesh;
            var temp = GameObject.CreatePrimitive(type);
            mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.DestroyImmediate(temp);
            return Meshes[type] = mesh;
        }

        public static Transform Group(string name, Transform parent, float x = 0, float y = 0, float z = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x, y, z);
            return t;
        }

        static Transform Shape(PrimitiveType type, Transform parent, string hex, Vector3 pos, Vector3 scale, bool glow)
        {
            var t = Group(type.ToString(), parent, pos.x, pos.y, pos.z);
            t.localScale = scale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = GetMesh(type);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Mat(hex, glow);
            return t;
        }

        public static Transform Box(Transform p, string hex, float x, float y, float z, float w, float h, float d, bool glow = false)
            => Shape(PrimitiveType.Cube, p, hex, new Vector3(x, y, z), new Vector3(w, h, d), glow);

        public static Transform Disc(Transform p, string hex, float x, float y, float z, float radius, float height)
            => Shape(PrimitiveType.Cylinder, p, hex, new Vector3(x, y, z), new Vector3(radius * 2, height / 2, radius * 2), false);

        public static Transform Ball(Transform p, string hex, float x, float y, float z, float radius, float sx = 1, float sy = 1, float sz = 1, bool glow = false)
            => Shape(PrimitiveType.Sphere, p, hex, new Vector3(x, y, z), new Vector3(sx, sy, sz) * radius * 2, glow);

        public static Transform Pill(Transform p, string hex, float x, float y, float z, float radius, float height)
            => Shape(PrimitiveType.Capsule, p, hex, new Vector3(x, y, z), new Vector3(radius * 2, height / 2, radius * 2), false);

        static Transform Plate(Transform parent, string name, float x, float y, float z)
        {
            var g = Group(name, parent, x, y, z);
            Disc(g, "#fffdf5", 0, .02f, 0, .24f, .04f);
            Disc(g, "#fffdf5", 0, .045f, 0, .36f, .03f);
            return g;
        }

        public static GameObject DishModel(Dish dish, Transform parent, float x = 0, float y = 0, float z = 0)
        {
            Transform g;
            if (dish == Dish.Soup)
            {
                g = Group("Soup", parent, x, y, z);
                Disc(g, "#fffdf5", 0, .03f, 0, .2f, .06f);
                Disc(g, "#fffdf5", 0, .15f, 0, .33f, .2f);
                Disc(g, "#ee8a32", 0, .25f, 0, .28f, .02f);
                Ball(g, "#4f9160", .09f, .26f, .05f, .05f);
                Ball(g, "#fff0c9", -.08f, .26f, -.05f, .05f);
                return g.gameObject;
            }
            g = Plate(parent, dish.ToString(), x, y, z);
            if (dish == Dish.Burger)
            {
                Disc(g, "#d99a4b", 0, .1f, 0, .22f, .08f);
                Disc(g, "#5d3422", 0, .17f, 0, .24f, .07f);
                Disc(g, "#69b04f", 0, .22f, 0, .27f, .03f);
                Ball(g, "#e0a352", 0, .26f, 0, .24f, 1, .7f, 1);
            }
            else
            {
                Disc(g, "#d99a4b", 0, .09f, 0, .39f, .06f);
                Disc(g, "#f6c944", 0, .125f, 0, .33f, .02f);
                for (int i = 0; i < 5; i++) Disc(g, "#c93a28", Mathf.Cos(i * 1.257f) * .19f, .14f, Mathf.Sin(i * 1.257f) * .19f, .07f, .02f);
            }
            return g.gameObject;
        }

        public static GameObject BurntModel(Transform parent, float x, float y, float z)
        {
            var g = Plate(parent, "Burnt dish", x, y, z);
            Ball(g, "#241a16", 0, .15f, 0, .24f, 1, .6f, 1);
            return g.gameObject;
        }

        public static GameObject DirtyModel(Transform parent, float x, float y, float z)
        {
            var g = Plate(parent, "Dirty plate", x, y, z);
            Ball(g, "#8a5a3a", .08f, .07f, .05f, .09f, 1, .4f, 1);
            Ball(g, "#d8432e", -.1f, .07f, -.04f, .06f, 1, .4f, 1);
            return g.gameObject;
        }
    }
}
