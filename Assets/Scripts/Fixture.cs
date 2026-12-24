using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>Something a worker can do from where they stand. Without run it is only a hint.</summary>
    public class Act
    {
        public Fixture fixture;
        public string text;
        public Action run;
        public float hold; // seconds the button has to be held, or 0 for a press
    }

    public enum Fix { Cooker, Board, Spot, Rack, Sink, Storage, Bin, Menu, Desk, Sign, Stall, Boxes, Table, Spill, Shop }
    public enum CookState { Idle, Cooking, Ready, Burnt, Dirty }

    /// <summary>Anything in the restaurant that people use. Offer decides what a worker can do with it.</summary>
    public class Fixture : MonoBehaviour
    {
        public Fix kind;
        public Cooker cooker;
        public Place place;
        public Up need;            // only there once this upgrade
        public int needLevel;      // has reached this level
        public int slot;           // which of several, such as the crates on the market stall
        public bool pass;          // the counter between the kitchen and the dining room
        public Fixture later;      // for a free worktop: what will stand here once it is bought
        public bool cafe;          // in the coffee shop
        public Transform gear;     // the model that is hidden until it is bought
        public Vector3 itemSpot;   // where food goes
        public Vector2 stand;      // where staff stand to use it
        public Vector2 front;      // for the pass: where waiters stand
        public float reach = 1.3f, ring = .55f;

        [NonSerialized] public Item item;
        [NonSerialized] public CookState state;
        [NonSerialized] public float time, progress; // progress: how much of a held action is done
        [NonSerialized] public int uses;
        [NonSerialized] public Worker user;          // staff member who has claimed it
        GameObject view;

        public Vector2 Pos => new Vector2(transform.position.x, transform.position.z);
        public virtual Vector2 Point => Pos;
        public bool Owned(Game g) => g.Save.Level(need) >= needLevel && !(later && later.Owned(g));

        protected Act Can(string text, Action run) => new Act { fixture = this, text = text, run = run };
        protected Act Hold(string text, float seconds, Action run) => new Act { fixture = this, text = text, run = run, hold = seconds };
        protected Act Hint(string text) => new Act { fixture = this, text = text };

        public void SetItem(Item i)
        {
            item = i;
            progress = 0;
            Redraw();
        }

        public void Redraw()
        {
            if (view) Destroy(view);
            view = null;
            if (kind == Fix.Cooker) view = CookerView();
            else if (item != null)
            {
                view = item.Show(transform, itemSpot);
                if (item.kind == Item.Kind.Box) Kit.Label(view.transform, view.transform.position + new Vector3(0, .13f, -.32f), item.boxCount.ToString(), .3f, 30);
            }
        }

        public void ShowModel(GameObject v) { if (view) Destroy(view); view = v; }

        public virtual void Reset()
        {
            state = CookState.Idle;
            time = 0;
            uses = 0;
            user = null;
            SetItem(null);
        }

        public virtual Act Offer(Worker w, Game g)
        {
            switch (kind)
            {
                case Fix.Cooker: return OfferCooker(w, g);
                case Fix.Board: return OfferBoard(w, g);
                case Fix.Spot: return OfferSpot(w, g);
                case Fix.Rack: return OfferRack(w, g);
                case Fix.Sink: return OfferSink(w, g);
                case Fix.Storage: return OfferStorage(w, g);
                case Fix.Stall: return OfferStall(w, g);
                case Fix.Boxes: return OfferBoxes(w, g);
                case Fix.Shop:
                    if (g.ShopsOpen) return Can(slot == (int)Shop.Cafe ? "Look round the old coffee shop" : $"Go into {((Shop)slot).Info().name.ToLower()}", () => g.ShowTownPage((Shop)slot, w));
                    return Hint("Shops open before you open and after you close");
                case Fix.Sign: return cafe ? g.OfferCafeSign(this) : g.OfferSign(this);
                case Fix.Menu: return g.Phase == Phase.Morning ? Can("Set today's menu", g.ShowMenuPage) : null;
                case Fix.Desk:
                    if (g.Phase == Phase.Closing) return Can("Order food for tomorrow", () => g.ShowOrderPage(false));
                    return g.Phase == Phase.Morning ? Can("Order a rush delivery", () => g.ShowOrderPage(true)) : null;
                case Fix.Spill: return Hold("Mop the floor", 1.1f, () => { g.RemoveSpill(this); g.sfx.Pick(); });
                case Fix.Bin:
                    if (w.held.Count == 0) return null;
                    var last = w.Last;
                    return Can("Throw away " + last, () =>
                    {
                        w.Remove(last);
                        if (last.plate && !last.Paper) w.Add(last.parts.Count > 0 ? Item.DirtyPlate() : last); // the plate stays
                        if (last.kind == Item.Kind.Dirty) w.Add(last);
                        g.sfx.Pick();
                    });
            }
            return null;
        }

        /* ---------- Cookers ---------- */

        /// <summary>What happens when these parts are cooked here. Null if they can't be.</summary>
        Cooking Recipe(Item i, bool whole) => i == null || !i.Loose ? null : Rules.Dishes.Select(d => d.cooking).FirstOrDefault(c =>
            c != null && c.cooker == cooker && (whole ? i.Is(c.parts) : i.parts.All(c.parts.Contains)));

        public Cooking Current => state == CookState.Cooking ? Recipe(item, true) : null;
        string Name => cooker == Cooker.Espresso ? "coffee machine" : cooker.ToString().ToLower();

        /// <summary>Puts food in, and starts cooking once everything is there. False if it doesn't belong.</summary>
        public bool Load(Item food)
        {
            if (state != CookState.Idle) return false;
            var both = item == null ? food : Item.Merge(item, food);
            if (Recipe(both, false) == null) return false;
            item = both;
            time = 0;
            if (Recipe(both, true) != null) state = CookState.Cooking;
            Redraw();
            return true;
        }

        /// <summary>Takes the food out. After a few uses the cooker needs a scrub.</summary>
        public Item Empty()
        {
            var i = item;
            bool cooked = state == CookState.Ready || state == CookState.Burnt;
            uses = state == CookState.Burnt || state == CookState.Dirty ? 0 : uses + (cooked ? 1 : 0);
            state = uses >= Rules.UsesBeforeDirty ? CookState.Dirty : CookState.Idle;
            time = 0;
            SetItem(null);
            return i;
        }

        public void StepCooker(float dt, Game g)
        {
            if (state != CookState.Cooking && state != CookState.Ready) return;
            time += dt;
            if (state == CookState.Cooking && time >= g.CookTime(Current))
            {
                item = new Item { parts = Current.Result.ToList(), age = item.age, plate = cooker == Cooker.Espresso }; // coffee comes out in a cup
                state = CookState.Ready;
                time = 0;
                Redraw();
                g.sfx.Ready();
            }
            else if (state == CookState.Ready && cooker != Cooker.Espresso && time >= g.BurnTime)
            {
                state = CookState.Burnt;
                Redraw();
                g.sfx.Bad();
            }
        }

        GameObject CookerView()
        {
            if (state == CookState.Burnt) return Kit.Model("Burnt", transform, itemSpot.x, itemSpot.y, itemSpot.z).gameObject;
            if (item == null || cooker == Cooker.Espresso && state == CookState.Cooking) return null;
            if (cooker == Cooker.Oven && state == CookState.Cooking)
            {
                var pizza = Kit.Model("PizzaBaking", transform, itemSpot.x, itemSpot.y, itemSpot.z);
                pizza.localScale *= .72f; // small enough for the oven's mouth
                return pizza.gameObject;
            }
            if (cooker == Cooker.Pot && state != CookState.Idle && item.parts.Count > 1) return null; // the pot model already has soup in it
            return item.Show(transform, itemSpot);
        }

        Act OfferCooker(Worker w, Game g)
        {
            if (!Owned(g)) return null;
            if (state == CookState.Dirty) return Hold($"Scrub the {Name}", 1.8f, () => { Empty(); g.sfx.Pick(); });
            if (state == CookState.Burnt) return Hold("Scrape out burnt food", 1.5f, () => { Empty(); g.sfx.Pick(); });
            if (state == CookState.Ready)
            {
                foreach (var h in w.held.Where(h => h.plate))
                {
                    var both = Item.Merge(h, item);
                    if (both != null) return Can($"Put {item} on the plate", () => { Empty(); w.Replace(h, both); g.sfx.Pick(); });
                }
                if (item.NeedsPlate) return Hint("Bring a clean plate");
                return w.CanAdd(item) ? Can("Pick up " + item, () => { w.Add(Empty()); g.sfx.Pick(); }) : null;
            }
            if (state == CookState.Cooking) return null;
            foreach (var h in w.held)
            {
                var both = item == null ? h : Item.Merge(item, h);
                if (both != null && Recipe(both, false) != null)
                    return Can($"Put {h} {(cooker == Cooker.Grill ? "on" : "in")} the {Name}", () => { if (Load(h)) { w.Remove(h); g.sfx.Sizzle(); } });
            }
            if (item != null && w.CanAdd(item)) return Can("Take back " + item, () => { var i = item; SetItem(null); w.Add(i); g.sfx.Pick(); });
            if (w.held.Count > 0) return null;
            return Hint(cooker == Cooker.Grill ? "The grill cooks meat" : cooker == Cooker.Pot ? "The pot cooks soup and rice" : cooker == Cooker.Oven ? "The oven bakes pizza" : "Bring beans from the cupboard");
        }

        /* ---------- Counters ---------- */

        public void Chop()
        {
            SetItem(Item.Of(item.parts[0].food, Prep.Chopped, item.age));
        }

        Act OfferBoard(Worker w, Game g)
        {
            if (!Owned(g)) return null;
            if (item == null)
            {
                var h = w.held.LastOrDefault(q => q.CanChop);
                return h == null ? OfferSpot(w, g) : Can($"Put {h} on the board", () => { w.Remove(h); SetItem(h); g.sfx.Pick(); });
            }
            if (item.CanChop) return Hold($"Chop {item}", 1.4f, () => { Chop(); g.sfx.Pick(); });
            return OfferSpot(w, g);
        }

        Act OfferSpot(Worker w, Game g)
        {
            if (!Owned(g)) return null;
            if (item == null)
            {
                var h = w.Last;
                return h == null ? null : Can("Put down " + h, () => { w.Remove(h); SetItem(h); g.sfx.Pick(); });
            }
            foreach (var h in w.held)
            {
                var both = Item.Merge(item, h);
                if (both == null) continue;
                if (h.plate) return Can($"Put {item} on the plate", () => { SetItem(null); w.Replace(h, both); g.sfx.Pick(); });
                return Can($"Add {h}", () => { w.Remove(h); SetItem(both); g.sfx.Pick(); });
            }
            return w.CanAdd(item) ? Can("Pick up " + item, () => { var i = item; SetItem(null); w.Add(i); g.sfx.Pick(); }) : null;
        }

        Act OfferRack(Worker w, Game g)
        {
            var spare = w.held.FirstOrDefault(h => h.plate && h.parts.Count == 0);
            if (spare != null) return Can("Put the plate back", () => { w.Remove(spare); g.CleanPlates++; });
            if (w.held.Any(h => h.kind != Item.Kind.Food || h.plate)) return null;
            if (g.CleanPlates == 0) return Hint("No clean plates. Wash some up");
            foreach (var h in w.held)
            {
                var both = Item.Merge(Item.CleanPlate(), h);
                if (both != null && w.held.Count == 1) return Can($"Put {h} on a plate", () => { g.CleanPlates--; w.Replace(h, both); g.sfx.Pick(); });
            }
            return w.held.Count == 0 ? Can("Take a plate", () => { g.CleanPlates--; w.Add(Item.CleanPlate()); g.sfx.Pick(); }) : null;
        }

        Act OfferSink(Worker w, Game g)
        {
            if (w.held.Any(h => h.kind == Item.Kind.Dirty)) return Can("Put dirty plates in the sink", () => { g.DropDirty(w); g.sfx.Pick(); });
            return g.DirtyPlates > 0 ? Hold($"Wash up ({g.DirtyPlates} left)", 1.1f, () => { g.DirtyPlates--; g.CleanPlates++; g.sfx.Pick(); }) : null;
        }

        /* ---------- Storeroom, deliveries and market ---------- */

        Act OfferStorage(Worker w, Game g) => Owned(g) ? Can(StorageText(w, g), () => { w.OpenPicker(this, g); g.sfx.Pick(); }) : null;

        string StorageText(Worker w, Game g)
        {
            string name = place.ToString().ToLower();
            var box = w.held.Find(h => h.kind == Item.Kind.Box);
            if (box != null) return $"Put away {box.boxFood.Info().name}";
            return w.held.Count == 0 && g.Save.Used(place) > 0 ? $"Take food from the {name}" : $"Open the {name}";
        }

        readonly Dictionary<Food, (int count, GameObject box)> shown = new Dictionary<Food, (int, GameObject)>();
        int shownLevel;

        /// <summary>One box for each food that is stored here, with how many there are written on it.</summary>
        public void ShowStock(SaveData s)
        {
            int level = s.Level(need);
            foreach (var f in Rules.AllFoods)
            {
                int count = s.Count(f, place);
                shown.TryGetValue(f, out var old);
                if (old.count == count && (level == shownLevel || place == Place.Shelf)) continue;
                if (old.box) Destroy(old.box);
                shown[f] = (count, count > 0 ? StockBox(f, count, level) : null);
            }
            shownLevel = level;
        }

        GameObject StockBox(Food f, int count, int level)
        {
            // Every food keeps its own place, so boxes never move about
            int column, row;
            Vector3 at;
            float size;
            bool chest = place == Place.Freezer, big = level > 1;
            if (chest)
            {
                column = (int)f % 4; row = (int)f / 4;
                size = big ? .5f : .45f;
                at = new Vector3((row - 1) * (big ? .26f : .235f), big ? .76f : .66f, (1.5f - column) * (big ? .5f : .3f));
            }
            else if (place == Place.Fridge)
            {
                column = (int)f % 3; row = (int)f / 3;
                size = big ? .75f : .48f;
                float height = big ? 2.1f : 1.8f;
                at = new Vector3((column - 1) * (big ? .54f : .31f), .215f + (3 - row) * (height - .2f) / 4, -.2f);
            }
            else if (place == Place.Cupboard)
            {
                size = 1;
                at = new Vector3((f - Food.Milk) * .8f, .875f, -.05f);
            }
            else
            {
                column = (int)f % 4; row = (int)f / 4;
                size = 1;
                at = new Vector3(-.93f + column * .62f, .225f + (2 - row) * .65f, -.05f);
            }
            var box = Item.Box(f, count).Show(transform, at).transform;
            box.localScale = Vector3.one * size;
            if (chest) box.localRotation = Quaternion.Euler(0, 90, 0);
            var front = chest ? new Vector3(-.02f, .26f, -.06f) : new Vector3(0, .13f * size, -.25f * size - .07f);
            Kit.Label(box, box.position + front, count.ToString(), chest ? .19f : Mathf.Lerp(.2f, .3f, size), chest ? 49 : 30);
            return box.gameObject;
        }

        Act OfferStall(Worker w, Game g)
        {
            if (g.Phase != Phase.Morning) return null;
            var o = g.market[slot];
            if (o.boxes == 0) return Hint("Sold out");
            string text = $"Buy {Rules.BoxSize} {o.food.Info().name} for ${o.price}";
            var box = Item.Box(o.food);
            if (g.Save.money < o.price) return Hint(text + ". Not enough money");
            return w.CanAdd(box) ? Can(text, () => { g.Save.money -= o.price; o.boxes--; w.Add(box); g.ShowMarket(); g.sfx.Buy(); }) : null;
        }

        Act OfferBoxes(Worker w, Game g)
        {
            if (g.boxes.Count == 0) return null;
            var top = g.boxes[g.boxes.Count - 1];
            return w.CanAdd(top) ? Can("Pick up " + top, () => { g.boxes.Remove(top); w.Add(top); g.ShowBoxes(); g.sfx.Pick(); }) : null;
        }
    }
}
