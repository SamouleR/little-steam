using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PetiteVapeur
{
    /// Écran de chargement, avant le menu : Anis court devant la fourmi et la souris, et la cuisine passe du matin au soir avec le vrai chargement (Goal, de 0 à 1).
    /// Les images de Resources/Chargement sont des photos des vrais modèles, prises par le test « PhotosDeChargement ».
    public class Loading : MonoBehaviour
    {
        static readonly string[] Tips = { "Quand l'ombre est juste, le chemin sort du mur.", "Cache-toi derrière un plateau : la fourmi perd ta trace.", "Souffle sur le scarabée avant de lancer le jet.", "La souris vole tes éclats d'or. Reprends-les !", "Chaque cloche dorée te rend une vapeur.", "Les éclats d'or montrent le bon chemin." };
        /// Images par course, et place des pieds dans chaque image (depuis le bas).
        public const int Frames = 16; public const float Foot = .1f;
        public float Goal; public PanelSettings Panel { get; private set; } public float Shown { get; private set; } public bool Full => Shown >= 1 && time > 2.8f;
        VisualElement root, scene, veil, fill; readonly List<VisualElement> letters = new(); Ui.Carved percent; float time, lace, dash; bool closing, opened; System.Action then; Color ink; readonly Texture2D[] walls = new Texture2D[4]; Texture2D table, soft, anis, ant, mouse;

        public static Loading Open() { var l = new GameObject("Écran de chargement").AddComponent<Loading>(); l.Build(); return l; }
        static VisualElement Box(VisualElement to, bool row = false) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } to?.Add(e); return e; }
        static void Fit(VisualElement e) { e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; }
        static void Round(VisualElement e, float r) => e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        static Ui.Carved Word(string t, float size, Color c, float rim, float max = 560) { var w = new Ui.Carved(t, size, max); w.style.color = c; if (rim > 0) { w.style.unityTextOutlineWidth = rim; w.style.unityTextOutlineColor = Palette.Hex("4A2415"); } return w; }
        static Texture2D Photo(string n) => Resources.Load<Texture2D>("Chargement/" + n);

        void Build()
        {
            for (int i = 0; i < 4; i++) walls[i] = Photo("mur" + (i + 1)); table = Photo("table"); anis = Photo("anis"); ant = Photo("fourmi"); mouse = Photo("souris");
            const int N = 64; soft = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f; soft.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, d))); } soft.Apply();
            Panel = Instantiate(Resources.Load<PanelSettings>("PVPanel")); Panel.referenceResolution = new Vector2Int(1280, 720); Panel.sortingOrder = 100; var doc = gameObject.AddComponent<UIDocument>(); doc.panelSettings = Panel; root = doc.rootVisualElement; Fit(root);
            scene = Box(root); Fit(scene); scene.style.backgroundColor = Palette.Hex("4A2C18"); scene.style.overflow = Overflow.Hidden; scene.generateVisualContent += Draw;
            var logo = Box(scene); logo.style.position = Position.Absolute; logo.style.left = 30; logo.style.top = 18; logo.style.width = 408; logo.style.height = 272; logo.style.backgroundImage = Resources.Load<Texture2D>("Icones/logo"); logo.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100));
            var low = Box(scene, true); low.style.position = Position.Absolute; low.style.left = 48; low.style.right = 48; low.style.bottom = 30; low.style.alignItems = Align.FlexEnd; low.style.justifyContent = Justify.SpaceBetween;
            var tip = Box(low); Relief.Clay(tip, Palette.Hex("FFF9EC"), 26); tip.style.paddingLeft = tip.style.paddingRight = 24; tip.style.paddingTop = tip.style.paddingBottom = 12; tip.Add(Word(Tips[Random.Range(0, Tips.Length)], 23, Palette.Hex("8E1F18"), 0, 640));
            var right = Box(low); right.style.width = 400; var line = Box(right, true); line.style.justifyContent = Justify.SpaceBetween; line.style.alignItems = Align.FlexEnd; var word = Box(line, true); foreach (char ch in "Chargement") { var c = Word(ch.ToString(), 38, Color.white, 3); c.style.marginRight = 4; word.Add(c); letters.Add(c); }
            percent = Word("0", 38, Palette.Hex("FFD978"), 3); line.Add(percent);
            var bar = Box(right); bar.style.height = 24; bar.style.marginTop = 4; Relief.Clay(bar, Palette.Hex("6B452D"), 15); bar.style.height = 30; bar.style.paddingLeft = bar.style.paddingRight = 5; bar.style.justifyContent = Justify.Center;
            fill = Box(bar); fill.style.height = 20; fill.style.minWidth = 20; fill.style.width = 0; Relief.Clay(fill, Palette.Hex("E03024"), 10);
            veil = Box(root); Fit(veil); veil.generateVisualContent += x => { if (lace > 0) Ui.Lace(x, veil.contentRect, veil.contentRect.center, lace, ink); };
        }

        /// Une image posée à l'écran ; uv : la partie de la photo à montrer.
        internal static void Quad(MeshGenerationContext x, Texture2D t, Rect r, Rect uv, Color c)
        {
            if (!t || c.a <= .002f) return; var m = x.Allocate(4, 6, t); Vertex V(float px, float py, float u, float v) => new() { position = new Vector3(px, py, Vertex.nearZ), uv = new Vector2(u, v), tint = c };
            m.SetNextVertex(V(r.xMin, r.yMin, uv.xMin, uv.yMax)); m.SetNextVertex(V(r.xMax, r.yMin, uv.xMax, uv.yMax)); m.SetNextVertex(V(r.xMax, r.yMax, uv.xMax, uv.yMin)); m.SetNextVertex(V(r.xMin, r.yMax, uv.xMin, uv.yMin)); foreach (ushort i in new ushort[] { 0, 1, 2, 2, 3, 0 }) m.SetNextIndex(i);
        }
        void Draw(MeshGenerationContext x)
        {
            var r = scene.contentRect; if (r.width < 1) return; float W = r.width, S = r.height / 720, horizon = 432 * S;
            // le mur défile doucement, et change de repas pendant que ce repas se prépare
            float h = 492 * S, period = h * 2, off = Mathf.Repeat(time * 130 * S / period, 1), day = Mathf.Clamp(Shown * 4.4f - .7f, 0, 3); int a = Mathf.Min(2, (int)day); var from = new Rect(off, 0, W / period, 1); var at = new Rect(0, horizon - h + 6 * S, W, h); float mix = Mathf.SmoothStep(0, 1, (day - a - .55f) / .45f); Quad(x, walls[a], at, from, Color.white); Quad(x, walls[a + 1], at, from, new Color(1, 1, 1, mix));
            float night = Mathf.Clamp01(day - 2.2f) * .3f; var light = Color.Lerp(Color.white, Palette.Hex("8C9AD8"), night); float th = 300 * S, tp = th * 4; Quad(x, table, new Rect(0, horizon, W, th), new Rect(Mathf.Repeat(time * 560 * S / tp, 1), 0, W / tp, 1), light); Quad(x, soft, new Rect(-W * .2f, horizon - 14 * S, W * 1.4f, 28 * S), new Rect(.5f, 0, .01f, 1), new Color(.12f, .06f, .03f, .55f));
            // la course : Anis en tête, la fourmi et la souris derrière
            float run = W * .5f + 205 * S + dash * dash * W * 1.5f, sway = Mathf.Sin(time * 1.3f); Runner(x, mouse, run - (560 + sway * 26) * S, 560 * S, 258 * S, 19, light); Runner(x, ant, run - (312 + Mathf.Sin(time * 1.7f + 1) * 22) * S, 545 * S, 290 * S, 21, light);
            for (int i = 0; i < 20; i++) { float u = Mathf.Repeat(time * 1.6f + i / 20f, 1), k = (.3f + u * 1.1f) * 62 * S; Quad(x, soft, new Rect(run - 60 * S - u * 250 * S - k / 2, 556 * S - u * 26 * S - k / 2 + Mathf.Sin(i * 2.4f) * 8 * S, k, k), new Rect(0, 0, 1, 1), new Color(1, .97f, .92f, .3f * (1 - u))); }
            Runner(x, anis, run, 566 * S, 330 * S, 22 + dash * 14, light);
            for (int i = 0; i < 30; i++) { float u = Mathf.Repeat(time * .95f + i / 30f, 1), k = (.3f + u) * 80 * S; Quad(x, soft, new Rect(run + (118 - u * 330) * S - k / 2, (330 - u * 95 + Mathf.Sin(u * 11 - time * 3) * 9 * u) * S - k / 2, k, k), new Rect(0, 0, 1, 1), new Color(.55f, .63f, .74f, .36f * (1 - u) * Mathf.Clamp01(u * 8))); }
        }
        /// foot : où se posent les pieds ; size : côté de l'image ; pace : images par seconde.
        void Runner(MeshGenerationContext x, Texture2D t, float cx, float foot, float size, float pace, Color c)
        {
            Quad(x, soft, new Rect(cx - size * .36f, foot - size * .06f, size * .72f, size * .12f), new Rect(0, 0, 1, 1), new Color(.08f, .04f, .02f, .62f)); int f = (int)(time * pace * 2) % Frames; const float e = .001f; Quad(x, t, new Rect(cx - size / 2, foot - size * (1 - Foot), size, size), new Rect(f % 4 * .25f + e, .75f - f / 4 * .25f + e, .25f - e * 2, .25f - e * 2), c);
        }

        /// Referme l'écran : Anis file, le napperon passe, puis s'ouvre sur le menu. next est appelé quand tout est caché.
        public void Close(Color c, System.Action next) { ink = c; then = next; closing = true; }

        void Update()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); time += dt; Shown = Mathf.MoveTowards(Shown, Goal, dt * .5f); if (!opened) scene.MarkDirtyRepaint();
            fill.style.width = Length.Percent(Shown * 100); percent.Set(Mathf.RoundToInt(Shown * 100).ToString());
            for (int i = 0; i < letters.Count; i++) letters[i].style.translate = new Translate(0, -8 * Mathf.Pow(Mathf.Max(0, Mathf.Sin(time * 4 - i * .42f)), 3));
            if (!closing) return; dash += dt * 1.5f; if (dash < .55f) return; lace = Mathf.MoveTowards(lace, opened ? 0 : 1, dt / .4f); veil.MarkDirtyRepaint();
            if (!opened && lace >= 1) { opened = true; scene.style.display = DisplayStyle.None; then?.Invoke(); } else if (opened && lace <= 0) Destroy(gameObject);
        }
        void OnDestroy() { Application.runInBackground = Prefs.Web; if (Panel) Destroy(Panel); if (soft) Destroy(soft); foreach (var t in walls) if (t) Resources.UnloadAsset(t); foreach (var t in new[] { table, anis, ant, mouse }) if (t) Resources.UnloadAsset(t); }
    }
}
