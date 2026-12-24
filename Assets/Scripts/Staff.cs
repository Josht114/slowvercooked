using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Slovercooked
{
    [Flags] public enum Role { Waiter = 1, Chef = 2, Cleaner = 4, Barista = 8 }

    /// <summary>A hired waiter, chef, cleaner or barista. They use the same cookers, counters and plates as the players.</summary>
    public class Staff : Worker
    {
        class Job
        {
            public Vector2 at, look;
            public float time;               // how long it takes once there
            public object target;            // so two people don't do the same job
            public Func<bool> valid;         // someone else may have been first
            public Func<bool> ready;         // wait for this before starting
            public Action done;
        }

        public Role role;
        public Vector2 home;
        public Dish? cooking;
        readonly Game g;
        Job job;
        IEnumerator<Job> plan; // the steps of a dish
        float busy, waited;
        bool arrived, stop;

        public Staff(Game game) : base(game) { g = game; }

        public void Cancel()
        {
            foreach (var f in g.restaurant.fixtures) if (f.user == this) f.user = null;
            job = null;
            plan = null;
            cooking = null;
            busy = 0;
        }

        public void GoHome() { Cancel(); body.path.Clear(); body.path.AddRange(g.nav.Find(body.Pos, home)); }

        bool Taken(object target) => g.staff.Any(s => s != this && s.job != null && s.job.target == target);

        void Begin(Job j)
        {
            job = j;
            arrived = false;
            busy = waited = 0;
            body.path.Clear();
            if (Vector2.Distance(body.Pos, j.at) > .1f) body.path.AddRange(g.nav.Find(body.Pos, j.at));
        }

        public void Step(float dt)
        {
            float speed = 3.2f * (1 + .1f * g.Save.Level(Up.Shoes));
            if (job == null)
            {
                var next = NextJob();
                if (next != null) Begin(next);
                else
                {
                    if (body.path.Count == 0 && Vector2.Distance(body.Pos, home) > .5f) body.path.AddRange(g.nav.Find(body.Pos, home));
                    body.Walk(speed * .8f, dt);
                    return;
                }
            }
            if (!arrived)
            {
                if (body.path.Count > 0 && !body.Walk(speed, dt)) return;
                arrived = true;
            }
            body.Face(job.look - body.Pos, dt);
            body.Animate(false, dt);
            if (job.valid != null && !job.valid())
            {
                bool partOfDish = plan != null;
                job = null;
                if (partOfDish) GiveUp();
                return;
            }
            if (job.ready != null && !job.ready())
            {
                if ((waited += dt) > 45) GiveUp(); // nothing is coming free, so start again
                return;
            }
            busy += dt;
            if (busy < job.time) return;
            var finished = job;
            job = null;
            finished.done();
            if (stop) GiveUp();
        }

        void GiveUp()
        {
            stop = false;
            Cancel();
            DropAll();
        }

        Job At(Fixture f, Action done, float time = .15f) => new Job { at = f.stand, look = f.Pos, target = f, done = done, time = time };

        Job NextJob()
        {
            if (plan != null)
            {
                if (plan.MoveNext()) return plan.Current;
                Cancel();
            }
            Job j = null;
            if ((role & Role.Waiter) != 0) j = WaiterJob();
            if (j == null && (role & Role.Chef) != 0 && held.Count == 0 && g.Phase == Phase.Open && StartDish()) return NextJob();
            if (j == null && (role & Role.Cleaner) != 0) j = CleanerJob();
            if (j == null && (role & Role.Barista) != 0)
            {
                j = BaristaJob();
                if (j == null && StartDrink()) return NextJob();
            }
            return j;
        }

        /* ---------- Waiting ---------- */

        Job SinkJob() => held.Any(h => h.kind == Item.Kind.Dirty) ? At(g.restaurant.sink, () => g.DropDirty(this)) : null;

        Job ClearJob()
        {
            if (held.Any(h => h.kind != Item.Kind.Dirty) || !CanAdd(Item.DirtyPlate())) return null;
            var t = g.Tables.FirstOrDefault(q => q.plateLeft && !Taken(q));
            return t ? new Job { at = t.Side, look = t.Pos, target = t, valid = () => t.plateLeft, time = .15f, done = () => { t.TakePlate(); Add(Item.DirtyPlate()); } } : null;
        }

        Job ServeJob(Customer c, Item dish) => new Job { at = c.table.Side, look = c.table.Pos, target = c, valid = () => c.mood == Mood.Waiting, time = .15f, done = () => g.Serve(c, this, dish) };

        Job WaiterJob()
        {
            var dish = held.FirstOrDefault(h => h.Dish != null);
            if (dish != null)
            {
                var c = g.Waiting(dish.Dish.Value).Where(q => !Taken(q)).OrderBy(q => q.patience).FirstOrDefault();
                if (c != null) return ServeJob(c, dish);
                var spot = g.restaurant.fixtures.OrderBy(f => !f.pass).FirstOrDefault(f => f.kind == Fix.Spot && !f.cafe && f.Owned(g) && f.item == null && f.user == null);
                if (spot && g.Phase == Phase.Open) return At(spot, () => { if (spot.item == null) { Remove(dish); spot.SetItem(dish); } });
                return At(g.restaurant.bin, () => Replace(dish, Item.DirtyPlate()));
            }
            var asks = g.customers.Where(q => q.mood == Mood.Ordering && !Taken(q)).OrderBy(q => q.patience).FirstOrDefault();
            if (asks != null && held.Count == 0) return new Job { at = asks.table.Side, look = asks.table.Pos, target = asks, valid = () => asks.mood == Mood.Ordering, time = .4f, done = () => g.TakeOrder(asks) };
            if (held.Count == 0)
            {
                var ready = g.restaurant.fixtures.FirstOrDefault(f => f.kind == Fix.Spot && !f.cafe && f.item?.Dish != null && !f.item.Paper && !Taken(f)
                    && g.Waiting(f.item.Dish.Value).Count() > g.staff.Count(s => s.held.Any(h => h.Dish == f.item.Dish)));
                if (ready) return new Job { at = ready.front, look = ready.Pos, target = ready, valid = () => ready.item?.Dish != null, time = .15f, done = () => { var i = ready.item; ready.SetItem(null); Add(i); } };
            }
            return ClearJob() ?? SinkJob();
        }

        /* ---------- Cleaning ---------- */

        Job Wash() => At(g.restaurant.sink, () => { if (g.DirtyPlates > 0) { g.DirtyPlates--; g.CleanPlates++; } }, 1.2f);
        Job Scrub(Fixture f) => At(f, () => { if (f.state == CookState.Dirty || f.state == CookState.Burnt) f.Empty(); }, 1.8f);

        Job CleanerJob()
        {
            var j = ClearJob() ?? SinkJob();
            if (j != null) return j;
            if (held.Count > 0) return null;
            if (g.DirtyPlates > 0 && !Taken(g.restaurant.sink))
                return Wash();
            var black = g.restaurant.fixtures.FirstOrDefault(f => !f.cafe && (f.state == CookState.Dirty || f.state == CookState.Burnt) && !Taken(f));
            if (black) return Scrub(black);
            var spill = g.spills.FirstOrDefault(q => !Taken(q));
            if (spill) return new Job { at = spill.Pos + new Vector2(0, .4f), look = spill.Pos, target = spill, valid = () => g.spills.Contains(spill), time = 1.4f, done = () => g.RemoveSpill(spill) };
            var t = g.Tables.FirstOrDefault(q => q.messy && !q.plateLeft && q.customer == null && !Taken(q));
            if (t) return new Job { at = t.Side, look = t.Pos, target = t, valid = () => t.messy, time = 1, done = () => t.messy = false };
            return null;
        }

        /* ---------- Cooking ---------- */

        /// <summary>What people in one of the two places are waiting for, the least patient first.</summary>
        List<Dish> Orders(bool cafe) => g.customers.Where(c => c.mood == Mood.Waiting && c.table.cafe == cafe).OrderBy(c => c.patience).Select(c => c.order).Distinct().ToList();

        bool StartDish()
        {
            foreach (var d in Orders(false))
            {
                if (g.Demand(d) <= 0 || !d.Info().parts.All(p => g.Save.Count(p.food) > 0)) continue;
                cooking = d;
                plan = Make(d).GetEnumerator();
                return true;
            }
            return false;
        }

        IEnumerable<Fixture> Free(Fix kind) => g.restaurant.fixtures.Where(f => f.kind == kind && f.cafe == (role == Role.Barista) && f.Owned(g) && f.item == null && f.user == null && f.state == CookState.Idle);

        /// <summary>The steps of one dish: fetch, chop, cook, plate and put on the pass.</summary>
        IEnumerable<Job> Make(Dish dish)
        {
            var info = dish.Info();
            var foods = info.parts.Select(p => p.food).ToList();

            // Fetch, visiting each cupboard once
            while (foods.Count > 0)
            {
                var places = g.restaurant.fixtures.Where(f => f.kind == Fix.Storage && f.Owned(g) && foods.Any(q => g.Save.Count(q, f.place) > 0));
                var from = places.OrderByDescending(f => foods.Count(q => g.Save.Count(q, f.place) > 0)).FirstOrDefault();
                if (!from) { stop = true; yield break; }
                yield return At(from, () =>
                {
                    foreach (var f in foods.ToList())
                    {
                        float age = g.Save.Take(f, from.place);
                        if (age < 0) continue;
                        Add(Item.Of(f, Prep.Raw, age));
                        foods.Remove(f);
                    }
                }, .5f);
            }

            var toCook = info.cooking?.parts ?? new Part[0];
            foreach (var part in toCook.Concat(info.parts).Where(p => p.prep == Prep.Chopped).Distinct().ToList())
            {
                Fixture board = null;
                yield return Wait(() => board = Claim(Fix.Board, null));
                yield return At(board, () => { Swap(new Part(part.food, Prep.Raw), part); board.user = null; }, 1.4f);
            }

            if (info.cooking != null) foreach (var j in Cook(info.cooking)) yield return j;

            if (g.CleanPlates == 0 && g.DirtyPlates > 0) yield return Wash();
            var plate = At(g.restaurant.rack, () =>
            {
                g.CleanPlates--;
                var done = Item.CleanPlate();
                done.parts.AddRange(info.parts);
                held.Clear();
                Add(done);
            });
            plate.target = null; // the rack is for everyone
            plate.ready = () => g.CleanPlates > 0;
            yield return plate;

            Fixture spot = null;
            yield return Wait(() => spot = Claim(Fix.Spot, null));
            var put = At(spot, () => { var i = Last; Remove(i); spot.SetItem(i); spot.user = null; });
            put.valid = () => spot.item == null;
            yield return put;
        }

        /// <summary>Uses a cooker, from putting the food in to taking it out. Stop ends the whole plan.</summary>
        IEnumerable<Job> Cook(Cooking cooking)
        {
            Fixture cooker = null;
            var all = g.restaurant.fixtures.Where(f => f.kind == Fix.Cooker && f.cooker == cooking.cooker && f.Owned(g)).ToList();
            var black = all.FirstOrDefault(f => (f.state == CookState.Dirty || f.state == CookState.Burnt) && f.user == null);
            if (black && !Free(Fix.Cooker).Any(all.Contains)) yield return Scrub(black);
            yield return Wait(() => cooker = Claim(Fix.Cooker, cooking.cooker));
            yield return At(cooker, () =>
            {
                foreach (var p in cooking.parts) { var i = held.Find(h => h.parts[0].Equals(p)); if (i != null && cooker.Load(i)) Remove(i); }
                if (cooker.state != CookState.Cooking) stop = true;
            });
            if (stop) yield break;
            var cook = At(cooker, () =>
            {
                Add(cooker.Empty());
                cooker.user = null;
            });
            cook.valid = () => cooker.state == CookState.Cooking || cooker.state == CookState.Ready;
            cook.ready = () => cooker.state == CookState.Ready;
            yield return cook;
        }

        /* ---------- Coffee ---------- */

        Job BaristaJob()
        {
            var drink = held.FirstOrDefault(h => h.Dish != null);
            if (drink != null)
            {
                var c = g.Waiting(drink.Dish.Value).Where(q => !Taken(q)).OrderBy(q => q.patience).FirstOrDefault();
                if (c != null) return ServeJob(c, drink);
            }
            if (held.Count > 0) DropAll(); // they left before it was ready
            // Something a player has made and left on the counter
            var ready = g.restaurant.fixtures.FirstOrDefault(f => f.cafe && f.kind == Fix.Spot && f.item != null && f.item.Paper && !Taken(f) && g.Waiting(f.item.Dish.Value).Any(q => !Taken(q)));
            if (ready) return new Job { at = ready.stand, look = ready.Pos, target = ready, valid = () => ready.item != null && ready.item.Paper, time = .15f, done = () => { var i = ready.item; ready.SetItem(null); Add(i); } };
            if (Orders(true).Count > 0) return null;
            var dirty = g.restaurant.fixtures.FirstOrDefault(f => f.cafe && f.state == CookState.Dirty && !Taken(f));
            return dirty ? Scrub(dirty) : null;
        }

        bool StartDrink()
        {
            foreach (var d in Orders(true))
            {
                if (g.Demand(d) <= 0 || !d.Info().parts.All(p => g.Save.Count(p.food) > 0)) continue;
                cooking = d;
                plan = Drink(d).GetEnumerator();
                return true;
            }
            return false;
        }

        /// <summary>The steps of a coffee, latte or cake. Serving it is the next job.</summary>
        IEnumerable<Job> Drink(Dish dish)
        {
            var cupboard = g.restaurant.cupboard;
            Job Fetch(Food f) => At(cupboard, () =>
            {
                float age = g.Save.Take(f, cupboard.place);
                if (age < 0) { stop = true; return; }
                var one = Item.Of(f, Prep.Raw, age);
                if (held.Count == 0) { Add(one); return; }
                var both = Item.Merge(held[0], one);
                if (both == null) stop = true; else Replace(held[0], both);
            }, .4f);
            var info = dish.Info();
            if (info.cooking == null) { yield return Fetch(info.parts[0].food); yield break; }
            yield return Fetch(Food.Beans);
            foreach (var j in Cook(info.cooking)) yield return j;
            if (dish == Dish.Latte) yield return Fetch(Food.Milk);
        }

        void Swap(Part a, Part b)
        {
            var i = held.Find(h => h.Loose && h.parts[0].Equals(a));
            if (i == null) stop = true; else Replace(i, Item.Of(b.food, b.prep, i.age));
        }

        Fixture Claim(Fix kind, Cooker? cooker)
        {
            var f = Free(kind).Where(q => cooker == null || q.cooker == cooker)
                .OrderBy(q => kind == Fix.Spot && !q.pass) // the pass first: it is nearer the tables and feeds the belt
                .ThenBy(q => (q.stand - body.Pos).sqrMagnitude).FirstOrDefault();
            if (f) f.user = this;
            return f;
        }

        /// <summary>Stands still until something is free.</summary>
        Job Wait(Func<bool> free) => new Job { at = body.Pos, look = body.Pos, ready = free, done = () => { } };
    }
}
