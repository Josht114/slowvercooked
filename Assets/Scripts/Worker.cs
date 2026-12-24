using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>A player or staff member: a body, what they hold and what they are doing.</summary>
    public class Worker
    {
        public Person body;
        public readonly List<Item> held = new List<Item>();
        public Item Last => held.Count > 0 ? held[held.Count - 1] : null;

        // Players only
        public Controls controls;
        public Color colour;
        public Vector2 move;
        public bool press, holding, back;
        public Act act;            // what the button would do now
        public Picker picker;
        public int number;         // 0 for player 1
        public Outfit outfit;
        public OutfitInfo Wearing => outfit.Info();

        /// <summary>The inventory that opens at a shelf, fridge or freezer.</summary>
        public class Picker
        {
            public const int Columns = 4;
            public Fixture storage;
            public int index;
            public bool moved; // the stick has to come back before it moves on again
        }

        readonly Game game;
        public Worker(Game g) { game = g; }

        /* ---------- Hands ---------- */

        static int Sort(Item i) => i.kind == Item.Kind.Dirty ? 0 : i.kind == Item.Kind.Box ? 1 : i.plate ? 2 : 3;

        /// <summary>Hands hold several things of one sort: three ingredients, but only one plate or box to begin with.</summary>
        public bool CanAdd(Item i)
        {
            if (held.Count == 0) return true;
            int most = (Sort(i) == 0 ? 4 : Sort(i) == 3 ? 3 : 1) + game.Save.Level(Up.Tray);
            return Sort(held[0]) == Sort(i) && held.Count < most;
        }

        public void Refresh() => body.ShowHeld(held);
        public void Add(Item i) { held.Add(i); Refresh(); }
        public void Remove(Item i) { held.Remove(i); Refresh(); }
        public void Replace(Item old, Item now) { held[held.IndexOf(old)] = now; Refresh(); }
        public void DropAll() { held.Clear(); Refresh(); }

        /* ---------- Putting away and taking out ---------- */

        /// <summary>One thing in the open inventory: something in the hands, or a food that is stored here.</summary>
        public class Entry
        {
            public Item mine;     // set for things in the hands
            public Food food;     // set for stored food
            public int count, row, column;
            public string text;   // what the button does, or why it does nothing
            public Action use;
        }

        /// <summary>Everything in the open inventory: hands in the first row, then what is stored.</summary>
        public List<Entry> Entries(Game g)
        {
            var place = picker.storage.place;
            var list = new List<Entry>();
            for (int i = 0; i < held.Count; i++) list.Add(Mine(held[i], i, place, g));
            int first = held.Count > 0 ? 1 : 0, n = 0;
            foreach (var f in Rules.AllFoods)
            {
                int count = g.Save.Count(f, place);
                if (count == 0) continue;
                list.Add(Stored(f, count, first + n / Picker.Columns, n % Picker.Columns, place, g));
                n++;
            }
            return list;
        }

        Entry Mine(Item i, int column, Place place, Game g)
        {
            var e = new Entry { mine = i, count = i.kind == Item.Kind.Box ? i.boxCount : 1, column = column };
            bool box = i.kind == Item.Kind.Box;
            if (!box && !i.Storable) { e.text = "Only fresh ingredients go in here"; return e; }
            var food = box ? i.boxFood : i.parts[0].food;
            if (food.Info().Cafe != (place == Place.Cupboard)) { e.text = food.Info().Cafe ? "Belongs in the coffee shop" : "Belongs in the restaurant"; return e; }
            if (g.Save.Free(place) == 0) { e.text = "No room left"; return e; }
            e.text = $"Put away {food.Info().name}" + (box ? $" ({Mathf.Min(i.boxCount, g.Save.Free(place))})" : "");
            e.use = () =>
            {
                int put = g.Save.Add(food, place, e.count, i.age);
                g.Moved(picker.storage, $"+{put} {food.Info().name}", true);
                if (box && put < i.boxCount) { i.boxCount -= put; Refresh(); }
                else Remove(i);
                if (box && held.Count == 0) picker = null; // on to the next box
            };
            return e;
        }

        Entry Stored(Food f, int count, int row, int column, Place place, Game g)
        {
            var e = new Entry { food = f, count = count, row = row, column = column, text = "Your hands are full" };
            var one = Item.Of(f);
            bool free = CanAdd(one);
            var onto = held.FirstOrDefault(h => h.plate && Item.Merge(h, one) != null) ?? (free ? null : held.FirstOrDefault(h => Item.Merge(h, one) != null));
            if (!free && onto == null) return e;
            e.text = $"Take 1 {f.Info().name}";
            e.use = () =>
            {
                one.age = g.Save.Take(f, place);
                g.Moved(picker.storage, $"-1 {f.Info().name}", false);
                if (onto != null) Replace(onto, Item.Merge(onto, one)); else Add(one);
            };
            return e;
        }

        public void OpenPicker(Fixture storage, Game g)
        {
            picker = new Picker { storage = storage, moved = true };
            var all = Entries(g);
            var start = all.Find(e => e.mine?.kind == Item.Kind.Box) ?? Suggest(all, g) ?? all.Find(e => e.use != null);
            picker.index = Mathf.Max(0, all.IndexOf(start));
        }

        /// <summary>The food that orders need most, or else the first that can be taken.</summary>
        static Entry Suggest(List<Entry> all, Game g) => all.Where(e => e.mine == null && e.use != null).OrderByDescending(e => Mathf.Max(0, g.Wanted(e.food))).FirstOrDefault();

        public void StepPicker(Game g)
        {
            var all = Entries(g);
            bool pressed = press;
            press = false;
            if (back || pressed && all.Count == 0) { picker = null; return; }
            picker.index = Mathf.Clamp(picker.index, 0, Mathf.Max(0, all.Count - 1));
            if (Mathf.Abs(move.x) < .3f && Mathf.Abs(move.y) < .3f) picker.moved = false;
            else if (!picker.moved && move.magnitude > .5f)
            {
                picker.moved = true;
                if (!Move(all)) { picker = null; return; }
            }
            if (!pressed) return;
            var e = all[picker.index];
            if (e.use == null) { g.sfx.Bad(); return; }
            e.use();
            g.sfx.Pick();
            if (picker == null) return;

            // Stay on the same food, or on the next thing in the hands. The menu stays open until it is closed.
            all = Entries(g);
            int next = e.mine != null && held.Count > 0 ? Mathf.Min(picker.index, held.Count - 1) : all.FindIndex(q => q.mine == null && q.food == e.food);
            picker.index = next >= 0 ? next : Mathf.Clamp(picker.index, 0, Mathf.Max(0, all.Count - 1));
        }

        /// <summary>Moves to the next thing. False when walking away: down from the last row.</summary>
        bool Move(List<Entry> all)
        {
            if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
            {
                picker.index = Mathf.Clamp(picker.index + Math.Sign(move.x), 0, Mathf.Max(0, all.Count - 1));
                return true;
            }
            if (all.Count == 0) return move.y > 0;
            var now = all[picker.index];
            int row = now.row - Math.Sign(move.y);
            var there = all.Where(e => e.row == row).OrderBy(e => Mathf.Abs(e.column - now.column)).FirstOrDefault();
            if (there != null) picker.index = all.IndexOf(there);
            return there != null || move.y > 0;
        }
    }
}
