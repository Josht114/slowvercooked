using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Slovercooked
{
    /// <summary>The pages that open on the right: title, players, shop, menu, orders and pause.</summary>
    public partial class Game
    {
        readonly List<Controls> team = new List<Controls>();
        int chosen, eraseSlot = -1;
        bool joining, lostController, bagOpen;

        /// <summary>Buttons that work in menus as well as in the game.</summary>
        void StepMenus()
        {
            if (joining) { StepJoining(); return; }
            if (Phase == Phase.Title) { if (hud.CanGoBack && Controls.BackPressed()) hud.Back(); return; }
            if (Paused)
            {
                if (bagOpen && players.Any(p => p.controls.Bag)) { Resume(); return; }
                if (lostController && !players.Any(p => p.controls.Lost)) Resume();
                else if (Controls.PausePressed() || Controls.BackPressed()) Resume();
                return;
            }
            if (hud.PageOpen) { if (hud.CanGoBack && Controls.BackPressed()) hud.Back(); return; }
            lostController = players.Any(p => p.controls.Lost);
            if (lostController || Controls.PausePressed()) { ShowPausePage(); return; }
            var opener = players.Find(p => p.controls.Bag && p.picker == null);
            if (opener != null) ShowBagPage(opener);
        }

        /* ---------- Title ---------- */

        void ShowTitlePage()
        {
            joining = false;
            hud.Show(new Page
            {
                title = "Slovercooked",
                body = () => "Run a restaurant as a sloth. Put the food away, set a menu, cook what people order, then clean up and shop for tomorrow.\n\nChoose a restaurant:",
                rows = () =>
                {
                    var rows = new List<Row>();
                    for (int i = 0; i < SaveFiles.Slots; i++)
                    {
                        int slot = i;
                        var s = SaveFiles.Load(slot);
                        rows.Add(new Row
                        {
                            name = $"<b>Restaurant {slot + 1}</b>",
                            desc = s == null ? "Empty" : $"{(s.evening ? "Before day" : "Day")} {s.day}, ${s.money}, {s.stars:0.0} stars",
                            value = s == null ? "New" : "Play",
                            click = () => { chosen = slot; ShowTeamPage(); },
                        });
                        if (s != null) rows.Add(new Row
                        {
                            name = "", desc = eraseSlot == slot ? "This can't be undone." : "",
                            value = eraseSlot == slot ? "Really?" : "Erase", quiet = true,
                            click = () => { if (eraseSlot == slot) { SaveFiles.Delete(slot); eraseSlot = -1; } else eraseSlot = slot; },
                        });
                    }
                    return rows;
                },
                main = "Quit game", mainClick = Application.Quit, mainQuiet = true,
            });
        }

        void ShowTeamPage()
        {
            eraseSlot = -1;
            joining = false;
            hud.Show(new Page
            {
                title = "Who is playing?",
                body = () => "Up to four people can run the restaurant together on this screen, with controllers or by sharing the keyboard.\n\nMore customers come when there are more of you.",
                rows = () => new List<Row>
                {
                    new Row { name = "<b>On my own</b>", desc = "Keyboard or controller, whichever you pick up.", value = "Start", click = () => Begin(chosen, new List<Controls> { new Controls() }) },
                    new Row { name = "<b>Together</b>", desc = "Two to four players.", value = "Choose", click = ShowJoinPage },
                },
                backText = "Back", back = ShowTitlePage,
            });
        }

        void ShowJoinPage()
        {
            team.Clear();
            joining = true;
            joinReady = Time.unscaledTime + .3f;
            hud.Show(new Page
            {
                title = "Join in",
                body = () => "Press <b>A</b> (or Cross) on a controller, <b>Space</b> for the left of the keyboard, or <b>Enter</b> for the right.\n\n" +
                    (team.Count < 2 ? "You need at least two players." : "Everyone here? Player 1 presses their button again to start."),
                rows = () => Enumerable.Range(0, 4).Select(i => new Row
                {
                    name = $"<b><color={(i == 0 ? "#3b2417" : Colours[i])}>\u25cf</color> Player {i + 1}</b>",
                    desc = i < team.Count ? team[i].Name : "Waiting...",
                }).ToList(),
                main = "Start", mainClick = StartTeam, mainOn = () => team.Count >= 2,
                backText = "Back", back = ShowTeamPage, noKeys = true,
            });
        }

        float joinReady;

        void StepJoining()
        {
            if (Controls.BackPressed()) { hud.Back(); return; }
            if (Time.unscaledTime < joinReady) return;
            var c = Controls.Joining();
            if (c != null) Join(c);
        }

        public void Join(Controls c)
        {
            int i = team.FindIndex(q => q.Same(c));
            if (i == 0 && team.Count >= 2) { StartTeam(); return; }
            if (i >= 0 || team.Count == 4) return;
            team.Add(c);
            sfx.Ready();
            hud.RefreshPage();
        }

        void StartTeam()
        {
            if (team.Count < 2) return;
            joining = false;
            Begin(chosen, team.ToList());
        }

        /* ---------- Pause ---------- */

        void ShowPausePage()
        {
            Paused = true;
            hud.Show(new Page
            {
                title = lostController ? "Controller lost" : "Paused",
                body = () => (lostController ? "A controller was switched off or unplugged. Connect it again to carry on.\n\n" : "") +
                    "Move: WASD, arrows or left stick. Use: Space, E, Enter or A. Close a cupboard: Q, Backspace or B. Inventory: Tab, / or Y.\n\nSaved every morning and evening. If you leave now, this day starts again from its morning.",
                rows = () => new List<Row>
                {
                    new Row { name = "<b>Sound</b>", desc = sfx.Muted ? "Off" : "On", value = sfx.Muted ? "Turn on" : "Turn off", click = () => sfx.Muted = !sfx.Muted },
                    new Row { name = "<b>Leave</b>", desc = "Go back to the title screen.", value = "Leave", click = Quit },
                }.Concat(RecipeRows()).ToList(),
                main = "Carry on", mainClick = Resume,
            });
        }

        IEnumerable<Row> RecipeRows() => Rules.AllDishes.Where(Save.Knows).Select(d => new Row { name = "<b>" + Rules.Cap(d.Info().name) + "</b>", desc = Recipe(d) });

        static string Recipe(Dish d)
        {
            string text = string.Join(" + ", d.Info().parts.Select(p => p.ToString()));
            return d == Dish.Soup ? "chop tomato + onion, then cook in the pot" : d == Dish.Pizza ? "dough + chopped tomato + cheese, then bake" : text;
        }

        void Resume() { Paused = lostController = bagOpen = false; hud.HidePage(); }

        /* ---------- Inventory ---------- */

        /// <summary>A player's tools and clothes. The game waits while it is open.</summary>
        public void ShowBagPage(Worker w)
        {
            Paused = bagOpen = true;
            hud.Show(new Page
            {
                title = players.Count > 1 ? $"Player {w.number + 1}'s inventory" : "Your inventory",
                body = () => "<b>Hands:</b> " + (w.held.Count == 0 ? "empty" : string.Join(", ", w.held.Select(h => h.ToString()))) +
                    $"\n<b>Wearing:</b> {w.Wearing.name}. {w.Wearing.desc}\n\nUpgrade your tools at {Shop.Kitchen.Info().name.ToLower()} and buy outfits at the clothes shop. Both are in the town square.",
                rows = () => new[] { Up.Knife, Up.Sponge, Up.Gloves }.Select(ToolRow)
                    .Concat(Rules.AllOutfits.Where(o => Save.outfits[(int)o]).Select(o => OutfitRow(o, w))).ToList(),
                main = "Close", mainClick = Resume,
            });
        }

        Row ToolRow(Up tool)
        {
            int level = Save.Level(tool), best = tool.Info().costs.Length;
            int faster = Mathf.RoundToInt((Mathf.Pow(1.25f, level) - 1) * 100);
            return new Row
            {
                picture = ToolModel(tool),
                name = $"<b>{tool.Info().tool[level]}</b>  <size=12>{(level == best ? "the best there is" : $"level {level + 1} of {best + 1}")}</size>",
                desc = tool == Up.Gloves ? $"Cooked food burns after {BurnTime:0} seconds."
                    : (tool == Up.Knife ? "For chopping." : "For washing and cleaning.") + (level > 0 ? $" {faster}% faster than at first." : ""),
            };
        }

        Row OutfitRow(Outfit o, Worker w)
        {
            var i = o.Info();
            bool mine = Save.outfits[(int)o], on = w.outfit == o;
            return new Row
            {
                picture = "Characters/" + i.model,
                name = $"<b>{i.name}</b>{(!mine && i.day > 0 && i.day == Save.DaysDone ? "  <color=#b02a18>NEW</color>" : "")}",
                desc = i.desc,
                value = on ? "Wearing" : mine ? "Wear" : "$" + i.cost,
                on = !on && (mine || Save.money >= i.cost),
                click = () => { if (Save.outfits[(int)o]) Wear(w, o); else BuyOutfit(w, o); },
            };
        }

        /* ---------- Today's menu ---------- */

        public void ShowMenuPage()
        {
            hud.Show(new Page
            {
                title = "Today's menu",
                body = () => "Customers choose from the dishes you turn on. A dish needs all its ingredients in the storeroom.",
                rows = () => Rules.AllDishes.Where(Save.Knows).Select(d =>
                {
                    var missing = d.Info().parts.Where(p => Save.Count(p.food) == 0).Select(p => p.food.Info().name).ToList();
                    int most = d.Info().parts.Min(p => Save.Count(p.food));
                    return new Row
                    {
                        name = $"<b>{Rules.Cap(d.Info().name)}</b>  ${d.Info().price}",
                        desc = missing.Count > 0 ? "Out of " + string.Join(", ", missing) : $"Enough for {most}: " + string.Join(", ", d.Info().parts.Select(p => p.food.Info().name)),
                        value = missing.Count > 0 ? "No food" : Save.menu[(int)d] ? "On" : "Off",
                        on = missing.Count == 0, quiet = !Save.menu[(int)d],
                        click = () => Save.menu[(int)d] = !Save.menu[(int)d],
                    };
                }).ToList(),
                main = "Done", mainClick = hud.HidePage, back = hud.HidePage,
            });
        }

        /* ---------- Ordering food ---------- */

        int BoxPrice(Food f, bool rush) => Mathf.CeilToInt(f.Info().cost * Rules.BoxSize * (rush ? Rules.RushPrice : 1));

        public void ShowOrderPage(bool rush)
        {
            var basket = new int[Rules.Foods.Length];
            int Total() => Rules.AllFoods.Sum(f => basket[(int)f] * BoxPrice(f, rush));
            // Coffee shop supplies are put away for you, so there has to be room for them
            bool Fits(Food f) => !f.Info().Cafe || Save.Used(Place.Cupboard) + Save.CafeFoods.Sum(q => basket[(int)q] + Save.orders[(int)q]) * Rules.BoxSize + Rules.BoxSize <= Save.Capacity(Place.Cupboard);
            hud.Show(new Page
            {
                title = rush ? "Rush delivery" : "Order for tomorrow",
                body = () => (rush ? "Comes at once, but costs half as much again." : "Comes tomorrow morning.") + $" A box holds {Rules.BoxSize} portions.\n" +
                    string.Join(", ", new[] { Place.Shelf, Place.Fridge, Place.Freezer, Place.Cupboard }.Where(p => Save.Capacity(p) > 0).Select(p => $"{p} {Save.Used(p)} of {Save.Capacity(p)}")) +
                    $"\nKeeps: days on the shelf / in a fridge / in a freezer.{(Save.HasCafe ? " Coffee shop supplies are put away for you." : "")}\n\nTotal <b>${Total()}</b> of ${Save.money}",
                rows = () => Save.KnownFoods.Concat(Save.CafeFoods).Select(f =>
                {
                    int coming = Save.orders[(int)f];
                    var i = f.Info();
                    return new Row
                    {
                        name = $"<b>{Rules.Cap(i.name)}</b>  ${BoxPrice(f, rush)}",
                        desc = $"Have {Save.Count(f)}{(coming > 0 ? $", {coming * Rules.BoxSize} coming" : "")}. Keeps {(i.Cafe ? i.cupboard.ToString() : $"{i.shelf}/{i.fridge}/{i.freezer}")} days",
                        value = basket[(int)f].ToString(),
                        less = () => { if (basket[(int)f] > 0) basket[(int)f]--; },
                        click = () => { if (Total() + BoxPrice(f, rush) <= Save.money && Fits(f)) basket[(int)f]++; else sfx.Bad(); },
                    };
                }).ToList(),
                main = "Order", mainOn = () => Total() > 0, mainClick = () => { PlaceOrder(basket, rush); hud.HidePage(); },
                backText = "Cancel", back = hud.HidePage,
            });
        }

        public void PlaceOrder(int[] basket, bool rush)
        {
            int total = Rules.AllFoods.Sum(f => basket[(int)f] * BoxPrice(f, rush));
            if (total > Save.money) return;
            Save.money -= total;
            spent += total;
            foreach (var f in Rules.AllFoods)
                if (rush) Deliver(f, basket[(int)f]);
                else Save.orders[(int)f] += basket[(int)f];
            if (rush) ShowBoxes();
            sfx.Buy();
        }

        void AskFinish()
        {
            if (Save.orders.Sum() > 0) { EndDay(); return; }
            hud.Show(new Page
            {
                title = "Nothing ordered",
                body = () => "You haven't ordered any food for tomorrow. The order desk is in the storeroom.\n\nYou can still use what is left, visit the market or pay for a rush delivery in the morning.",
                rows = () => new List<Row>(),
                main = "Finish anyway", mainClick = EndDay, backText = "Go back", back = hud.HidePage,
            });
        }

        /* ---------- Evening and the town ---------- */

        /// <summary>Pops up when the last customer has gone: today's takings and what is new in town.</summary>
        void ShowClosedPage()
        {
            Row New(string name, string cost, Shop shop, string desc) => new Row { name = $"<b>{name}</b>  {cost} <size=13>at {shop.Info().name}</size>", desc = desc };
            var fresh = Rules.Shops.SelectMany(s => s.sells).Where(u => u.Info().day == Save.DaysDone && Save.OnSale(u) && Save.NextCost(u) > 0).Select(u => New(u.Info().name, Price(u), Rules.SoldBy(u), u.Info().desc))
                .Concat(Rules.Ads.Where(a => a.day == Save.DaysDone).Select(a => New(a.name, "$" + a.cost, Shop.Adverts, a.desc)))
                .Concat(Rules.Outfits.Where(o => o.day == Save.DaysDone).Select(o => New(o.name, "$" + o.cost, Shop.Clothes, o.desc))).ToList();
            hud.Show(new Page
            {
                popup = true,
                title = "Closed for the day",
                body = () => $"<size=22><color=#2f7347><b>You made ${earned}</b></color></size>\nServed {served}, left hungry {lost}.{(Save.HasCafe ? $" The coffee shop made ${cafeEarned} of it." : "")} You now have ${Save.money}{Bills()}.\n\n" +
                    (fresh.Count > 0 ? "<b>New in the town square:</b>" : "Nothing new in town today, but the shops are open."),
                rows = () => fresh,
                main = "Carry on", mainClick = hud.HidePage, back = hud.HidePage,
            });
        }

        /// <summary>What has to be paid tonight, for the end of a sentence.</summary>
        string Bills()
        {
            var due = new List<string>();
            if (WagesDue > 0) due.Add($"${WagesDue} of wages");
            if (Save.Rent > 0) due.Add($"${Save.Rent} of rent");
            return due.Count > 0 ? $", with {string.Join(" and ", due)} to pay tonight" : "";
        }

        void ShowReportPage()
        {
            hud.Show(new Page
            {
                title = Save.day > 1 ? $"Day {Save.day - 1} is done" : "Before day 1",
                body = () => Save.news + (Save.ad > 0 ? $"\nBooked for tomorrow: <b>{Rules.Ads[Save.ad - 1].name}</b>" : ""),
                rows = () => new List<Row>(),
                main = "Start day " + Save.day, mainClick = StartMorning,
                backText = "Leave", backClickOnly = Quit,
            });
        }

        /// <summary>Inside one of the shops in the square.</summary>
        public void ShowTownPage(Shop shop, Worker w)
        {
            hud.Show(new Page
            {
                title = shop.Info().name,
                body = () => shop.Info().desc + $"\n\nYou have <b>${Save.money}</b>." +
                    (shop == Shop.Adverts ? $" Adverts bought now are for <b>{(Phase == Phase.Morning ? "today" : "tomorrow")}</b>." : "") +
                    (shop != Shop.Adverts && shop != Shop.Clothes && !shop.Info().sells.Any(ForSale) ? "\n\n" + NothingHere(shop) : ""),
                rows = () => (shop == Shop.Adverts ? AdRows() : shop == Shop.Clothes ? Rules.AllOutfits.Where(o => Save.outfits[(int)o] || o.Info().day <= Save.DaysDone).Select(o => OutfitRow(o, w)).ToList() : new List<Row>()).Concat(shop.Info().sells.Where(ForSale)
                    .OrderByDescending(u => u.Info().day == Save.DaysDone).ThenBy(Save.NextCost).Select(UpgradeRow)).ToList(),
                main = "Done", mainClick = hud.HidePage, back = hud.HidePage,
            });
        }

        string NothingHere(Shop shop)
        {
            if (shop == Shop.Cafe) return $"The owner will sell it after day {Up.Cafe.Info().day}. It costs ${Up.Cafe.Info().costs[0]}.";
            return shop.Info().sells.All(u => Save.NextCost(u) == 0) ? "You have everything they sell." : "Nothing for you today. Come back another day.";
        }

        /// <summary>Pops up when the coffee shop is bought, to say how it works.</summary>
        void ShowCafePage()
        {
            Row Tip(string name, string desc) => new Row { name = $"<b>{name}</b>", desc = desc };
            hud.Show(new Page
            {
                popup = true,
                title = "The coffee shop is yours",
                body = () => "It is all cleaned up, with coffee and milk in the cupboard to start you off. It is open at the same time as the restaurant, but only while its own sign says so.",
                rows = () => new List<Row>
                {
                    Tip("Coffee", "Beans in the machine, then serve the cup."),
                    Tip("Latte", "Take milk from the cupboard while you hold a coffee."),
                    Tip("Supplies", "Order at either desk. They are put away for you."),
                    Tip("Barista", $"${Up.Barista.Info().wage} a day at recruitment. Runs it while you cook."),
                },
                main = "Carry on", mainClick = hud.HidePage, back = hud.HidePage,
            });
        }

        bool ForSale(Up u) => Save.OnSale(u) && (Save.NextCost(u) > 0 || u.Info().wage > 0); // staff stay listed so they can be let go

        string Price(Up u) => u.Info().wage > 0 ? $"${u.Info().wage} a day" : "$" + Save.NextCost(u);

        Row UpgradeRow(Up u)
        {
            var i = u.Info();
            bool later = Save.Bought(u) > 0 && i.laterName != null, fresh = i.day > 0 && i.day == Save.DaysDone;
            if (i.wage > 0) return new Row
            {
                name = $"<b>{i.name}</b>  {Price(u)}{(fresh ? "  <color=#b02a18>NEW</color>" : "")}",
                desc = i.desc,
                value = Save.Level(u).ToString(),
                on = Save.NextCost(u) > 0,
                click = () => Buy(u),
                less = () => LetGo(u),
            };
            string missing = Save.Missing(u);
            int cost = Save.NextCost(u);
            return new Row
            {
                picture = i.tool != null ? u.ToString() + (Save.Level(u) + 1) : null,
                name = $"<b>{(i.tool != null ? i.tool[Save.Level(u) + 1] : later ? i.laterName : i.name)}</b>  {(fresh ? "<color=#b02a18>NEW</color>" : i.grows > 0 ? $"<size=12>bought {Save.Bought(u)}</size>" : i.costs.Length > 1 ? $"<size=12>{Save.Bought(u)} of {i.costs.Length}</size>" : "")}",
                desc = missing ?? (later ? i.laterDesc : i.desc),
                value = "$" + cost,
                on = missing == null && Save.money >= cost,
                click = () => Buy(u),
            };
        }

        List<Row> AdRows()
        {
            int booked = Phase == Phase.Morning ? Save.ad : Save.nextAd;
            return Enumerable.Range(0, Rules.Ads.Length).Where(i => Rules.Ads[i].day <= Save.DaysDone).Select(i => new Row
            {
                name = $"<b>{Rules.Ads[i].name}</b>",
                desc = Rules.Ads[i].desc,
                value = booked == i + 1 ? "Booked" : "$" + Rules.Ads[i].cost,
                on = booked == 0 && Save.money >= Rules.Ads[i].cost,
                click = () => BuyAd(i),
            }).ToList();
        }

        /* ---------- What to do next ---------- */

        public string Goal()
        {
            if (Phase == Phase.Morning)
            {
                if (BoxesOut > 0) return $"Morning: put the delivery in the storeroom ({BoxesOut} to go)";
                return "Morning: visit the town square, set the menu on the blackboard, then turn the sign by the door";
            }
            if (Phase == Phase.Open)
            {
                if (TimeLeft <= 0) return "Last orders: finish serving everyone inside";
                if (customers.Count > 0 && customers.All(c => c.table.cafe)) return "Serve the coffee shop: beans in the machine, and milk from the cupboard for a latte";
                return customers.Any(c => c.mood == Mood.Ordering) ? "Take the order of the customer with the question mark" : "Cook what is on the tickets, put it on a plate and serve it";
            }
            if (Phase == Phase.Closing)
            {
                int mess = Tables.Count(t => t.messy) + spills.Count;
                if (mess > 0) return $"Closing: wipe the tables and mop the floor ({mess} left)";
                return Save.orders.Sum() == 0 ? "Closing: order tomorrow's food at the desk in the storeroom" : "All done. Visit the shops in the square, or turn the sign by the door to finish the day";
            }
            return "";
        }
    }
}
