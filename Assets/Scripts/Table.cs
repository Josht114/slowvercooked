using System;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>A table with one chair. The customer sits on the kitchen side, facing the camera.</summary>
    public class Table : Fixture
    {
        [NonSerialized] public Customer customer;
        [NonSerialized] public bool plateLeft; // a dirty plate is waiting to be cleared
        [NonSerialized] public bool messy;     // needs a wipe before the day can end
        static readonly Vector3 PlateSpot = new Vector3(0, .812f, .34f);

        public Vector2 Seat => Pos + new Vector2(0, 1.1f);
        public Vector2 Side => Pos + new Vector2(1.35f, 0);

        public void ShowFood(Item dish) => ShowModel(dish.Show(transform, PlateSpot));
        public void LeavePlate()
        {
            if (cafe) { ShowModel(null); return; } // paper cups, so nothing to clear
            plateLeft = messy = true;
            ShowModel(Item.DirtyPlate().Show(transform, PlateSpot));
        }
        public void TakePlate() { plateLeft = false; ShowModel(null); }

        public override void Reset()
        {
            base.Reset();
            customer = null;
            plateLeft = messy = false;
        }

        public override Act Offer(Worker w, Game g)
        {
            var c = customer;
            if (c != null && c.mood == Mood.Ordering) return Can("Take the order", () => g.TakeOrder(c));
            if (c != null && c.mood == Mood.Waiting)
            {
                var dish = w.held.Find(h => h.Dish == c.order);
                if (dish != null) return Can("Serve " + dish, () => g.Serve(c, w, dish));
                return w.held.Exists(h => h.Dish != null) ? Hint($"They ordered {c.order.Info().name}") : null;
            }
            if (plateLeft)
            {
                var dirty = Item.DirtyPlate();
                return w.CanAdd(dirty) ? Can("Clear the plate", () => { TakePlate(); w.Add(dirty); g.sfx.Pick(); }) : null;
            }
            if (messy && c == null && w.held.Count == 0) return Hold("Wipe the table", .9f, () => { messy = false; g.sfx.Pick(); });
            return null;
        }
    }
}
