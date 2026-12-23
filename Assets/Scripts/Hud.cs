using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Slovercooked
{
    /// <summary>Everything drawn over the 3D view, built in code.</summary>
    public class Hud : MonoBehaviour
    {
        const float PanelWidth = 420;
        static readonly Color Ink = Kit.Hex("#3b2417"), Paper = Kit.Hex("#fff6e4"), Red = Kit.Hex("#d8432e"),
            Green = Kit.Hex("#3f8f5b"), Amber = Kit.Hex("#e9a21f"), Faint = new Color(0, 0, 0, .14f);

        /// <summary>A small card that follows a customer or a station.</summary>
        public class Tag
        {
            public RectTransform root;
            public Image card, bar;
            public GameObject track;
            public RawImage icon;
            public Text text;
            public void Remove() => Destroy(root.gameObject);
        }

        class FloatingText { public Text text; public Vector3 at; public float age; }
        class Row { public Up up; public Text title, desc, price; public Button button; }

        Game game;
        RectTransform canvas, tags, panel, prompt, help;
        Sprite round, star;
        Font font;
        Text money, day, title, body, openText, promptText, resetText, banner;
        Image dayBar;
        Image[] stars;
        readonly List<Row> rows = new List<Row>();
        readonly List<FloatingText> floats = new List<FloatingText>();
        readonly Dictionary<Station, Tag> stationTags = new Dictionary<Station, Tag>();
        readonly RenderTexture[] icons = new RenderTexture[3];
        float bannerUntil, resetUntil;

        /// <summary>How much of the screen width the shop covers.</summary>
        public float PanelShare => PanelWidth / Mathf.Max(PanelWidth * 1.5f, canvas.rect.width);

        public void Build(Game g)
        {
            game = g;
            font = Font.CreateDynamicFontFromOSFont(new[] { "Trebuchet MS", "Segoe UI", "Arial" }, 16);
            var circle = CircleTexture();
            round = Sprite.Create(circle, new Rect(0, 0, 64, 64), Vector2.one / 2, 200, 0, SpriteMeshType.FullRect, Vector4.one * 31);
            star = StarSprite();

            var c = gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800);
            scaler.matchWidthOrHeight = 1; // the shop always fits in height
            gameObject.AddComponent<GraphicRaycaster>();
            canvas = (RectTransform)transform;
            if (!EventSystem.current) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            for (int i = 0; i < 3; i++) icons[i] = DrawIcon((Dish)i);
            tags = Area("Tags", canvas, 0, 0, 1, 1);
            foreach (var s in game.restaurant.stations) stationTags[s] = NewTag(false);
            BuildTopBar();
            BuildPrompt();
            BuildPanel();
            Canvas.ForceUpdateCanvases();
        }

        void OnDestroy() { foreach (var i in icons) if (i) i.Release(); }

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
            var set = b.colors;
            set.normalColor = set.selectedColor = color;
            set.highlightedColor = Color.Lerp(color, Color.black, .15f);
            set.pressedColor = Color.Lerp(color, Color.black, .3f);
            set.disabledColor = Kit.Hex("#e9dcc2");
            b.colors = set;
            b.navigation = new Navigation { mode = Navigation.Mode.None }; // Space is for cooking, not for buttons
            b.onClick.AddListener(() => { EventSystem.current.SetSelectedGameObject(null); click(); });
            return b;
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
            var bar = At("Top bar", canvas, 14, 14, 410, 56);
            Paint(bar, Paper);
            money = Write(At("Money", bar, 20, 0, 105, 56), "", 27, Green, TextAnchor.MiddleLeft, true);
            day = Write(At("Day", bar, 125, 6, 130, 24), "", 15, Ink, TextAnchor.MiddleLeft, true);
            dayBar = MakeBar(At("Day bar", bar, 125, 33, 125, 8)).fill;
            stars = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                Paint(At("Star back", bar, 272 + i * 24, 16, 24, 24), Faint, false).sprite = star;
                stars[i] = Paint(At("Star", bar, 272 + i * 24, 16, 24, 24), Amber, false);
                stars[i].sprite = star;
                stars[i].type = Image.Type.Filled;
                stars[i].fillMethod = Image.FillMethod.Horizontal;
            }
        }

        void BuildPrompt()
        {
            help = Area("Help", canvas, 0, 0, 0, 0);
            help.pivot = Vector2.zero;
            help.anchoredPosition = new Vector2(14, 14);
            help.sizeDelta = new Vector2(440, 30);
            Paint(help, new Color(Paper.r, Paper.g, Paper.b, .85f));
            Write(Area("Text", help, 0, 0, 1, 1), "Move: WASD or arrows. Use: Space or E. Pause: P. Sound: M", 14, Ink, TextAnchor.MiddleCenter);

            prompt = Area("Prompt", canvas, .5f, 0, .5f, 0);
            prompt.pivot = new Vector2(.5f, 0);
            prompt.anchoredPosition = new Vector2(0, 56);
            prompt.sizeDelta = new Vector2(330, 46);
            Paint(prompt, Ink);
            promptText = Write(Area("Text", prompt, 0, 0, 1, 1), "", 19, Paper, TextAnchor.MiddleCenter, true);

            var b = Area("Banner", canvas, 0, .7f, 1, .9f);
            banner = Write(b, "", 44, Color.white, TextAnchor.MiddleCenter, true);
            var edge = b.gameObject.AddComponent<Outline>();
            edge.effectColor = Ink;
            edge.effectDistance = new Vector2(2, -2);
        }

        void BuildPanel()
        {
            panel = Area("Shop", canvas, 1, 0, 1, 1);
            panel.pivot = new Vector2(1, .5f);
            panel.sizeDelta = new Vector2(PanelWidth, 0);
            Paint(panel, Paper, false).raycastTarget = true;
            title = Write(At("Title", panel, 22, 16, 376, 36), "", 27, Ink, TextAnchor.MiddleLeft, true);
            body = Write(At("Text", panel, 22, 56, 376, 130), "", 15, Ink, TextAnchor.UpperLeft);
            for (int i = 0; i < Rules.Upgrades.Length; i++)
            {
                var up = (Up)i;
                var r = At(Rules.Upgrades[i].name, panel, 22, 194 + i * 48, 376, 48);
                Paint(At("Line", r, 0, 0, 376, 1), Kit.Hex("#e3cba4"), false);
                var row = new Row { up = up };
                row.title = Write(At("Name", r, 0, 5, 290, 20), "", 16, Ink);
                row.desc = Write(At("What it does", r, 0, 25, 290, 18), "", 13, Ink);
                var button = At("Buy", r, 296, 7, 80, 35);
                row.button = MakeButton(button, Green, () => { game.Buy(up); RefreshShop(); });
                row.price = Write(Area("Price", button, 0, 0, 1, 1), "", 15, Color.white, TextAnchor.MiddleCenter, true);
                rows.Add(row);
            }
            var open = At("Open", panel, 22, 736, 270, 48);
            MakeButton(open, Red, () => game.OpenDay());
            openText = Write(Area("Text", open, 0, 0, 1, 1), "", 18, Color.white, TextAnchor.MiddleCenter, true);
            var reset = At("Start over", panel, 304, 736, 94, 48);
            MakeButton(reset, Paper, StartOver);
            resetText = Write(Area("Text", reset, 0, 0, 1, 1), "", 14, Ink, TextAnchor.MiddleCenter);
        }

        void StartOver()
        {
            if (Time.unscaledTime < resetUntil) game.StartOver();
            else resetUntil = Time.unscaledTime + 3; // press twice to erase the save
        }

        /* ---------- Shop ---------- */

        public void ShowShop(string heading, string text)
        {
            title.text = heading;
            body.text = text;
            openText.text = "Open for day " + game.Save.day;
            panel.gameObject.SetActive(true);
            help.gameObject.SetActive(false);
            RefreshShop();
        }

        public void HideShop()
        {
            panel.gameObject.SetActive(false);
            help.gameObject.SetActive(true);
        }

        void RefreshShop()
        {
            foreach (var r in rows)
            {
                var u = Rules.Upgrades[(int)r.up];
                int bought = game.Save.Bought(r.up), cost = game.Save.NextCost(r.up);
                bool later = bought > 0 && u.laterName != null;
                r.title.text = $"<b>{(later ? u.laterName : u.name)}</b>  <size=12>{bought} of {u.costs.Length}</size>";
                r.desc.text = later ? u.laterDesc : u.desc;
                r.price.text = cost > 0 ? "$" + cost : "Owned";
                r.button.interactable = cost > 0 && game.Save.money >= cost;
                r.price.color = r.button.interactable ? Color.white : Kit.Hex("#7a6047");
            }
        }

        /* ---------- Things that follow the 3D view ---------- */

        public Tag NewTag(bool withIcon)
        {
            var t = new Tag { root = Area("Tag", tags, 0, 0, 0, 0) };
            t.root.pivot = new Vector2(.5f, 0);
            t.root.sizeDelta = withIcon ? new Vector2(58, 62) : new Vector2(76, 38);
            t.card = Paint(t.root, Paper);
            if (withIcon)
            {
                t.icon = At("Dish", t.root, 6, 2, 46, 46).gameObject.AddComponent<RawImage>();
                t.icon.raycastTarget = false;
                (t.track, t.bar) = MakeBar(At("Bar", t.root, 8, 49, 42, 6));
            }
            else
            {
                t.text = Write(At("Text", t.root, 0, 4, 76, 18), "", 13, Ink, TextAnchor.MiddleCenter, true);
                (t.track, t.bar) = MakeBar(At("Bar", t.root, 10, 25, 56, 6));
            }
            t.root.gameObject.SetActive(false);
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

        public void Refresh(PlayerAction action)
        {
            var save = game.Save;
            money.text = "$" + save.money;
            day.text = !game.Open ? "Before day " + save.day : game.TimeLeft > 0 ? "Day " + save.day : "Last orders";
            SetBar(dayBar, game.Open ? game.TimeLeft / game.dayLength : 1);
            for (int i = 0; i < 5; i++) stars[i].fillAmount = save.stars - i;
            resetText.text = Time.unscaledTime < resetUntil ? "Erase save?" : "Start over";

            prompt.gameObject.SetActive(action != null);
            if (action != null) promptText.text = "Space:  " + action.text;

            foreach (var (s, tag) in stationTags)
            {
                bool show = game.Open && s.state != StationState.Idle;
                tag.root.gameObject.SetActive(show);
                if (!show) continue;
                bool cooking = s.state == StationState.Cooking, burnt = s.state == StationState.Burnt;
                tag.text.text = s.state.ToString();
                tag.text.color = cooking ? Ink : Color.white;
                tag.card.color = cooking ? Paper : burnt ? Ink : Green;
                tag.track.SetActive(!burnt);
                tag.bar.color = cooking ? Amber : Kit.Hex("#ffd76a");
                SetBar(tag.bar, cooking ? s.time / game.CookTime(s) : 1 - s.time / game.burnTime);
                Place(tag.root, new Vector3(s.X, 2.4f, s.transform.position.z));
            }
            foreach (var c in game.customers)
            {
                bool show = c.mood == Mood.Waiting;
                c.tag.root.gameObject.SetActive(show);
                if (!show) continue;
                float left = c.patience / game.MaxPatience;
                c.tag.icon.texture = icons[(int)c.order];
                c.tag.bar.color = left > .5f ? Green : left > .25f ? Amber : Red;
                SetBar(c.tag.bar, left);
                Place(c.tag.root, c.body.transform.position + Vector3.up * 2.1f);
            }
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

            if (game.Paused) banner.text = "Paused";
            banner.enabled = game.Paused || Time.unscaledTime < bannerUntil;
            banner.rectTransform.offsetMax = new Vector2(game.Open ? 0 : -PanelWidth, 0); // keep clear of the shop
        }

        /* ---------- Pictures made in code ---------- */

        /// <summary>Photographs the 3D dish so orders show the real thing.</summary>
        static RenderTexture DrawIcon(Dish d)
        {
            var spot = new Vector3(0, -200, 0);
            var model = Kit.DishModel(d, null, spot.x, spot.y, spot.z);
            var cam = new GameObject("Icon camera").AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = .43f;
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 10;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.transform.position = spot + new Vector3(0, 3, -3);
            cam.transform.LookAt(spot + Vector3.up * .15f);
            var rt = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            DestroyImmediate(cam.gameObject);
            DestroyImmediate(model);
            return rt;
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
