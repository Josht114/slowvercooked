using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>Something that can be carried: food, a plate, a dirty plate or a delivery box.</summary>
    public class Item
    {
        public enum Kind { Food, Dirty, Box }
        public Kind kind;
        public bool plate;
        public List<Part> parts = new List<Part>();
        public float age;
        public Food boxFood;
        public int boxCount;

        public static Item Of(Food f, Prep p = Prep.Raw, float age = 0) => new Item { parts = { new Part(f, p) }, age = age, plate = f.Info().served };
        public static Item CleanPlate() => new Item { plate = true };
        public static Item DirtyPlate() => new Item { kind = Kind.Dirty };
        public static Item Box(Food f, int count = Rules.BoxSize) => new Item { kind = Kind.Box, boxFood = f, boxCount = count };

        public bool Loose => kind == Kind.Food && !plate;
        public bool RawUnit => Loose && parts.Count == 1 && parts[0].prep == Prep.Raw;
        /// <summary>One untouched portion, which can go back where it came from.</summary>
        public bool Storable => kind == Kind.Food && parts.Count == 1 && parts[0].prep == Prep.Raw && (!plate || parts[0].food.Info().served);
        /// <summary>From the coffee shop, so there is nothing to wash up.</summary>
        public bool Paper => Dish is Dish d && d.Info().cafe;
        public bool CanChop => RawUnit && parts[0].food.Info().chop;
        public bool NeedsPlate => Loose && Is(Slovercooked.Dish.Soup.Info().parts);
        public bool Is(IReadOnlyCollection<Part> set) => parts.Count == set.Count && parts.All(set.Contains);

        /// <summary>The finished dish on this plate, if it is one.</summary>
        public Dish? Dish
        {
            get
            {
                if (kind != Kind.Food || !plate) return null;
                int i = System.Array.FindIndex(Rules.Dishes, d => Is(d.parts));
                return i < 0 ? (Dish?)null : (Dish)i;
            }
        }

        /// <summary>Two things put together, or null when they don't belong together.</summary>
        public static Item Merge(Item a, Item b)
        {
            if (a.kind != Kind.Food || b.kind != Kind.Food || a.plate && b.plate) return null;
            if (a.parts.Any(b.parts.Contains)) return null;
            var both = a.parts.Concat(b.parts).ToList();
            bool plate = a.plate || b.plate;
            // On a plate it has to lead to a finished dish. Without one it has to go into a cooker together.
            bool fits = plate
                ? Rules.Dishes.Any(d => both.All(d.parts.Contains) && !(d.cafe && (a.parts.Count == 0 || b.parts.Count == 0))) // coffee doesn't go on a plate
                : Rules.Dishes.Any(d => d.cooking != null && both.All(d.cooking.parts.Contains));
            return fits ? new Item { plate = plate, parts = both, age = Mathf.Max(a.age, b.age) } : null;
        }

        public override string ToString()
        {
            if (kind == Kind.Dirty) return "dirty plate";
            if (kind == Kind.Box) return "box of " + boxFood.Info().name;
            if (Dish is Dish d) return d.Info().name;
            if (parts.Count == 0) return "plate";
            foreach (var q in Rules.Dishes)
                if (q.cooking != null && q.cooking.parts.Length > 1 && !plate)
                {
                    if (Is(q.cooking.parts)) return "uncooked " + q.name;
                    if (Is(q.parts)) return q.name;
                }
            return string.Join(" and ", parts.Select(p => p.ToString()));
        }

        /* ---------- Looks ---------- */

        static string Model(Part p) => p.food + p.prep.ToString();

        public static List<string> Models(IReadOnlyCollection<Part> parts)
        {
            bool All(Dish d) => d.Info().parts.All(parts.Contains);
            if (All(Slovercooked.Dish.Pizza)) return new List<string> { "Pizza" };
            if (All(Slovercooked.Dish.Soup)) return new List<string> { "Soup" };
            var list = parts.Select(Model).ToList();
            if (parts.Count > 1 && list.Remove("DoughRaw")) list.Insert(0, "PizzaBase");
            return list;
        }

        /// <summary>The model that stands for this in a menu.</summary>
        public string Picture => kind == Kind.Dirty ? "DirtyPlate" : kind == Kind.Box ? boxFood + "Raw" : Dish?.ToString() ?? Models(parts).DefaultIfEmpty("PlateStack").First();

        public GameObject Show(Transform parent, Vector3 at)
        {
            var root = Kit.Group("Item", parent, at.x, at.y, at.z);
            if (kind == Kind.Dirty) Kit.Model("DirtyPlate", root);
            else if (kind == Kind.Box)
            {
                Kit.Model("Crate", root);
                for (int i = 0; i < Mathf.Min(5, boxCount); i++) Kit.Model(boxFood + "Raw", root, (i % 3 - (i < 3 ? 1 : .5f)) * .17f, .2f, i < 3 ? .08f : -.09f).localScale *= .72f;
            }
            else if (Dish is Dish d) Kit.Model(d.ToString(), root);
            else
            {
                if (plate) Kit.Model("PlateStack", root);
                var models = Models(parts);
                float low = plate ? .03f : 0;
                for (int i = 0; i < models.Count; i++)
                {
                    bool onBase = models[0] == "PizzaBase";
                    float a = i * Mathf.PI * 2 / models.Count, r = models.Count > 1 && !onBase ? .13f : 0;
                    var m = Kit.Model(models[i], root, Mathf.Cos(a) * r, low + (onBase && i > 0 ? .02f + i * .012f : 0), Mathf.Sin(a) * r);
                    if (models.Count > 1 && !onBase) m.localScale *= .85f;
                    else if (onBase && i > 0) m.localScale *= 1.5f;
                }
            }
            return root.gameObject;
        }
    }
}
