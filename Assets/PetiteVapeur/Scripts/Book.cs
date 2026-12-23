using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    /// Le carnet de recettes en vrai volume : il se couche, s'ouvre sur ses deux charnières et ses feuilles se courbent en tournant.
    /// Repère du livre fermé et debout : x vers la droite, y le long du dos, z vers l'arrière.
    public class Book
    {
        public const float W = 2.7f, H = 3.5f, D = .46f; const float Paper = 2.56f, Wide = 2.86f, Tall = 3.36f, Low = (H - Tall) / 2, Gutter = -W / 2 - .02f - D / 2, Bed = D / 2 - .035f, Thick = .39f, Curl = .15f; const int N = 30;
        /// Planche imprimée par l'interface : une colonne par recette ; pages de gauche, pages de droite, onglets.
        public const int PageW = 442, PageH = 519, TabH = 60; public static readonly int SheetW = PageW * Levels.All.Length, SheetH = PageH * 2 + TabH;
        static readonly Vector3 Stand = new(.12f, .3f, -3.9f), Lie = new(-Gutter, .29f, -7.2f); static readonly Quaternion StandQ = Quaternion.Euler(8, 17, 6), LieQ = Quaternion.Euler(90, 0, 0);

        public readonly Transform root, front; readonly Material cloth; float hop; public void Dye(Color c) => cloth.color = c; public void Hop() => hop = 1; readonly Transform spine, cover, tabs; readonly Material print, edge; readonly Leaf left, right; readonly Leaf[] turn = new Leaf[3]; readonly int pages = Levels.All.Length;
        float open = -1, t = 1; int from, to; public int Page => to; public bool Turning => t < 1; public float Open => Mathf.Max(0, open);
        class Leaf { public Mesh mesh; public GameObject go; public readonly List<Vector3> v = new(), n = new(); public readonly List<Vector2> uv = new(); public readonly List<int> a = new(), b = new(); }

        public Book(Transform parent)
        {
            root = Models.Node("Livre", parent); cloth = new Material(Art.Cloth); print = new Material(Art.Paper) { color = Color.white }; print.SetFloat("_Smoothness", .12f);
            var lines = new Texture2D(1, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; for (int i = 0; i < 64; i++) lines.SetPixel(0, i, Color.Lerp(Palette.Hex("EADDBF"), Palette.Hex("A8946E"), Mathf.PerlinNoise(i * .83f, 3) * .9f)); lines.Apply(); edge = new Material(Art.Paper) { color = Color.white }; edge.SetTexture("_BaseMap", lines);
            Kitchen.Block(root, cloth, new Vector3(0, H / 2, D / 2), new Vector3(W, H, .07f), .02f);
            spine = Models.Node("Dos", root, new Vector3(-W / 2 - .02f, 0, D / 2)); Kitchen.Block(spine, cloth, new Vector3(0, H / 2, -D / 2), new Vector3(.1f, H, D + .07f), .045f); foreach (float y in new[] { .5f, H - .5f }) Kitchen.Block(spine, Art.Brass, new Vector3(-.01f, y, -D / 2), new Vector3(.1f, .09f, D + .1f), .03f);
            cover = Models.Node("Couverture", spine, new Vector3(0, 0, -D)); front = Models.Node("Plat", cover, new Vector3(W / 2 + .02f, 0, D / 2)); Kitchen.Block(front, cloth, new Vector3(0, H / 2, -D / 2), new Vector3(W, H, .07f), .02f);
            left = Make("Pages lues", cover); right = Make("Pages à lire", root); for (int i = 0; i < 3; i++) { turn[i] = Make("Feuille", root); turn[i].go.SetActive(false); }
            tabs = Models.Node("Onglets", root); for (int i = 0; i < pages; i++) { var l = Make("Onglet", tabs); float y = H - .85f - i * .62f, x0 = Gutter + Wide - .22f, x1 = Gutter + Wide + .4f; float s = TabH; var uv = Cell(i * PageW, PageH * 2, s, s); Quad(l, new Vector3(x0, y, 0), new Vector3(x1 - x0, 0, 0), new Vector3(0, .52f, 0), Vector3.back, uv); Upload(l); }
        }
        Leaf Make(string name, Transform p) { var l = new Leaf { mesh = new Mesh { name = name } }; l.mesh.MarkDynamic(); l.go = Models.Part(p, l.mesh, print, default, Vector3.one).gameObject; l.go.GetComponent<Renderer>().sharedMaterials = new[] { print, edge }; return l; }
        public void Print(Texture sheet) => print.SetTexture("_BaseMap", sheet);
        static Rect Cell(float x, float y, float w, float h) => new(x / SheetW, 1 - (y + h) / SheetH, w / SheetW, h / SheetH);
        static Rect Side(int page, bool isLeft) => Cell(page * PageW, isLeft ? 0 : PageH, PageW, PageH);

        // ---------- pages ----------
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        static float S(int i, float w) => w * Mathf.Pow(i / (float)N, 1.7f); // plus de points près de la reliure
        /// Pente de la page posée, à la distance s de la reliure, sur une pile d'épaisseur h.
        static float Slope(float s, float h) => Mathf.Atan(h / Curl * Mathf.Exp(-s / Curl));
        static Vector2[] Rest(float h, float o, float w) // o : 0 bloc fermé et droit, 1 page posée dans le livre ouvert
        {
            var p = new Vector2[N + 1]; var q = Vector2.zero; for (int i = 0; i <= N; i++) { if (i > 0) { float s0 = S(i - 1, w), s1 = S(i, w), a = Slope((s0 + s1) / 2, h); q += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (s1 - s0); } p[i] = q; }
            for (int i = 0; i <= N; i++) p[i] = Vector2.Lerp(new Vector2(S(i, w), h), p[i], o); return p;
        }
        static Vector2[] Bend(float k, float hr, float hl, int way)
        {
            var p = new Vector2[N + 1]; var q = Vector2.zero; float e = Ease(k), lift = Mathf.Sin(k * Mathf.PI) * 1.25f * way;
            for (int i = 0; i <= N; i++)
            {
                if (i > 0) { float s0 = S(i - 1, Wide), s1 = S(i, Wide), s = (s0 + s1) / 2, lo = Slope(s, hr), hi = Mathf.PI - Slope(s, hl), a = Mathf.Clamp(Mathf.Lerp(lo, hi, e) + lift * (Mathf.Pow(s / Wide, 1.4f) - .12f), lo, hi); q += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (s1 - s0); }
                p[i] = q;
            }
            return p;
        }
        static void Clear(Leaf l) { l.v.Clear(); l.n.Clear(); l.uv.Clear(); l.a.Clear(); l.b.Clear(); }
        static void Upload(Leaf l) { l.mesh.Clear(); l.mesh.SetVertices(l.v); l.mesh.SetNormals(l.n); l.mesh.SetUVs(0, l.uv); l.mesh.subMeshCount = 2; l.mesh.SetTriangles(l.a, 0); l.mesh.SetTriangles(l.b, 1); l.mesh.RecalculateBounds(); l.mesh.RecalculateTangents(); }
        static void Tri(Leaf l, List<int> to, int a, int b, int c) { bool ok = Vector3.Dot(Vector3.Cross(l.v[b] - l.v[a], l.v[c] - l.v[a]), l.n[a] + l.n[b] + l.n[c]) >= 0; to.Add(a); to.Add(ok ? b : c); to.Add(ok ? c : b); }
        static void Quad(Leaf l, Vector3 o, Vector3 x, Vector3 y, Vector3 n, Rect r, bool side = false) { int k = l.v.Count; for (int i = 0; i < 4; i++) { l.v.Add(o + x * (i & 1) + y * (i >> 1)); l.n.Add(n); l.uv.Add(new Vector2(r.x + r.width * (i & 1), r.y + r.height * (i >> 1))); } Tri(l, side ? l.b : l.a, k, k + 1, k + 2); Tri(l, side ? l.b : l.a, k + 1, k + 3, k + 2); }
        /// Une face imprimée le long de la courbe. at : place d'un point (distance, hauteur) ; flip : la reliure est à droite de l'image.
        static void Face(Leaf l, Vector2[] c, System.Func<Vector2, Vector3> at, Rect r, bool flip, float sign)
        {
            int k = l.v.Count; for (int i = 0; i <= N; i++)
            {
                var d = c[Mathf.Min(N, i + 1)] - c[Mathf.Max(0, i - 1)]; var o = at(Vector2.zero); var n = (at(new Vector2(-d.y, d.x)) - o).normalized * sign; float u = Mathf.Pow(i / (float)N, 1.7f); if (flip) u = 1 - u;
                for (int j = 0; j < 2; j++) { l.v.Add(at(c[i]) + Vector3.up * (Low + j * Tall)); l.n.Add(n); l.uv.Add(new Vector2(r.x + r.width * u, r.y + r.height * j)); }
            }
            for (int i = 0; i < N; i++) { Tri(l, l.a, k + i * 2, k + i * 2 + 1, k + i * 2 + 2); Tri(l, l.a, k + i * 2 + 1, k + i * 2 + 3, k + i * 2 + 2); }
        }
        /// Pile de pages : dessus imprimé, tranches rayées.
        static void Pile(Leaf l, Vector2[] c, System.Func<Vector2, Vector3> at, Rect r, bool flip)
        {
            Clear(l); Face(l, c, at, r, flip, 1); for (int j = 0; j < 2; j++)
            {
                int k = l.v.Count; for (int i = 0; i <= N; i++) for (int m = 0; m < 2; m++) { l.v.Add(at(new Vector2(c[i].x, m == 0 ? 0 : c[i].y)) + Vector3.up * (Low + j * Tall)); l.n.Add(j == 0 ? Vector3.down : Vector3.up); l.uv.Add(new Vector2(0, m == 0 ? 0 : c[i].y * 3)); }
                for (int i = 0; i < N; i++) { Tri(l, l.b, k + i * 2, k + i * 2 + 1, k + i * 2 + 2); Tri(l, l.b, k + i * 2 + 1, k + i * 2 + 3, k + i * 2 + 2); }
            }
            var a = at(new Vector2(c[N].x, 0)); var h = at(new Vector2(c[N].x, c[N].y)) - a; var side = (at(Vector2.right) - at(Vector2.zero)).normalized; int q = l.v.Count; for (int i = 0; i < 4; i++) { l.v.Add(a + Vector3.up * (Low + (i & 1) * Tall) + h * (i >> 1)); l.n.Add(side); l.uv.Add(new Vector2(0, (i >> 1) * c[N].y * 3)); } Tri(l, l.b, q, q + 1, q + 2); Tri(l, l.b, q + 1, q + 3, q + 2); Upload(l);
        }

        // ---------- mouvement ----------
        /// Épaisseur de pages à droite quand on lit la page p.
        float Right(float p) => Mathf.Lerp(.3f, .1f, p / (pages - 1));
        public void Set(int page, bool isOpen) { from = to = page; t = 1; open = isOpen ? 1 : 0; Pose(); }
        public void Go(int page) { from = to; to = page; t = 0; Pose(); }
        public void Finish() { if (!Turning) return; t = 1; Pose(); }
        /// Avance l'ouverture et la feuille qui tourne.
        public void Step(float dt, bool reading)
        {
            float o = Mathf.MoveTowards(open, reading ? 1 : 0, dt / 1.25f); bool move = o != open || Turning || hop > 0; hop = Mathf.Max(0, hop - dt * 3.2f); open = o; if (Turning) t = Mathf.Min(1, t + dt / (.62f + .14f * (Mathf.Abs(to - from) - 1))); if (move) Pose();
        }
        void Pose()
        {
            float lay = Ease(open / .7f), o = Ease((open - .3f) / .7f); root.localPosition = Vector3.Lerp(Stand, Lie, lay) + Vector3.up * (Mathf.Sin(lay * Mathf.PI) * .35f + Mathf.Sin(hop * Mathf.PI) * .16f); root.localRotation = Quaternion.Slerp(StandQ, LieQ, lay) * Quaternion.Euler(0, Mathf.Sin(hop * Mathf.PI) * -14, 0);
            spine.localRotation = Quaternion.Euler(0, 90 * o, 0); cover.localRotation = Quaternion.Euler(0, 90 * o, 0); float page = Mathf.Lerp(from, to, Ease(t)), hr = Right(page), w = Mathf.Lerp(Paper, Wide, o), tr = Mathf.Lerp(Thick, hr, o), tl = Mathf.Lerp(.002f, Thick - hr, o);
            int lo = Turning ? Mathf.Min(from, to) : to, hi = Turning ? Mathf.Max(from, to) : to; float x0 = Mathf.Lerp(-W / 2 + .05f, Gutter, o), l0 = Mathf.Lerp(.09f, -D / 2, o);
            Pile(right, Rest(tr, o, w), p => new Vector3(x0 + p.x, 0, Bed - p.y), Side(hi, false), false); left.go.SetActive(o > .02f); if (o > .02f) Pile(left, Rest(tl, o, w), p => new Vector3(l0 + p.x, 0, .035f + p.y), Side(lo, true), true);
            tabs.gameObject.SetActive(o > .6f); tabs.localScale = Vector3.one; tabs.localPosition = new Vector3((o - 1) * 1.2f, 0, Bed - .045f);
            int count = Turning ? hi - lo : 0, way = to > from ? 1 : -1; for (int i = 0; i < 3; i++)
            {
                var f = turn[i]; f.go.SetActive(i < count); if (i >= count) continue; int order = way > 0 ? i : count - 1 - i; float late = order * .16f, k = Mathf.Clamp01((t * (1 + (count - 1) * .16f) - late)); if (way < 0) k = 1 - k;
                var c = Bend(k, hr, Thick - hr, way); float up = .006f + .004f * (k < .5f ? count - i : i + 1); Vector3 At(Vector2 p) => new(Gutter + p.x, 0, Bed - p.y - up); Clear(f); Face(f, c, At, Side(lo + i, false), false, 1); Face(f, c, At, Side(lo + i + 1, true), true, -1); Upload(f);
            }
        }

        /// Point de la planche imprimée sous un rayon (souris) ; faux en dehors du livre ouvert.
        public bool Hit(Ray ray, out Vector2 at)
        {
            at = default; if (open < 1) return false; var a = root.InverseTransformPoint(ray.origin); var d = root.InverseTransformDirection(ray.direction); if (d.z < .05f) return false;
            Vector3 On(float h) => a + d * ((Bed - h - a.z) / d.z); var tab = On(.045f); for (int i = 0; i < pages; i++) { float y = H - .85f - i * .62f; if (tab.x > Gutter + Wide - .02f && tab.x < Gutter + Wide + .4f && tab.y > y && tab.y < y + .52f) { at = new Vector2(i * PageW + 30, PageH * 2 + 30); return true; } }
            bool isLeft = On(.2f).x < Gutter; float r = Right(to); var p = On(isLeft ? Thick - r : r); float u = Mathf.Abs(p.x - Gutter) / (Wide - .06f), v = 1 - (p.y - Low) / Tall; if (u > 1 || v < 0 || v > 1) return false; at = new Vector2(to * PageW + (isLeft ? 1 - u : u) * PageW, (isLeft ? 0 : PageH) + v * PageH); return true;
        }
        /// Point du monde sur la page de droite (u, v depuis le coin haut gauche).
        public Vector3 Spot(float u, float v) => root.TransformPoint(new Vector3(Gutter + u * Wide, Low + (1 - v) * Tall, Bed - Right(to) - .05f));
    }
}
