using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace Slovercooked
{
    public enum Mood { Arriving, Waiting, Eating, Leaving }

    public class Customer
    {
        public Person body;
        public Table table;
        public Dish order;
        public Mood mood;
        public float patience, eating;
        public int pay;
        public Hud.Tag tag;
        public bool gone;
    }

    /// <summary>Something the player can do from where they stand.</summary>
    public class PlayerAction
    {
        public float distance, size;
        public Vector2 spot;
        public string text;
        public Action run;
    }

    /// <summary>Runs the restaurant: the day, the player, customers, staff and money.</summary>
    public class Game : MonoBehaviour
    {
        const string SaveKey = "Slovercooked.Save";

        [Header("Tuning")]
        public float dayLength = 90;
        public float patience = 42;
        public float eatTime = 7;
        public float burnTime = 16;
        public float walkSpeed = 4;

        [Header("Scene")]
        public Restaurant restaurant;
        public Camera cam;

        class Waiter
        {
            public Person body;
            public Vector2 home;
            public object target;   // a Station to pick up from, a Customer to serve or a Table to clear
        }

        public SaveData Save { get; private set; }
        public bool Open { get; private set; }
        public bool Paused { get; private set; }
        public float TimeLeft { get; private set; }
        public Person Player { get; private set; }
        public readonly List<Customer> customers = new List<Customer>();
        public int served, lost, earned, spent; // today

        readonly List<Waiter> waiters = new List<Waiter>();
        Person cook;
        Station cookTarget;
        Hud hud;
        Sfx sfx;
        LineRenderer ring;
        ParticleSystem smoke;
        float nextCustomer, puffTimer, lookX;
        bool cameraPlaced;

        List<Station> Stations => restaurant.stations;
        int Level(Up u) => Save.Level(u);
        bool Owned(Station s) => Level(s.dish.Upgrade()) >= s.neededLevel;
        public float CookTime(Station s) => s.dish.Info().time * Mathf.Pow(.82f, Level(Up.Heat));
        public float MaxPatience => patience * (1 + .15f * Level(Up.Decor));
        IEnumerable<Customer> Waiting(Dish d) => customers.Where(c => c.mood == Mood.Waiting && c.order == d);

        void Awake()
        {
            QualitySettings.shadowDistance = 60;
            QualitySettings.antiAliasing = 4;
            QualitySettings.vSyncCount = 1;
            Load();
            sfx = gameObject.AddComponent<Sfx>();
            Player = Person.Create("Player", new Look { skin = "#9a7350", top = "#9a7350", legs = "#7d5b3e", hat = Person.ChefHat, sloth = true });
            Player.Pos = new Vector2(0, 2.8f);
            Player.transform.rotation = Quaternion.Euler(0, 180, 0);
            MakeRing();
            MakeSmoke();
            hud = new GameObject("Hud").AddComponent<Hud>();
            hud.Build(this);
            ShowWorld();
            hud.ShowShop("Slovercooked", Save.day > 1
                ? "Welcome back. Your restaurant is as you left it."
                : "You are a sloth with a restaurant. Cook what customers ask for, carry it to their table, then clear the dirty plate so someone else can sit down.\n\nFood left on the heat too long burns. Spend what you earn on upgrades between days.");
        }

        /* ---------- Saving ---------- */

        void Load()
        {
            Save = null;
            try { Save = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey, "")); }
            catch (ArgumentException) { /* unreadable save: start fresh */ }
            if (Save?.levels == null || Save.levels.Length != Rules.Upgrades.Length) Save = new SaveData();
        }

        void Store()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Save));
            PlayerPrefs.Save();
        }

        public void StartOver()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        /* ---------- Upgrades ---------- */

        public bool Buy(Up u)
        {
            int cost = Save.NextCost(u);
            if (Open || cost == 0 || Save.money < cost) return false;
            Save.money -= cost;
            Save.levels[(int)u]++;
            Store();
            ShowWorld();
            sfx.Buy();
            if (u == Up.Statue) hud.Banner("You run a legendary restaurant!");
            return true;
        }

        void ShowWorld()
        {
            restaurant.Show(Save);
            while (waiters.Count < Level(Up.Waiter))
            {
                var w = new Waiter { home = new Vector2(-9 + waiters.Count * 17, 2.7f) };
                w.body = Person.Create("Waiter", new Look { skin = "#c98d63", top = "#2f5d62", legs = "#2b2b33", hair = "#33231b" });
                w.body.Pos = w.home;
                waiters.Add(w);
            }
            if (Level(Up.Cook) > 0 && !cook)
            {
                cook = Person.Create("Cook", new Look { skin = "#f0c49a", top = "#fff6e4", legs = "#46526b", hat = Person.ChefHat, hair = "#a8552b" });
                cook.Pos = new Vector2(-1.7f, 3.5f);
            }
        }

        /* ---------- The day ---------- */

        public void OpenDay()
        {
            Open = true;
            Paused = false;
            TimeLeft = dayLength;
            nextCustomer = 1;
            served = lost = earned = spent = 0;
            hud.HideShop();
            hud.Banner("Day " + Save.day);
        }

        void CloseDay()
        {
            Open = false;
            foreach (var c in customers) Remove(c);
            customers.Clear();
            int wages = Level(Up.Waiter) * Rules.WaiterWage + Level(Up.Cook) * Rules.CookWage;
            Save.money = Mathf.Max(0, Save.money - wages);
            foreach (var t in restaurant.tables) { t.Clear(); t.customer = null; }
            foreach (var s in Stations) s.Set(StationState.Idle);
            Player.DropAll();
            foreach (var w in waiters) { w.target = null; w.body.DropAll(); Route(w.body, w.home); }
            cookTarget = null;
            string text = $"Customers served: <b>{served}</b>\nLeft hungry: <b>{lost}</b>\nSales and tips: <b>${earned}</b>\nIngredients: <b>-${spent}</b>";
            if (wages > 0) text += $"\nWages: <b>-${wages}</b>";
            string title = $"Day {Save.day} is done";
            Save.day++;
            Store();
            hud.ShowShop(title, text);
        }

        void Update()
        {
            var k = Keyboard.current;
            Vector2 move = Vector2.zero;
            bool use = false;
            if (k != null)
            {
                if (k.wKey.isPressed || k.upArrowKey.isPressed) move.y++;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) move.y--;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x--;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x++;
                use = k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame;
                if (Open && k.pKey.wasPressedThisFrame) Paused = !Paused;
                if (k.mKey.wasPressedThisFrame) { sfx.Muted = !sfx.Muted; hud.Banner(sfx.Muted ? "Sound off" : "Sound on"); }
            }
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (!Paused) Step(dt, move, use);
        }

        void LateUpdate()
        {
            MoveCamera(Time.deltaTime);
            var a = Open && !Paused ? FindAction() : null;
            ring.enabled = a != null;
            if (a != null)
            {
                ring.transform.position = new Vector3(a.spot.x, .08f, a.spot.y);
                ring.transform.localScale = Vector3.one * a.size;
            }
            hud.Refresh(a);
        }

        /// <summary>Moves the whole game on by a moment.</summary>
        public void Step(float dt, Vector2 move, bool use)
        {
            if (!Open)
            {
                Player.Animate(false, dt);
                foreach (var w in waiters) w.body.Walk(3, dt);
                if (cook) cook.Animate(false, dt);
                return;
            }
            TimeLeft = Mathf.Max(0, TimeLeft - dt);
            nextCustomer -= dt;
            if (TimeLeft > 0 && nextCustomer <= 0 && AddCustomer())
                nextCustomer = Mathf.Max(2, 10.5f - Save.stars - Level(Up.Table) * .55f - Save.day * .1f) * Random.Range(.75f, 1.25f);
            MovePlayer(move, dt);
            if (use) FindAction()?.run();
            foreach (var c in customers) StepCustomer(c, dt);
            customers.RemoveAll(c => c.gone);
            foreach (var w in waiters) StepWaiter(w, dt);
            if (cook) StepCook(dt);
            StepStations(dt);
            if (TimeLeft <= 0 && customers.All(c => c.mood == Mood.Leaving)) CloseDay();
        }

        void StepStations(float dt)
        {
            puffTimer -= dt;
            bool puff = puffTimer <= 0;
            if (puff) puffTimer = .3f;
            foreach (var s in Stations)
            {
                if (s.state == StationState.Idle) continue;
                s.time += dt;
                if (s.state == StationState.Cooking && s.time >= CookTime(s)) { s.Set(StationState.Ready); sfx.Ready(); }
                else if (s.state == StationState.Ready && s.time >= burnTime) { s.Set(StationState.Burnt); sfx.Bad(); }
                if (puff) smoke.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(s.X + Random.Range(-.25f, .25f), 1.9f, 4.8f),
                    velocity = Vector3.up * .9f,
                    startColor = s.state == StationState.Burnt ? new Color(.2f, .16f, .14f, .7f) : new Color(1, 1, 1, .55f),
                    startLifetime = 1.3f,
                    startSize = Random.Range(.25f, .45f),
                }, 1);
            }
        }

        /* ---------- Player ---------- */

        void MovePlayer(Vector2 move, float dt)
        {
            bool moving = move.sqrMagnitude > .01f;
            var p = Player.Pos;
            if (moving)
            {
                move = Vector2.ClampMagnitude(move, 1);
                p += move * walkSpeed * (1 + .14f * Level(Up.Shoes)) * dt;
                Player.Face(move, dt);
            }
            for (int i = 0; i < Level(Up.Table); i++)
            {
                var t = restaurant.tables[i].Pos;
                p = PushOut(p, t, 1.15f);
                p = PushOut(p, t + new Vector2(0, 1.2f), .65f);
            }
            Player.Pos = new Vector2(Mathf.Clamp(p.x, -9.5f, 9.5f), Mathf.Clamp(p.y, -6.2f, 3.8f));
            Player.Animate(moving, dt);
        }

        static Vector2 PushOut(Vector2 p, Vector2 centre, float radius)
        {
            var d = p - centre;
            if (d.sqrMagnitude >= radius * radius) return p;
            return centre + (d == Vector2.zero ? Vector2.down : d.normalized) * radius;
        }

        /// <summary>The nearest thing the player could do right now, or null.</summary>
        public PlayerAction FindAction()
        {
            PlayerAction best = null;
            var p = Player.Pos;
            void Offer(float distance, Vector2 spot, float size, string text, Action run)
            {
                if (best == null || distance < best.distance) best = new PlayerAction { distance = distance, spot = spot, size = size, text = text, run = run };
            }
            bool room = Player.carry.Count < 1 + Level(Up.Tray);
            foreach (var s in Stations)
            {
                float d = Vector2.Distance(p, new Vector2(s.X, Restaurant.FrontZ));
                if (d > 1.5f || !Owned(s)) continue;
                var info = s.dish.Info();
                var spot = new Vector2(s.X, Restaurant.FrontZ - .5f);
                if (s.state == StationState.Idle) Offer(d, spot, .7f, $"Cook {info.name} (${info.cost})", () => StartCooking(s));
                if (s.state == StationState.Ready && room) Offer(d, spot, .7f, $"Pick up {info.name}", () => { Player.Take(s.dish); s.Set(StationState.Idle); sfx.Pick(); });
                if (s.state == StationState.Burnt) Offer(d, spot, .7f, $"Scrape off burnt {info.name}", () => { s.Set(StationState.Idle); sfx.Pick(); });
            }
            foreach (var t in restaurant.tables)
            {
                float d = Vector2.Distance(p, t.Pos);
                if (d > 2.1f) continue;
                var c = t.customer;
                if (c != null && c.mood == Mood.Waiting && Player.carry.Contains(c.order)) Offer(d, t.Pos, 1.1f, $"Serve {c.order.Info().name}", () => Serve(c, Player));
                if (t.dirty) Offer(d, t.Pos, 1.1f, "Clear table", () => ClearTable(t));
            }
            float x = restaurant.bin.position.x, toBin = Vector2.Distance(p, new Vector2(x, Restaurant.FrontZ));
            if (toBin < 1.5f && Player.carry.Count > 0)
                Offer(toBin, new Vector2(x, Restaurant.FrontZ - .5f), .7f, "Throw away dish", () => { Player.Give(Player.carry[Player.carry.Count - 1]); sfx.Pick(); });
            return best;
        }

        void StartCooking(Station s)
        {
            int cost = Mathf.Min(Save.money, s.dish.Info().cost); // no money left? cook anyway, so you can't get stuck
            Save.money -= cost;
            spent += cost;
            s.Set(StationState.Cooking);
            sfx.Sizzle();
        }

        void Serve(Customer c, Person by)
        {
            by.Give(c.order);
            float mood = c.patience / MaxPatience;
            c.pay = Mathf.RoundToInt(c.order.Info().price * (1 + mood * (.25f + .12f * Level(Up.Decor))));
            c.mood = Mood.Eating;
            c.eating = eatTime;
            c.table.ShowFood(c.order);
            ChangeStars(mood > .5f ? .1f : mood > .2f ? .04f : -.03f);
            sfx.Serve();
        }

        void ClearTable(Table t) { t.Clear(); sfx.Pick(); }
        void ChangeStars(float by) => Save.stars = Mathf.Clamp(Save.stars + by, 1, 5);

        /* ---------- Customers ---------- */

        static T Any<T>(IReadOnlyList<T> list) => list[Random.Range(0, list.Count)];

        bool AddCustomer()
        {
            var free = restaurant.tables.Take(Level(Up.Table)).Where(t => t.customer == null && !t.dirty).ToList();
            if (free.Count == 0) return false;
            var table = Any(free);
            var menu = new[] { Dish.Burger, Dish.Soup, Dish.Pizza }.Where(d => Level(d.Upgrade()) > 0).ToList();
            var c = new Customer { table = table, order = Any(menu), tag = hud.NewTag(true) };
            c.body = Person.Create("Customer", new Look
            {
                skin = Any(new[] { "#f0c49a", "#c98d63", "#8d5a3b", "#f6d5b5" }),
                top = Any(new[] { "#5b7fb0", "#e9a21f", "#8a5aa0", "#4f9160", "#e07a5f" }),
                legs = Any(new[] { "#46526b", "#5b4636", "#3d5a50" }),
                hair = Any(new[] { "#33231b", "#7a4526", "#d9a441", "#8d8d8d" }),
                hat = Random.value < .25f ? "#d8432e" : null,
            });
            var t = table.Pos;
            c.body.Pos = new Vector2(13.5f, Restaurant.AisleZ - 3);
            c.body.path.AddRange(new[] { new Vector2(13, Restaurant.AisleZ), new Vector2(t.x + 1.25f, Restaurant.AisleZ), t + new Vector2(1.25f, 1.1f), t + new Vector2(0, 1.1f) });
            table.customer = c;
            customers.Add(c);
            return true;
        }

        void StepCustomer(Customer c, float dt)
        {
            if (c.mood == Mood.Arriving)
            {
                if (c.body.Walk(3.4f, dt)) { c.mood = Mood.Waiting; c.patience = MaxPatience; }
            }
            else if (c.mood == Mood.Leaving)
            {
                if (c.body.Walk(3.8f, dt)) Remove(c);
            }
            else
            {
                c.body.Face(Vector2.down, dt);
                c.body.Animate(false, dt, true);
                var above = new Vector3(c.table.Pos.x, 2.3f, c.table.Pos.y);
                if (c.mood == Mood.Waiting && (c.patience -= dt) <= 0)
                {
                    lost++;
                    ChangeStars(-.3f);
                    hud.Float("Left hungry", above, "#b02a18");
                    sfx.Bad();
                    Leave(c);
                }
                else if (c.mood == Mood.Eating)
                {
                    c.eating -= dt;
                    c.body.head.localRotation = Quaternion.Euler(Mathf.Sin(c.eating * 7) * 9, 0, 0);
                    if (c.eating > 0) return;
                    c.body.head.localRotation = Quaternion.identity;
                    Save.money += c.pay;
                    earned += c.pay;
                    served++;
                    hud.Float("+$" + c.pay, above, "#2f7347");
                    sfx.Cash();
                    c.table.MakeDirty();
                    Leave(c);
                }
            }
        }

        void Leave(Customer c)
        {
            var t = c.table.Pos;
            c.table.customer = null;
            c.mood = Mood.Leaving;
            c.body.path.AddRange(new[] { t + new Vector2(1.25f, 1.1f), new Vector2(t.x + 1.25f, Restaurant.AisleZ), new Vector2(13, Restaurant.AisleZ), new Vector2(13.5f, Restaurant.AisleZ + 9) });
        }

        void Remove(Customer c)
        {
            if (c.gone) return;
            c.gone = true;
            Destroy(c.body.gameObject);
            c.tag.Remove();
        }

        /* ---------- Staff ---------- */

        static float Lane(float x) => new[] { -4f, 0f, 4f, 8f }.OrderBy(l => Mathf.Abs(l - x)).First();

        /// <summary>Staff keep to the lanes between tables, so they never walk through furniture.</summary>
        static void Route(Person p, Vector2 to)
        {
            const float Kitchen = 2.7f;
            var from = p.Pos;
            bool fromDining = from.y < 2, toDining = to.y < 2;
            float a = Lane(from.x), b = Lane(to.x);
            p.path.Clear();
            if (fromDining) p.path.Add(new Vector2(a, from.y));
            if (fromDining && !(toDining && a == b)) p.path.Add(new Vector2(a, Kitchen));
            if (toDining && !(fromDining && a == b)) p.path.Add(new Vector2(b, Kitchen));
            if (toDining) p.path.Add(new Vector2(b, to.y));
            p.path.Add(to);
        }

        void StepWaiter(Waiter w, float dt)
        {
            var body = w.body;
            if (w.target != null)
            {
                if (!body.Walk(3.6f, dt)) return;
                var target = w.target;
                w.target = null;
                // Someone else may have got there first, so check again
                if (target is Station s && s.state == StationState.Ready) { body.Take(s.dish); s.Set(StationState.Idle); }
                else if (target is Customer c && c.mood == Mood.Waiting && body.carry.Contains(c.order)) Serve(c, body);
                else if (target is Table t && t.dirty) ClearTable(t);
                return;
            }
            bool Free(object o) => waiters.All(q => q.target != o);
            void Go(object target, Vector2 to) { w.target = target; Route(body, to); }
            if (body.carry.Count > 0)
            {
                var dish = body.carry[0];
                var c = Waiting(dish).Where(Free).OrderBy(q => q.patience).FirstOrDefault();
                if (c != null) { Go(c, c.table.Pos + new Vector2(1.3f, 0)); return; }
                if (!customers.Any(q => q.order == dish && q.mood == Mood.Arriving)) body.DropAll();
            }
            else
            {
                int Coming(Dish d) => waiters.Count(q => q.body.carry.Contains(d) || q.target is Station st && st.dish == d);
                var s = Stations.FirstOrDefault(q => q.state == StationState.Ready && Free(q) && Waiting(q.dish).Count() > Coming(q.dish));
                if (s) { Go(s, new Vector2(s.X, 3.6f)); return; }
                var t = restaurant.tables.FirstOrDefault(q => q.dirty && Free(q));
                if (t) { Go(t, t.Pos + new Vector2(1.3f, 0)); return; }
            }
            if (body.path.Count == 0 && Vector2.Distance(body.Pos, w.home) > .3f) Route(body, w.home);
            body.Walk(3, dt);
        }

        /// <summary>How many more of a dish are needed than are already on the way.</summary>
        int Demand(Dish d) => Waiting(d).Count()
            - Stations.Count(s => s.dish == d && (s.state == StationState.Cooking || s.state == StationState.Ready))
            - Player.carry.Count(q => q == d) - waiters.Sum(w => w.body.carry.Count(q => q == d));

        void StepCook(float dt)
        {
            if (cookTarget)
            {
                if (!cook.Walk(3.2f, dt)) return;
                if (cookTarget.state == StationState.Burnt) cookTarget.Set(StationState.Idle);
                else if (cookTarget.state == StationState.Idle && Demand(cookTarget.dish) > 0) StartCooking(cookTarget);
                cookTarget = null;
                return;
            }
            cookTarget = Stations.FirstOrDefault(s => Owned(s) && (s.state == StationState.Burnt || s.state == StationState.Idle && Demand(s.dish) > 0));
            if (cookTarget) { cook.path.Clear(); cook.path.Add(new Vector2(cookTarget.X, 3.5f)); }
            else { cook.Face(Vector2.down, dt); cook.Animate(false, dt); }
        }

        /* ---------- Camera and effects ---------- */

        void MoveCamera(float dt)
        {
            float shop = Open ? 0 : hud.PanelShare;
            float distance = 21 * Mathf.Max(1, 1.8f / (cam.aspect * (1 - shop)));
            float halfWidth = distance * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect;
            float x = Open ? Player.Pos.x * .08f : halfWidth * shop;
            var target = new Vector3(0, distance * .74f, -.3f - distance * .68f);
            float ease = cameraPlaced ? Mathf.Min(1, dt * 4) : 1;
            cameraPlaced = true;
            lookX = Mathf.Lerp(lookX, x, ease);
            var pos = Vector3.Lerp(cam.transform.position, target, ease);
            pos.x = lookX;
            cam.transform.position = pos;
            cam.transform.LookAt(new Vector3(lookX, 0, -.3f));
        }

        void MakeRing()
        {
            ring = new GameObject("Highlight").AddComponent<LineRenderer>();
            ring.transform.rotation = Quaternion.Euler(90, 0, 0);
            ring.alignment = LineAlignment.TransformZ;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.widthMultiplier = .1f;
            ring.material = new Material(Shader.Find("Sprites/Default"));
            ring.positionCount = 40;
            for (int i = 0; i < 40; i++) ring.SetPosition(i, new Vector3(Mathf.Cos(i * Mathf.PI / 20), Mathf.Sin(i * Mathf.PI / 20), 0));
            ring.enabled = false;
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
            smoke.GetComponent<ParticleSystemRenderer>().material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Hud.CircleTexture() };
            smoke.Play();
        }
    }
}
