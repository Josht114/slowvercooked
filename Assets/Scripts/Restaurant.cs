using System.Collections.Generic;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>
    /// The building and everything fixed in it. The scene builder creates it once and saves it in the
    /// scene, so it can be looked at and adjusted in the editor. The camera looks towards +z.
    /// </summary>
    public class Restaurant : MonoBehaviour
    {
        public const float FrontZ = 4;      // front edge of the kitchen counter
        public const float AisleZ = -1.72f; // customers walk in along this line

        public List<Station> stations = new List<Station>();
        public List<Table> tables = new List<Table>();  // in the order they are bought
        public List<GameObject> decor = new List<GameObject>(); // one per decoration level
        public GameObject statue;
        public Transform bin;

        /// <summary>Shows only what has been bought.</summary>
        public void Show(SaveData s)
        {
            for (int i = 0; i < tables.Count; i++) tables[i].gameObject.SetActive(i < s.Level(Up.Table));
            for (int i = 0; i < decor.Count; i++) decor[i].SetActive(i < s.Level(Up.Decor));
            foreach (var st in stations) st.gear.gameObject.SetActive(s.Level(st.dish.Upgrade()) >= st.neededLevel);
            statue.SetActive(s.Level(Up.Statue) > 0);
        }

        public static Restaurant Build()
        {
            var r = new GameObject("Restaurant").AddComponent<Restaurant>();
            r.BuildShell();
            r.BuildKitchen();
            r.BuildTables();
            r.BuildDecor();
            return r;
        }

        void BuildShell()
        {
            var g = Kit.Group("Building", transform);
            Kit.Box(g, "#86b27a", 0, -.35f, 0, 90, .2f, 70);
            Kit.Box(g, "#cfc4b0", 13.5f, -.2f, 0, 4.5f, .1f, 70);
            Kit.Box(g, "#8a5a3a", 0, -.17f, -.3f, 20.6f, .3f, 13.2f);
            for (int x = 0; x < 20; x++)
                for (int z = 0; z < 4; z++)
                    Kit.Box(g, (x + z) % 2 == 0 ? "#f3ead6" : "#6fa79b", x - 9.5f, 0, 2.5f + z, 1, .04f, 1);
            for (int i = 0; i < 9; i++) Kit.Box(g, i % 2 == 0 ? "#c0844f" : "#c98f5c", 0, 0, 1.52f - i * .955f, 20, .04f, .94f);
            Kit.Box(g, "#f2d9ae", 0, 1.7f, 6.15f, 20.6f, 3.4f, .3f);
            Kit.Box(g, "#6fa79b", 0, 1.75f, 5.97f, 20, 1.3f, .06f);
            Kit.Box(g, "#ecca97", -10.15f, 1.7f, -.3f, .3f, 3.4f, 12.6f);
            Kit.Box(g, "#d8432e", 0, .27f, -6.75f, 20.6f, .55f, .3f);
            Kit.Box(g, "#d8432e", 10.15f, .27f, 2.65f, .3f, .55f, 6.7f);
            Kit.Box(g, "#d8432e", 10.15f, .27f, -4.65f, .3f, .55f, 3.9f);
            foreach (float z in new[] { -.75f, -2.7f }) Kit.Box(g, "#7a4526", 10.15f, 1.3f, z, .36f, 2.6f, .36f);
            Kit.Box(g, "#7a4526", 10.15f, 2.7f, AisleZ, .42f, .4f, 2.4f);
            Kit.Box(g, "#d8432e", 9, .03f, AisleZ, 1.6f, .05f, 1.5f);

            var trees = new[] { new Vector3(-13, 1.2f, 3), new Vector3(-13.5f, 1, -4), new Vector3(17.5f, 1.3f, 5), new Vector3(17.8f, 1.1f, -5), new Vector3(-5, 1.2f, 9.5f), new Vector3(5, 1, 10) };
            foreach (var t in trees) // y is the size
            {
                var tree = Kit.Group("Tree", g, t.x, -.3f, t.z);
                tree.localScale = Vector3.one * t.y;
                Kit.Disc(tree, "#7a4f33", 0, .8f, 0, .22f, 1.6f);
                Kit.Ball(tree, "#4f9160", 0, 2.5f, 0, 1.2f);
                Kit.Ball(tree, "#62a56d", .7f, 2, -.4f, .8f);
            }
        }

        void BuildKitchen()
        {
            for (int i = 0; i < 6; i++)
            {
                var dish = (Dish)(i / 2);
                var s = Kit.Group($"{dish} station {i % 2 + 1}", transform, -8.2f + i * 2.6f, 0, 5).gameObject.AddComponent<Station>();
                s.dish = dish;
                s.neededLevel = i % 2 + 1;
                stations.Add(s);
                Kit.Box(s.transform, "#a9643a", 0, .47f, 0, 2.45f, .95f, 1.5f);
                Kit.Box(s.transform, "#f3ead6", 0, 1, 0, 2.55f, .1f, 1.6f);
                var g = s.gear = Kit.Group("Gear", s.transform, 0, 1.05f, 0);
                s.foodSpot = new Vector3(0, .12f, -.1f);
                if (dish == Dish.Burger)
                {
                    Kit.Box(g, "#33363b", 0, .06f, 0, 1.4f, .12f, 1);
                    for (int b = -3; b < 4; b++) Kit.Box(g, "#6b7078", b * .18f, .13f, 0, .05f, .03f, .9f);
                }
                else if (dish == Dish.Soup)
                {
                    Kit.Disc(g, "#33363b", 0, .03f, 0, .5f, .06f);
                    Kit.Disc(g, "#c4482f", 0, .36f, 0, .47f, .6f);
                    Kit.Disc(g, "#ee8a32", 0, .67f, 0, .42f, .03f);
                    foreach (int side in new[] { -1, 1 }) Kit.Box(g, "#33363b", side * .56f, .5f, 0, .2f, .08f, .16f);
                    s.foodSpot = new Vector3(0, .7f, 0);
                }
                else
                {
                    Kit.Ball(g, "#b5563a", 0, 0, .1f, .95f, 1, 1, .75f);
                    Kit.Box(g, "#2b1a14", 0, .27f, -.58f, .85f, .5f, .2f);
                    Kit.Box(g, "#ff8a2a", 0, .12f, -.68f, .6f, .14f, .06f, true);
                    Kit.Disc(g, "#8a3f2a", 0, 1.1f, .2f, .14f, .6f);
                    s.foodSpot = new Vector3(0, 0, -.68f);
                }
            }
            bin = Kit.Group("Bin", transform, 8.6f, 0, 4.9f);
            Kit.Disc(bin, "#5c6b73", 0, .5f, 0, .46f, 1);
            Kit.Disc(bin, "#3f4a50", 0, 1.04f, 0, .54f, .1f);
        }

        void BuildTables()
        {
            foreach (float z in new[] { .3f, -3.9f })
                foreach (float x in new[] { -2f, 2f, -6f, 6f })
                {
                    var t = Kit.Group($"Table {tables.Count + 1}", transform, x, 0, z);
                    tables.Add(t.gameObject.AddComponent<Table>());
                    Kit.Disc(t, "#fff6e4", 0, .85f, 0, .85f, .1f);
                    Kit.Disc(t, "#d8432e", 0, .79f, 0, .88f, .05f);
                    Kit.Disc(t, "#7a4526", 0, .4f, 0, .1f, .75f);
                    Kit.Disc(t, "#7a4526", 0, .05f, 0, .43f, .06f);
                    Kit.Box(t, "#6fa79b", 0, .42f, 1.15f, .6f, .1f, .6f);
                    Kit.Box(t, "#7a4526", 0, .8f, 1.45f, .6f, .7f, .1f);
                    foreach (int sx in new[] { -1, 1 })
                        foreach (int sz in new[] { -1, 1 })
                            Kit.Box(t, "#7a4526", sx * .24f, .2f, 1.15f + sz * .24f, .08f, .4f, .08f);
                }
        }

        void BuildDecor()
        {
            var names = new[] { "Plants", "Pictures", "Carpet", "Fairy lights" };
            var g = new Transform[4];
            for (int i = 0; i < 4; i++) { g[i] = Kit.Group(names[i], transform); decor.Add(g[i].gameObject); }

            foreach (var (x, z) in new[] { (-9.3f, 1.5f), (-9.3f, -6f), (9.3f, -6f), (9.3f, 1.5f) })
            {
                Kit.Disc(g[0], "#d8432e", x, .28f, z, .3f, .55f);
                for (int i = 0; i < 6; i++) Kit.Ball(g[0], i % 2 == 0 ? "#62a56d" : "#4f9160", x + Mathf.Cos(i) * .22f, .8f + i * .12f, z + Mathf.Sin(i) * .22f, .22f, 1, 1.4f, 1);
            }
            var art = new[] { ("#6fa79b", "#e9a21f"), ("#d8432e", "#fff6e4"), ("#e9a21f", "#3b2417") };
            for (int i = 0; i < 3; i++)
            {
                float z = 1 - i * 2.8f;
                Kit.Box(g[1], "#7a4526", -9.95f, 2, z, .1f, 1.3f, 1.7f);
                Kit.Box(g[1], art[i].Item1, -9.93f, 2, z, .12f, 1.1f, 1.5f);
                Kit.Ball(g[1], art[i].Item2, -9.87f, 2, z, .36f, .1f, 1, 1);
            }
            Kit.Box(g[2], "#a83a3a", -.6f, .035f, AisleZ, 17.5f, .03f, 1.3f);
            foreach (int s in new[] { -1, 1 }) Kit.Box(g[2], "#e9a21f", -.6f, .037f, AisleZ + s * .5f, 17.5f, .032f, .08f);
            var bulbs = new[] { "#ffd76a", "#ff9d6a", "#9be0c8" };
            for (int i = 0; i < 21; i++) Kit.Ball(g[3], bulbs[i % 3], -9.5f + i * .95f, 3 - Mathf.Abs(Mathf.Sin(i * .63f)) * .35f, 5.8f, .11f, 1, 1, 1, true);

            var st = Kit.Group("Golden sloth statue", transform, 9, 0, -4);
            statue = st.gameObject;
            Kit.Box(st, "#f3ead6", 0, .35f, 0, 1, .7f, 1);
            var sloth = Person.Create("Sloth", new Look { skin = "#e9a21f", top = "#e9a21f", legs = "#e9a21f", hat = Person.ChefHat, sloth = true }, st);
            sloth.transform.localPosition = new Vector3(0, .7f, 0);
            sloth.transform.localRotation = Quaternion.Euler(0, 180, 0);
            sloth.MakeStatue();
            DestroyImmediate(sloth);
        }
    }
}
