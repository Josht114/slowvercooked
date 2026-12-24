using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Slovercooked
{
    /// <summary>One line of a page: something to read, buy or switch.</summary>
    public class Row
    {
        public string name, desc, value;
        public string picture; // a model to show in front
        public Action click, less; // with less there is a minus button too
        public bool on = true, quiet;
    }

    /// <summary>A page of the panel on the right. The functions run again after every click.</summary>
    public class Page
    {
        public string title, main, backText;
        public Func<string> body;
        public Func<List<Row>> rows;
        public Func<bool> mainOn;
        public Action mainClick;
        public Action back;          // also on Escape and B
        public Action backClickOnly; // only by choosing the button
        public bool mainQuiet, noKeys;
        public bool popup; // a small card in the middle of the screen
    }

    /// <summary>Everything drawn over the 3D view, built in code.</summary>
    public class Hud : MonoBehaviour
    {
        const float PanelWidth = 420;
        const int PerPage = 10;
        static readonly Color Ink = Kit.Hex("#3b2417"), Paper = Kit.Hex("#fff6e4"), Red = Kit.Hex("#d8432e"),
            Green = Kit.Hex("#3f8f5b"), Amber = Kit.Hex("#e9a21f"), Quiet = Kit.Hex("#8a7560"), Faint = new Color(0, 0, 0, .14f);

        /// <summary>A small card that follows something in the 3D view.</summary>
        class Tag
        {
            public RectTransform root;
            public Image card, bar;
            public GameObject track;
            public RawImage icon;
            public Text text;
            public bool used;
        }

        class Ticket { public Dish order; public RectTransform root; public Image bar; public bool used; }
        class FloatingText { public Text text; public Vector3 at; public float age; }
        class Line { public GameObject root; public Text name, desc, value, count; public Button button, less; public RawImage picture; public Row row; }

        class Mark
        {
            public Worker player;
            public LineRenderer ring, feet;
            public RectTransform card;
            public Image paint;
            public Text text;
            public Inventory bag;
        }

        /// <summary>The card that opens at a shelf, fridge or freezer: the hands on top, then what is stored.</summary>
        class Inventory
        {
            public RectTransform root, focus, put, take, button;
            public Image paint;
            public Text title, putText, takeText, what, action, close;
            public readonly List<Tile> tiles = new List<Tile>();
        }

        class Tile { public RectTransform root; public Image back; public RawImage icon; public Text count, name; }

        Game game;
        RectTransform canvas, tags, panel, prompt, goal, tickets, focus;
        Sprite round, star;
        Font font;
        Text money, day, ambience, title, body, promptText, goalText, banner, mainText, backText, moreText;
        Button mainButton, backButton, moreButton;
        Image dayBar, promptCard;
        RectTransform cafeBar;
        Text cafeText;
        Image[] stars;
        readonly List<Line> lines = new List<Line>();
        readonly List<Mark> marks = new List<Mark>();
        readonly List<FloatingText> floats = new List<FloatingText>();
        readonly Dictionary<object, Tag> live = new Dictionary<object, Tag>();
        readonly Dictionary<Customer, Ticket> orders = new Dictionary<Customer, Ticket>();
        readonly Dictionary<string, RenderTexture> icons = new Dictionary<string, RenderTexture>();
        Page page;
        int firstRow, closedFrame = -5;
        float bannerUntil, keysFrom;

        /// <summary>How much of the screen width the panel covers.</summary>
        public float PanelShare => page != null && page.popup ? 0 : PanelWidth / Mathf.Max(PanelWidth * 1.5f, canvas.rect.width);
        /// <summary>Stays true for a moment after closing, so the press that closed it does nothing else.</summary>
        public bool PageOpen => page != null || Time.frameCount <= closedFrame + 1;
        public bool CanGoBack => page?.back != null;
        public void Back() => page.back();

        public void Build(Game g)
        {
            game = g;
            font = Kit.Font;
            var circle = CircleTexture();
            round = Sprite.Create(circle, new Rect(0, 0, 64, 64), Vector2.one / 2, 200, 0, SpriteMeshType.FullRect, Vector4.one * 31);
            star = StarSprite();

            var c = gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800);
            scaler.matchWidthOrHeight = 1; // the panel always fits in height
            gameObject.AddComponent<GraphicRaycaster>();
            canvas = (RectTransform)transform;
            if (!EventSystem.current) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            tags = Area("Tags", canvas, 0, 0, 1, 1);
            tickets = Area("Tickets", canvas, 0, 0, 1, 1);
            BuildTopBar();
            BuildPrompt();
            BuildBelt();
            BuildPanel();
            Canvas.ForceUpdateCanvases();
        }

        void OnDestroy() { foreach (var i in icons.Values) if (i) i.Release(); }

        /* ---------- Building blocks ---------- */

        static RectTransform Area(string name, Transform parent, float minX, float minY, float maxX, float maxY)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = new Vector2(minX, minY);
            r.anchorMax = new Vector2(maxX, maxY);
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        /// <summary>A box measured from its parent's top left corner.</summary>
        static RectTransform At(string name, Transform parent, float x, float y, float w, float h)
        {
            var r = Area(name, parent, 0, 1, 0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        Image Paint(RectTransform r, Color color, bool rounded = true)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            if (rounded) { i.sprite = round; i.type = Image.Type.Sliced; }
            return i;
        }

        Text Write(RectTransform r, string s, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = s;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.raycastTarget = false;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        Button MakeButton(RectTransform r, Color color, Action click)
        {
            var image = Paint(r, Color.white);
            image.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            Tint(b, color);
            b.onClick.AddListener(() => click());
            return b;
        }

        static void Tint(Button b, Color color)
        {
            var set = b.colors;
            set.normalColor = set.selectedColor = color;
            set.highlightedColor = Color.Lerp(color, Color.black, .15f);
            set.pressedColor = Color.Lerp(color, Color.black, .3f);
            set.disabledColor = Kit.Hex("#e9dcc2");
            set.fadeDuration = .05f;
            b.colors = set;
        }

        (GameObject track, Image fill) MakeBar(RectTransform r)
        {
            Paint(r, Faint, false);
            var fill = Paint(Area("Fill", r, 0, 0, 1, 1), Green, false);
            return (r.gameObject, fill);
        }

        static void SetBar(Image fill, float share) => fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(share), 1);

        /* ---------- Layout ---------- */

        void BuildTopBar()
        {
            var bar = At("Top bar", canvas, 14, 14, 410, 62);
            Paint(bar, Paper);
            money = Write(At("Money", bar, 20, 0, 105, 62), "", 27, Green, TextAnchor.MiddleLeft, true);
            money.resizeTextForBestFit = true; // long numbers get smaller
            money.resizeTextMaxSize = 27;
            day = Write(At("Day", bar, 125, 8, 140, 24), "", 15, Ink, TextAnchor.MiddleLeft, true);
            dayBar = MakeBar(At("Day bar", bar, 125, 37, 125, 8)).fill;
            stars = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                Paint(At("Star back", bar, 272 + i * 24, 9, 24, 24), Faint, false).sprite = star;
                stars[i] = Paint(At("Star", bar, 272 + i * 24, 9, 24, 24), Amber, false);
                stars[i].sprite = star;
                stars[i].type = Image.Type.Filled;
                stars[i].fillMethod = Image.FillMethod.Horizontal;
            }
            ambience = Write(At("Ambience", bar, 272, 35, 130, 18), "", 13, Ink);
            cafeBar = At("Coffee shop", canvas, 14, 82, 410, 30);
            Paint(cafeBar, Paper);
            cafeText = Write(At("Text", cafeBar, 20, 0, 370, 30), "", 14, Ink);
        }

        void BuildPrompt()
        {
            goal = Area("What to do", canvas, 0, 0, 0, 0);
            goal.pivot = Vector2.zero;
            goal.anchoredPosition = new Vector2(14, 14);
            goal.sizeDelta = new Vector2(640, 30);
            Paint(goal, new Color(Paper.r, Paper.g, Paper.b, .9f));
            goalText = Write(Area("Text", goal, 0, 0, 1, 1), "", 14, Ink, TextAnchor.MiddleCenter);

            prompt = Area("Prompt", canvas, .5f, 0, .5f, 0);
            prompt.pivot = new Vector2(.5f, 0);
            prompt.anchoredPosition = new Vector2(0, 56);
            promptCard = Paint(prompt, Ink);
            promptText = Write(Area("Text", prompt, 0, 0, 1, 1), "", 19, Paper, TextAnchor.MiddleCenter, true);
            promptText.horizontalOverflow = HorizontalWrapMode.Overflow;

            var b = Area("Banner", canvas, 0, .7f, 1, .9f);
            banner = Write(b, "", 44, Color.white, TextAnchor.MiddleCenter, true);
            var edge = b.gameObject.AddComponent<Outline>();
            edge.effectColor = Ink;
            edge.effectDistance = new Vector2(2, -2);
        }

        static readonly Up[] BeltTools = { Up.Knife, Up.Sponge, Up.Gloves };
        RectTransform belt;
        readonly RawImage[] beltPictures = new RawImage[3];
        readonly Text[] beltLevels = new Text[3];
        Text beltText;

        /// <summary>The tools you carry, in the corner.</summary>
        void BuildBelt()
        {
            belt = Area("Tools", canvas, 1, 0, 1, 0);
            belt.pivot = new Vector2(1, 0);
            belt.anchoredPosition = new Vector2(-14, 14);
            belt.sizeDelta = new Vector2(184, 84);
            Paint(belt, new Color(Paper.r, Paper.g, Paper.b, .9f));
            for (int i = 0; i < 3; i++)
            {
                beltPictures[i] = At("Tool", belt, 10 + i * 56, 5, 52, 52).gameObject.AddComponent<RawImage>();
                beltPictures[i].raycastTarget = false;
                beltLevels[i] = Write(At("Level", belt, 38 + i * 56, 38, 24, 20), "", 14, Red, TextAnchor.MiddleRight, true);
            }
            beltText = Write(At("Button", belt, 0, 59, 184, 20), "", 13, Ink, TextAnchor.MiddleCenter);
        }

        void RefreshBelt()
        {
            bool show = game.players.Count > 0 && !PageOpen && (game.players.Count == 1 || game.players.All(p => p.picker == null));
            belt.gameObject.SetActive(show);
            if (!show) return;
            for (int i = 0; i < 3; i++)
            {
                beltPictures[i].texture = Icon(game.ToolModel(BeltTools[i]));
                beltLevels[i].text = (game.Save.Level(BeltTools[i]) + 1).ToString();
            }
            beltText.text = game.players[0].controls.BagButton + ":  inventory";
        }

        void BuildPanel()
        {
            panel = Area("Panel", canvas, 1, 0, 1, 1);
            panel.pivot = new Vector2(1, .5f);
            panel.sizeDelta = new Vector2(PanelWidth, 0);
            Paint(panel, Paper, false).raycastTarget = true;
            focus = At("Focus", panel, 0, 0, 10, 10); // drawn behind the chosen button
            Paint(focus, Ink);
            title = Write(At("Title", panel, 22, 14, 376, 36), "", 27, Ink, TextAnchor.MiddleLeft, true);
            body = Write(At("Text", panel, 22, 56, 376, 150), "", 15, Ink, TextAnchor.UpperLeft);
            for (int i = 0; i < PerPage; i++)
            {
                float y = 216 + i * 48;
                var l = new Line();
                var r = At("Row", panel, 22, y, 376, 48);
                l.root = r.gameObject;
                Paint(At("Line", r, 0, 0, 376, 1), Kit.Hex("#e3cba4"), false);
                l.name = Write(At("Name", r, 0, 5, 300, 20), "", 16, Ink);
                l.desc = Write(At("What it does", r, 0, 25, 292, 18), "", 13, Ink);
                l.picture = At("Picture", r, 0, 4, 40, 40).gameObject.AddComponent<RawImage>();
                l.picture.raycastTarget = false;
                l.less = MakeButton(At("Less", r, 268, 8, 34, 33), Red, () => Click(l.row.less));
                Write(Area("Minus", l.less.transform, 0, 0, 1, 1), "-", 20, Color.white, TextAnchor.MiddleCenter, true);
                l.count = Write(At("Count", r, 302, 8, 40, 33), "", 17, Ink, TextAnchor.MiddleCenter, true);
                l.button = MakeButton(At("Button", r, 296, 7, 80, 35), Green, () => Click(l.row.click));
                l.value = Write(Area("Value", l.button.transform, 0, 0, 1, 1), "", 15, Color.white, TextAnchor.MiddleCenter, true);
                lines.Add(l);
            }
            mainButton = MakeButton(At("Main", panel, 22, 736, 218, 48), Red, () => Click(page.mainClick));
            mainText = Write(Area("Text", mainButton.transform, 0, 0, 1, 1), "", 18, Color.white, TextAnchor.MiddleCenter, true);
            moreButton = MakeButton(At("More", panel, 248, 736, 70, 48), Quiet, () => { firstRow += PerPage; if (firstRow >= rowCount) firstRow = 0; RefreshPage(); });
            moreText = Write(Area("Text", moreButton.transform, 0, 0, 1, 1), "", 14, Color.white, TextAnchor.MiddleCenter, true);
            backButton = MakeButton(At("Back", panel, 326, 736, 72, 48), Quiet, () => Click(page.back ?? page.backClickOnly));
            backText = Write(Area("Text", backButton.transform, 0, 0, 1, 1), "", 14, Color.white, TextAnchor.MiddleCenter, true);
            panel.gameObject.SetActive(false);
        }

        /* ---------- Pages ---------- */

        int rowCount;

        void Click(Action what)
        {
            if (what == null) return;
            what();
            RefreshPage();
        }

        public void Show(Page p)
        {
            page = p;
            firstRow = 0;
            keysFrom = Time.unscaledTime + .35f; // so someone still pressing buttons doesn't choose by accident
            panel.gameObject.SetActive(true);
            EventSystem.current.SetSelectedGameObject(null);
            RefreshPage();
        }

        public void HidePage()
        {
            page = null;
            closedFrame = Time.frameCount;
            EventSystem.current.SetSelectedGameObject(null);
            panel.gameObject.SetActive(false);
        }

        public void RefreshPage()
        {
            if (page == null) return;
            title.text = page.title;
            body.text = page.body();
            var rows = page.rows();
            rowCount = rows.Count;
            if (firstRow >= rowCount) firstRow = 0;
            for (int i = 0; i < PerPage; i++)
            {
                var l = lines[i];
                bool there = firstRow + i < rows.Count;
                l.root.SetActive(there);
                if (!there) continue;
                var r = l.row = rows[firstRow + i];
                bool steps = r.less != null;
                l.picture.gameObject.SetActive(r.picture != null);
                if (r.picture != null) l.picture.texture = Icon(r.picture);
                l.name.text = r.name;
                l.desc.text = r.desc;
                l.less.gameObject.SetActive(steps);
                l.less.interactable = r.value != "0";
                l.count.gameObject.SetActive(steps);
                l.count.text = steps ? r.value : "";
                l.button.gameObject.SetActive(r.click != null);
                var at = (RectTransform)l.button.transform;
                at.anchoredPosition = new Vector2(steps ? 342 : 296, steps ? -8 : -7);
                at.sizeDelta = steps ? new Vector2(34, 33) : new Vector2(80, 35);
                l.value.text = steps ? "+" : r.value;
                l.button.interactable = r.on;
                Tint(l.button, r.quiet ? Quiet : Green);
                l.value.color = r.on ? Color.white : Kit.Hex("#7a6047");
            }
            PlacePanel(Mathf.Min(PerPage, rowCount - firstRow));
            mainButton.gameObject.SetActive(page.main != null);
            mainText.text = page.main;
            Tint(mainButton, page.mainQuiet ? Quiet : Red);
            mainButton.interactable = page.mainOn == null || page.mainOn();
            mainText.color = mainButton.interactable ? Color.white : Kit.Hex("#7a6047");
            moreButton.gameObject.SetActive(rowCount > PerPage);
            moreText.text = $"More\n{firstRow / PerPage + 1} of {(rowCount + PerPage - 1) / PerPage}";
            backButton.gameObject.SetActive(page.backText != null);
            backText.text = page.backText;
        }

        /// <summary>Down the whole right side, or just big enough for its rows in the middle.</summary>
        void PlacePanel(int shown)
        {
            float x = page.popup ? .5f : 1, top = page.popup ? 168 : 216, foot = page.popup ? top + shown * 48 + 14 : 736;
            panel.anchorMin = new Vector2(x, page.popup ? .5f : 0);
            panel.anchorMax = new Vector2(x, page.popup ? .5f : 1);
            panel.pivot = new Vector2(x, .5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(PanelWidth, page.popup ? foot + 64 : 0);
            for (int i = 0; i < PerPage; i++)
            {
                ((RectTransform)lines[i].root.transform).anchoredPosition = new Vector2(22, -top - i * 48);
                // Rows that are only there to be read can use the whole width
                bool read = i < shown && lines[i].row.click == null;
                float left = i < shown && lines[i].row.picture != null ? 48 : 0;
                lines[i].name.rectTransform.anchoredPosition = new Vector2(left, -5);
                lines[i].desc.rectTransform.anchoredPosition = new Vector2(left, -25);
                lines[i].name.rectTransform.sizeDelta = new Vector2((read ? 376 : 300) - left, 20);
                lines[i].desc.rectTransform.sizeDelta = new Vector2((read ? 376 : 292) - left, 18);
            }
            foreach (var b in new[] { mainButton, moreButton, backButton })
            {
                var r = (RectTransform)b.transform;
                r.anchoredPosition = new Vector2(r.anchoredPosition.x, -foot);
            }
        }

        /// <summary>Lets keys and controllers move through the buttons, and shows which one is chosen.</summary>
        void StepKeys()
        {
            var events = EventSystem.current;
            bool on = page != null && !page.noKeys && Time.unscaledTime > keysFrom;
            events.sendNavigationEvents = on;
            var chosen = events.currentSelectedGameObject;
            if (on && (!chosen || !chosen.activeInHierarchy))
            {
                // In a list of choices start at the top, otherwise on the main button
                var first = page.mainQuiet || page.main == null ? lines.Where(l => l.root.activeSelf && l.button.gameObject.activeSelf && l.button.interactable).Select(l => l.button).FirstOrDefault() : mainButton;
                chosen = first ? first.gameObject : null;
                events.SetSelectedGameObject(chosen);
            }
            if (!on) chosen = null;
            focus.gameObject.SetActive(chosen);
            if (!chosen) return;
            var r = (RectTransform)chosen.transform;
            focus.position = r.position + new Vector3(-3, 3) * canvas.localScale.x;
            focus.sizeDelta = r.sizeDelta + Vector2.one * 6;
            var k = Keyboard.current;
            if (k != null && k.spaceKey.wasPressedThisFrame) ExecuteEvents.Execute(chosen, new BaseEventData(events), ExecuteEvents.submitHandler);
        }

        /* ---------- Things that follow the 3D view ---------- */

        /// <summary>The card that belongs to something, made the first time it is asked for.</summary>
        Tag TagOf(object owner, bool withIcon, Vector3 world)
        {
            if (!live.TryGetValue(owner, out var t))
            {
                t = live[owner] = new Tag { root = Area("Tag", tags, 0, 0, 0, 0) };
                t.root.pivot = new Vector2(.5f, 0);
                t.root.sizeDelta = withIcon ? new Vector2(52, 56) : new Vector2(76, 38);
                t.card = Paint(t.root, Paper);
                if (withIcon)
                {
                    t.text = Write(At("Question", t.root, 0, 2, 52, 40), "?", 30, Red, TextAnchor.MiddleCenter, true);
                    t.icon = At("Dish", t.root, 5, 2, 42, 42).gameObject.AddComponent<RawImage>();
                    t.icon.raycastTarget = false;
                    (t.track, t.bar) = MakeBar(At("Bar", t.root, 8, 45, 36, 6));
                }
                else
                {
                    t.text = Write(At("Text", t.root, 0, 4, 76, 18), "", 13, Ink, TextAnchor.MiddleCenter, true);
                    (t.track, t.bar) = MakeBar(At("Bar", t.root, 10, 25, 56, 6));
                }
            }
            t.used = true;
            Place(t.root, world);
            return t;
        }

        public void Float(string text, Vector3 at, string color)
        {
            var r = Area("Floating text", tags, 0, 0, 0, 0);
            r.sizeDelta = new Vector2(220, 30);
            var t = Write(r, text, 23, Kit.Hex(color), TextAnchor.MiddleCenter, true);
            r.gameObject.AddComponent<Outline>().effectColor = Color.white;
            floats.Add(new FloatingText { text = t, at = at });
        }

        public void Banner(string text) { banner.text = text; bannerUntil = Time.unscaledTime + 2; }

        void Place(RectTransform r, Vector3 world)
        {
            var v = game.cam.WorldToViewportPoint(world);
            r.anchoredPosition = new Vector2(v.x * canvas.rect.width, v.y * canvas.rect.height);
        }

        static Color Urgency(float left) => left > .5f ? Green : left > .25f ? Amber : Red;

        public void Refresh()
        {
            StepKeys();
            var save = game.Save;
            bool playing = game.Phase != Phase.Title;
            money.transform.parent.gameObject.SetActive(playing);
            money.text = "$" + save.money;
            day.text = game.Phase == Phase.Evening ? "Before day " + save.day : game.Phase == Phase.Open ? game.TimeLeft > 0 ? $"Day {save.day}, {(int)game.TimeLeft / 60}:{(int)game.TimeLeft % 60:00}" : "Last orders"
                : $"Day {save.day}, {game.Phase.ToString().ToLower()}";
            SetBar(dayBar, game.Phase == Phase.Open ? game.TimeLeft / game.dayLength : game.Phase == Phase.Closing ? 0 : 1);
            for (int i = 0; i < 5; i++) stars[i].fillAmount = save.stars - i;
            cafeBar.gameObject.SetActive(playing && save.HasCafe && game.Phase != Phase.Evening);
            if (cafeBar.gameObject.activeSelf)
            {
                int waiting = game.customers.Count(c => c.table.cafe && c.mood == Mood.Waiting);
                cafeText.text = $"<b>Coffee shop</b>  {save.cafeStars:0.0} stars, " + (waiting > 0 ? $"<color=#b02a18><b>{waiting} waiting</b></color>"
                    : !save.cafeOpen ? "sign says closed" : !game.CafeStocked ? "<color=#b02a18>nothing to sell</color>" : game.Phase == Phase.Open ? "open" : "ready to open");
            }
            ambience.text = $"Ambience {game.Ambience:0.0} of 5";
            string todo = PageOpen ? "" : game.Goal();
            goal.gameObject.SetActive(todo != "");
            goalText.text = todo;

            RefreshPlayers();
            RefreshBelt();
            RefreshTags();
            RefreshTickets();
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i];
                f.age += Time.deltaTime;
                Place(f.text.rectTransform, f.at + Vector3.up * f.age);
                f.text.canvasRenderer.SetAlpha(Mathf.Clamp01((1.4f - f.age) * 2));
                if (f.age < 1.4f) continue;
                Destroy(f.text.gameObject);
                floats.RemoveAt(i);
            }
            banner.enabled = Time.unscaledTime < bannerUntil;
            banner.rectTransform.offsetMax = new Vector2(page != null && !page.popup ? -PanelWidth : 0, 0); // keep clear of the panel
        }

        void RefreshTags()
        {
            foreach (var t in live.Values) t.used = false;
            foreach (var f in game.restaurant.fixtures.Concat(game.spills))
            {
                var above = new Vector3(f.Point.x, f.kind == Fix.Cooker ? 2.3f : f.kind == Fix.Spill ? .5f : 1.7f, f.Point.y);
                if (f.progress > 0)
                {
                    var t = TagOf(f, false, above);
                    t.text.text = f.kind == Fix.Board ? "Chopping" : f.kind == Fix.Sink ? "Washing" : "Cleaning";
                    Colour(t, Paper, Ink, Green, f.progress);
                }
                else if (f.kind == Fix.Cooker && f.state != CookState.Idle)
                {
                    var t = TagOf(f, false, above);
                    bool cooking = f.state == CookState.Cooking, ready = f.state == CookState.Ready;
                    t.text.text = f.state.ToString();
                    Colour(t, cooking ? Paper : ready ? Green : Ink, cooking ? Ink : Color.white, cooking ? Amber : Kit.Hex("#ffd76a"),
                        cooking ? f.time / game.CookTime(f.Current) : 1 - f.time / game.BurnTime);
                    t.track.SetActive(cooking || ready && f.cooker != Cooker.Espresso); // coffee can wait
                }
            }
            foreach (var c in game.customers)
            {
                if (c.mood != Mood.Ordering && c.mood != Mood.Waiting) continue;
                var t = TagOf(c, true, c.body.transform.position + Vector3.up * 1.9f);
                bool known = c.mood == Mood.Waiting;
                t.icon.enabled = known;
                t.text.enabled = !known;
                if (known) t.icon.texture = Icon(c.order.ToString());
                float left = c.patience / c.longest;
                t.bar.color = Urgency(left);
                SetBar(t.bar, left);
            }
            foreach (var gone in live.Where(q => !q.Value.used).ToList()) { Destroy(gone.Value.root.gameObject); live.Remove(gone.Key); }
        }

        static void Colour(Tag t, Color card, Color text, Color bar, float share)
        {
            t.card.color = card;
            t.text.color = text;
            t.bar.color = bar;
            t.track.SetActive(true);
            SetBar(t.bar, share);
        }

        /// <summary>The orders along the top, each with the ingredients it needs.</summary>
        void RefreshTickets()
        {
            tickets.gameObject.SetActive(!PageOpen);
            foreach (var t in orders.Values) t.used = false;
            int n = 0;
            foreach (var c in game.customers.Where(c => c.mood == Mood.Waiting).OrderBy(c => c.patience).Take(8))
            {
                if (orders.TryGetValue(c, out var t) && t.order != c.order) { Destroy(t.root.gameObject); t = null; } // they changed their mind
                if (t == null)
                {
                    t = orders[c] = new Ticket { order = c.order, root = Area("Ticket", tickets, 1, 1, 1, 1) };
                    t.root.pivot = Vector2.one;
                    t.root.sizeDelta = new Vector2(82, 92);
                    Paint(t.root, Paper);
                    Picture(t.root, c.order.ToString(), 17, 2, 48);
                    var parts = c.order.Info().parts;
                    for (int i = 0; i < parts.Length; i++) Picture(t.root, parts[i].food + "Raw", 41 - parts.Length * 12.5f + i * 25, 50, 25);
                    t.bar = MakeBar(At("Bar", t.root, 9, 79, 64, 6)).fill;
                }
                t.used = true;
                t.root.anchoredPosition = new Vector2(-14 - n++ * 88, -14);
                float left = c.patience / c.longest;
                t.bar.color = Urgency(left);
                SetBar(t.bar, left);
            }
            foreach (var gone in orders.Where(q => !q.Value.used).ToList()) { Destroy(gone.Value.root.gameObject); orders.Remove(gone.Key); }
        }

        void Picture(RectTransform parent, string model, float x, float y, float size)
        {
            var i = At(model, parent, x, y, size, size).gameObject.AddComponent<RawImage>();
            i.texture = Icon(model);
            i.raycastTarget = false;
        }

        /* ---------- Players ---------- */

        static LineRenderer Ring(string name, Color colour, float width)
        {
            var ring = new GameObject(name).AddComponent<LineRenderer>();
            ring.transform.rotation = Quaternion.Euler(90, 0, 0);
            ring.alignment = LineAlignment.TransformZ;
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.widthMultiplier = width;
            ring.material = new Material(Shader.Find("Sprites/Default"));
            ring.startColor = ring.endColor = colour;
            ring.positionCount = 40;
            for (int i = 0; i < 40; i++) ring.SetPosition(i, new Vector3(Mathf.Cos(i * Mathf.PI / 20), Mathf.Sin(i * Mathf.PI / 20), 0));
            ring.enabled = false;
            return ring;
        }

        public void MakePlayerMarks()
        {
            foreach (var p in game.players)
            {
                var m = new Mark { player = p, ring = Ring("Highlight", p.colour, .08f), feet = Ring("Player colour", p.colour, .16f) };
                m.feet.transform.localScale = Vector3.one * .42f;
                m.card = Area("Player prompt", tags, 0, 0, 0, 0);
                m.card.pivot = new Vector2(.5f, 1);
                m.paint = Paint(m.card, Ink);
                m.text = Write(Area("Text", m.card, 0, 0, 1, 1), "", 13, Paper, TextAnchor.MiddleCenter, true);
                m.text.horizontalOverflow = HorizontalWrapMode.Overflow;
                marks.Add(m);
            }
        }

        void RefreshPlayers()
        {
            bool alone = marks.Count == 1, show = !PageOpen;
            prompt.gameObject.SetActive(false);
            foreach (var m in marks)
            {
                var p = m.player;
                var feet = p.body.transform.position;
                m.feet.enabled = !alone;
                m.feet.transform.position = feet + Vector3.up * .06f;
                var a = show ? p.act : null;
                m.ring.enabled = a?.run != null;
                if (m.ring.enabled) PlaceRing(m.ring, a.fixture);

                RefreshInventory(m, show && p.picker != null);
                string text = null;
                bool hint = false;
                if (a != null)
                {
                    hint = a.run == null;
                    text = hint ? a.text : $"{(a.hold > 0 ? "Hold " : "")}{p.controls.Button}:  {a.text}";
                }
                if (alone)
                {
                    m.card.gameObject.SetActive(false);
                    if (text == null) continue;
                    prompt.gameObject.SetActive(true);
                    promptText.text = text;
                    promptCard.color = hint ? Quiet : Ink;
                    prompt.sizeDelta = new Vector2(Mathf.Max(200, promptText.preferredWidth + 50), 46);
                }
                else
                {
                    m.card.gameObject.SetActive(text != null);
                    if (text == null) continue;
                    m.text.text = text;
                    m.text.color = hint ? Paper : p.colour;
                    m.paint.color = hint ? Quiet : Ink;
                    m.card.sizeDelta = new Vector2(m.text.preferredWidth + 26, 26);
                    Place(m.card, feet + new Vector3(0, 0, -.55f));
                    m.card.SetAsLastSibling();
                }
            }
        }

        const float BagScale = 1.1f, BagGap = 12;
        /// <summary>How much of the screen width the shelf window covers when one person plays.</summary>
        public float BagShare => (BagWide * BagScale + BagGap * 2) / canvas.rect.width;
        const float TileWide = 78, TileHigh = 70, BagWide = Worker.Picker.Columns * TileWide + 28;

        Inventory MakeInventory(Color colour)
        {
            var b = new Inventory { root = Area("Inventory", canvas, 0, 0, 0, 0) };
            Paint(b.root, Paper);
            b.title = Write(At("Title", b.root, 18, 8, 300, 26), "", 19, Ink, TextAnchor.MiddleLeft, true);
            b.put = At("Put away", b.root, 8, 40, BagWide - 16, 40);
            Paint(b.put, Kit.Hex("#cfe3c4"));
            b.putText = Write(At("Title", b.put, 12, 5, 300, 20), "", 14, Ink, TextAnchor.MiddleLeft, true);
            b.take = At("Take", b.root, 8, 40, BagWide - 16, 40);
            Paint(b.take, Kit.Hex("#f6dcab"));
            b.takeText = Write(At("Title", b.take, 12, 5, 300, 20), "", 14, Ink, TextAnchor.MiddleLeft, true);
            b.focus = At("Focus", b.root, 0, 0, TileWide, TileHigh);
            Paint(b.focus, colour == Color.white ? Red : colour);
            b.what = Write(At("What", b.root, 18, 0, 312, 20), "", 14, Ink);
            b.button = At("Button", b.root, 8, 0, 226, 36);
            b.paint = Paint(b.button, Green);
            b.action = Write(Area("Text", b.button, 0, 0, 1, 1), "", 14, Color.white, TextAnchor.MiddleCenter, true);
            b.close = Write(At("Close", b.root, 238, 0, BagWide - 246, 36), "", 13, Ink, TextAnchor.MiddleCenter);
            return b;
        }

        void RefreshInventory(Mark m, bool open)
        {
            if (!open) { if (m.bag != null) m.bag.root.gameObject.SetActive(false); return; }
            var b = m.bag ??= MakeInventory(m.player.colour);
            b.root.gameObject.SetActive(true);
            var p = m.player;
            var place = p.picker.storage.place;
            var all = p.Entries(game);
            int mine = p.held.Count, stored = all.Count - mine;
            int rows = (stored + Worker.Picker.Columns - 1) / Worker.Picker.Columns;
            bool needed = all.Any(e => e.mine == null && game.Wanted(e.food) > 0);

            b.title.text = $"{place}   <size=14>{game.Save.Used(place)} of {game.Save.Capacity(place)} full</size>";
            b.putText.text = mine > 0 ? "Put away, from your hands" : "Your hands are empty";
            b.put.sizeDelta = new Vector2(BagWide - 16, mine > 0 ? 32 + TileHigh : 30);
            float takeTop = 40 + b.put.sizeDelta.y + 6;
            b.takeText.text = stored == 0 ? $"The {place.ToString().ToLower()} is empty" : needed ? "Take   <size=12>green ones are needed for orders</size>" : "Take";
            b.take.anchoredPosition = new Vector2(8, -takeTop);
            b.take.sizeDelta = new Vector2(BagWide - 16, stored > 0 ? 32 + rows * TileHigh : 30);

            b.focus.gameObject.SetActive(all.Count > 0);
            for (int i = 0; i < Mathf.Max(all.Count, b.tiles.Count); i++)
            {
                if (i == b.tiles.Count) b.tiles.Add(MakeTile(b.root));
                var t = b.tiles[i];
                t.root.gameObject.SetActive(i < all.Count);
                if (i >= all.Count) continue;
                var e = all[i];
                bool hand = e.mine != null;
                float step = hand && mine > Worker.Picker.Columns ? Worker.Picker.Columns * TileWide / mine : TileWide;
                t.root.anchoredPosition = new Vector2(14 + e.column * step, -(hand ? 40 + 26 : takeTop + 26 + (e.row - (mine > 0 ? 1 : 0)) * TileHigh));
                t.icon.texture = Icon(hand ? e.mine.Picture : e.food + "Raw");
                t.icon.color = new Color(1, 1, 1, e.use != null ? 1 : .4f);
                t.back.color = !hand && game.Wanted(e.food) > 0 ? Kit.Hex("#9fd08a") : Paper;
                t.count.text = hand && e.mine.kind != Item.Kind.Box ? "" : e.count.ToString();
                t.name.text = !hand ? e.food.Info().name : e.mine.kind == Item.Kind.Box ? e.mine.boxFood.Info().name : e.mine.Loose && e.mine.parts.Count == 1 ? e.mine.parts[0].food.Info().name : e.mine.Dish != null ? e.mine.ToString() : "plate";
                if (i == p.picker.index) b.focus.anchoredPosition = t.root.anchoredPosition;
            }

            float foot = takeTop + b.take.sizeDelta.y + 4;
            var now = all.Count > 0 ? all[Mathf.Clamp(p.picker.index, 0, all.Count - 1)] : null;
            b.what.rectTransform.anchoredPosition = new Vector2(18, -foot);
            b.what.text = now == null ? "" : Rules.Cap(now.mine != null ? now.mine + Keeps(now.mine, place) : now.food.Info().name + Left(now.food, place));
            b.button.anchoredPosition = new Vector2(8, -foot - 24);
            b.button.gameObject.SetActive(now != null);
            b.close.rectTransform.anchoredPosition = new Vector2(238, -foot - 24);
            if (now != null)
            {
                b.paint.color = now.use == null ? Quiet : now.mine != null ? Green : Kit.Hex("#c4700f");
                b.action.text = now.use == null ? now.text : $"{p.controls.Button}:  {now.text}";
            }
            b.close.text = p.controls.BackButton + ":  close";
            b.root.sizeDelta = new Vector2(BagWide, foot + 68);

            if (marks.Count == 1)
            {
                // At the right edge. The camera moves over to keep the storeroom beside it.
                b.root.pivot = new Vector2(1, .5f);
                b.root.localScale = Vector3.one * BagScale;
                b.root.anchoredPosition = new Vector2(canvas.rect.width - BagGap, canvas.rect.height * .5f);
            }
            else
            {
                // Each player has their own place along the bottom
                b.root.pivot = new Vector2(.5f, 0);
                b.root.localScale = Vector3.one * Mathf.Min(.9f, canvas.rect.width / marks.Count / (BagWide + 10));
                b.root.anchoredPosition = new Vector2(canvas.rect.width * (marks.IndexOf(m) + .5f) / marks.Count, 50);
            }
            b.root.SetAsLastSibling();
        }

        Tile MakeTile(RectTransform parent)
        {
            var t = new Tile { root = At("Tile", parent, 0, 0, TileWide, TileHigh) };
            t.back = Paint(At("Back", t.root, 3, 3, TileWide - 6, TileHigh - 6), Paper);
            t.icon = At("Picture", t.root, 10, 4, 44, 44).gameObject.AddComponent<RawImage>();
            t.icon.raycastTarget = false;
            t.count = Write(At("Count", t.root, 40, 8, 30, 24), "", 19, Ink, TextAnchor.MiddleRight, true);
            t.name = Write(At("Name", t.root, 2, 47, TileWide - 4, 18), "", 12, Ink, TextAnchor.MiddleCenter);
            return t;
        }

        static string Days(int n) => n + (n == 1 ? " day" : " days");

        static string Keeps(Item i, Place place)
        {
            if (i.kind != Item.Kind.Box && !i.Storable) return "";
            var food = i.kind == Item.Kind.Box ? i.boxFood : i.parts[0].food;
            if (food.Info().Cafe != (place == Slovercooked.Place.Cupboard)) return "";
            return $", keeps {Days(Mathf.RoundToInt(food.Info().Days(place)))} here";
        }

        /// <summary>How long the oldest of a stored food is still good.</summary>
        string Left(Food f, Place place)
        {
            int days = Mathf.CeilToInt((.99f - game.Save.stock.Where(q => q.food == f && q.place == place).Max(q => q.age)) * f.Info().Days(place));
            return days <= 1 ? ", use today" : $", good for {Days(days)}";
        }

        static void PlaceRing(LineRenderer ring, Fixture f)
        {
            bool counter = f.kind == Fix.Board || f.kind == Fix.Spot || f.kind == Fix.Rack || f.kind == Fix.Sink;
            var at = new Vector3(f.Point.x, counter ? 1.08f : f.kind == Fix.Stall ? 1.05f : .07f, f.Point.y);
            if (f.kind == Fix.Cooker || f.kind == Fix.Storage || f.kind == Fix.Shop) at = new Vector3(f.stand.x, .07f, f.stand.y);
            ring.transform.position = at;
            ring.transform.localScale = Vector3.one * f.ring;
        }

        /* ---------- Pictures made in code ---------- */

        /// <summary>Photographs a 3D model so orders show the real thing.</summary>
        RenderTexture Icon(string model)
        {
            if (icons.TryGetValue(model, out var done) && done) return done;
            var spot = new Vector3(0, -200, 0);
            var thing = Kit.Model(model, null, spot.x, spot.y, spot.z);
            var cam = new GameObject("Icon camera").AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = model.EndsWith("Raw") ? .23f : .43f;
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 10;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.transform.position = spot + new Vector3(0, 3, -3);
            cam.transform.LookAt(spot + Vector3.up * (model.EndsWith("Raw") ? .08f : .15f));
            bool person = model.StartsWith("Characters/");
            if (person || BeltTools.Any(t => model.StartsWith(t.ToString())))
            {
                // Tools lie across the picture and people face it, both just big enough to fill it
                if (!person) thing.rotation = Quaternion.Euler(0, -65, 0) * thing.rotation;
                var all = thing.GetComponentsInChildren<Renderer>();
                var b = all[0].bounds;
                foreach (var r in all) b.Encapsulate(r.bounds);
                cam.orthographicSize = Mathf.Max(b.extents.x, b.extents.y, person ? 0 : b.extents.z) * 1.1f;
                cam.transform.position = b.center + (person ? new Vector3(0, .5f, -4) : new Vector3(0, 3, -3));
                cam.transform.LookAt(b.center);
            }
            var rt = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            DestroyImmediate(cam.gameObject);
            DestroyImmediate(thing.gameObject);
            return icons[model] = rt;
        }

        static Texture2D Draw(int size, Func<Vector2, bool> inside)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int i = 0; i < 16; i++)
                        if (inside(new Vector2((x + (i % 4 + .5f) / 4) / size * 2 - 1, (y + (i / 4 + .5f) / 4) / size * 2 - 1))) hits++;
                    tex.SetPixel(x, y, new Color(1, 1, 1, hits / 16f));
                }
            tex.Apply();
            return tex;
        }

        public static Texture2D CircleTexture() => Draw(64, p => p.magnitude <= 1);

        /// <summary>A puff that fades towards its edge, for steam and smoke.</summary>
        public static Texture2D PuffTexture()
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = new Vector2((x + .5f) / 32 - 1, (y + .5f) / 32 - 1).magnitude, a = Mathf.Clamp01(1 - d);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a * (3 - 2 * a)));
                }
            tex.Apply();
            return tex;
        }

        static Sprite StarSprite()
        {
            var tex = Draw(64, p =>
            {
                // Distance to the edge of a five-pointed star in this direction
                float a = Mathf.Repeat(Mathf.Atan2(p.x, p.y), Mathf.PI * 2 / 5);
                a = Mathf.Min(a, Mathf.PI * 2 / 5 - a);
                const float Tip = .95f, Dip = .42f;
                float half = Mathf.PI / 5;
                float edge = Tip * Dip * Mathf.Sin(half) / (Tip * Mathf.Sin(a) + Dip * Mathf.Sin(half - a));
                return p.magnitude <= edge;
            });
            return Sprite.Create(tex, new Rect(0, 0, 64, 64), Vector2.one / 2);
        }
    }
}
