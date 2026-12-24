using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace PetiteVapeur
{
    /// Toute l'interface (UI Toolkit), construite par le code.
    /// Plaques d'émail cobalt sur le mur clair, cartes de porcelaine pour les menus, filets de laiton.
    /// Souris, clavier et manette partagent la même sélection, toujours visible.
    public class Ui : MonoBehaviour
    {
        Game game; VisualElement root, title, map, hud, card, banner, hint, veil; FontAsset serif; VisualElement sugars, flakeBox, lives;
        float veilA, bannerT, hintA, repeatT, lastAct = -1; int navDir; Action veilDo; bool options, pad; string hintKey = ""; int hudSugars, hudFlakes, hudLives; float used;
        public PanelSettings Panel { get; private set; }
        /// Vrai pendant un fondu ou juste après une action de menu : le jeu ignore alors les touches.
        public bool Busy => veilDo != null || Time.unscaledTime - lastAct < .15f;

        /// Un élément que l'on peut choisir.
        class Item { public VisualElement e; public Action press; public Action<int> side; public Action<bool> look; }
        readonly List<Item> items = new(); int sel; Action back;
        public int Selected => sel; public int Count => items.Count; public bool OptionsOpen => options;

        public void Init(Game g)
        {
            game = g; Panel = Instantiate(Resources.Load<PanelSettings>("PVPanel")); Scale(); Prefs.Render(); var doc = gameObject.AddComponent<UIDocument>(); doc.panelSettings = Panel; root = doc.rootVisualElement;
            Fill(root); root.pickingMode = PickingMode.Ignore; root.style.color = Palette.Ivory; root.style.fontSize = 19;
            serif = FontAsset.CreateFontAsset("Arial Rounded MT Bold", "Regular", 90) ?? FontAsset.CreateFontAsset("Palatino Linotype", "Regular", 90); if (serif) root.style.unityFontDefinition = FontDefinition.FromSDFFont(serif); // police du système ; sinon celle d'Unity
            title = Layer(); map = Layer(); marks = Layer(); marks.generateVisualContent += Marks; hud = Layer(); banner = Layer(); hint = Layer(); card = Layer(); veil = Layer(); veil.generateVisualContent += Iris;
            hand = Box(); Fill(hand); hand.generateVisualContent += Hand; root.Add(hand);
            hint.style.alignItems = banner.style.alignItems = Align.Center; hint.style.justifyContent = Justify.FlexEnd; hint.style.paddingBottom = 30; banner.style.justifyContent = Justify.FlexEnd; banner.style.paddingBottom = 34; hint.style.paddingRight = banner.style.paddingRight = 340; Show(banner, false); Show(hint, false);
        }
        void Scale() => Panel.referenceResolution = new Vector2Int(Mathf.RoundToInt(1280 / Prefs.TextScale), Mathf.RoundToInt(720 / Prefs.TextScale));

        // ---------- briques ----------
        static void Fill(VisualElement e) { e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; }
        VisualElement Layer() { var e = Box(); Fill(e); root.Add(e); return e; }
        static VisualElement Box(bool row = false) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } return e; }
        static void Round(VisualElement e, float r) => e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        static void Border(VisualElement e, float w, Color c) { e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = w; e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = c; }
        static void Pad(VisualElement e, float x, float y) { e.style.paddingLeft = e.style.paddingRight = x; e.style.paddingTop = e.style.paddingBottom = y; }
        static void Ease(VisualElement e, float s, params string[] what) { var n = new List<StylePropertyName>(); foreach (var w in what) n.Add(w); e.style.transitionProperty = n; e.style.transitionDuration = new List<TimeValue> { new(s, TimeUnit.Second) }; e.style.transitionTimingFunction = new List<EasingFunction> { new(EasingMode.EaseOutCubic) }; }
        /// Entrée en douceur : l'élément monte de quelques pixels et apparaît.
        static void Enter(VisualElement e, int delay = 0, float rise = 14) { e.style.opacity = 0; e.style.translate = new Translate(0, rise); e.schedule.Execute(() => { Ease(e, .32f, "opacity", "translate"); e.style.opacity = 1; e.style.translate = new Translate(0, 0); }).StartingIn(20 + delay); }
        static readonly Color Milk = new(.985f, .96f, .9f, .97f);
        static T Plate<T>(T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; e.style.color = Palette.Cobalt; Relief.Clay(e, Milk, 22); Pad(e, 20, 9); return e; }
        static Label Text(string t, float size = 19, Color? c = null)
        {
            var l = new Label(t) { pickingMode = PickingMode.Ignore }; l.style.fontSize = size; l.style.whiteSpace = WhiteSpace.Normal; l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0; l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0; if (c.HasValue) l.style.color = c.Value; return l;
        }
        static VisualElement Gap(float w, float h = 0) { var e = Box(); e.style.width = w; e.style.height = h; e.style.flexShrink = 0; return e; }
        static VisualElement Grow() { var e = Box(); e.style.flexGrow = 1; return e; }
        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        enum Look { Main, Dark, Light }
        VisualElement Button(string t, Action press, Look look, bool grow = false)
        {
            var b = Pill(null, t, grow ? 340 : Mathf.Max(150, Logo.Trace(t.ToUpperInvariant(), 21, null) + 64), 56, 27, press, null); if (look == Look.Main) Relief.Dye(b, Palette.Hex("FFD978")); return b;
        }
        void Add(VisualElement e, Action press, Action<int> side, Action<bool> look)
        {
            var it = new Item { e = e, press = press, side = side, look = look }; items.Add(it); e.pickingMode = PickingMode.Position;
            e.userData = new Hot { over = on => { if (on) Pick(items.IndexOf(it), true); }, click = () => { if (items.Contains(it)) { Pick(items.IndexOf(it), false); Press(); } } };
        }
        /// Zone sensible à la souris : survol, clic, glisser (position dans l'élément).
        class Hot { public Action<bool> over; public Action click; public Action<Vector2> drag; public Action drop; }
        VisualElement under, held; Vector2 lastMouse;
        // ---------- pointeur ----------
        VisualElement hand; Vector2 tip; float press, idle = 99; readonly List<(Vector2 at, float t)> taps = new(); static readonly Vector2 Tip = new(.28f, .055f);
        /// Essais : fige l’effet du clic à cet instant pour la photo.
        public float Freeze = -1; public bool HandShown => idle < 6 && !pad;
        /// Le pointeur du jeu : une flèche émaillée en volume. Chaque clic l'écrase un instant et fait jaillir des éclats d'or (pas de cercle : choix de Samuel).
        void Hand(MeshGenerationContext x)
        {
            if (Freeze >= 0) { taps.Clear(); taps.Add((tip, Freeze)); } var gold = Resources.Load<Texture2D>("Icones/eclat"); foreach (var (at, t) in taps)
            {
                float u = t / .5f, e = 1 - (1 - u) * (1 - u);
                if (gold) for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + .4f, s = 19 * (1 - u * u); var q = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (12 + e * 48) + Vector2.up * u * u * 16; Loading.Quad(x, gold, new Rect(q.x - s / 2, q.y - s / 2, s, s), new Rect(0, 0, 1, 1), Color.white); }
            }
            var pic = Relief.Get("curseur"); if (!pic || !HandShown) return; float z = 62 * (1 - press * .2f); var o = tip - Tip * z; Loading.Quad(x, pic, new Rect(o.x + 4, o.y + 6, z, z), new Rect(0, 0, 1, 1), new Color(0, 0, 0, .28f)); Loading.Quad(x, pic, new Rect(o.x, o.y, z, z), new Rect(0, 0, 1, 1), Color.white);
        }
        void OnDisable() => UnityEngine.Cursor.visible = true;
        void Pointer()
        {
            var ms = Mouse.current; if (ms == null || root.panel == null) return; var at = ms.position.ReadValue(); var all = root.panel.visualTree.worldBound; var p = new Vector2(at.x / Screen.width * all.width, (1 - at.y / Screen.height) * all.height);
            bool moved = (at - lastMouse).sqrMagnitude > .2f, down = ms.leftButton.wasPressedThisFrame, up = ms.leftButton.wasReleasedThisFrame; lastMouse = at;
            float now = Mathf.Min(.05f, Time.unscaledDeltaTime); tip = p; idle = moved || down || ms.leftButton.isPressed ? 0 : idle + now; press = Mathf.MoveTowards(press, ms.leftButton.isPressed ? 1 : 0, now * 9); for (int i = taps.Count - 1; i >= 0; i--) { taps[i] = (taps[i].at, taps[i].t + now); if (taps[i].t > .5f) taps.RemoveAt(i); } if (down) { taps.Add((p, 0)); game.Sfx.Tap(); } UnityEngine.Cursor.visible = !Relief.Get("curseur"); hand.MarkDirtyRepaint(); if (veilDo != null) return;
            if (held != null && held.userData is Hot h && h.drag != null) { if (ms.leftButton.isPressed) h.drag(held.WorldToLocal(p)); else { h.drop?.Invoke(); held = null; } return; }
            var e = root.panel.Pick(p); while (e != null && e.userData is not Hot) e = e.parent;
            if (e == null && game.Mode == Mode.Map && !options && sheet && game.Map.Book.Hit(Camera.main.ScreenPointToRay(at), out var on)) { e = sheet.rootVisualElement.panel.Pick(on); while (e != null && e.userData is not Hot) e = e.parent; } // la souris touche le papier du livre
            if (e != under && (moved || down)) { (under?.userData as Hot)?.over?.Invoke(false); under = e; (e?.userData as Hot)?.over?.Invoke(true); }
            if (down) { held = e; if (e?.userData is Hot d && d.drag != null) d.drag(e.WorldToLocal(p)); } if (up) { var was = held; held = null; if (was != null && was == e && !Busy) ((Hot)e.userData).click?.Invoke(); }
        }
        void Pick(int i, bool sound) { if (i < 0 || i >= items.Count) return; if (i != sel && sound) game.Sfx.Tick(); sel = i; for (int k = 0; k < items.Count; k++) items[k].look?.Invoke(k == sel); }
        /// Valide l'élément choisi.
        public void Press() { if (veilDo != null || sel >= items.Count) return; lastAct = Time.unscaledTime; game.Sfx.Click(); items[sel].press?.Invoke(); }
        /// Déplace la sélection : dx (gauche, droite), dy (haut, bas).
        public void Move(int dx, int dy)
        {
            if (veilDo != null) return; if (game.Mode == Mode.Map && !options && dx != 0) { Sail(dx); return; } if (items.Count == 0) return;
            if (dx != 0 && items[sel].side != null) { items[sel].side(dx); return; } int d = dx + dy; if (d != 0) Pick((sel + d + items.Count) % items.Count, true);
        }
        public void Back() { if (back == null || veilDo != null) return; lastAct = Time.unscaledTime; game.Sfx.Tick(); back(); }
        void Reset(Action b) { items.Clear(); sel = 0; back = b; }

        // ---------- touches affichées ----------
        static string Name(UnityEngine.InputSystem.Controls.KeyControl k, string fallback) { var n = Prefs.Web ? "" : k.displayName; /* un navigateur ne dit pas quel clavier est branché : on affiche l'AZERTY */ return string.IsNullOrEmpty(n) || n.Length > 2 ? fallback : n.ToUpper(); }
        string Keys(string act) => Keys(act, pad);
        static string Keys(string act, bool pad)
        {
            var kb = Keyboard.current; bool ps = Gamepad.current is DualShockGamepad;
            if (pad) return act switch { "walk" => "Stick gauche", "turn" => "Stick droit", "jump" or "ok" => ps ? "Croix" : "A", "blow" => ps ? "Rond" : "B", "jet" => ps ? "Carré" : "X", "back" => ps ? "Rond" : "B", "zoom" => ps ? "Triangle" : "Y", "center" => "Clic stick droit", "sail" => "Stick gauche", _ => ps ? "Options" : "Menu" };
            return act switch { "walk" => kb == null ? "ZQSD" : Name(kb.wKey, "Z") + Name(kb.aKey, "Q") + Name(kb.sKey, "S") + Name(kb.dKey, "D"), "turn" => "Glisser la souris", "jump" => "Espace", "blow" => kb == null ? "V" : Name(kb.vKey, "V"), "jet" => kb == null ? "X" : Name(kb.xKey, "X"), "ok" => "Entrée", "back" => "Échap", "zoom" => "Molette", "center" => kb == null ? "F" : Name(kb.fKey, "F"), "sail" => "←  →", _ => "Échap" };
        }
        VisualElement Cap(string act) => Key(Keys(act));
        static VisualElement Key(string name) { var k = Box(); var t = Text(name, 20, Color.white); k.Add(Logo.Has(t.text) ? Fun(t) : t); Relief.Clay(k, Palette.Hex("6B452D"), 13); Pad(k, 12, 4); k.style.marginRight = 12; k.style.flexShrink = 0; return k; }
        VisualElement Help(params string[] pairs) { var r = Plate(Box(true)); Pad(r, 14, 7); for (int i = 0; i < pairs.Length; i += 2) { if (i > 0) r.Add(Gap(22)); r.Add(Cap(pairs[i])); r.Add(Fun(Text(pairs[i + 1], 23, Palette.Hex("8E2418")), 780)); } return r; }

        // ---------- écrans ----------
        public void Refresh()
        {
            options = keys = false; Draw();
        }
        void Draw()
        {
            if (trophy) Destroy(trophy.gameObject); trophy = null; var m = game.Mode; Show(title, m == Mode.Title && !options); Show(map, m == Mode.Map && !options); Show(hud, m == Mode.Playing); bool c = options || m is Mode.Paused or Mode.Ended or Mode.Finale; Show(card, c); if (m != Mode.Playing) { Show(banner, false); bannerT = 0; Hint(null, null); }
            Reset(null); if (options) { if (keys) KeyPage(); else Options(); } else if (m == Mode.Title) Title(); else if (m == Mode.Map) MapScreen(); else if (m == Mode.Playing) Hud(); else if (m == Mode.Paused) PauseCard(); else if (m == Mode.Finale) Finale(); else EndCard(); Pick(sel, false);
        }

        // Hors de la hiérarchie de l'interface : Unity impose sinon le même panneau aux deux.
        UIDocument cover; PanelSettings coverPanel; RenderTexture coverRt;
        void OnDestroy() { if (sheet) Destroy(sheet.gameObject); if (sheetPanel) Destroy(sheetPanel); if (sheetRt) { sheetRt.Release(); Destroy(sheetRt); } if (cover) Destroy(cover.gameObject); if (coverPanel) Destroy(coverPanel); if (coverRt) { coverRt.Release(); Destroy(coverRt); } }


        /// Couverture du livre : le nom du jeu, le numéro de la recette choisie et ses sucres trouvés.
        public Texture Cover()
        {
            var rt = new RenderTexture(1024, 1332, 24) { name = "Couverture", useMipMap = true, autoGenerateMips = true, anisoLevel = 8 }; var p = Instantiate(Resources.Load<PanelSettings>("PVPanel")); p.scaleMode = PanelScaleMode.ConstantPixelSize; p.scale = 1; p.targetTexture = rt; p.clearColor = true; p.colorClearValue = Covers[0];
            cover = new GameObject("Titre du livre").AddComponent<UIDocument>(); cover.panelSettings = p; coverPanel = p; coverRt = rt; Bind(0); return rt;
        }
        static readonly Color[] Covers = { Palette.Hex("EDB52E"), Palette.Hex("3F7D45"), Palette.Hex("F2A0B5"), Palette.Hex("1F2C5C") }, Inks = { Palette.Hex("8A2014"), Palette.Hex("FFF1C9"), Palette.Hex("8A1F42"), Palette.Hex("FFC466") };
        /// Refait la couverture pour la recette i, et teint le livre de la même couleur.
        void Bind(int i) { Relief.Printing = true; try { Dress(i); } finally { Relief.Printing = false; } }
        void Dress(int i)
        {
            var r = cover.rootVisualElement; r.Clear(); Fill(r); r.style.backgroundColor = Covers[i]; r.style.color = Inks[i]; Pad(r, 118, 112); r.style.alignItems = Align.FlexStart; if (serif) r.style.unityFontDefinition = FontDefinition.FromSDFFont(serif); game.Map?.Book.Dye(Covers[i]);
            r.Add(Fun(Text("Little", 150), 790)); var big = Fun(Text("Steam", 330), 788); r.Add(big); r.Add(Fun(Text("Carnet d'ombres", 130), 788)); r.Add(Grow()); var row = Box(true); row.style.alignSelf = Align.Stretch; row.style.alignItems = Align.FlexEnd; r.Add(row);
            for (int k = 0; k < 3; k++) row.Add(Slot(128, k < Prefs.Sugars(i))); row.Add(Grow()); var num = Fun(Text((i + 1).ToString(), 500)); num.style.marginBottom = 0; row.Add(num);
        }

        static Texture2D scrim; int bound = -1;
        /// Pastille du menu : lettres taillées, et quatre coins de couleur autour de celle qui est choisie.
        VisualElement Pill(VisualElement to, string t, float w, float h, float size, Action press, Action chosen)
        {
            var b = new VisualElement { name = t }; b.style.width = w; b.style.height = h; b.style.flexShrink = 0; b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center; Relief.Clay(b, new Color(1, .99f, .96f), h / 2); var l = Fun(Text(t, size, Palette.Hex("8E2418")), w - 50); b.Add(l); Ease(b, .16f, "scale");
            bool on = false; var ring = Box(); ring.style.position = Position.Absolute; ring.style.left = ring.style.right = ring.style.top = -9; ring.style.bottom = -13; b.Add(ring);
            ring.generateVisualContent += c =>
            {
                if (!on) return; var p = c.painter2D; float W = ring.layout.width, H = ring.layout.height, r = Mathf.Min(24, H * .25f), g = r * .66f; p.strokeColor = Palette.Hex("1E7FD0"); p.lineWidth = 8; p.lineCap = LineCap.Round;
                foreach (var (x, y, sx, sy) in new[] { (4f, 4f, 1f, 1f), (W - 4, 4f, -1f, 1f), (4f, H - 4, 1f, -1f), (W - 4, H - 4, -1f, -1f) }) { p.BeginPath(); p.MoveTo(new Vector2(x, y + sy * (r + g * .35f))); p.LineTo(new Vector2(x, y + sy * r)); p.QuadraticCurveTo(new Vector2(x, y), new Vector2(x + sx * r, y)); p.LineTo(new Vector2(x + sx * (r + g), y)); p.Stroke(); }
            };
            Add(b, press, null, o => { on = o; ring.MarkDirtyRepaint(); b.style.scale = new Scale(Vector2.one * (o ? 1.05f : 1)); if (o) chosen?.Invoke(); }); to?.Add(b); return b;
        }
        /// Écran titre : les recettes à gauche, le livre de la recette choisie à droite.
        void Title()
        {
            title.Clear(); if (!scrim) { scrim = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = Palette.Hex("F7F1E4"); for (int i = 0; i < 256; i++) { float k = Mathf.Clamp01(1.02f - i / 250f); scrim.SetPixel(i, 0, new Color(c.r, c.g, c.b, .97f * Mathf.Pow(k * k * (3 - 2 * k), .4f))); } scrim.Apply(); }
            var shade = Box(); shade.style.position = Position.Absolute; shade.style.left = shade.style.top = shade.style.bottom = 0; shade.style.width = Length.Percent(46); shade.style.backgroundImage = scrim; shade.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); title.Add(shade); title.style.color = Palette.Cobalt;
            int got = 0; for (int i = 0; i < Levels.All.Length; i++) got += Mathf.Max(0, Prefs.Sugars(i)); var top = Box(true); top.style.position = Position.Absolute; top.style.left = 34; top.style.top = 16; Tally(top, "anis", Prefs.Steam.ToString(), 92); top.Add(Gap(20)); Tally(top, "sucre", got.ToString(), 92); title.Add(top);
            var col = Box(); col.style.flexGrow = 1; col.style.justifyContent = Justify.Center; col.style.alignItems = Align.FlexStart; col.style.paddingLeft = 84; col.style.paddingTop = 96; title.Add(col); bound = -1;
            for (int i = 0; i < Levels.All.Length; i++) { int n = i; var b = Pill(col, "Recette " + (i + 1), 330, 82, 42, () => { game.Sfx.Page(); game.OpenMap(); }, () => { if (bound == n) return; bool first = bound < 0; bound = n; Bind(n); game.Map.Choose(n, !first); }); b.style.marginBottom = 20; Enter(b, 60 + i * 70); }
            var low = Box(true); low.style.marginTop = 14; col.Add(low); void Small(string t, Action a) { var b = Pill(low, t, 156, 56, 27, a, null); b.style.marginRight = 18; } Small("Options", OpenOptions); if (!Prefs.Web) Small("Quitter", Application.Quit); Enter(low, 380); var gold = Treasure(84); gold.style.position = Position.Absolute; gold.style.right = 40; gold.style.bottom = 20; title.Add(gold); Enter(gold, 440); sel = game.Map.Selected;
        }

        // ---------- le carnet de recettes ----------
        VisualElement left, right; static Texture2D fold;
        static readonly Color PageInk = Palette.Hex("3A2A1C"), PageSoft = Palette.Hex("6B5238"), PagePaper = Palette.Hex("F3E9D2");
        /// Couleur de chaque recette, celle de son repas : jaune du matin, vert du midi, rose du goûter, bleu nuit du dîner.
        static readonly string[] Tabs = { "EDB52E", "4F9155", "F2A0B5", "2F4380" };
        /// Compteur : une icône et son nombre.
        /// Compteur : l'image en couleur, et le nombre bien gras posé dessus.
        static void Tally(VisualElement to, string image, string n, float size = 78)
        {
            var b = Box(true); b.style.alignItems = Align.FlexEnd; var pic = Box(); pic.style.width = pic.style.height = size; pic.style.backgroundImage = Resources.Load<Texture2D>("Icones/" + image); pic.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); b.Add(pic);
            var l = Fun(Text(n, size * .56f, Color.white)); l.style.unityTextOutlineColor = Palette.Hex("3A241B"); l.style.unityTextOutlineWidth = size * .055f; l.style.marginLeft = -size * .25f; l.style.marginBottom = size * .02f; b.Add(l); to.Add(b);
        }
        /// En bas des menus : cloches dorées et éclats d'or trouvés dans toutes les recettes.
        static VisualElement Treasure(float size)
        {
            int b = 0, bs = 0, f = 0, fs = 0; for (int i = 0; i < Levels.All.Length; i++) { b += Prefs.Bells(i); bs += Gadget.Bells(i); f += Mathf.Min(Prefs.Flakes(i), Levels.All[i].flakes.Length); fs += Levels.All[i].flakes.Length; }
            var r = Box(true); r.name = "tresor"; r.pickingMode = PickingMode.Ignore; Tally(r, "cloche", b + "/" + bs, size); r.Add(Gap(26)); Tally(r, "eclat", f + "/" + fs, size); return r;
        }
        void MapScreen()
        {
            map.Clear(); map.style.justifyContent = Justify.SpaceBetween; map.style.alignItems = Align.Center; Pad(map, 26, 18); int got = 0; for (int i = 0; i < Levels.All.Length; i++) got += Mathf.Max(0, Prefs.Sugars(i));
            var top = Box(true); top.style.alignSelf = Align.Stretch; map.Add(top); top.style.alignItems = Align.FlexStart; var a = Box(true); Tally(a, "anis", Prefs.Steam.ToString(), 92); a.Add(Gap(20)); Tally(a, "sucre", got.ToString(), 92); top.Add(a); top.Add(Grow()); var free = Plate(Box()); free.Add(Fun(Text("Cuisine libre", 26, Palette.Hex("8E2418")))); top.Add(free);
            var row = Box(true); row.style.alignSelf = Align.Stretch; row.style.justifyContent = Justify.SpaceBetween; map.Add(row); row.Add(Arrow(-1)); row.Add(Arrow(1)); var gold = Treasure(70); gold.style.marginBottom = -5; map.Add(gold); Enter(gold, 700, 14);
            WriteBook(); items.Add(new Item { press = () => { int i = game.Map.Selected; Fade(() => game.Play(i)); } }); Arrows(); back = game.Menu; Enter(top, 0, -14); Enter(row, 700, 0);
        }
        void Arrows() { int i = game.Map.Selected; foreach (var n in new[] { ("gauche", -1), ("droite", 1) }) { var e = map.Q(n.Item1); if (e != null) e.style.opacity = i + n.Item2 >= 0 && i + n.Item2 < Levels.All.Length ? 1 : .35f; } }

        // ---------- pages imprimées du livre ----------
        UIDocument sheet; PanelSettings sheetPanel; RenderTexture sheetRt;
        /// Planche de toutes les pages, projetée sur les feuilles du livre en 3D.
        public Texture Sheet()
        {
            sheetRt = new RenderTexture(Book.SheetW * 2, Book.SheetH * 2, 24) { name = "Pages du carnet", useMipMap = true, autoGenerateMips = true, anisoLevel = 8 }; sheetPanel = Instantiate(Resources.Load<PanelSettings>("PVPanel")); sheetPanel.scaleMode = PanelScaleMode.ConstantPixelSize; sheetPanel.scale = 2; sheetPanel.targetTexture = sheetRt; sheetPanel.clearColor = true; sheetPanel.colorClearValue = PagePaper;
            sheet = new GameObject("Pages du carnet").AddComponent<UIDocument>(); sheet.panelSettings = sheetPanel; var r = sheet.rootVisualElement; Fill(r); r.style.fontSize = 19; if (serif) r.style.unityFontDefinition = FontDefinition.FromSDFFont(serif); WriteBook(); return sheetRt;
        }
        public Texture SheetTexture => sheetRt;
        void WriteBook() { Relief.Printing = true; try { Print(); } finally { Relief.Printing = false; } }
        void Print()
        {
            var r = sheet.rootVisualElement; r.Clear(); under = held = null; for (int i = 0; i < Levels.All.Length; i++)
            {
                int n = i; left = Page(true); right = Page(false); foreach (var p in new[] { left, right }) { p.style.position = Position.Absolute; p.style.left = i * Book.PageW; p.style.top = p == left ? 0 : Book.PageH; p.style.height = Book.PageH; p.style.overflow = Overflow.Hidden; r.Add(p); } Recipe(i);
                var t = Box(); t.style.position = Position.Absolute; t.style.left = i * Book.PageW; t.style.top = Book.PageH * 2; t.style.width = Book.PageW; t.style.height = Book.TabH; t.style.backgroundColor = Palette.Hex(Tabs[i]); t.pickingMode = PickingMode.Position; t.userData = new Hot { click = () => Sail(n - game.Map.Selected) }; t.style.justifyContent = Justify.Center; var l = Fun(Text((i + 1).ToString(), 44, i % 2 == 0 ? Palette.Ink : Color.white)); l.style.marginLeft = 30; t.Add(l); r.Add(t);
            }
        }
        static VisualElement Page(bool isLeft)
        {
            if (!fold) { fold = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int i = 0; i < 64; i++) fold.SetPixel(i, 0, new Color(.25f, .16f, .08f, .42f * Mathf.Pow(1 - i / 63f, 2.2f))); fold.Apply(); }
            var p = Box(); p.style.width = Book.PageW; p.style.backgroundColor = PagePaper; Pad(p, 38, 24); p.style.alignItems = Align.Center; p.style.color = PageInk; p.style.transformOrigin = new TransformOrigin(Length.Percent(isLeft ? 100 : 0), Length.Percent(50)); return p;
        }
        static void Gutter(VisualElement p, bool isLeft) { var s = Box(); s.style.position = Position.Absolute; s.style.top = s.style.bottom = 0; s.style.width = 60; if (isLeft) { s.style.right = 0; s.style.scale = new Scale(new Vector2(-1, 1)); } else s.style.left = 0; s.style.backgroundImage = fold; s.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); p.Add(s); }
        VisualElement Arrow(int d)
        {
            var b = Plate(Box()); Pad(b, 12, 20); b.style.marginLeft = b.style.marginRight = 14; b.Add(new Icon(d < 0 ? Glyph.Left : Glyph.Right, 28, Palette.Cobalt)); b.name = d < 0 ? "gauche" : "droite"; Ease(b, .16f, "scale", "background-color", "opacity"); b.pickingMode = PickingMode.Position;
            b.userData = new Hot { over = o => { b.style.scale = new Scale(Vector2.one * (o ? 1.08f : 1)); Relief.Dye(b, o ? Color.white : Milk); }, click = () => Sail(d) }; return b;
        }
        /// Tourne d pages : la feuille se replie sur la reliure, puis se rouvre de l'autre côté.
        void Sail(int d)
        {
            if (veilDo != null || game.Map.Book.Turning || d == 0) return; if (!game.Map.Go(d)) { game.Sfx.Note(165, 0, .12f, .2f, Wave.Triangle); return; } game.Sfx.Page(); if (game.Manual) game.Map.Book.Finish(); Arrows();
        }
        void Recipe(int i)
        {
            var L = Levels.All[i]; int s = Prefs.Sugars(i), plates = 0; var make = Make.Turn; foreach (var st in L.tables[0].stands) if (st.Swells) make = st.make; foreach (var t in L.tables) foreach (var st in t.stands) if (st.make == make) plates++;
            // page de gauche : la recette
            var head = Box(true); head.style.alignSelf = Align.Stretch; VisualElement Line() { var e = Box(); e.style.flexGrow = 1; e.style.height = 3; e.style.backgroundColor = new Color(.42f, .32f, .22f, .55f); return e; } head.Add(Line()); var num = Fun(Text((i + 1).ToString(), 54, Palette.Hex("8A3B22"))); num.style.marginLeft = num.style.marginRight = 18; head.Add(num); head.Add(Line()); head.style.paddingLeft = 46; left.Add(head); var name = Fun(Text(L.name, 42), 330); left.Add(name); left.Add(Gap(0, 16));
            var sg = Box(true); sg.style.marginBottom = 18; for (int k = 0; k < 3; k++) sg.Add(Slot(62, k < s)); left.Add(sg);
            var list = Box(); list.style.alignSelf = Align.Stretch; left.Add(list); void Row(string q, string what) { var r = Box(true); r.style.minHeight = 34; r.style.borderBottomWidth = 1; r.style.borderBottomColor = new Color(.42f, .32f, .22f, .3f); var n = Box(); n.style.width = 44; n.Add(Fun(Text(q, 27, Palette.Hex("8A3B22")))); r.Add(n); r.Add(Fun(Text(what, 21), 320)); list.Add(r); }
            Row(L.tables.Length.ToString(), "ombres à dresser au mur"); Row(plates.ToString(), make == Make.Bread ? "pains à gonfler" : make == Make.Sugar ? "sucres à faire fondre" : plates > 1 ? "plateaux à tourner" : "plateau à tourner"); var more = new List<string>(); foreach (var t in L.tables) { foreach (var st in t.stands) { string own = st.make switch { Make.Toast => "grille-pain", Make.Bowl => "bols", Make.Scale => "balance", Make.Tap => "robinet", Make.Syrup => "sirops", Make.Spin => "présentoir", Make.Wax => "cire", Make.Mirror => "miroir", _ => null }; if (own != null && !more.Contains(own)) more.Add(own); } if (t.timed >= 0 && !more.Contains("minuteur")) more.Add("minuteur"); string tie = make == Make.Turn ? "courroies" : "tuyaux"; if (t.link != null && !more.Contains(tie)) more.Add(tie); if (t.lamp != null && !more.Contains("bougie")) more.Add("bougie"); string mill = t.caramel ? "caramel" : "manivelle"; if (t.lift != null && !more.Contains(mill)) more.Add(mill); } for (int k = 0; k < more.Count; k += 2) Row("+", k + 1 < more.Count ? more[k] + " et " + more[k + 1] : more[k]); int bugs = 0; foreach (var t in L.tables) bugs += t.foes.Length; if (bugs > 0) Row(bugs.ToString(), bugs > 1 ? "petites bêtes à chasser" : "petite bête à chasser"); Row("1", "tasse à remplir"); left.Add(Grow());
            var all = Box(true); all.style.alignSelf = Align.Stretch; all.style.minHeight = 40; all.Add(new Icon(Glyph.Check, 28, Palette.Hex("8A3B22"), s >= 0 && Prefs.Flakes(i) >= L.flakes.Length)); all.Add(Gap(12)); all.Add(Fun(Text("Éclats d'or", 22))); all.Add(Grow()); all.Add(Fun(Text($"{Mathf.Min(Prefs.Flakes(i), L.flakes.Length)}/{L.flakes.Length}", 26, Palette.Hex("8A3B22")))); Tint(all);
            int bells = Gadget.Bells(i), rung = Prefs.Bells(i); var bl = Box(true); bl.style.alignSelf = Align.Stretch; bl.style.minHeight = 40; bl.style.marginBottom = 6; bl.Add(new Icon(Glyph.Check, 28, Palette.Hex("8A3B22"), rung >= bells)); bl.Add(Gap(12)); bl.Add(Fun(Text(bells > 1 ? "Cloches dorées" : "Cloche dorée", 22))); bl.Add(Grow()); bl.Add(Fun(Text(rung + "/" + bells, 26, Palette.Hex("8A3B22")))); Tint(bl); left.Add(bl); left.Add(all); Gutter(left, true);
            var flag = Box(); flag.style.position = Position.Absolute; flag.style.left = 8; flag.style.top = -4; flag.style.width = 38; flag.style.height = 74; flag.style.alignItems = Align.Center; flag.style.justifyContent = Justify.Center; flag.style.backgroundColor = Palette.Hex(Tabs[i]); flag.style.borderBottomLeftRadius = flag.style.borderBottomRightRadius = 16; flag.Add(new Icon(s >= 0 ? Glyph.Flower : Glyph.Steam, 26, i % 2 == 0 ? Palette.Ink : Color.white)); left.Add(flag);
            // page de droite : la photo, avec de la vraie vapeur qui monte devant
            var frame = Box(); frame.style.width = 366; frame.style.height = 270; frame.style.backgroundColor = Color.white; Pad(frame, 8, 8); Border(frame, 1, new Color(.42f, .32f, .22f, .35f)); frame.style.rotate = new Rotate(i % 2 == 0 ? -1.2f : 1.1f); right.Add(frame); var pic = Box(); pic.style.flexGrow = 1; pic.style.overflow = Overflow.Hidden; pic.style.backgroundColor = Palette.Hex("8C7A62"); var img = Resources.Load<Texture2D>("Photos/recette" + (i + 1)); if (img) { pic.style.backgroundImage = img; pic.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); } frame.Add(pic); { var stamp = Fun(Text(s < 0 ? "Nouveau !" : s == 3 ? "Parfait !" : "Servi !", 50, Palette.Hex(s < 0 ? "C8281E" : s == 3 ? "C98A12" : "2F7A55"))); stamp.style.unityTextOutlineColor = Color.white; stamp.style.unityTextOutlineWidth = 3; stamp.style.position = Position.Absolute; stamp.style.left = 62; stamp.style.top = 92; stamp.style.rotate = new Rotate(-11); frame.Add(stamp); }
           
            var info = Box(true); info.style.alignSelf = Align.Stretch; info.style.marginTop = 16; info.style.minHeight = 40; Tint(info); right.Add(info); if (s >= 0) { info.Add(new Icon(Glyph.Watch, 22, PageInk)); info.Add(Gap(8)); info.Add(Fun(Text(Clock(Prefs.Time(i)), 26))); info.Add(Grow()); info.Add(Fun(Text("Servi le " + Prefs.Day(i), 20, PageSoft))); } else { info.Add(Grow()); info.Add(Fun(Text("Jamais préparée", 23, PageSoft))); info.Add(Grow()); }
            right.Add(Grow()); var go = Box(); go.style.alignSelf = Align.Stretch; go.style.minHeight = 54; go.style.alignItems = Align.Center; go.style.justifyContent = Justify.Center; Round(go, 27); Border(go, 3, Palette.Bronze); go.style.backgroundColor = Palette.GoldHi; go.Add(Fun(Text("Cuisiner", 34, Palette.Hex("8E2418")))); go.pickingMode = PickingMode.Position; right.Add(go); Gutter(right, false);
            go.userData = new Hot { over = o => go.style.backgroundColor = o ? Palette.Hex("F6DFA6") : Palette.GoldHi, click = () => { if (game.Map.Selected == i) Press(); } };
        }
        /// Texte en lettres taillées du logo, réduit s'il dépasse la largeur donnée. Contour : unityTextOutline.
        internal class Carved : VisualElement
        {
            readonly float size, max; readonly bool solid = !Relief.Printing; string s = ""; float h;
            public Carved(string t, float size, float max) { this.size = size; this.max = max; pickingMode = PickingMode.Ignore; style.flexShrink = 0; Set(t); generateVisualContent += Paint; }
            public void Set(string t)
            {
                s = t.ToUpperInvariant().Replace("Œ", "OE"); h = size * .8f; float w = Logo.Trace(s, h, null); if (w > max) { h *= max / w; w = max; } bool accent = false; foreach (char c in s.Normalize(System.Text.NormalizationForm.FormD)) accent |= c is '\u0301' or '\u0300' or '\u0302';
                style.width = w; style.height = h; style.marginBottom = h * .16f; style.marginTop = h * (accent ? .32f : .16f); MarkDirtyRepaint();
            }
            void Paint(MeshGenerationContext c)
            {
                if (solid && Relief.Letters) { float edge = style.unityTextOutlineWidth.value * 2; if (edge > 0) { var q = c.painter2D; q.lineJoin = LineJoin.Round; Logo.Trace(s, h, o => { q.BeginPath(); foreach (var v in o) { q.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) q.LineTo(v[i]); q.ClosePath(); } q.strokeColor = style.unityTextOutlineColor.value; q.lineWidth = edge + h * .09f; q.Stroke(); }); } Relief.Write(c, s, h, Vector2.zero, resolvedStyle.color); return; }
                var p = c.painter2D; var ink = resolvedStyle.color; float rim = style.unityTextOutlineWidth.value * 2; p.lineJoin = LineJoin.Round; void Path(List<Vector2[]> o) { p.BeginPath(); foreach (var q in o) { p.MoveTo(q[0]); for (int i = 1; i < q.Length; i++) p.LineTo(q[i]); p.ClosePath(); } }
                if (rim > 0) Logo.Trace(s, h, o => { Path(o); p.strokeColor = style.unityTextOutlineColor.value; p.lineWidth = rim + h * .05f; p.Stroke(); });
                Logo.Trace(s, h, o => { Path(o); p.fillColor = p.strokeColor = ink; p.lineWidth = h * .05f; p.Fill(FillRule.OddEven); p.Stroke(); }); // le trait arrondit les angles
            }
        }
        static Carved Fun(Label l, float max = 620) { var c = new Carved(l.text, l.style.fontSize.value.value, max); c.style.color = l.style.color; return c; }
        /// Une phrase en lettres taillées, sur plusieurs lignes.
        static VisualElement Lines(string t, float size, float max, Color? ink = null)
        {
            var b = Box(); b.style.alignItems = Align.Center; string row = ""; void Out() { if (row != "") b.Add(Fun(Text(row, size, ink), max)); row = ""; } foreach (var w in t.Split(' ')) { var next = row == "" ? w : row + " " + w; if (Logo.Trace(next.ToUpperInvariant(), size * .8f, null) > max) { Out(); row = w; } else row = next; } Out(); return b;
        }
        /// Emplacement de sucre : le vrai morceau, ou son ombre s'il reste à trouver.
        static VisualElement Slot(float size, bool got, bool onPage = true) { var e = Box(); e.style.width = e.style.height = size; e.style.backgroundImage = Resources.Load<Texture2D>("Icones/sucre"); e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); if (!got) e.style.unityBackgroundImageTintColor = new Color(.16f, .1f, .07f, onPage ? .42f : .5f); if (!got && !onPage && Relief.Letters) e.style.unityBackgroundImageTintColor = new Color(.62f, .55f, .5f, .8f); else if (!got && !onPage) { var line = new Icon(Glyph.Sugar, size * .86f, Milk, false); line.style.position = Position.Absolute; line.style.left = line.style.top = size * .07f; e.Add(line); } return e; }
        static void Tint(VisualElement e) { e.style.backgroundColor = new Color(.42f, .32f, .22f, .12f); Pad(e, 12, 5); Round(e, 5); }
        static string Clock(float t) => $"{(int)t / 60}:{(int)t % 60:00}";

        void Hud()
        {
            if (game.Touring) { TourCard(); return; }
            hud.style.justifyContent = Justify.FlexStart; hud.Clear(); Pad(hud, 22, 20); var row = Box(true); row.style.alignItems = Align.FlexStart; hud.Add(row); var p = Box(); p.style.alignItems = Align.FlexStart; p.style.marginTop = -6; row.Add(p);
            sugars = Box(true); flakeBox = Box(true); lives = Box(true); p.Add(lives); p.Add(flakeBox); p.Add(sugars); flakeBox.style.marginTop = -4; sugars.style.marginTop = 2; foreach (var e in new[] { sugars, flakeBox, lives }) Ease(e, .2f, "scale"); hudSugars = -1; Hud(false);
            row.Add(Grow()); var b = Plate(Box(true)); Pad(b, 14, 7); b.name = "Pause"; b.Add(Cap("pause")); b.Add(Fun(Text("Pause", 22, Palette.Hex("8E2418")))); b.pickingMode = PickingMode.Position; b.userData = new Hot { over = o => Relief.Dye(b, o ? Color.white : Milk), click = () => { lastAct = Time.unscaledTime; game.Sfx.Click(); game.Pause(true); } }; row.Add(b);
            gauges = Box(true); gauges.style.position = Position.Absolute; gauges.style.right = 26; gauges.style.bottom = 20; gauges.style.alignItems = Align.FlexStart; hud.Add(gauges); Bubble("jump", "Saut", () => game.JumpReady); Bubble("blow", "Bouffée", () => game.PuffReady); Bubble("jet", "Jet brûlant", () => game.JetReady); Enter(p, 80, -26); Enter(b, 160, -26); Enter(gauges, 240, 30);
        }
        /// Pendant le survol : le numéro et le nom de la recette en bas, sur un ruban, et de quoi passer.
        void TourCard()
        {
            hud.Clear(); sugars = null; Pad(hud, 0, 34); hud.style.justifyContent = Justify.FlexEnd; hud.Add(Grow());
            var line = Box(true); line.style.alignItems = Align.FlexEnd; hud.Add(line); var ribbon = Box(true); Relief.Clay(ribbon, Milk, 40); ribbon.style.color = Palette.Cobalt; ribbon.style.marginLeft = -40; ribbon.style.paddingLeft = 84; ribbon.style.paddingRight = 52; ribbon.style.paddingTop = 12; ribbon.style.paddingBottom = 14; line.Add(ribbon);
            var disc = Box(); disc.style.width = disc.style.height = 74; Relief.Clay(disc, Palette.Hex("C8281E"), 37); disc.style.alignItems = Align.Center; disc.style.justifyContent = Justify.Center; disc.Add(Fun(Text((game.Index + 1).ToString(), 42, Color.white))); ribbon.Add(disc); ribbon.Add(Gap(22));
            var words = Box(); ribbon.Add(words); words.Add(Fun(Text("Recette " + (game.Index + 1), 22, Palette.Hex("8A3B22")))); words.Add(Fun(Text(game.Board.L.name, 40))); line.Add(Grow()); var skip = Help("ok", "Passer"); skip.style.marginRight = 30; line.Add(skip); Enter(ribbon, 250, 0); Enter(skip, 900);
        }
        static VisualElement Sep() { var e = Box(); e.style.width = 1; e.style.height = 24; e.style.marginLeft = e.style.marginRight = 15; e.style.backgroundColor = new Color(.79f, .64f, .35f, .5f); return e; }
        public void Hud(bool celebrate)
        {
            if (sugars == null || game.Board == null) return; bool first = hudSugars < 0;
            sugars.Clear(); lives.Clear(); flakeBox.Clear(); Tally(lives, "anis", game.Lives.ToString()); for (int k = 0; k < 3; k++) sugars.Add(Slot(54, k < game.Sugars, false)); Tally(flakeBox, "eclat", game.Flakes + "/" + game.Board.L.flakes.Length, 70);
            void Pop(VisualElement e) { e.style.scale = new Scale(Vector2.one * 1.3f); e.schedule.Execute(() => e.style.scale = new Scale(Vector2.one)).StartingIn(170); }
            if (!first) { if (game.Sugars != hudSugars) Pop(sugars); if (game.Flakes != hudFlakes) Pop(flakeBox); if (game.Lives != hudLives) Pop(lives); } hudSugars = game.Sugars; hudFlakes = game.Flakes; hudLives = game.Lives;
        }
        /// Range tout de suite le panneau d'arrivée.
        public void Quiet() { bannerT = 0; Show(banner, false); }
        /// Nom du lieu, affiché à l'arrivée.
        public void Banner()
        {
            High(false); banner.Clear(); var c = Plate(Box()); c.style.alignItems = Align.Center; Pad(c, 44, 16); c.Add(Fun(Text(game.Board.L.name, 40, Palette.Hex("B3241C")))); c.Add(Gap(0, 12)); c.Add(Lines(game.Board.L.tip, 23, 620)); banner.Add(c); banner.style.opacity = 1; Enter(c, 200, 18); Show(banner, true); bannerT = 4.2f; hintKey = ""; used = 0;
        }

        /// Le panneau passe en haut quand il ne faut pas cacher la table.
        void High(bool on) { banner.style.justifyContent = on ? Justify.FlexStart : Justify.FlexEnd; banner.style.paddingTop = on ? 26 : 0; banner.style.paddingLeft = on ? 340 : 0; }
        /// Une surprise trouvée : son nom, et combien on en a.
        public void Surprise(string text, int n)
        {
            banner.Clear(); var c = Plate(Box()); c.style.alignItems = Align.Center; Pad(c, 44, 16); c.Add(Fun(Text("Surprise !", 40, Palette.Hex("B3241C")))); c.Add(Gap(0, 12)); c.Add(Lines(text, 23, 620)); c.Add(Gap(0, 6)); c.Add(Lines(n >= PetiteVapeur.Surprise.Count ? "Les quatre sont trouvées : voici ta couronne !" : $"{n} sur {PetiteVapeur.Surprise.Count}", 23, 620)); banner.Add(c); High(true); banner.style.opacity = 1; Enter(c, 200, 18); Show(banner, true); bannerT = 4.2f; hintKey = "";
        }

        VisualElement Sheet(string head, float width)
        {
            card.Clear(); card.style.paddingTop = card.style.paddingLeft = 0; card.style.alignItems = Align.Center; card.style.justifyContent = Justify.Center; card.style.backgroundColor = new Color(.03f, .06f, .14f, .42f);
            var c = new VisualElement(); Relief.Clay(c, Palette.Porcelain, 44); Pad(c, 13, 13); c.style.width = width; c.style.color = Palette.Cobalt; card.Add(c);
            var n = Box(); Relief.Clay(n, Color.white, 30, "filet"); Pad(n, 38, 22); n.style.alignItems = Align.Center; c.Add(n); n.Add(Fun(Text(head, 54, Palette.Hex("B3241C")), width - 110)); n.Add(Gap(0, 16)); Enter(c, 0, 22); return n;
        }
        void PauseCard()
        {
            var c = Sheet("Pause infusion", 440); int k = game.Index; back = () => game.Pause(false); void B(string t, Action a, Look l) { var b = Button(t, a, l, true); b.style.marginBottom = 18; c.Add(b); }
            B("Reprendre", () => game.Pause(false), Look.Main); B("Recommencer", () => Fade(() => game.Play(k)), Look.Light); B("Options", OpenOptions, Look.Light); B("Retour au carnet", () => Fade(() => game.ToMap(k)), Look.Light);
        }
        VisualElement party; float partyT; Action skip; Color partyInk;
        /// Fin d'une recette : « Niveau terminé ! » en grand, lettre par lettre, puis le titre remonte et laisse la place aux résultats.
        void EndCard()
        {
            party = null; skip = null; rayK = 1; if (!game.Won) { Results(); return; } Fanfare(Covers[game.Index], 0, Results, "Niveau", "terminé !");
        }
        float rayK = 1; bool calm;
        /// Les quatre recettes sont réussies : le livre se feuillette, se referme, puis « Livre terminé ! » et le bilan de chaque recette.
        void Finale()
        {
            card.Clear(); card.style.paddingTop = 0; card.style.paddingLeft = 0; card.style.backgroundColor = Color.clear; party = null; partyT = 1; rayK = 1; calm = false; bool gone = false; var clock = Box(); card.Add(clock); bool Here() => game.Mode == Mode.Finale && !gone;
            clock.schedule.Execute(() => { if (Here()) { game.Map.Go(3); for (int i = 0; i < 3; i++) clock.schedule.Execute(game.Sfx.Page).StartingIn(1 + i * 170); } }).StartingIn(1000);
            clock.schedule.Execute(() => { if (Here()) { game.Map.Reading = false; game.Sfx.Arpeggio(.09f, .6f, .25f, 392, 494, 587, 784); } }).StartingIn(2250);
            skip = () => { if (!Here()) return; gone = true; game.Map.Reading = false; Fanfare(Palette.Hex("C8281E"), -310, Summary, "Livre", "terminé !"); }; var first = skip; clock.schedule.Execute(() => { if (Here()) first(); }).StartingIn(3700);
        }
        void Summary()
        {
            calm = true; var c = Sheet("Toutes les recettes", 560); card.style.backgroundColor = Color.clear; card.style.alignItems = Align.FlexStart; card.style.paddingLeft = 50; card.style.paddingTop = 138; int all = 0; back = game.Menu;
            for (int i = 0; i < Levels.All.Length; i++)
            {
                int n = i, s = Mathf.Max(0, Prefs.Sugars(i)); all += s; var r = Box(true); r.style.alignSelf = Align.Stretch; r.style.minHeight = 52; var num = Box(); num.style.width = num.style.height = 42; num.style.alignItems = Align.Center; num.style.justifyContent = Justify.Center; Relief.Clay(num, Covers[i], 15); num.Add(Fun(Text((i + 1).ToString(), 27, Inks[i]))); r.Add(num); r.Add(Gap(14)); r.Add(Fun(Text(Levels.All[i].name, 25), 260)); r.Add(Grow()); for (int k = 0; k < 3; k++) r.Add(Slot(40, k < s)); c.Add(r);
                r.style.opacity = 0; r.schedule.Execute(() => { if (game.Mode != Mode.Finale) return; Ease(r, .3f, "opacity"); r.style.opacity = 1; Bind(n); game.Map.Choose(n, true); game.Sfx.Note(new[] { 523f, 659, 784, 1047 }[n], 0, .6f, .3f); }).StartingIn(500 + i * 520);
            }
            var t = Box(true); t.style.alignSelf = Align.Stretch; t.style.marginTop = 8; t.Add(Fun(Text("Sucres", 30, Palette.Hex("8E2418")))); t.Add(Grow()); t.Add(Fun(Text($"{all} / {Levels.All.Length * 3}", 36, Palette.Hex("B3241C")))); c.Add(t);
            var row = Box(true); row.style.marginTop = 16; c.Add(row); void B(string s, Action a, Look l) { var b = Button(s, a, l); b.style.marginLeft = b.style.marginRight = 10; row.Add(b); } B("Carnet", () => Fade(() => game.ToMap(0)), Look.Main); B("Menu", () => Fade(game.Menu), Look.Light);
        }
        Trophy trophy;
        /// Un titre géant qui tombe lettre par lettre sur des rayons, puis se range pour laisser la place à la suite.
        void Fanfare(Color ink, float side, Action results, params string[] words)
        {
            card.Clear(); card.style.paddingTop = 0; card.style.backgroundColor = Color.clear; partyT = 0; partyInk = ink; items.Clear(); var rays = Box(); Fill(rays); rays.generateVisualContent += Party; card.Add(rays); party = rays;
            trophy = Trophy.Open(words, k => game.Sfx.Note(262 * Mathf.Pow(2, new[] { 0, 4, 7, 12, 7, 12, 16, 19, 16, 19, 24, 28, 24, 31 }[k % 14] / 12f), 0, .3f, .22f)); var show = trophy; var big = Box(); Fill(big); big.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); void Image() { if (!show) return; show.Fit(big.contentRect.width / big.contentRect.height); big.style.backgroundImage = Background.FromRenderTexture(show.Image); } big.RegisterCallback<GeometryChangedEvent>(_ => Image()); Image(); card.Add(big);
            skip = () =>
            {
                if (skip == null) return; skip = null; results(); card.Insert(0, rays); card.Add(big); if (show) show.Tidy(side); Pick(0, false); game.Sfx.Arpeggio(.07f, .5f, .3f, 784, 1047, 1319);
            };
            var next = skip; big.schedule.Execute(() => { if (party == rays && skip == next) next(); }).StartingIn(2500);
        }
        /// Rayons qui tournent, de la couleur de la recette, et pluie d'éclats d'or.
        void Party(MeshGenerationContext x)
        {
            var r = party.contentRect; if (r.width < 1) return; float a = Mathf.Clamp01(partyT * 3), R = r.width + r.height; var c = new Vector2(r.width / 2, r.height * .46f); var p = x.painter2D; Color dark = Color.Lerp(partyInk, Color.black, .12f), pale = Color.Lerp(partyInk, Color.white, .3f); dark.a = .8f * a * rayK; pale.a = .55f * a * rayK;
            p.fillColor = dark; p.BeginPath(); p.MoveTo(Vector2.zero); p.LineTo(new Vector2(r.width, 0)); p.LineTo(new Vector2(r.width, r.height)); p.LineTo(new Vector2(0, r.height)); p.ClosePath(); p.Fill();
            p.fillColor = pale; for (int i = 0; i < 14; i++) { float u = (i * 2 + partyT * .35f) * Mathf.PI / 14, w = Mathf.PI / 28; p.BeginPath(); p.MoveTo(c); p.LineTo(c + new Vector2(Mathf.Cos(u - w), Mathf.Sin(u - w)) * R); p.LineTo(c + new Vector2(Mathf.Cos(u + w), Mathf.Sin(u + w)) * R); p.ClosePath(); p.Fill(); }
        }
        void Results()
        {
            bool won = game.Won, last = game.Index == 3; int k = game.Index; var c = Sheet(!won ? "Anis est fêlée" : game.Board.L.name, 760); if (won) card.style.paddingTop = 138;
            if (won)
            {
                var r = Box(true); r.style.marginBottom = 16; c.Add(r);
                for (int i = 0; i < 3; i++) { var s = Slot(92, i < game.Sugars); s.style.marginLeft = s.style.marginRight = 7; r.Add(s); int n = i; if (i >= game.Sugars) continue; s.style.scale = new Scale(Vector2.zero); s.schedule.Execute(() => { Ease(s, .35f, "scale"); s.style.transitionTimingFunction = new List<EasingFunction> { new(EasingMode.EaseOutBack) }; s.style.scale = new Scale(Vector2.one); game.Sfx.Note(new[] { 659f, 784, 1047 }[n], 0, .5f, .3f); }).StartingIn(300 + i * 230); }
                void Line(Glyph g, Color ink, string name, string v, string best) { var l = Box(true); l.style.alignSelf = Align.Stretch; l.style.minHeight = 36; l.Add(new Icon(g, 30, ink)); l.Add(Gap(12)); l.Add(Fun(Text(name, 25))); l.Add(Grow()); if (best != "") { var b = Fun(Text(best, 20, Palette.Bronze)); b.style.marginRight = 18; l.Add(b); } l.Add(Fun(Text(v, 32, Palette.Hex("B3241C")))); l.style.paddingLeft = l.style.paddingRight = 40; c.Add(l); }
                int bf = Mathf.Max(game.Flakes, Prefs.Flakes(k)); float bt = Prefs.Time(k); Line(Glyph.Flake, Palette.Hex("D98A12"), "Éclats d'or", $"{game.Flakes} / {game.Board.L.flakes.Length}", bf > game.Flakes ? "Record : " + bf : ""); Line(Glyph.Watch, Palette.Cobalt, "Temps", Clock(game.Clock), game.Record ? "Nouveau record" : bt > 0 ? "Record : " + Clock(bt) : ""); int won1 = 0; foreach (var g in game.Board.gadgets) if (g.won) won1++; if (game.Board.gadgets.Count > 0) Line(Glyph.Bell, Palette.Hex("D98A12"), "Cloches dorées", $"{won1} / {game.Board.gadgets.Count}", ""); if (game.Foes.Count > 0) Line(Glyph.Steam, Palette.Hex("B3241C"), "Bêtes chassées", $"{game.Chased} / {game.Foes.Count}", "");
                if (game.Sugars == 3) { var stamp = Fun(Text("Parfait !", 45, Palette.Hex("C8281E"))); stamp.style.unityTextOutlineColor = Color.white; stamp.style.unityTextOutlineWidth = 4; stamp.style.position = Position.Absolute; stamp.style.right = 14; stamp.style.top = 122; stamp.style.rotate = new Rotate(13); stamp.style.scale = new Scale(Vector2.zero); c.Add(stamp); stamp.schedule.Execute(() => { stamp.style.scale = new Scale(Vector2.one * 2.2f); stamp.schedule.Execute(() => { Ease(stamp, .18f, "scale"); stamp.style.scale = new Scale(Vector2.one); game.Sfx.Note(90, .1f, .25f, .5f, Wave.Triangle); }).StartingIn(20); }).StartingIn(1250); }
            }
            else { c.Add(Lines("Un souffle renverse les petites bêtes, un jet brûlant les chasse.", 26, 560)); }
            var row = Box(true); row.style.marginTop = 22; c.Add(row); void B(string t, Action a, Look l) { var b = Button(t, a, l); b.style.marginLeft = b.style.marginRight = 10; row.Add(b); }
            if (won && game.Finished) B("Continuer", () => Fade(game.Finale), Look.Main); else if (won) B(last ? "Voir le carnet" : "Suivante", () => Fade(() => game.ToMap(last ? k : k + 1)), Look.Main); B(won ? "Rejouer" : "Réessayer", () => Fade(() => game.Play(k)), won ? Look.Light : Look.Main); if (!won || !last) B("Carnet", () => Fade(() => game.ToMap(k)), Look.Light);
        }

        // ---------- options ----------
        bool keys; public void OpenOptions() { options = true; keys = false; Draw(); }
        void Options()
        {
            var c = Sheet("Options", 790); back = () => { options = false; PlayerPrefs.Save(); Draw(); };
            Gauge(c, "Musique", () => Prefs.Music, v => Prefs.Music = v); Gauge(c, "Effets sonores", () => Prefs.Effects, v => Prefs.Effects = v);
            Choice(c, "Qualité de l'image", () => new[] { "Légère", "Belle", "Superbe" }[Prefs.Quality], d => { Prefs.Quality = (Prefs.Quality + d + 3) % 3; Prefs.Render(); });
            bool full = Prefs.Full; Choice(c, "Affichage", () => full ? "Plein écran" : "Fenêtre", _ => { full = !full; Prefs.Full = full; }); var row = Box(true); row.style.marginTop = 14; c.Add(row); var k = Button("Les touches", () => { keys = true; Draw(); }, Look.Light); k.style.marginRight = 20; row.Add(k); row.Add(Button("Retour", () => back(), Look.Main));
        }
        /// Toutes les touches du jeu, au clavier et à la manette, avec ce qu'elles font.
        void KeyPage()
        {
            var c = Sheet("Les touches", 1210); back = () => { keys = false; Draw(); Pick(4, false); }; var kb = Keyboard.current; string K(UnityEngine.InputSystem.Controls.KeyControl k, string f) => k == null ? f : Name(k, f);
            VisualElement Cell(VisualElement r, float w) { var e = Box(true); e.style.width = w; e.style.flexShrink = 0; r.Add(e); return e; } VisualElement Row(float h) { var r = Box(true); r.style.alignSelf = Align.Stretch; r.style.height = h; Pad(r, 12, 0); c.Add(r); return r; }
            var top = Row(30); Cell(top, 648); Cell(top, 236).Add(Fun(Text("Clavier et souris", 21, Palette.Bronze))); Cell(top, 190).Add(Fun(Text("Manette", 21, Palette.Bronze))); int n = 0;
            void Add(string name, string what, string act, params string[] keys) { var r = Row(43); if (n++ % 2 == 0) r.style.backgroundColor = new Color(.79f, .64f, .35f, .16f); Round(r, 12); Cell(r, 208).Add(Fun(Text(name, 25, Palette.Hex("B3241C")), 198)); Cell(r, 440).Add(Fun(Text(what, 19), 428)); var a = Cell(r, 236); foreach (var k in keys) a.Add(Key(k)); if (act != null) Cell(r, 190).Add(Key(Keys(act, true))); }
            Add("Marcher", "Longer le mur pour monter sur un chemin", "walk", Keys("walk", false), "Flèches");
            Add("Tourner la vue", "Regarder la cuisine sous un autre angle", "turn", "Souris", K(kb?.qKey, "A"), K(kb?.eKey, "E"));
            Add("Sauter", "Franchir un vide ou un insecte", "jump", "Espace");
            Add("Bouffée", "Tourner un plateau. À garder enfoncée", "blow", Keys("blow", false));
            Add("Jet brûlant", "Chasser une bête, fondre la glace", "jet", Keys("jet", false));
            Add("Zoom", "S'approcher d'Anis, ou reculer", "zoom", "Molette", K(kb?.cKey, "C"));
            Add("Recentrer", "Remettre la vue bien en face du mur", "center", Keys("center", false));
            Add("Recommencer", "Reprendre la recette depuis le début", null, K(kb?.rKey, "R"));
            Add("Pause", "Souffler un peu, ou ouvrir les options", "pause", "Échap");
            Add("Menus", "Choisir, puis valider", "ok", "Flèches", "Entrée");
            var b = Button("Retour", () => back(), Look.Main); b.style.marginTop = 12; c.Add(b);
        }
        VisualElement Line(VisualElement c, string name, out VisualElement r)
        {
            r = new VisualElement { name = name }; r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; r.style.alignSelf = Align.Stretch; r.style.minHeight = 58; Pad(r, 22, 3); Round(r, 29); r.style.marginBottom = 6; Ease(r, .14f, "background-color"); r.Add(Fun(Text(name, 30), 400)); r.Add(Grow()); c.Add(r); var right = Box(true); right.style.width = 236; right.style.justifyContent = Justify.SpaceBetween; r.Add(right); return right;
        }
        static Action<bool> Focus(VisualElement r) => on => { r.style.backgroundColor = on ? new Color(.79f, .64f, .35f, .3f) : Color.clear; Border(r, 2, on ? Palette.Bronze : Color.clear); };
        void Gauge(VisualElement c, string name, Func<float> get, Action<float> set)
        {
            var right = Line(c, name, out var r); var bar = new VisualElement(); bar.style.width = 180; bar.style.height = 26; bar.style.justifyContent = Justify.Center; right.Add(bar); var rail = Box(); rail.style.height = 14; Relief.Clay(rail, Palette.Hex("D9CDB4"), 7); bar.Add(rail); var fill = Box(); fill.style.height = 14; fill.style.minWidth = 14; Relief.Clay(fill, Palette.Hex("C8281E"), 7); rail.Add(fill);
            var knob = Box(); knob.style.position = Position.Absolute; knob.style.width = knob.style.height = 28; knob.style.top = -1; Relief.Clay(knob, Palette.Hex("F6B93B"), 14); bar.Add(knob); var n = Fun(Text("0", 28, Palette.Hex("B3241C"))); right.Add(n);
            void Paint() { float v = get(); fill.style.width = Length.Percent(v * 100); knob.style.left = v * 162 - 5; n.Set(Mathf.RoundToInt(v * 100).ToString()); } void Set(float v) { set(Mathf.Clamp01(v)); Paint(); } Paint();
            Add(r, null, d => { Set(Mathf.Round(get() * 10 + d) / 10); game.Sfx.Tick(); }, Focus(r)); var row = (Hot)r.userData; bar.userData = new Hot { over = row.over, drag = v => Set((v.x - 9) / 162), drop = () => game.Sfx.Tick() };
        }
        void Choice(VisualElement c, string name, Func<string> get, Action<int> go)
        {
            var right = Line(c, name, out var r); var l = new Icon(Glyph.Left, 24, Palette.Cobalt); var t = Fun(Text(get(), 28, Palette.Hex("B3241C")), 176); var n = new Icon(Glyph.Right, 24, Palette.Cobalt); right.Add(l); right.Add(t); right.Add(n);
            void Turn(int d) { go(d); t.Set(get()); game.Sfx.Tick(); } l.pickingMode = PickingMode.Position; Add(r, () => Turn(1), Turn, Focus(r)); l.userData = new Hot { over = ((Hot)r.userData).over, click = () => Turn(-1) };
        }

        // ---------- conseils au bon moment ----------
        void Hint(string act, string text)
        {
            var key = act == null ? "" : act + pad + text; if (key == hintKey) return; hintKey = key; if (act == null) return; hint.Clear(); hint.Add(Help(act, text)); hintA = 0; // disparaît en fondu sinon
        }
        /// Ce qu'il faut faire maintenant, dit en une phrase : toujours à la première recette, ensuite seulement si l'on hésite.
        (string act, string text) Goal() => game.Guide.To switch
        {
            Guide.Aim.Tool => ("walk", game.Guide.Tool.tool switch { Tool.Lamp => "Suis la flèche jusqu'à la bougie", Tool.Crank => game.Melts(game.Guide.Tool) ? "Suis la flèche jusqu'au caramel" : "Suis la flèche jusqu'à la manivelle", _ => game.Guide.Tool.Make switch { Make.Bread => "Suis la flèche jusqu'aux pains", Make.Sugar => "Suis la flèche jusqu'au sucre", Make.Toast => "Suis la flèche jusqu'au grille-pain", Make.Bowl => "Suis la flèche jusqu'aux bols", Make.Scale => "Suis la flèche jusqu'à la balance", Make.Tap => "Suis la flèche jusqu'au robinet", Make.Syrup => "Suis la flèche jusqu'aux sirops", Make.Spin => "Suis la flèche jusqu'au présentoir", Make.Mirror => "Suis la flèche jusqu'à la cloche d'argent", _ => "Suis la flèche jusqu'au plateau" } }),
            Guide.Aim.Foot => ("walk", "Le chemin est prêt : suis la flèche jusqu'au mur"),
            Guide.Aim.Path when game.Guide.Waiting => ("walk", "Attends sur la tartine : elle va sauter"),
            Guide.Aim.Path => ("walk", game.Board.Zone(game.Feet.x) == game.Board.L.tables.Length - 1 ? "Monte jusqu'à la tasse" : "Monte sur le chemin"),
            Guide.Aim.Next => ("walk", "Continue vers la table suivante"),
            _ => ("walk", null)
        };
        void Advise(float dt)
        {
            if (game.Mode != Mode.Playing || game.Won || game.Touring || bannerT > 1) { Hint(null, null); return; }
            var goal = Goal(); var foe = game.Threat; var kinds = new (string act, string text, bool now, string learn, int times)[]
            {
                ("walk", "Marcher : suis la flèche blanche", game.Clock > 1 && game.Still > 1, "walk", 1),
                ("blow", foe is { Kind: Bug.Beetle } ? "Souffler pour retourner le scarabée" : "Souffler pour la renverser", foe != null && !foe.Down && (foe.Kind == Bug.Beetle || Prefs.Learned("ant") == 0), "ant", 6),
                ("jet", "Jet brûlant : la chasser", foe != null && foe.Soft, "jet", 4),
                (game.Melts(game.Board.Near(game.Feet)) || game.Seals(game.Board.Near(game.Feet)) ? "jet" : "blow", game.VentTip, game.NearVent && game.Still > (Prefs.Learned("vent") > 2 ? 5 : .1f), "vent", 99999),
                ("jet", "Jet brûlant : faire fondre la glace", game.NearIce, "ice", 6),
                ("jump", "Sauter par-dessus le vide", game.Guide.Edge < 1.8f, "gap", 40),
                (goal.act, goal.text, goal.text != null && (game.Index == 0 || game.Still > 2.5f), "goal", 1),
                ("jump", "Sauter par-dessus les insectes", game.Clock > 5 && game.Still < 1, "jump", 1),
                ("turn", "Tourner la vue", game.Clock > 14 && game.Rig.Turned < 60, "turn", 1),
                ("zoom", "S'approcher d'Anis, ou reculer", game.Index > 0 && game.Clock > 8 && !game.NearVent, "zoom", 1),
            };
            if (Prefs.Learned("walk") == 0 && game.Still == 0 && game.Clock > .5f) { used += dt; if (used > .8f) Prefs.Learn("walk"); } if (Prefs.Learned("turn") == 0 && game.Rig.Turned >= 60) Prefs.Learn("turn");
            foreach (var k in kinds) if (k.now && Prefs.Learned(k.learn) < k.times) { Hint(k.act, k.text); return; } Hint(null, null);
        }
        float veilWas; static readonly Color Veil = Palette.Hex("B3241C");
        /// Changement d'écran : un napperon festonné, de la couleur de la recette, se referme sur Anis puis s'ouvre sur la suite.
        void Iris(MeshGenerationContext x)
        {
            if (veilA <= 0) return; var r = veil.contentRect; var c = r.center; if (game.Mode == Mode.Playing && !game.Touring && veil.panel != null) { var at = OnScreen(r, game.Feet + Vector3.up * .4f); if (r.Contains(at)) c = at; }
            Lace(x, r, c, veilA, Covers[game.Mode is Mode.Title or Mode.Map or Mode.Finale ? game.Map.Selected : game.Index]);
        }
        public Color Dye => Covers[game.Map.Selected];
        /// Le napperon : veilA va de 0 (ouvert) à 1 (fermé).
        internal static void Lace(MeshGenerationContext x, Rect r, Vector2 c, float veilA, Color ink)
        {
            float far = 0; foreach (var k in new[] { r.min, r.max, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMin) }) far = Mathf.Max(far, Vector2.Distance(k, c)); float hole = far * 1.12f * (1 - veilA) * (1 - veilA * .35f), spin = veilA * 1.4f; var p = x.painter2D;
            void Edge(float R) { for (int i = 0; i <= 168; i++) { float a = i / 168f * Mathf.PI * 2, q = R * (.93f + .1f * Mathf.Abs(Mathf.Sin(a * 7 + spin * 3))); var v = c + new Vector2(Mathf.Cos(a + spin), Mathf.Sin(a + spin)) * q; if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.ClosePath(); }
            p.fillColor = ink; p.BeginPath(); p.MoveTo(r.min); p.LineTo(new Vector2(r.xMax, r.yMin)); p.LineTo(r.max); p.LineTo(new Vector2(r.xMin, r.yMax)); p.ClosePath(); if (hole > 1) Edge(hole); p.Fill(FillRule.OddEven);
            if (hole > 1) { p.lineJoin = LineJoin.Round; p.strokeColor = Milk; p.lineWidth = 9; p.BeginPath(); Edge(hole); p.Stroke(); p.strokeColor = Palette.Gold; p.lineWidth = 3; p.BeginPath(); Edge(hole * 1.06f + 8); p.Stroke(); }
        }
        static Vector2 OnScreen(Rect r, Vector3 world) { var v = Camera.main.WorldToViewportPoint(world); return new Vector2(r.x + v.x * r.width, r.y + (1 - v.y) * r.height); }
        // ---------- signes au-dessus des insectes, et pression de la théière ----------
        VisualElement marks; bool marked;
        void Marks(MeshGenerationContext x)
        {
            marked = false; if (game.Mode != Mode.Playing || game.Touring || game.Board == null || Camera.main == null) return; var p = x.painter2D; p.lineJoin = LineJoin.Round;
            foreach (var f in game.Foes)
            {
                char m = f.Mark; if (m == ' ') continue; var w = f.t.position + Vector3.up * .62f; if (Camera.main.WorldToViewportPoint(w).z < 0) continue; marked = true; var at = OnScreen(marks.contentRect, w); float k = Mathf.Clamp01(f.Since / .14f), h = 46 * (k + Mathf.Sin(k * Mathf.PI) * .5f), wide = Logo.Trace(m.ToString(), h, null);
                void Path(List<Vector2[]> o) { p.BeginPath(); foreach (var q in o) { p.MoveTo(at + q[0] - new Vector2(wide / 2, h)); for (int i = 1; i < q.Length; i++) p.LineTo(at + q[i] - new Vector2(wide / 2, h)); p.ClosePath(); } }
                Logo.Trace(m.ToString(), h, o => { Path(o); p.strokeColor = Color.white; p.lineWidth = 11; p.Stroke(); if (!Relief.Letters) { Path(o); p.fillColor = Palette.Hex(m == '!' ? "D8281C" : "1E7FD0"); p.Fill(FillRule.OddEven); } }); if (Relief.Letters) Relief.Write(x, m.ToString(), h, at - new Vector2(wide / 2, h), Palette.Hex(m == '!' ? "D8281C" : "1E7FD0"));
            }
        }
        VisualElement gauges;
        /// Bulle d'action : l'icône, la touche, et un anneau qui se remplit quand la pression revient.
        void Bubble(string act, string name, Func<float> ready)
        {
            var b = Box(); b.style.alignItems = Align.Center; b.style.marginLeft = 18; var disc = Plate(Box()); Pad(disc, 0, 0); disc.style.width = disc.style.height = 74; Relief.Clay(disc, Milk, 37); disc.style.alignItems = Align.Center; disc.style.justifyContent = Justify.Center; var i = new Icon(Glyph.Steam, 40, Palette.Hex("B3241C")); if (act == "jet") i.style.rotate = new Rotate(90); else if (act == "jump") { i = new Icon(Glyph.Right, 34, Palette.Hex("B3241C")); i.style.rotate = new Rotate(-90); } var pic = Relief.Get(act switch { "jump" => "saut", "jet" => "jet", _ => "bouffee" }); if (pic) { var e = Box(); e.style.width = e.style.height = 60; e.style.backgroundImage = pic; disc.Add(e); } else disc.Add(i); b.Add(disc);
            var ring = Box(); Fill(ring); ring.generateVisualContent += c => { var p = c.painter2D; float k = ready(); var m = new Vector2(37, 35); p.lineWidth = 7; p.lineCap = LineCap.Round; p.strokeColor = new Color(.45f, .3f, .18f, .2f); p.BeginPath(); p.Arc(m, 32, 0, 360); p.Stroke(); if (k <= 0) return; p.strokeColor = k >= 1 ? Palette.Hex("1E7FD0") : Palette.Hex("E39A1F"); p.BeginPath(); p.Arc(m, 32, -90, -90 + 359.9f * k); p.Stroke(); }; disc.Add(ring);
            var cap = Cap(act); cap.style.marginRight = 0; cap.style.marginTop = -10; b.Add(cap); var n = Fun(Text(name, 19, Color.white)); n.style.unityTextOutlineColor = Palette.Hex("3A241B"); n.style.unityTextOutlineWidth = 2; n.style.marginTop = 6; b.Add(n); gauges.Add(b);
        }
        public void Fade(Action a) { if (veilDo == null) veilDo = a; }

        // ---------- commandes ----------
        void Update()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); veilA = Mathf.MoveTowards(veilA, veilDo != null ? 1 : 0, dt / .32f); if (veilA != veilWas) { veilWas = veilA; veil.MarkDirtyRepaint(); } if (veilA >= 1 && veilDo != null) { var a = veilDo; veilDo = null; lastAct = Time.unscaledTime; a(); }
            if (party != null && game.Mode is Mode.Ended or Mode.Finale && party != null) { partyT += dt; if (calm && game.Mode == Mode.Finale) rayK = Mathf.MoveTowards(rayK, 0, dt * 1.6f); party.MarkDirtyRepaint(); }
            if (bannerT > 0) { bannerT -= Time.deltaTime; banner.style.opacity = Mathf.Clamp01(bannerT * 1.6f); if (bannerT <= 0) Show(banner, false); }
            hintA = Mathf.MoveTowards(hintA, hintKey != "" ? 1 : 0, dt * 4); hint.style.opacity = hintA; Show(hint, hintA > 0); if (marked || game.Mode == Mode.Playing) marks.MarkDirtyRepaint(); if (gauges != null && game.Mode == Mode.Playing) foreach (var g in gauges.Children()) g[0][1].MarkDirtyRepaint(); if (!game.Manual) Advise(dt); Pointer(); Inputs(dt);
        }
        void Inputs(float dt)
        {
            var kb = Keyboard.current; var gp = Gamepad.current; var ms = Mouse.current; bool was = pad;
            if (gp != null && (gp.leftStick.ReadValue().magnitude > .4f || gp.rightStick.ReadValue().magnitude > .4f || gp.dpad.ReadValue().sqrMagnitude > .1f || gp.buttonSouth.isPressed || gp.buttonEast.isPressed || gp.startButton.isPressed)) pad = true;
            else if (kb != null && kb.anyKey.isPressed || ms != null && (ms.leftButton.isPressed || ms.delta.ReadValue().sqrMagnitude > 30)) pad = false;
            if (pad != was && (game.Mode == Mode.Map || game.Mode == Mode.Playing) && !options) { int s = sel; Draw(); Pick(s, false); }
            bool ok = false, no = false, pause = false; int dx = 0, dy = 0;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) dx = -1; if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) dx = 1; if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) dy = -1; if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) dy = 1; if (kb.tabKey.wasPressedThisFrame) dy = kb.shiftKey.isPressed ? -1 : 1;
                ok = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame; no = pause = kb.escapeKey.wasPressedThisFrame;
            }
            if (gp != null)
            {
                ok |= gp.buttonSouth.wasPressedThisFrame; no |= gp.buttonEast.wasPressedThisFrame; pause |= gp.startButton.wasPressedThisFrame; var v = gp.leftStick.ReadValue() + gp.dpad.ReadValue(); int d = v.magnitude < .55f ? 0 : Mathf.Abs(v.x) > Mathf.Abs(v.y) ? v.x > 0 ? 1 : 2 : v.y > 0 ? 3 : 4;
                bool go = d != 0 && (d != navDir || (repeatT -= dt) < 0); if (go) { repeatT = d != navDir ? .42f : .15f; if (d < 3) dx = d == 1 ? 1 : -1; else dy = d == 3 ? -1 : 1; } navDir = d;
            }
            if (Busy) return; if (game.Mode == Mode.Playing) { if (game.Touring) { if (ok || no || pause || ms != null && ms.leftButton.wasPressedThisFrame) { lastAct = Time.unscaledTime; game.Skip(); } return; } if (pause) { lastAct = Time.unscaledTime; game.Pause(true); } return; }
            if (game.Mode == Mode.Paused && !options && gp != null && gp.startButton.wasPressedThisFrame) { Back(); return; }
            if (game.Mode is Mode.Ended or Mode.Finale && skip != null) { if (partyT > .5f && (ok || ms != null && ms.leftButton.wasPressedThisFrame)) { lastAct = Time.unscaledTime; skip(); } return; }
            if (dx != 0 || dy != 0) Move(dx, dy); else if (ok) Press(); else if (no) Back();
        }
    }
}
