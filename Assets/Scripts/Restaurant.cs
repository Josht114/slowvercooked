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
            Kit.Model("Building", transform);
            Kit.Model("Ground", transform);
            var trees = new[] { new Vector3(-13.2f, 1.15f, 3), new Vector3(-13.8f, .95f, -4), new Vector3(18, 1.2f, 5), new Vector3(18.3f, 1, -5), new Vector3(-5, 1.15f, 10), new Vector3(5, .95f, 10.5f) };
            for (int i = 0; i < trees.Length; i++) // y is the size
                Kit.Model("Tree", transform, trees[i].x, -.06f, trees[i].z, i * 67).localScale *= trees[i].y;
        }

        void BuildKitchen()
        {
            var gear = new[] { "Grill", "Pot", "Oven" };
            for (int i = 0; i < 6; i++)
            {
                var dish = (Dish)(i / 2);
                var s = Kit.Group($"{dish} station {i % 2 + 1}", transform, -8.2f + i * 2.6f, 0, 5).gameObject.AddComponent<Station>();
                s.dish = dish;
                s.neededLevel = i % 2 + 1;
                stations.Add(s);
                Kit.Model("Counter", s.transform);
                s.gear = Kit.Group("Gear", s.transform, 0, 1.05f, 0);
                Kit.Model(gear[(int)dish], s.gear);
                if (dish == Dish.Burger) s.cookSpot = s.readySpot = new Vector3(0, .283f, .2f);
                if (dish == Dish.Soup) s.readySpot = new Vector3(0, 0, -.43f);
                if (dish == Dish.Pizza) { s.cookSpot = new Vector3(0, .1f, -.4f); s.readySpot = new Vector3(0, .095f, -.46f); }
            }
            bin = Kit.Model("Bin", transform, 8.6f, 0, 4.9f);
        }

        void BuildTables()
        {
            foreach (float z in new[] { .3f, -3.9f })
                foreach (float x in new[] { -2f, 2f, -6f, 6f })
                {
                    var t = Kit.Group($"Table {tables.Count + 1}", transform, x, 0, z);
                    tables.Add(t.gameObject.AddComponent<Table>());
                    Kit.Model("Table", t);
                    Kit.Model("Chair", t, 0, .02f, 1.15f);
                }
        }

        void BuildDecor()
        {
            var plants = Kit.Group("Plants", transform);
            var spots = new[] { (-9.35f, 1.4f), (-9.35f, -6f), (9.4f, -6f), (9.4f, 1.2f) };
            for (int i = 0; i < 4; i++) Kit.Model("Plant", plants, spots[i].Item1, .02f, spots[i].Item2, i * 80);
            decor.Add(plants.gameObject);
            foreach (var name in new[] { "Pictures", "Carpet", "FairyLights" }) decor.Add(Kit.Model(name, transform).gameObject);

            var st = Kit.Group("Golden sloth statue", transform, 9, .02f, -4);
            statue = st.gameObject;
            Kit.Model("Pedestal", st);
            var sloth = Person.Create("Sloth", new Look { model = "Sloth" }, st);
            sloth.MakeStatue();
            sloth.transform.localPosition = new Vector3(0, .7f, 0);
            sloth.transform.localRotation = Quaternion.Euler(0, 180, 0);
            DestroyImmediate(sloth);
        }
    }
}
