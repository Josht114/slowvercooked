using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>
    /// The building and everything fixed in it. The scene builder creates it once and saves it in the
    /// scene, so it can be looked at and adjusted in the editor. The camera looks towards +z.
    /// The dining room is at the front, with the kitchen and the storeroom behind it.
    /// </summary>
    public class Restaurant : MonoBehaviour
    {
        // The same numbers as Building in BlenderSources/props.py
        public const float West = -11, East = 11, Back = 8.3f, Divide = 2.5f, StoreWall = 6.3f;
        const float SmallKitchen = -8.3f; // west end of the kitchen until it is made bigger
        const float StallX = 15.6f, StallZ = .4f, ShopFront = 5.2f;
        const float StreetEast = 62; // where the street past the coffee shop ends
        // The coffee shop. Its walls use the same numbers as CafeNew in BlenderSources/props.py
        public const float CafeX = 42.5f, CafeWide = 4.9f, CafeFront = -3.9f, CafeBack = 5.4f;
        const float CafeDoor = CafeX + 1.25f, CafeCounter = 4.4f;
        static float ShopX(int i) => 14.7f + i * 3.85f;
        static readonly Vector2[] Benches = { new Vector2(20, 1.7f), new Vector2(27, 1.7f), new Vector2(31.9f, 1.7f) };
        static readonly Vector2[] Lamps = { new Vector2(18.9f, 2.4f), new Vector2(28.1f, 2.4f), new Vector2(18.9f, -5.6f), new Vector2(28.1f, -5.6f), new Vector2(35.2f, -5.6f) };
        static readonly Vector2[] FlowerBoxes = { new Vector2(23.5f, -5.6f), new Vector2(31.9f, -5.6f), new Vector2(23.5f, 2.6f) };
        static IEnumerable<Vector2> Circle(float x, float z, float r) => Enumerable.Range(0, 8).Select(i => new Vector2(x + Mathf.Cos(i * Mathf.PI / 4) * r, z + Mathf.Sin(i * Mathf.PI / 4) * r));
        const float FrontSmall = -3.1f, FrontBig = -6.2f;
        public const float AisleZ = -1.72f; // customers walk in along this line
        const float Counter = 7.3f, Pass = 3.2f; // middles of the back counter and of the one in the dividing wall

        public List<Fixture> fixtures = new List<Fixture>(); // everything that can be used
        public List<Table> tables = new List<Table>();       // in the order they are bought
        public List<GameObject> decor = new List<GameObject>(); // one per decoration level
        public List<Table> cafeTables = new List<Table>();   // in the order they are bought
        public Fixture sink, rack, bin, boxes, cupboard;
        public GameObject statue, frontWall, extension, extraPlants, kitchenSmall, kitchenBig, belt, signOpen, signClosed;
        public GameObject cafe, cafeOld, cafeSignOpen, cafeSignClosed; // the coffee shop, and what it is until you buy it
        public GameObject[] kitchenPictures; // one for each size of kitchen
        public GameObject[] storageModels; // fridge, walk-in fridge, freezer, walk-in freezer, wine cupboard, wine cellar

        /// <summary>Shows only what has been bought.</summary>
        public void Show(SaveData s)
        {
            for (int i = 0; i < tables.Count; i++) tables[i].gameObject.SetActive(i < s.Level(Up.Table));
            cafe.SetActive(s.HasCafe);
            cafeOld.SetActive(!s.HasCafe);
            cafeSignOpen.SetActive(s.cafeOpen);
            cafeSignClosed.SetActive(!s.cafeOpen);
            for (int i = 0; i < cafeTables.Count; i++) cafeTables[i].gameObject.SetActive(i < s.Level(Up.CafeTable));
            for (int i = 0; i < decor.Count; i++) decor[i].SetActive(i < s.Level(Up.Decor));
            foreach (var f in fixtures) if (f.gear) f.gear.gameObject.SetActive(s.Level(f.need) >= f.needLevel);
            bool big = s.Level(Up.Dining) > 0;
            frontWall.SetActive(!big);
            extension.SetActive(big);
            extraPlants.SetActive(big);
            bool roomy = s.Level(Up.Kitchen) > 0;
            kitchenSmall.SetActive(!roomy);
            kitchenBig.SetActive(roomy);
            for (int i = 0; i < 2; i++) kitchenPictures[i].SetActive(s.Level(Up.Decor) > 1 && roomy == (i == 1));
            belt.SetActive(s.Level(Up.Belt) > 0);
            statue.SetActive(s.Level(Up.Statue) > 0);
            var ups = new[] { Up.Fridge, Up.Freezer, Up.Wine };
            for (int i = 0; i < 6; i++) storageModels[i].SetActive(s.Level(ups[i / 2]) == i % 2 + 1);
        }

        public void ShowSign(bool open) { signOpen.SetActive(open); signClosed.SetActive(!open); }

        /// <summary>Everything people have to walk round.</summary>
        public List<Rect> Obstacles(SaveData s)
        {
            var list = new List<Rect>();
            void Wall(float x0, float z0, float x1, float z1) => list.Add(Rect.MinMaxRect(x0, z0, x1, z1));
            void Box(float x, float z, float w, float d) => list.Add(new Rect(x - w / 2, z - d / 2, w, d));
            float front = s.Level(Up.Dining) > 0 ? FrontBig : FrontSmall;
            Wall(West - 1, front - .3f, East + .3f, front);
            Wall(West - 1, front, West, Back);
            Wall(West - 1, Back, East + .3f, Back + 1);
            Wall(East, -.9f, East + .3f, Back);
            Wall(East, front, East + .3f, -2.55f);
            Box(11.78f, -.62f, .86f, .1f);
            Box(11.78f, -2.83f, .86f, .1f);
            // Dividing wall, with its three doorways
            var edges = new[] { West, -4.85f, -3.15f, 3.15f, 4.85f, 7.65f, 9.35f, East };
            for (int i = 0; i < 8; i += 2) Wall(edges[i], Divide - .15f, edges[i + 1], Divide + .15f);
            Wall(StoreWall - .15f, Divide, StoreWall + .15f, 4.55f);
            Wall(StoreWall - .15f, 6.25f, StoreWall + .15f, Back);
            // Kitchen
            Wall(West, Counter - .8f, 4.7f, Back);
            Wall(-10.9f, 2.4f, -5.7f, Pass + .8f);
            Wall(-2.6f, 2.4f, 2.6f, Pass + .8f);
            Box(5.6f, 3.1f, .8f, .8f);
            if (s.Level(Up.Kitchen) > 0) Wall(West, 3.95f, West + 1.6f, 6.55f);
            else Wall(West - 1, Divide - .15f, SmallKitchen, Back);
            if (s.Level(Up.Belt) > 0) Box(0, 2.15f, 5, .45f);
            // Storeroom
            Box(7.85f, 7.9f, 2.6f, .7f);
            if (s.Level(Up.Fridge) > 0) Box(10.1f, 7.8f, 1.75f, .9f);
            if (s.Level(Up.Freezer) > 0) Box(10.5f, 5.4f, .9f, 2.2f);
            if (s.Level(Up.Wine) > 0) Box(10.2f, 2.95f, 1.4f, .6f);
            Box(6.9f, 3, .8f, .6f);
            // Dining room
            for (int i = 0; i < s.Level(Up.Table); i++)
            {
                Box(tables[i].Pos.x, tables[i].Pos.y, 1.6f, 1.6f);
                Box(tables[i].Pos.x, tables[i].Pos.y + 1.2f, .5f, .5f);
            }
            Box(10.3f, .6f, .7f, .6f);
            Box(10.5f, -2.8f, .4f, .4f);
            if (s.Level(Up.Statue) > 0) Box(-10.2f, AisleZ, 1, 1);
            if (s.Level(Up.Decor) > 0)
            {
                Box(-10.45f, 1.9f, .6f, .6f);
                if (front == FrontBig) { Box(-10.45f, -5.6f, .6f, .6f); Box(10.45f, -5.6f, .6f, .6f); }
            }
            // The town square
            Box(StallX, StallZ, 3.6f, 1);
            Wall(East, 5, 12.9f, 10);
            Wall(12.7f, ShopFront, CafeX - CafeWide, 10);
            for (int i = 0; i < 6; i++) foreach (float side in new[] { -1.25f, 1.25f }) Box(ShopX(i) + side, ShopFront - .4f, .9f, .6f);
            foreach (var p in Circle(23.5f, -1, 1.1f)) Box(p.x, p.y, 1, 1);
            foreach (var p in Benches) Box(p.x, p.y, 1.7f, .6f);
            foreach (var p in Lamps) Box(p.x, p.y, .3f, .3f);
            foreach (var p in FlowerBoxes) Box(p.x, p.y, 1.5f, .5f);
            // The edge of the world
            Wall(StreetEast, -9, StreetEast + 1, 10);
            Wall(East, -7.5f, StreetEast + 1, -6.7f);
            // The coffee shop
            float west = CafeX - CafeWide, east = CafeX + CafeWide;
            Wall(east + .3f, CafeFront - .3f, StreetEast + 1, 10);
            if (!s.HasCafe)
            {
                Wall(west - .3f, CafeFront - .5f, east + .3f, 10);
                Box(CafeX - 1.6f, -4.7f, 1.4f, .3f);
                return list;
            }
            Wall(west - .3f, CafeFront - .3f, west, 10);
            Wall(east, CafeFront - .3f, east + .3f, 10);
            Wall(west, CafeBack, east, 10);
            Wall(west, CafeFront - .3f, CafeDoor - .85f, CafeFront);
            Wall(CafeDoor + .85f, CafeFront - .3f, east, CafeFront);
            Wall(west, CafeCounter - .8f, CafeX + .4f, CafeBack);
            Box(cupboard.Pos.x, cupboard.Pos.y, 2.6f, .7f);
            Box(CafeX + 4.35f, 4.8f, .8f, .8f);
            Box(CafeX + 4.4f, 2.7f, .8f, .6f);
            Box(CafeDoor + 1.9f, CafeFront - .7f, .4f, .4f);
            Box(CafeX - 4.4f, -3.4f, .6f, .6f);
            for (int i = 0; i < s.Level(Up.CafeTable); i++)
            {
                Box(cafeTables[i].Pos.x, cafeTables[i].Pos.y, 1.25f, 1.25f);
                Box(cafeTables[i].Pos.x, cafeTables[i].Pos.y + 1.2f, .5f, .5f);
            }
            return list;
        }

        /* ---------- Building it ---------- */

        public static Restaurant Build()
        {
            var r = new GameObject("Restaurant").AddComponent<Restaurant>();
            r.BuildShell();
            r.BuildKitchen();
            r.BuildStoreroom();
            r.BuildTables();
            r.BuildDecor();
            r.BuildSquare();
            r.BuildCafe();
            r.fixtures.AddRange(r.tables);
            r.fixtures.AddRange(r.cafeTables);
            return r;
        }

        void BuildShell()
        {
            Kit.Model("Building", transform);
            Kit.Model("Ground", transform);
            frontWall = Kit.Model("FrontWall", transform).gameObject;
            extension = Kit.Model("Extension", transform).gameObject;
            var trees = new[] { new Vector3(-14.4f, 1.15f, 4), new Vector3(-15, .95f, -5), new Vector3(51.6f, 1.2f, 6), new Vector3(52.5f, 1, -1.2f), new Vector3(-6, 1.15f, 12.5f), new Vector3(5, .95f, 13) };
            for (int i = 0; i < trees.Length; i++) // y is the size
                Kit.Model("Tree", transform, trees[i].x, -.06f, trees[i].z, i * 67).localScale *= trees[i].y;
        }

        Fixture Place(string name, Fix kind, float x, float z, Vector2 stand, Vector3 itemSpot = default)
        {
            var f = Kit.Group(name, transform, x, 0, z).gameObject.AddComponent<Fixture>();
            f.kind = kind;
            f.stand = f.front = stand;
            f.itemSpot = itemSpot;
            fixtures.Add(f);
            return f;
        }

        void BuildKitchen()
        {
            // The west end, which is added when the kitchen is made bigger
            kitchenSmall = Kit.Model("KitchenSmall", transform).gameObject;
            var big = Kit.Group("Bigger kitchen", transform);
            kitchenBig = big.gameObject;
            Kit.Model("KitchenBig", big);
            for (int i = 0; i < 6; i++)
            {
                var cooker = (Cooker)(i / 2);
                float x = i == 5 ? -9.6f : -7 + i * 2.6f; // the second oven only fits in the bigger kitchen
                Kit.Model("Counter", i == 5 ? big : transform, x, 0, Counter);
                var f = Place($"{cooker} {i % 2 + 1}", Fix.Cooker, x, Counter, new Vector2(i == 5 ? -8.9f : x, 6.1f));
                f.cooker = cooker;
                f.need = new[] { Up.Grill, Up.Soup, Up.Pizza }[i / 2];
                f.needLevel = i % 2 + 1;
                f.reach = 1.7f;
                f.ring = .7f;
                f.gear = Kit.Group("Gear", f.transform, 0, 1.05f, 0);
                Kit.Model(cooker.ToString(), f.gear);
                f.itemSpot = cooker == Cooker.Grill ? new Vector3(0, 1.333f, .2f) : cooker == Cooker.Pot ? new Vector3(0, 1.05f, -.5f) : new Vector3(0, 1.15f, -.4f);
            }
            // Every free stretch of worktop: between the cookers, and where a cooker hasn't been bought yet
            void Worktop(float x, float z, Vector2 stand, Vector3 spot, bool roomy, Fixture later = null)
            {
                var f = Place("Worktop", Fix.Spot, x, z, stand, spot);
                f.reach = 1.6f;
                f.ring = .4f;
                f.later = later;
                if (roomy) { f.need = Up.Kitchen; f.needLevel = 1; }
            }
            var onBack = new Vector3(0, 1.05f, -.25f);
            foreach (var f in fixtures.Where(f => f.kind == Fix.Cooker && f.name != "Grill 1").ToList()) Worktop(f.Pos.x, Counter, f.stand, onBack, f.Pos.x < -9, f);
            foreach (float x in new[] { -8.2f, -5.7f, -3.1f, -.5f, 2.1f }) Worktop(x, Counter, new Vector2(x, 6.1f), onBack, x < -8);
            foreach (float x in new[] { -9.5f, -8.7f }) Worktop(x, Pass, new Vector2(-8.7f, 4.4f), new Vector3(0, 1.05f, 0), true);

            Kit.Model("Shelf", transform, 5.45f, 0, Back - .2f).localScale = Vector3.one * .62f;

            // The counters in the dividing wall face the kitchen
            foreach (float x in new[] { -9.6f, -7, -1.3f, 1.3f }) Kit.Model("Counter", x < -9 ? big : transform, x, 0, Pass, 0);
            sink = Place("Sink", Fix.Sink, -7.5f, Pass, new Vector2(-7.5f, 4.4f));
            Kit.Model("Sink", sink.transform, 0, 1.05f, 0, 0).localScale *= .9f;
            rack = Place("Plate rack", Fix.Rack, -6.25f, Pass, new Vector2(-6.25f, 4.4f));
            Kit.Model("Rack", rack.transform, 0, 1.05f, 0, 0);
            foreach (float x in new[] { -2.2f, 2.2f }) AddBoard(x);
            foreach (float x in new[] { -1.32f, -.44f, .44f, 1.32f })
            {
                var f = Place("Pass", Fix.Spot, x, Pass, new Vector2(x, 4.4f), new Vector3(0, 1.05f, 0));
                f.pass = true;
                f.front = new Vector2(Mathf.Clamp(x, -1.1f, 1.1f), 1.65f);
                f.reach = 1.65f;
                f.ring = .4f;
            }
            foreach (var f in new[] { sink, rack }) f.reach = 1.6f;

            bin = Place("Bin", Fix.Bin, 5.6f, 3.1f, new Vector2(5.4f, 4));
            Kit.Model("Bin", bin.transform);

            // Bought later: a counter along the west wall
            Kit.Model("Counter", big, West + .8f, 0, 5.25f, 90);
            for (int i = 0; i < 3; i++)
            {
                float z = 4.45f + i * .8f;
                var f = Place(i == 1 ? "Extra board" : "Extra space", i == 1 ? Fix.Board : Fix.Spot, West + .9f, z, new Vector2(West + 2, z), new Vector3(0, i == 1 ? 1.09f : 1.05f, 0));
                f.need = Up.Kitchen;
                f.needLevel = 1;
                f.reach = 1.5f;
                f.ring = .4f;
                if (i == 1) Kit.Model("Board", big, West + .9f, 1.05f, z, 90);
            }
        }

        void AddBoard(float x)
        {
            var f = Place("Chopping board", Fix.Board, x, Pass, new Vector2(x, 4.4f), new Vector3(0, 1.09f, 0));
            f.reach = 1.6f;
            f.ring = .4f;
            Kit.Model("Board", f.transform, 0, 1.05f, 0, 0);
        }

        void BuildStoreroom()
        {
            Fixture Store(Place place, Up need, float x, float z, Vector2 stand)
            {
                var f = Place(place.ToString(), Fix.Storage, x, z, stand);
                f.place = place;
                f.need = need;
                f.needLevel = need == Up.Shelves ? 0 : 1;
                f.reach = 1.7f;
                f.ring = .7f;
                return f;
            }
            var shelf = Store(Slovercooked.Place.Shelf, Up.Shelves, 7.85f, 7.9f, new Vector2(7.85f, 7));
            Kit.Model("StoreShelf", shelf.transform);
            var fridge = Store(Slovercooked.Place.Fridge, Up.Fridge, 10.1f, 7.8f, new Vector2(9.9f, 6.9f));
            var freezer = Store(Slovercooked.Place.Freezer, Up.Freezer, 10.5f, 5.4f, new Vector2(9.6f, 5.4f));
            storageModels = new[]
            {
                Kit.Model("Fridge", fridge.transform), Kit.Model("FridgeBig", fridge.transform),
                Kit.Model("Freezer", freezer.transform, turn: 270), Kit.Model("FreezerBig", freezer.transform, turn: 270),
                Kit.Model("Wine", transform, 10.2f, 0, 2.95f, 0), Kit.Model("WineBig", transform, 10.2f, 0, 2.95f, 0),
            }.Select(t => t.gameObject).ToArray();
            var desk = Place("Order desk", Fix.Desk, 6.9f, 3, new Vector2(7, 3.7f));
            Kit.Model("Desk", desk.transform, turn: 0);
            boxes = Place("Deliveries", Fix.Boxes, 10.2f, 1.7f, new Vector2(9.4f, 1.6f));
        }

        void BuildTables()
        {
            foreach (float z in new[] { -.5f, -4.5f })
                foreach (float x in new[] { -2f, 2f, -6f, 6f })
                {
                    var t = Kit.Group($"Table {tables.Count + 1}", transform, x, 0, z).gameObject.AddComponent<Table>();
                    t.kind = Fix.Table;
                    t.stand = t.Side;
                    t.reach = 1.75f;
                    t.ring = 1.05f;
                    tables.Add(t);
                    Kit.Model("Table", t.transform);
                    Kit.Model("Chair", t.transform, 0, .02f, 1.15f);
                }
            var menu = Place("Menu board", Fix.Menu, 10.3f, .6f, new Vector2(9.7f, 0));
            Kit.Model("MenuBoard", menu.transform, turn: 215);
            var sign = Place("Open sign", Fix.Sign, 10.5f, -2.8f, new Vector2(10, -2.2f));
            signOpen = Kit.Model("SignOpen", sign.transform).gameObject;
            signClosed = Kit.Model("SignClosed", sign.transform).gameObject;
            belt = Kit.Model("SushiBelt", transform, 0, 0, 2.15f).gameObject;
        }

        void BuildDecor()
        {
            var plants = Kit.Group("Plants", transform);
            Kit.Model("Plant", plants, -10.45f, .02f, 1.9f);
            Kit.Model("Plant", plants, 5.45f, 1.38f, Back - .2f, 80).localScale *= .3f; // on the spice shelf
            extraPlants = Kit.Group("Plants at the front", plants).gameObject;
            Kit.Model("Plant", extraPlants.transform, -10.45f, .02f, -5.6f, 80);
            Kit.Model("Plant", extraPlants.transform, 10.45f, .02f, -5.6f, 160);
            decor.Add(plants.gameObject);
            foreach (var name in new[] { "Pictures", "Carpet", "FairyLights" }) decor.Add(Kit.Model(name, transform).gameObject);

            kitchenPictures = new[] { SmallKitchen, West }.Select(x => Kit.Model("KitchenPicture", transform, x).gameObject).ToArray();

            var st = Kit.Group("Golden sloth statue", transform, -10.2f, .02f, AisleZ);
            statue = st.gameObject;
            Kit.Model("Pedestal", st);
            var sloth = Person.Create("Sloth", new Look { model = "Sloth" }, st);
            sloth.MakeStatue();
            sloth.transform.localPosition = new Vector3(0, .7f, 0);
            sloth.transform.localRotation = Quaternion.Euler(0, 140, 0);
            DestroyImmediate(sloth);
        }

        /// <summary>Writes the shop names. Done when the game starts, as the letters can't be kept in the scene.</summary>
        public void WriteSigns()
        {
            // The coffee shop: its name before and after, and the board outside while it is for sale
            foreach (var old in new[] { cafeOld, cafe })
                Kit.Write(old.transform, new Vector3(CafeX, 3.93f, CafeBack + .03f), "Coffee shop", new Vector2(3.4f, .6f), 150, 62, 20, old == cafe ? "#fff6e4" : "#c9a58f");
            Kit.Write(cafeOld.transform, new Vector3(CafeX - 1.6f, 1.27f, -4.78f), "For sale", new Vector2(1.3f, .6f), 200, 52, 11.5f, "#b02a18");
            foreach (var f in fixtures.Where(f => f.kind == Fix.Shop && f.slot != (int)Shop.Cafe))
                Kit.Write(f.transform, new Vector3(f.Pos.x, 2.85f, ShopFront - .25f), ((Shop)f.slot).Info().name, new Vector2(3.4f, .6f), 150, 58, 20, "#fff6e4");
        }

        void BuildCafe()
        {
            var ruin = Kit.Group("Old coffee shop", transform);
            cafeOld = ruin.gameObject;
            Kit.Model("CafeOld", ruin, CafeX);
            Kit.Model("CafeSign", ruin, CafeX, 3.9f, CafeBack + .12f);
            var board = Place("For sale board", Fix.Shop, CafeX - 1.6f, -4.7f, new Vector2(CafeX - 1.6f, -5.4f));
            board.transform.SetParent(ruin, true);
            board.slot = (int)Shop.Cafe;
            board.reach = 1.6f;
            board.ring = .6f;
            Kit.Model("ForSale", board.transform);

            var shop = Kit.Group("Coffee shop", transform);
            cafe = shop.gameObject;
            Kit.Model("CafeNew", shop, CafeX);
            Kit.Model("CafeSign", shop, CafeX, 3.9f, CafeBack + .12f);
            Kit.Model("Plant", shop, CafeX - 4.4f, .02f, -3.4f, 40);
            Fixture Add(string name, Fix kind, float x, float z, Vector2 stand, Vector3 spot = default)
            {
                var f = Place(name, kind, x, z, stand, spot);
                f.transform.SetParent(shop, true);
                f.cafe = true;
                f.need = Up.Cafe;
                f.needLevel = 1;
                return f;
            }
            Fixture second = null;
            for (int i = 0; i < 2; i++)
            {
                float x = CafeX - 3.5f + i * 2.6f;
                Kit.Model("Counter", shop, x, 0, CafeCounter);
                var f = Add("Coffee machine " + (i + 1), Fix.Cooker, x, CafeCounter, new Vector2(x, CafeCounter - 1.2f), new Vector3(0, 1.05f, -.55f));
                f.cooker = Cooker.Espresso;
                if (i == 1) { f.need = Up.CafeMachine; second = f; }
                f.reach = 1.7f;
                f.ring = .7f;
                f.gear = Kit.Group("Gear", f.transform, 0, 1.05f, 0);
                Kit.Model("Espresso", f.gear);
            }
            foreach (float x in new[] { -4.55f, -2.2f, -.9f, .1f })
            {
                var f = Add("Coffee shop worktop", Fix.Spot, CafeX + x, CafeCounter, new Vector2(CafeX + x, CafeCounter - 1.2f), new Vector3(0, 1.05f, -.35f));
                f.reach = 1.6f;
                f.ring = .4f;
                if (x == -.9f) f.later = second;
            }
            cupboard = Add("Cupboard", Fix.Storage, CafeX + 2.2f, 4.95f, new Vector2(CafeX + 2.2f, 4.05f));
            cupboard.place = Slovercooked.Place.Cupboard;
            cupboard.reach = 1.7f;
            cupboard.ring = .7f;
            Kit.Model("StoreShelf", cupboard.transform);
            Kit.Model("Bin", Add("Coffee shop bin", Fix.Bin, CafeX + 4.35f, 4.8f, new Vector2(CafeX + 4.2f, 3.9f)).transform);
            Kit.Model("Desk", Add("Coffee shop order desk", Fix.Desk, CafeX + 4.4f, 2.7f, new Vector2(CafeX + 3.7f, 3)).transform, turn: 0);
            var sign = Add("Coffee shop sign", Fix.Sign, CafeDoor + 1.9f, CafeFront - .7f, new Vector2(CafeDoor + 1.4f, CafeFront - 1.2f));
            cafeSignOpen = Kit.Model("SignOpen", sign.transform).gameObject;
            cafeSignClosed = Kit.Model("SignClosed", sign.transform).gameObject;
            foreach (float z in new[] { .7f, -2.2f })
                foreach (float x in new[] { -.4f, 2.9f, -3.7f })
                {
                    var t = Kit.Group($"Coffee shop table {cafeTables.Count + 1}", shop, CafeX + x, 0, z).gameObject.AddComponent<Table>();
                    t.kind = Fix.Table;
                    t.cafe = true;
                    t.stand = t.Side;
                    t.reach = 1.75f;
                    t.ring = 1;
                    cafeTables.Add(t);
                    Kit.Model("CafeTable", t.transform);
                    Kit.Model("Chair", t.transform, 0, .02f, 1.05f);
                }
        }

        void BuildSquare()
        {
            for (int i = 0; i < 6; i++)
            {
                var shop = Place($"{(Shop)i} shop", Fix.Shop, ShopX(i), ShopFront, new Vector2(ShopX(i), ShopFront - .9f));
                shop.slot = i;
                shop.reach = 1.4f;
                shop.ring = .6f;
                Kit.Model("Shop" + (Shop)i, shop.transform);
            }
            Kit.Model("Fountain", transform, 23.5f, 0, -1);
            foreach (var p in Benches) Kit.Model("Bench", transform, p.x, 0, p.y);
            foreach (var p in Lamps) Kit.Model("Lamp", transform, p.x, 0, p.y);
            foreach (var p in FlowerBoxes) Kit.Model("FlowerBox", transform, p.x, 0, p.y);

            Kit.Model("Stall", transform, StallX, 0, StallZ);
            for (int i = 0; i < 4; i++)
            {
                float x = StallX - 1.32f + i * .88f;
                var f = Place($"Market crate {i + 1}", Fix.Stall, x, StallZ, new Vector2(x, StallZ - .9f));
                f.slot = i;
                f.ring = .42f;
                f.reach = 1.5f;
            }
        }
    }
}
