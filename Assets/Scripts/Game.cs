using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace Slovercooked
{
    public enum Phase { Title, Evening, Morning, Open, Closing }
    public enum Mood { Arriving, Ordering, Waiting, Eating, Leaving }

    public class Customer
    {
        public Person body;
        public Table table;
        public Dish order;
        public Mood mood;
        public float patience, longest, eating;
        public int pay;
        public bool gone, onBelt, stuck; // stuck: their meal can't be made any more
    }

    /// <summary>
    /// Runs the restaurant. Each day goes Morning (put food away, set the menu), Open, Closing (clean, order food)
    /// and Evening (the shop). The pages of the menus are in Menus.cs.
    /// </summary>
    public partial class Game : MonoBehaviour
    {
        [Header("Tuning")]
        public float dayLength = 300;
        public float orderPatience = 50;  // seconds a customer waits for someone to take their order
        public float foodPatience = 115;  // and then for their food
        public float eatTime = 9;
        public float burnTime = 20;
        public float walkSpeed = 4;
        public int plates = 6;

        [Header("Scene")]
        public Restaurant restaurant;
        public Camera cam;

        public class Offer { public Food food; public int boxes, price; }

        public SaveData Save { get; private set; }
        public Phase Phase { get; private set; }
        public bool Paused { get; private set; }
        public float TimeLeft { get; private set; }
        public int Slot { get; private set; } = -1;
        public readonly Nav nav = new Nav();
        public readonly List<Worker> players = new List<Worker>();
        public readonly List<Staff> staff = new List<Staff>();
        public readonly List<Customer> customers = new List<Customer>();
        public readonly List<Fixture> spills = new List<Fixture>();
        public readonly List<Item> boxes = new List<Item>();
        public readonly Offer[] market = { new Offer(), new Offer(), new Offer(), new Offer() };
        public int served, lost, earned, spent, cafeServed, cafeEarned; // today. The coffee shop's share is counted in both
        [NonSerialized] public Sfx sfx;

        class Glide { public GameObject view; public Customer to; public Item dish; public float t; public Vector3 from; }
        readonly List<Glide> gliding = new List<Glide>();
        readonly List<GameObject> marketViews = new List<GameObject>();
        Hud hud;
        ParticleSystem smoke;
        float nextCustomer, nextDrinker, puffTimer, stockCheck, lookX;
        int cleanPlates, dirtyPlates;
        readonly int[] worked = new int[Rules.Upgrades.Length]; // how many of each kind of staff worked today
        bool cameraPlaced, soldOut;

        public static readonly string[] Colours = { "#f6f3ec", "#7fb2e8", "#f2c14e", "#b98be0" };

        int Level(Up u) => Save.Level(u);
        public IEnumerable<Table> Tables => restaurant.tables.Take(Level(Up.Table));
        public IEnumerable<Customer> Waiting(Dish d) => customers.Where(c => c.mood == Mood.Waiting && c.order == d && !c.onBelt);
        public float CookTime(Cooking c) => c.time * Mathf.Pow(.85f, Level(Up.Heat));

        /// <summary>How long cooked food can wait on the cooker. Better oven gloves give more time.</summary>
        public float BurnTime => burnTime + 5 * Level(Up.Gloves);

        /// <summary>The model of one of the tools, as good as it is now.</summary>
        public string ToolModel(Up tool) => tool + Level(tool).ToString();

        /// <summary>Seconds a held job takes this player, with their tools and clothes.</summary>
        float JobTime(Worker p, Act a)
        {
            bool chop = a.fixture.kind == Fix.Board;
            return a.hold * Mathf.Pow(.8f, Level(chop ? Up.Knife : Up.Sponge)) / (1 + (chop ? p.Wearing.chop : p.Wearing.clean));
        }

        /// <summary>From 0 to 5. Decoration raises it; spills and dirty tables lower it.</summary>
        public float Ambience => Mathf.Clamp(1 + Level(Up.Decor) - .4f * spills.Count - .25f * Tables.Count(t => t.plateLeft), 0, 5);

        public int CleanPlates
        {
            get => cleanPlates;
            set
            {
                cleanPlates = value;
                var stack = Kit.Group("Plates", restaurant.rack.transform, 0, 1.17f, 0);
                for (int i = 0; i < Mathf.Min(value, 14); i++) Kit.Model("PlateStack", stack, i % 2 * .5f - .25f, i / 2 * .035f, 0).localScale *= .75f;
                restaurant.rack.ShowModel(stack.gameObject);
            }
        }

        public int DirtyPlates
        {
            get => dirtyPlates;
            set
            {
                dirtyPlates = value;
                var stack = Kit.Group("Dirty plates", restaurant.sink.transform, 0, 1.07f, 0);
                for (int i = 0; i < Mathf.Min(value, 12); i++) Kit.Model("DirtyPlate", stack, i % 2 * .5f - .25f, i / 2 * .06f, 0).localScale *= .75f;
                restaurant.sink.ShowModel(stack.gameObject);
            }
        }

        void Awake()
        {
            QualitySettings.shadowDistance = 60;
            QualitySettings.antiAliasing = 4;
            QualitySettings.vSyncCount = 1;
            sfx = gameObject.AddComponent<Sfx>();
            MakeSmoke();
            Save = SaveData.New();
            SaveFiles.ImportOld();
            hud = new GameObject("Hud").AddComponent<Hud>();
            hud.Build(this);
            restaurant.WriteSigns();
            ShowWorld();
            ShowTitlePage();
        }

        /* ---------- Starting ---------- */

        /// <summary>Opens a save file with one worker for each set of controls.</summary>
        public void Begin(int slot, List<Controls> team)
        {
            Slot = slot;
            Save = SaveFiles.Load(slot) ?? SaveData.New();
            for (int i = 0; i < team.Count; i++)
            {
                var p = new Worker(this) { controls = team[i], colour = Kit.Hex(Colours[i]), number = i };
                Dress(p, (Outfit)Save.worn[i]);
                p.body.Pos = new Vector2(8.2f - i * 1.1f, 1.6f);
                p.body.transform.rotation = Quaternion.Euler(0, 180, 0);
                players.Add(p);
            }
            hud.MakePlayerMarks();
            if (Save.evening) { Phase = Phase.Evening; ShowWorld(); ShowReportPage(); }
            else StartMorning();
        }

        /// <summary>Gives a player the body that wears this outfit.</summary>
        void Dress(Worker p, Outfit o)
        {
            var old = p.body;
            p.outfit = o;
            var look = new Look { model = o.Info().model };
            if (p.number > 0) { look.apron = Colours[p.number]; look.scarf = Colours[p.number]; }
            p.body = Person.Create("Player " + (p.number + 1), look);
            if (!old) return;
            p.body.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation);
            p.Refresh();
            Destroy(old.gameObject);
        }

        /// <summary>A player puts on something the team owns.</summary>
        public bool Wear(Worker p, Outfit o)
        {
            if (!Save.outfits[(int)o] || p.outfit == o) return false;
            Save.worn[p.number] = (int)o;
            Dress(p, o);
            sfx.Pick();
            return true;
        }

        /// <summary>Buys an outfit and puts it on.</summary>
        public bool BuyOutfit(Worker p, Outfit o)
        {
            if (!ShopsOpen || Save.outfits[(int)o] || Save.money < o.Info().cost || o.Info().day > Save.DaysDone) return false;
            Save.money -= o.Info().cost;
            Save.outfits[(int)o] = true;
            Wear(p, o);
            sfx.Buy();
            return true;
        }

        void Store() { if (Slot >= 0 && !SaveFiles.Write(Slot, Save)) hud.Banner("Could not save the game"); }

        /// <summary>Back to the title. A day that isn't finished starts again from its morning.</summary>
        public void Quit() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        void ShowWorld()
        {
            restaurant.Show(Save);
            restaurant.ShowSign(Phase == Phase.Open && TimeLeft > 0);
            nav.Set(restaurant.Obstacles(Save));
            Hire(Up.Waiter, Role.Waiter, "Waiter", new Vector2(-5.8f, 1.9f), new Vector2(7, 1.7f), "#c98d63", "#33231b");
            Hire(Up.Cleaner, Role.Cleaner, "Waiter", new Vector2(-6.2f, 5.2f), default, "#8d5a3b", "#8d8d8d");
            Hire(Up.Chef, Role.Chef, "Cook", new Vector2(3.6f, 5.3f), default, "#f0c49a", "#7a4526");
            Hire(Up.Barista, Role.Barista, "Waiter", new Vector2(Restaurant.CafeX - 2.1f, 3.1f), new Vector2(Restaurant.CafeX + .3f, 3.1f), "#8d5a3b", "#33231b");
        }

        void Hire(Up up, Role role, string model, Vector2 home, Vector2 second, string skin, string hair)
        {
            while (staff.Count(s => s.role == role) < Level(up))
            {
                bool first = staff.All(s => s.role != role);
                var look = new Look { model = model, skin = first ? skin : "#f0c49a", hair = first ? hair : "#a8552b" };
                if (role == Role.Cleaner) look.apron = "#9cc7b4";
                if (role == Role.Barista) look.apron = "#8a5a3c";
                var w = new Staff(this) { role = role, home = first ? home : second, body = Person.Create(role.ToString(), look) };
                w.body.Pos = w.home;
                staff.Add(w);
            }
        }

        static readonly Up[] Staffing = { Up.Chef, Up.Waiter, Up.Cleaner, Up.Barista };

        /// <summary>Wages owed tonight to everyone who worked today.</summary>
        public int WagesDue => Staffing.Sum(u => worked[(int)u] * u.Info().wage);

        /// <summary>One of these staff leaves. They are still paid for today if they worked.</summary>
        public bool LetGo(Up u)
        {
            if (u.Info().wage == 0 || Level(u) == 0) return false;
            Save.levels[(int)u]--;
            var role = u == Up.Chef ? Role.Chef : u == Up.Waiter ? Role.Waiter : u == Up.Barista ? Role.Barista : Role.Cleaner;
            var s = staff.FindLast(w => w.role == role);
            if (s == null) return true;
            s.Cancel();
            s.DropAll();
            staff.Remove(s);
            Destroy(s.body.gameObject);
            return true;
        }

        /// <summary>The shops in the square serve you before you open and after you close.</summary>
        public bool ShopsOpen => Phase == Phase.Morning || Phase == Phase.Closing;

        /// <summary>How many times more customers come because of adverts.</summary>
        float Fame => 1 + (Save.ad > 0 ? Rules.Ads[Save.ad - 1].more : 0) + .1f * Level(Up.Column) + .15f * Level(Up.Statue) + .03f * Level(Up.Sponsor);

        /// <summary>Books an advert: for today before opening, or for tomorrow after closing.</summary>
        public bool BuyAd(int i)
        {
            bool today = Phase == Phase.Morning;
            if (!ShopsOpen || Save.money < Rules.Ads[i].cost || (today ? Save.ad : Save.nextAd) > 0) return false;
            Save.money -= Rules.Ads[i].cost;
            if (today) Save.ad = i + 1; else Save.nextAd = i + 1;
            sfx.Buy();
            return true;
        }

        // Nothing is saved here: a day that is left half way starts again from its morning, with the money back
        public bool Buy(Up u)
        {
            int cost = Save.NextCost(u);
            if (!ShopsOpen || cost == 0 || (u.Info().wage == 0 && Save.money < cost) || !Save.OnSale(u) || Save.Missing(u) != null) return false;
            if (u.Info().wage == 0) Save.money -= cost; // staff are paid at the end of each day
            Save.levels[(int)u]++;
            if (u == Up.Plates) CleanPlates += 4;
            // Something may be lying where a new cooker goes
            foreach (var f in restaurant.fixtures.Where(f => f.kind == Fix.Spot && f.later && f.item != null && !f.Owned(this)).ToList())
            {
                var spot = restaurant.fixtures.Find(q => q.kind == Fix.Spot && q.cafe == f.cafe && q.item == null && q.Owned(this));
                if (spot) spot.SetItem(f.item);
                f.SetItem(null);
            }
            if (u == Up.Barista && Level(u) == 1) Save.cafeOpen = true;
            if (u == Up.Cafe)
            {
                Save.Add(Food.Beans, Place.Cupboard, 10);
                Save.Add(Food.Milk, Place.Cupboard, 5);
            }
            ShowWorld();
            sfx.Buy();
            if (u == Up.Statue) hud.Banner("The whole town wants to see it!");
            if (u == Up.Cafe) ShowCafePage();
            return true;
        }

        /* ---------- Morning ---------- */

        public void StartMorning()
        {
            Phase = Phase.Morning;
            Save.evening = false;
            Store();
            served = lost = earned = spent = cafeServed = cafeEarned = 0;
            Array.Clear(worked, 0, worked.Length);
            soldOut = false;
            foreach (var f in restaurant.fixtures) f.Reset();
            foreach (var w in players.Concat(staff)) w.DropAll();
            foreach (var s in staff) s.GoHome();
            CleanPlates = plates + 4 * Level(Up.Plates);
            DirtyPlates = 0;
            boxes.Clear();
            foreach (var f in Rules.AllFoods) Deliver(f, Save.delivery[(int)f]);
            ShowBoxes();
            StockMarket();
            ShowWorld();
            hud.HidePage();
            hud.Banner("Day " + Save.day);
        }

        /// <summary>Restaurant food waits in boxes by the door. Coffee shop supplies go straight into its cupboard.</summary>
        void Deliver(Food f, int count)
        {
            if (f.Info().Cafe) Save.Add(f, Place.Cupboard, count * Rules.BoxSize);
            else for (int i = 0; i < count; i++) boxes.Add(Item.Box(f));
        }

        public void ShowBoxes()
        {
            var pile = Kit.Group("Boxes", restaurant.boxes.transform);
            for (int i = 0; i < boxes.Count; i++)
            {
                var box = boxes[i].Show(pile, new Vector3(i % 3 * -.68f + .4f, i / 6 * .34f, i / 3 % 2 * -.52f)).transform;
                Kit.Label(box, box.position + new Vector3(0, .13f, -.32f), boxes[i].boxCount.ToString(), .3f, 30);
            }
            restaurant.boxes.ShowModel(pile.gameObject);
        }

        /// <summary>Four random foods at a good price. The same day always has the same market, so reloading doesn't help.</summary>
        void StockMarket()
        {
            var dice = new System.Random(Save.day * 7919 + 17);
            var foods = Save.KnownFoods.OrderBy(_ => dice.Next()).Take(4).ToList();
            for (int i = 0; i < 4; i++)
            {
                market[i].boxes = i < foods.Count ? dice.Next(1, 4) : 0;
                if (i >= foods.Count) continue;
                market[i].food = foods[i];
                market[i].price = Mathf.Max(1, Mathf.RoundToInt(foods[i].Info().cost * Rules.BoxSize * (.4f + .3f * (float)dice.NextDouble())));
            }
            ShowMarket();
        }

        public void ShowMarket()
        {
            foreach (var v in marketViews) Destroy(v);
            marketViews.Clear();
            foreach (var f in restaurant.fixtures.Where(f => f.kind == Fix.Stall))
            {
                var pile = Kit.Group("Food", f.transform, 0, .86f, 0);
                marketViews.Add(pile.gameObject);
                var o = market[f.slot];
                for (int i = 0; i < o.boxes * 3; i++) Kit.Model(o.food + "Raw", pile, i % 3 * .22f - .22f, .03f, i / 3 * .2f - .2f).localScale *= .85f;
            }
        }

        public bool InStock(Dish d) => Save.Knows(d) && d.Info().parts.All(p => Save.Count(p.food) > 0);
        public bool OnMenu(Dish d) => Save.menu[(int)d] && InStock(d);
        /// <summary>The coffee shop is yours, its sign says open and it has something to sell.</summary>
        public bool CafeTrading => Save.cafeOpen && CafeStocked;
        public bool CafeStocked => Rules.CafeDishes.Any(InStock);

        /// <summary>The sign outside the coffee shop. It stays the way you leave it from day to day.</summary>
        public Act OfferCafeSign(Fixture sign)
        {
            if (Phase != Phase.Morning && Phase != Phase.Open) return null;
            if (!Save.cafeOpen && !CafeStocked) return new Act { fixture = sign, text = "Nothing to sell. Order some at the desk inside" };
            return new Act { fixture = sign, text = Save.cafeOpen ? "Close the coffee shop" : Phase == Phase.Morning ? "Open the coffee shop when the restaurant opens" : "Open the coffee shop", run = () =>
            {
                Save.cafeOpen = !Save.cafeOpen;
                nextDrinker = 1;
                restaurant.Show(Save);
                sfx.Pick();
            } };
        }

        /// <summary>Delivery boxes that aren't in the storeroom yet.</summary>
        int BoxesOut => boxes.Count + players.Sum(p => p.held.Count(h => h.kind == Item.Kind.Box)) + restaurant.fixtures.Count(f => f.item?.kind == Item.Kind.Box);
        bool Broke => Save.money < 30 && !Rules.AllDishes.Any(InStock) && BoxesOut == 0 && players.All(p => p.held.Count == 0);

        const int NeighbourGift = 40;

        /// <summary>Food for a day of burgers when there is no food and no money, so nobody gets stuck.</summary>
        void Rescue(int[] into) { into[(int)Food.Bun]++; into[(int)Food.Meat]++; into[(int)Food.Lettuce]++; }

        public Act OfferSign(Fixture sign)
        {
            Act Make(string text, Action run) => new Act { fixture = sign, text = text, run = run };
            if (Phase == Phase.Morning)
            {
                if (Rules.AllDishes.Any(OnMenu)) return Make("Open the restaurant", OpenDoors);
                if (CafeTrading) return Make("Open only the coffee shop", OpenDoors);
                if (Broke) return Make("Ask a neighbour for groceries", () =>
                {
                    var gift = new int[Rules.Foods.Length];
                    Rescue(gift);
                    foreach (var f in Rules.AllFoods) for (int i = 0; i < gift[(int)f]; i++) boxes.Add(Item.Box(f));
                    ShowBoxes();
                    sfx.Buy();
                });
                return Make(boxes.Count > 0 ? "Put the delivery away first" : "Nothing on the menu is in stock", null);
            }
            if (Phase != Phase.Closing) return null;
            int tables = Tables.Count(t => t.messy);
            if (tables + spills.Count > 0) return Make($"Still to clean: {Count(tables, "table")}, {Count(spills.Count, "spill")}", null);
            return Make("Finish the day", AskFinish);
        }

        public static string Count(int n, string what) => $"{n} {what}{(n == 1 ? "" : "s")}";

        public void OpenDoors()
        {
            Phase = Phase.Open;
            foreach (var u in Staffing) worked[(int)u] = Level(u);
            TimeLeft = dayLength;
            nextCustomer = nextDrinker = 1;
            soldOut = !Rules.AllDishes.Any(OnMenu); // on a day for the coffee shop only
            restaurant.ShowSign(true);
            hud.Banner("Open!");
            sfx.Buy();
        }

        /* ---------- Closing ---------- */

        void CloseDoors()
        {
            Phase = Phase.Closing;
            restaurant.ShowSign(false);
            Save.closed = true;
            ShowClosedPage();
            foreach (var s in staff) if (s.role == Role.Chef || s.role == Role.Barista) { s.DropAll(); s.GoHome(); }
        }

        /// <summary>Wages, spoiled food and tomorrow's delivery.</summary>
        public void EndDay()
        {
            var news = new List<string> { $"Served <b>{served}</b>, left hungry <b>{lost}</b>", $"Sales and tips <b>${earned}</b>, food bought <b>${spent}</b>" };
            if (Save.HasCafe) news.Add($"The coffee shop served <b>{cafeServed}</b> of them and made <b>${cafeEarned}</b>");
            int wages = 0;
            var quit = new List<string>();
            foreach (var u in Staffing)
                for (int i = 0; i < worked[(int)u]; i++)
                {
                    int wage = u.Info().wage;
                    if (Save.money >= wage) { Save.money -= wage; wages += wage; }
                    else if (LetGo(u)) quit.Add(u.Info().name.ToLower());
                }
            if (wages > 0) news.Add($"Wages <b>${wages}</b>");
            if (quit.Count > 0) news.Add("<color=#b02a18>Left because you couldn't pay them:</color> " + string.Join(", ", quit));
            int rent = Mathf.Min(Save.Rent, Save.money); // you never owe more than you have
            Save.money -= rent;
            if (Save.Rent > 0) news.Add($"Rent <b>${rent}</b>{(rent < Save.Rent ? $" of ${Save.Rent}. The landlord let you off the rest" : "")}");
            int left = BoxesOut;
            if (left > 0) news.Add($"{left} {(left == 1 ? "box" : "boxes")} left out and thrown away");
            var off = Save.Night();
            if (off.Count > 0) news.Add("<color=#b02a18>Gone off:</color> " + string.Join(", ", off.Select(o => $"{o.Value} {o.Key.Info().name}")));
            Save.orders.CopyTo(Save.delivery, 0);
            Array.Clear(Save.orders, 0, Save.orders.Length);
            bool noFood = Save.delivery.Sum() == 0 && !Rules.AllDishes.Any(InStock);
            if (Save.money < 30 && (noFood || Save.stars < 2))
            {
                // Enough to get going again after a bad patch
                if (noFood) Rescue(Save.delivery);
                Save.money += NeighbourGift;
                news.Add($"A neighbour gave you <b>${NeighbourGift}</b>{(noFood ? " and is bringing you some groceries" : " to help you through")}.");
            }
            Save.ad = Save.nextAd;
            Save.nextAd = 0;
            Save.day++;
            Save.closed = false;
            Save.news = string.Join("\n", news);
            Save.evening = true;
            Phase = Phase.Evening;
            boxes.Clear();
            ShowBoxes();
            foreach (var f in restaurant.fixtures) f.Reset();
            foreach (var w in players.Concat(staff)) w.DropAll();
            foreach (var p in players) p.picker = null;
            foreach (var s in staff) s.GoHome();
            Store();
            ShowReportPage();
        }

        /* ---------- Every frame ---------- */

        void Update()
        {
            if (Controls.SoundPressed()) { sfx.Muted = !sfx.Muted; hud.Banner(sfx.Muted ? "Sound off" : "Sound on"); }
            foreach (var p in players)
            {
                p.controls.Read();
                bool busy = hud.PageOpen;
                p.move = busy ? Vector2.zero : p.controls.Move;
                p.press = !busy && p.controls.Press;
                p.holding = !busy && p.controls.Holding;
                p.back = !busy && p.controls.Back;
            }
            StepMenus();
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (!Paused && Phase != Phase.Title) Step(dt);
        }

        void LateUpdate()
        {
            MoveCamera(Time.deltaTime);
            foreach (var f in restaurant.fixtures) if (f.kind == Fix.Storage) f.ShowStock(Save);
            hud.Refresh();
        }

        /// <summary>Moves the whole game on by a moment.</summary>
        public void Step(float dt)
        {
            foreach (var p in players) StepPlayer(p, dt);
            if (Phase == Phase.Evening) { foreach (var s in staff) s.body.Walk(3, dt); return; }
            foreach (var f in restaurant.fixtures) if (f.kind == Fix.Cooker) f.StepCooker(dt, this);
            Steam(dt);
            foreach (var s in staff) s.Step(dt);
            foreach (var c in customers.ToList()) StepCustomer(c, dt);
            customers.RemoveAll(c => c.gone);
            StepBelt(dt);
            if ((stockCheck -= dt) <= 0) { stockCheck = 1; CheckOrders(); }
            if (Phase != Phase.Open) return;
            TimeLeft = Mathf.Max(0, TimeLeft - dt);
            nextCustomer -= dt;
            if (TimeLeft > 0 && nextCustomer <= 0 && AddCustomer())
                nextCustomer = Mathf.Max(5, 24 - 2 * Save.stars - 1.2f * Level(Up.Table) - .25f * Save.day) * Random.Range(.75f, 1.25f) / ((1 + .25f * (players.Count - 1)) * Fame);
            if (TimeLeft > 0 && CafeTrading && (nextDrinker -= dt) <= 0 && AddDrinker())
                nextDrinker = Mathf.Max(7, 26 - 2 * Save.cafeStars - 1.5f * Level(Up.CafeTable)) * Random.Range(.75f, 1.25f) / ((1 + .25f * (players.Count - 1)) * Fame);
            if (TimeLeft <= 0) restaurant.ShowSign(false);
            if (TimeLeft <= 0 && customers.All(c => c.mood == Mood.Leaving)) CloseDoors();
        }

        void Steam(float dt)
        {
            puffTimer -= dt;
            if (puffTimer > 0) return;
            puffTimer = .3f;
            foreach (var s in restaurant.fixtures)
            {
                if (s.kind != Fix.Cooker || s.state == CookState.Idle || s.state == CookState.Dirty) continue;
                smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(s.Pos.x + Random.Range(-.25f, .25f), 1.9f, s.Pos.y - .2f),
                    velocity = Vector3.up * .9f,
                    startColor = s.state == CookState.Burnt ? new Color(.16f, .13f, .12f, .8f) : new Color(1, 1, 1, .5f),
                    startLifetime = 1.3f,
                    startSize = Random.Range(.45f, .8f),
                }, 1);
            }
        }

        /* ---------- Players ---------- */

        void StepPlayer(Worker p, float dt)
        {
            if (p.picker != null)
            {
                p.act = null;
                p.StepPicker(this);
                p.body.Animate(false, dt);
                return;
            }
            bool moving = p.move.sqrMagnitude > .01f;
            if (moving)
            {
                p.body.Pos = nav.PushOut(p.body.Pos + p.move * walkSpeed * (1 + .1f * Level(Up.Shoes)) * (1 + p.Wearing.walk) * dt);
                p.body.Pos = new Vector2(Mathf.Min(p.body.Pos.x, Restaurant.CafeX + 6.5f), p.body.Pos.y); // the street goes on, but you don't
                p.body.Face(p.move, dt);
            }
            p.body.Animate(moving, dt);
            p.act = Phase == Phase.Evening ? null : FindAct(p);
            var a = p.act;
            bool press = p.press;
            p.press = false;
            bool working = a?.run != null && a.hold > 0 && p.holding;
            p.body.Use(working ? ToolModel(a.fixture.kind == Fix.Board ? Up.Knife : Up.Sponge) : null);
            if (working && !moving) p.body.Face(a.fixture.Point - p.body.Pos, dt);
            if (a?.run == null) return;
            if (a.hold <= 0) { if (press) a.run(); return; }
            if (!p.holding) return;
            a.fixture.progress += dt / JobTime(p, a);
            if (a.fixture.progress < 1) return;
            a.fixture.progress = 0;
            a.run();
        }

        /// <summary>The nearest thing this player could do right now, or null. Hints come last.</summary>
        public Act FindAct(Worker w)
        {
            Act best = null;
            float near = float.MaxValue;
            var ahead = w.body.transform.forward * .4f;
            var p = w.body.Pos + new Vector2(ahead.x, ahead.z);
            foreach (var f in restaurant.fixtures.Concat(spills))
            {
                float d = Vector2.Distance(p, f.Point);
                if (d > f.reach || !f.gameObject.activeInHierarchy) continue;
                var a = f.Offer(w, this);
                if (a == null) continue;
                if (a.run == null) d += 10;
                if (d >= near) continue;
                near = d;
                best = a;
            }
            return best;
        }

        public void DropDirty(Worker w)
        {
            DirtyPlates += w.held.RemoveAll(h => h.kind == Item.Kind.Dirty);
            w.Refresh();
        }

        /// <summary>Says what went on or came off a shelf.</summary>
        public void Moved(Fixture storage, string text, bool stored) => hud.Float(text, new Vector3(storage.Pos.x, 2, storage.Pos.y), stored ? "#2f7347" : "#b06a10");

        /* ---------- What is needed ---------- */

        IEnumerable<Item> Lying => restaurant.fixtures.Where(f => f.item != null).Select(f => f.item).Concat(players.Concat(staff).SelectMany(w => w.held)).Where(i => i.kind == Item.Kind.Food);
        int Out(Food f) => Lying.Sum(i => i.parts.Count(p => p.food == f));
        int Ordered(Food f) => customers.Count(c => c.mood == Mood.Waiting && c.order.Info().parts.Any(p => p.food == f));

        /// <summary>How many more of a food the current orders need.</summary>
        public int Wanted(Food f) => Ordered(f) - Out(f);

        /// <summary>How many more people could order this dish.</summary>
        public int Portions(Dish d) => (Save.menu[(int)d] || d.Info().cafe) && Save.Knows(d) ? Mathf.Max(0, d.Info().parts.Min(p => Save.Count(p.food) + Out(p.food) - Ordered(p.food))) : 0;

        /// <summary>How many of a dish are ordered but neither made nor being made by a chef.</summary>
        public int Demand(Dish d) => Waiting(d).Count() - Lying.Count(i => i.Dish == d) - staff.Count(s => s.cooking == d && s.held.All(h => h.Dish != d));

        /* ---------- Customers ---------- */

        static T Any<T>(IReadOnlyList<T> list) => list[Random.Range(0, list.Count)];

        bool AddCustomer()
        {
            var free = Tables.Where(t => t.customer == null && !t.plateLeft).ToList();
            if (free.Count == 0) return false;
            if (Rules.AllDishes.Sum(Portions) <= customers.Count(c => !c.table.cafe && (c.mood == Mood.Arriving || c.mood == Mood.Ordering)))
            {
                if (customers.Any(c => !c.table.cafe)) return false;
                if (!soldOut) hud.Banner("Sold out!");
                soldOut = true;
                if (!CafeTrading) TimeLeft = Mathf.Min(TimeLeft, 3); // otherwise the day goes on for the coffee shop
                return false;
            }
            Arrive(Any(free), new Vector2(Random.Range(14f, 18f), -6.3f));
            return true;
        }

        /// <summary>Someone for the coffee shop, coming along the street from the east.</summary>
        bool AddDrinker()
        {
            var free = restaurant.cafeTables.Take(Level(Up.CafeTable)).Where(t => t.customer == null).ToList();
            if (free.Count == 0 || Rules.CafeDishes.Sum(Portions) <= customers.Count(c => c.table.cafe && c.mood == Mood.Arriving)) return false;
            Arrive(Any(free), StreetEnd);
            return true;
        }

        static Vector2 StreetEnd => new Vector2(60, Random.Range(-6, -4.9f));

        void Arrive(Table table, Vector2 from)
        {
            var c = new Customer { table = table };
            c.body = Person.Create("Customer", new Look
            {
                model = Any(new[] { "CustomerA", "CustomerB", "CustomerC" }),
                skin = Any(new[] { "#f0c49a", "#c98d63", "#8d5a3b", "#f6d5b5" }),
                top = Any(new[] { "#5b7fb0", "#d9a03a", "#8a6a9c", "#5f8f68", "#cf6f57" }),
                legs = Any(new[] { "#46526b", "#5b4636", "#3d5a50" }),
                hair = Any(new[] { "#33231b", "#7a4526", "#d9a441", "#8d8d8d" }),
            });
            c.body.Pos = from;
            c.body.path.AddRange(nav.Find(c.body.Pos, table.Seat, true));
            table.customer = c;
            customers.Add(c);
        }

        void Wait(Customer c, Mood mood, float seconds)
        {
            c.mood = mood;
            // Word gets round, and people expect more: a little less patience every day
            float hurry = Mathf.Max(.65f, 1 - .015f * (Save.day - 1));
            c.patience = c.longest = seconds * hurry * (1 + .1f * AmbienceFor(c));
        }

        void StepCustomer(Customer c, float dt)
        {
            if (c.mood == Mood.Arriving) { if (c.body.Walk(3.4f, dt)) { if (c.table.cafe) Choose(c, Rules.CafeDishes); else Wait(c, Mood.Ordering, orderPatience); } return; }
            if (c.mood == Mood.Leaving) { if (c.body.Walk(3.8f, dt)) Remove(c); return; }
            c.body.Face(Vector2.down, dt);
            c.body.Animate(false, dt, true, c.mood == Mood.Eating);
            if (c.mood == Mood.Eating)
            {
                c.eating -= dt;
                if (c.eating > 0) return;
                Save.money += c.pay;
                earned += c.pay;
                served++;
                if (c.table.cafe) { cafeServed++; cafeEarned += c.pay; }
                hud.Float("+$" + c.pay, Above(c), "#2f7347");
                sfx.Cash();
                c.table.LeavePlate();
                if (!c.table.cafe && Random.value < .3f && spills.Count < 5) AddSpill(c.table.Pos + new Vector2(Random.Range(-1.6f, 1.6f), -1.25f));
                Leave(c);
            }
            else if (!c.onBelt && (c.patience -= dt) <= 0)
            {
                lost++;
                ChangeStars(-.2f, c.table.cafe);
                hud.Float("Left hungry", Above(c), "#b02a18");
                sfx.Bad();
                Leave(c);
            }
        }

        static Vector3 Above(Customer c) => new Vector3(c.table.Pos.x, 2.3f, c.table.Pos.y);
        /// <summary>A poor rating recovers quickly. The last star takes the longest to earn.</summary>
        void ChangeStars(float by, bool cafe)
        {
            float now = cafe ? Save.cafeStars : Save.stars;
            if (by > 0) by *= now < 2.5f ? 3 : now < 4 ? 1 : .35f;
            now = Mathf.Clamp(now + by, 1, 5);
            if (cafe) Save.cafeStars = now; else Save.stars = now;
        }

        /// <summary>Decoration and spills only matter to people who can see them.</summary>
        float AmbienceFor(Customer c) => c.table.cafe ? 2 : Ambience;

        public void TakeOrder(Customer c)
        {
            if (Choose(c, Rules.AllDishes)) sfx.Pick();
        }

        /// <summary>Picks something that can still be made, or leaves when there is nothing.</summary>
        bool Choose(Customer c, Dish[] dishes)
        {
            var menu = dishes.Where(d => Portions(d) > 0).ToList();
            if (menu.Count == 0) { hud.Float("Nothing left", Above(c), "#b02a18"); Leave(c); return false; }
            c.order = Any(menu);
            Wait(c, Mood.Waiting, foodPatience);
            return true;
        }

        /// <summary>
        /// Shares out the food there is between the people waiting, the least patient first. Anyone it runs out for
        /// picks something else, or leaves without costing any stars.
        /// </summary>
        void CheckOrders()
        {
            var waiting = customers.Where(c => c.mood == Mood.Waiting && !c.onBelt).OrderBy(c => c.patience).ToList();
            if (waiting.Count == 0) return;
            var burnt = restaurant.fixtures.Where(f => f.state == CookState.Burnt).Select(f => f.item).ToList();
            var items = Lying.Where(i => i.parts.Count > 0 && !burnt.Contains(i)).OrderByDescending(i => i.parts.Count).ToList();
            var stock = Rules.AllFoods.Select(f => Save.Count(f)).ToArray();

            // Uses up what this dish needs. False, and nothing is used, when there isn't enough
            bool Make(Dish d)
            {
                var need = d.Info().parts.Select(p => p.food).ToList();
                var used = new List<Item>();
                foreach (var i in items)
                {
                    // Half a pizza is only good for pizza, but a coffee can still become a latte
                    if (!i.parts.All(p => need.Contains(p.food))) continue;
                    used.Add(i);
                    need.RemoveAll(f => i.parts.Any(p => p.food == f));
                }
                if (need.Any(f => stock[(int)f] == 0)) return false;
                items.RemoveAll(used.Contains);
                foreach (var f in need) stock[(int)f]--;
                return true;
            }

            foreach (var c in waiting.ToList())
            {
                var ready = items.Find(i => i.Dish == c.order);
                if (ready == null) continue;
                items.Remove(ready);
                waiting.Remove(c);
                c.stuck = false;
            }
            var without = new List<Customer>();
            foreach (var c in waiting) if (Make(c.order)) c.stuck = false; else without.Add(c);
            foreach (var c in without)
            {
                if (!c.stuck) { c.stuck = true; continue; } // food may be changing hands, so look twice
                c.stuck = false;
                var instead = (c.table.cafe ? Rules.CafeDishes : Rules.AllDishes).Where(d => d != c.order && Save.Knows(d) && (c.table.cafe || Save.menu[(int)d])).OrderBy(_ => Random.value).ToList();
                int pick = instead.FindIndex(Make);
                if (pick < 0) { hud.Float("Nothing left", Above(c), "#b02a18"); Leave(c); continue; }
                hud.Float($"No {c.order.Info().name} left. {Rules.Cap(instead[pick].Info().name)} instead", Above(c), "#b06a10");
                c.order = instead[pick];
                Wait(c, Mood.Waiting, foodPatience);
            }
        }

        public void Serve(Customer c, Worker by, Item dish)
        {
            by.Remove(dish);
            Feed(c, dish, by.Wearing.tips);
        }

        void Feed(Customer c, Item dish, float moreTips = 0)
        {
            float mood = c.patience / c.longest;
            int drink = c.table.cafe ? 0 : new[] { 0, 4, 9 }[Level(Up.Wine)];
            c.pay = Mathf.RoundToInt(c.order.Info().price * (1 + .03f * Level(Up.Recipes)) * (1 + mood * (.2f + .1f * AmbienceFor(c)) * (1 + moreTips))) + drink;
            c.mood = Mood.Eating;
            c.eating = eatTime;
            c.table.ShowFood(dish);
            ChangeStars(mood > .5f ? .04f : mood > .2f ? .02f : -.03f, c.table.cafe);
            sfx.Serve();
        }

        void Leave(Customer c)
        {
            c.table.customer = null;
            c.mood = Mood.Leaving;
            c.body.path.AddRange(nav.Find(c.table.Seat, c.table.cafe ? StreetEnd : new Vector2(Random.Range(14f, 18f), -6.3f)));
        }

        void Remove(Customer c) { c.gone = true; Destroy(c.body.gameObject); }

        void AddSpill(Vector2 at)
        {
            var f = Kit.Group("Spill", restaurant.transform, at.x, 0, at.y).gameObject.AddComponent<Fixture>();
            f.kind = Fix.Spill;
            f.reach = 1;
            f.ring = .5f;
            Kit.Model("Spill", f.transform, turn: Random.Range(0, 360));
            spills.Add(f);
        }

        public void RemoveSpill(Fixture f) { spills.Remove(f); Destroy(f.gameObject); }

        /* ---------- Sushi belt ---------- */

        /// <summary>Sushi on the pass slides to the two tables beside it.</summary>
        void StepBelt(float dt)
        {
            if (Level(Up.Belt) > 0)
                foreach (var f in restaurant.fixtures)
                {
                    if (!f.pass || f.item?.Dish != Dish.Sushi) continue;
                    var c = Waiting(Dish.Sushi).FirstOrDefault(q => q.table == restaurant.tables[0] || q.table == restaurant.tables[1]);
                    if (c == null) break;
                    c.onBelt = true;
                    var from = new Vector3(f.Pos.x, 1, 2.15f);
                    gliding.Add(new Glide { to = c, dish = f.item, from = from, view = f.item.Show(null, from) });
                    f.SetItem(null);
                }
            foreach (var g in gliding)
            {
                g.t += dt;
                var side = new Vector3(g.to.table.Pos.x, 1, 2.15f);
                var end = new Vector3(g.to.table.Pos.x, .82f, g.to.table.Pos.y + .34f);
                g.view.transform.position = g.t < 1.6f ? Vector3.Lerp(g.from, side, g.t / 1.6f) : Vector3.Lerp(side, end, (g.t - 1.6f) / .5f);
                if (g.t < 2.1f) continue;
                Destroy(g.view);
                g.to.onBelt = false;
                Feed(g.to, g.dish);
            }
            gliding.RemoveAll(g => g.t >= 2.1f);
        }

        /* ---------- Camera and effects ---------- */

        void MoveCamera(float dt)
        {
            float page = hud.PageOpen ? hud.PanelShare : 0;
            bool big = Level(Up.Dining) > 0;
            float distance = (big ? 24.5f : 22.5f) * Mathf.Max(1, 1.62f / (cam.aspect * (1 - page)));
            bool shelf = players.Count == 1 && players[0].picker != null;
            if (shelf) distance *= 1.1f;
            float halfWidth = distance * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect;
            float x = 0, inCafe = 0; // inCafe: 1 when everyone is at the coffee shop
            if (players.Count > 0)
            {
                float left = players.Min(p => p.body.Pos.x), right = players.Max(p => p.body.Pos.x);
                if (page == 0 || right > 12) x = players.Average(p => p.body.Pos.x) * .06f + Mathf.Max(0, right - 11) * .95f; // follow people out to the square
                inCafe = Mathf.InverseLerp(Restaurant.CafeX - Restaurant.CafeWide - 4.5f, Restaurant.CafeX - Restaurant.CafeWide, left);
                x = Mathf.Lerp(x, Restaurant.CafeX, inCafe);
                if (right > 12)
                {
                    // Far enough away to see everyone
                    float wide = halfWidth * (1 - page), need = (right - left) / 2 + 3;
                    if (need > wide) { distance *= need / wide; halfWidth *= need / wide; wide = need; }
                    x = Mathf.Clamp(x, right - wide + 3, left + wide - 3);
                }
            }
            x += halfWidth * page;
            // Look further right, from a little further away, while a shelf is open, so its window sits beside the storeroom and hides no tables
            if (shelf) x = Mathf.Max(x, (players[0].picker.storage.cafe ? Restaurant.CafeX + Restaurant.CafeWide : 11) - halfWidth * 1.15f * (1 - 2 * hud.BagShare));
            float lookZ = Mathf.Lerp(big ? .5f : 2.1f, .3f, inCafe);
            var target = new Vector3(0, distance * .76f, lookZ - distance * .66f);
            float ease = cameraPlaced ? Mathf.Min(1, dt * 4) : 1;
            cameraPlaced = true;
            lookX = Mathf.Lerp(lookX, x, ease);
            var pos = Vector3.Lerp(cam.transform.position, target, ease);
            pos.x = lookX;
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0, -.76f, .66f));
        }

        void MakeSmoke()
        {
            smoke = new GameObject("Smoke").AddComponent<ParticleSystem>();
            smoke.Stop();
            var main = smoke.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0;
            var emission = smoke.emission;
            emission.enabled = false;
            var shape = smoke.shape;
            shape.enabled = false;
            var fade = smoke.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = g;
            smoke.GetComponent<ParticleSystemRenderer>().material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Hud.PuffTexture() };
            smoke.Play();
        }
    }
}
