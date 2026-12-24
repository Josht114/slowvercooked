using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>Some portions of one food that arrived together.</summary>
    [Serializable]
    public class Batch
    {
        public Food food;
        public Place place;
        public int count;
        public float age; // 0 is fresh, 1 has gone off
    }

    /// <summary>Everything about one restaurant that is kept between sessions.</summary>
    [Serializable]
    public class SaveData
    {
        public int money = 40, day = 1;
        public float stars = 3;
        public bool evening;      // saved in the shop, after the day before
        public int[] levels = new int[0];
        public bool[] menu = new bool[0];
        public int[] orders = new int[0];   // boxes that come tomorrow
        public int[] delivery = new int[0]; // boxes that came this morning
        public List<Batch> stock = new List<Batch>();
        public bool[] outfits = new bool[0]; // which are owned
        public int[] worn = new int[0];      // by each player
        public int ad, nextAd;    // adverts for today and tomorrow: 0 is none, 1 the first in Rules.Ads
        public string news = "";  // last evening's report
        public float cafeStars = 2.5f; // the coffee shop has its own rating
        public bool cafeOpen;          // it opens whenever the restaurant does

        /// <summary>True from closing time until the next day. What is new in town is on sale by then.</summary>
        [NonSerialized] public bool closed;
        public int DaysDone => closed ? day : day - 1;

        public static SaveData New()
        {
            var s = new SaveData();
            s.Repair();
            s.menu[(int)Dish.Burger] = true;
            s.delivery[(int)Food.Bun] = s.delivery[(int)Food.Meat] = s.delivery[(int)Food.Lettuce] = 2;
            s.delivery[(int)Food.Tomato] = 1;
            return s;
        }

        /// <summary>Fills in whatever an older save doesn't have yet.</summary>
        public void Repair()
        {
            int had = levels.Length;
            Array.Resize(ref levels, Rules.Upgrades.Length);
            for (int i = 0; i < levels.Length; i++)
            {
                var u = Rules.Upgrades[i];
                levels[i] = i < had ? Mathf.Clamp(levels[i], u.start, u.start + (u.grows > 0 ? 1000 : u.costs.Length)) : u.start;
            }
            if (Level(Up.Pizza) > 1) levels[(int)Up.Kitchen] = Mathf.Max(1, Level(Up.Kitchen)); // the second oven stands there
            Array.Resize(ref menu, Rules.Dishes.Length);
            Array.Resize(ref orders, Rules.Foods.Length);
            Array.Resize(ref delivery, Rules.Foods.Length);
            stock.RemoveAll(b => b.count <= 0 || (int)b.food >= Rules.Foods.Length);
            Array.Resize(ref outfits, Rules.Outfits.Length);
            outfits[0] = true;
            Array.Resize(ref worn, 4);
            for (int i = 0; i < worn.Length; i++) if (worn[i] < 0 || worn[i] >= outfits.Length || !outfits[worn[i]]) worn[i] = 0;
            ad = Mathf.Clamp(ad, 0, Rules.Ads.Length);
            nextAd = Mathf.Clamp(nextAd, 0, Rules.Ads.Length);
            day = Mathf.Max(1, day);
            stars = Mathf.Clamp(stars, 1, 5);
            cafeStars = Mathf.Clamp(cafeStars, 1, 5);
            cafeOpen &= HasCafe;
        }

        /* ---------- Upgrades ---------- */

        public int Level(Up u) => levels[(int)u];
        public int Bought(Up u) => levels[(int)u] - u.Info().start;
        public bool HasCafe => Level(Up.Cafe) > 0;
        public bool OnSale(Up u) => u.Info().day <= DaysDone && (HasCafe || !u.Info().cafe);
        public bool Knows(Dish d) => d.Info().unlock == null || Level(d.Info().unlock.Value) > 0;
        public IEnumerable<Food> KnownFoods => FoodsOf(Rules.AllDishes);
        public IEnumerable<Food> CafeFoods => FoodsOf(Rules.CafeDishes);
        IEnumerable<Food> FoodsOf(Dish[] dishes) => Rules.AllFoods.Where(f => dishes.Any(d => Knows(d) && d.Info().parts.Any(p => p.food == f)));

        /// <summary>Rent for a day. The more you have built up, the more it is. Staff have wages instead.</summary>
        public int Rent => Rules.RentEach * Mathf.Max(0, Enumerable.Range(0, levels.Length).Where(i => Rules.Upgrades[i].wage == 0).Sum(i => Bought((Up)i)) - Rules.FreeOfRent);

        /// <summary>Price of the next level, or 0 when there is none left.</summary>
        public int NextCost(Up u)
        {
            var costs = u.Info().costs;
            if (u.Info().grows > 0) return 10 * Mathf.RoundToInt(Mathf.Min(1e8f, costs[0] / 10f * Mathf.Pow(u.Info().grows, Bought(u))));
            return Bought(u) < costs.Length ? costs[Bought(u)] : 0;
        }

        /// <summary>Why this can't be bought yet, or null.</summary>
        public string Missing(Up u)
        {
            if (u == Up.Table && Level(u) >= 4 && Level(Up.Dining) == 0) return "Needs a bigger dining room.";
            if (u == Up.Pizza && Level(u) >= 1 && Level(Up.Kitchen) == 0) return "Needs a bigger kitchen.";
            if (u == Up.Sundae && Level(Up.Freezer) == 0) return "Needs a freezer.";
            if (u == Up.Sushi && Level(Up.Soup) == 0) return "Needs a soup pot.";
            if (u == Up.Belt && Level(Up.Sushi) == 0) return "Needs sushi.";
            return null;
        }

        /* ---------- Storeroom ---------- */

        public int Capacity(Place p)
        {
            if (p == Place.Shelf) return 40 + 20 * Level(Up.Shelves);
            if (p == Place.Cupboard) return HasCafe ? 90 : 0;
            return new[] { 0, 25, 70 }[Level(p == Place.Fridge ? Up.Fridge : Up.Freezer)];
        }

        public int Used(Place p) => stock.Where(b => b.place == p).Sum(b => b.count);
        public int Free(Place p) => Capacity(p) - Used(p);
        public int Count(Food f) => stock.Where(b => b.food == f).Sum(b => b.count);
        public int Count(Food f, Place p) => stock.Where(b => b.food == f && b.place == p).Sum(b => b.count);

        /// <summary>Stores as much as fits and returns how much that was.</summary>
        public int Add(Food f, Place p, int count, float age = 0)
        {
            count = Mathf.Min(count, Free(p));
            if (count <= 0) return 0;
            var b = stock.Find(q => q.food == f && q.place == p && Mathf.Abs(q.age - age) < .01f);
            if (b == null) stock.Add(b = new Batch { food = f, place = p, age = age });
            b.count += count;
            return count;
        }

        /// <summary>Takes one portion, the oldest first. Returns its age, or -1 when there is none.</summary>
        public float Take(Food f, Place p)
        {
            var b = stock.Where(q => q.food == f && q.place == p).OrderByDescending(q => q.age).FirstOrDefault();
            if (b == null) return -1;
            if (--b.count == 0) stock.Remove(b);
            return b.age;
        }

        /// <summary>Everything gets a day older. Returns what went off.</summary>
        public Dictionary<Food, int> Night()
        {
            foreach (var b in stock) b.age += 1 / b.food.Info().Days(b.place);
            var off = stock.Where(b => b.age > .99f).GroupBy(b => b.food).ToDictionary(g => g.Key, g => g.Sum(b => b.count));
            stock.RemoveAll(b => b.age > .99f);
            return off;
        }
    }

    /// <summary>Three save files in the player's own app data folder.</summary>
    public static class SaveFiles
    {
        public const int Slots = 3;
        const string OldKey = "Slovercooked.Save";
        public static string Folder = Application.persistentDataPath;

        static string PathOf(int slot) => Path.Combine(Folder, $"restaurant{slot + 1}.json");
        static string BackupOf(int slot) => PathOf(slot) + ".bak";

        public static SaveData Load(int slot) => Read(PathOf(slot)) ?? Read(BackupOf(slot));

        static SaveData Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var s = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (s == null || s.levels == null || s.levels.Length == 0) return null;
                s.Repair();
                return s;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning($"Could not read {path}: {e.Message}");
                return null;
            }
        }

        /// <summary>Writes beside the old file first, so a crash can't leave half a save. False if it failed.</summary>
        public static bool Write(int slot, SaveData s)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string path = PathOf(slot), fresh = path + ".new";
                File.WriteAllText(fresh, JsonUtility.ToJson(s, true));
                if (File.Exists(path)) File.Replace(fresh, path, BackupOf(slot));
                else File.Move(fresh, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not save: " + e.Message);
                return false;
            }
        }

        public static void Delete(int slot)
        {
            File.Delete(PathOf(slot));
            File.Delete(BackupOf(slot));
        }

        [Serializable] class OldSave { public int money, day; public float stars; public int[] levels; }

        /// <summary>Brings a restaurant from the first version of the game into slot 1.</summary>
        public static void ImportOld()
        {
            string json = PlayerPrefs.GetString(OldKey, "");
            if (json == "" || Load(0) != null) return;
            OldSave old;
            try { old = JsonUtility.FromJson<OldSave>(json); }
            catch (ArgumentException) { return; }
            if (old?.levels == null || old.levels.Length != 11) return;
            var s = SaveData.New();
            s.money = Mathf.Max(s.money, old.money);
            s.day = Mathf.Max(1, old.day);
            s.stars = old.stars;
            var ups = new[] { Up.Table, Up.Grill, Up.Soup, Up.Pizza, Up.Shoes, Up.Tray, Up.Heat, Up.Decor, Up.Waiter, Up.Chef, Up.Statue };
            for (int i = 0; i < ups.Length; i++) s.levels[(int)ups[i]] = old.levels[i];
            if (s.Level(Up.Table) > 4) s.levels[(int)Up.Dining] = 1;
            s.Repair();
            if (!Write(0, s)) return;
            PlayerPrefs.DeleteKey(OldKey);
            PlayerPrefs.Save();
        }
    }
}
