using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    public enum Tool { Plate, Lamp, Crank }

    /// Un niveau : plusieurs tables à la suite, chacune avec sa lampe et ses mécanismes.
    /// La silhouette de chaque ustensile est projetée depuis la lampe sur le mur (z = 0). Quand l'ombre d'un plateau est juste,
    /// des planches sortent du mur le long de cette ombre : c'est là, et seulement là, qu'Anis peut marcher.
    public class Stage
    {
        public const float Pitch = 15.6f, Edge = 7, Lane = -.32f, Dx = .05f, Reach = 2.1f, Climb = .385f;
        public static readonly Vector3 Lamp = new(0, .62f, -9);
        const int N = 345, Mid = 172, Step = 312; // colonnes d'une table, colonne du centre, colonnes entre deux tables

        public class Plate
        {
            public Tool tool; public Transform tr; public Stand s; public int table, index, notch, count; public float angle, clock, grow, joy; public Vector3 at; public bool built, busy;
            public Transform path; public Transform[] planks; public Transform[][] sets; public Transform dial, rise; // planches du chemin, cadran du minuteur, étagère et ses tiges
            public bool run; public float dip; public Transform[] slabs, pans, chains; public Transform load, stream; public Renderer[][] casts; public Light glow; public float Y(int j) => s.Weighs ? s.PadY(j, angle) + (j == 0 ? dip : -dip) : angle; public bool Busy => busy && !run; public Make Make => tool == Tool.Plate ? s.make : Make.Turn; public bool Slides => tool == Tool.Plate && s.Slides; public int Bowls => s.Pile(notch); public Transform slab, lever; public float hold, shift; public readonly List<Transform> pile = new(); public Transform pour; // coulée de caramel
            /// Angle du plateau, ou taille du pain ou du sucre, à ce cran.
            public float Goal(int n) => s.make == Make.Toast ? s.high : s.make == Make.Bowl ? Stand.Step(s.Pile(n)) : s.Weighs ? s.Pile(n) : s.make switch { Make.Turn or Make.Spin => -n * 45, Make.Syrup => -n * 120, Make.Mirror => -n * 180, Make.Bread or Make.Sugar => s.Size(n), _ => 0 };
        }
        /// Le repas de ce niveau : il décide de la nourriture qui sort du mur.
        public int Mood => Mathf.Max(0, System.Array.IndexOf(Levels.All, L)) % Theme.All.Length;
        public readonly Level L; public readonly List<Plate> plates = new(), tools = new(); readonly List<float>[][] cols, fix; public readonly List<Gadget> gadgets = new();
        /// Une planche vient de sortir (sa position, son rang) ; un chemin est fini ou se défait ; un minuteur sonne.
        public System.Action<Vector3, int> OnPlank; public System.Action<Plate, bool> OnPath; public System.Action<Plate> OnRing;

        public Stage(Level l)
        {
            L = l; cols = new List<float>[l.tables.Length][]; fix = new List<float>[l.tables.Length][]; int which = System.Array.IndexOf(Levels.All, l); if (which >= 0) for (int k = 0; k < l.tables.Length; k++) gadgets.AddRange(Gadget.For(which, k));
            for (int k = 0; k < l.tables.Length; k++)
            {
                var t = l.tables[k]; float ox = k * Pitch;
                for (int i = 0; i < t.Tools; i++)
                {
                    int n = t.start[i]; var p = new Plate { table = k, index = i, notch = n, count = t.Count(i) };
                    if (i < t.stands.Length) { p.s = t.stands[i]; p.angle = p.Goal(n); p.at = new Vector3(ox + p.s.x, 0, p.s.z); if (p.s.apart) p.at = new Vector3(ox + p.s.px, 0, p.s.pz); p.built = p.Make == Make.Toast; if (p.Make == Make.Spin) p.run = p.busy = true; plates.Add(p); }
                    else if (t.lamp != null && i == t.stands.Length) { p.tool = Tool.Lamp; p.angle = t.lamp[n]; p.at = new Vector3(ox + p.angle, 0, Lamp.z); }
                    else { p.tool = Tool.Crank; p.angle = t.lift[n]; p.at = new Vector3(ox + 4.4f, 0, -4.3f); }
                    tools.Add(p);
                }
                Cast(k);
            }
        }
        Plate Find(int k, Tool t) { foreach (var p in tools) if (p.table == k && p.tool == t) return p; return null; }
        /// Où se trouve la lampe sur son rail, à cette table.
        public float LampX(int k) => k < L.tables.Length ? Find(k, Tool.Lamp)?.angle ?? 0 : 0;
        public int Zone(float x) => Mathf.Clamp(Mathf.RoundToInt(x / Pitch), 0, L.tables.Length - 1);

        // ---------- ombres ----------
        static IEnumerable<Vector3> Hull(Stand s, float[] p, int notch) { if (s.Swells) { var k = s.Scale(s.Size(notch)); foreach (var h in Hull(p)) yield return Vector3.Scale(h - Vector3.up * .1f, k) + Vector3.up * .1f; yield break; } var q = Quaternion.Euler(0, -45 * s.Facing(notch), 0); foreach (var h in Hull(p)) yield return q * h; }
        static IEnumerable<Vector3> Hull(float[] p)
        {
            if (p.Length == 4) { for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6; var q = new Vector3(p[0] + p[2] * Mathf.Cos(a), .1f, p[1] + p[2] * Mathf.Sin(a)); yield return q; q.y = p[3]; yield return q; } yield break; }
            for (int e = 0; e < 6; e += 3) for (int c = 0; c < 8; c++) yield return new Vector3(p[e] + ((c & 1) == 0 ? -.05f : .05f), p[e + 1] + ((c & 2) == 0 ? -.05f : .05f), p[e + 2] + ((c & 4) == 0 ? -.05f : .05f));
        }
        /// Ombre d'une pièce sur le mur, colonne par colonne, quand son plateau est bien tourné et la lampe à sa place.
        static void Shade(Table t, Stand st, float[] part, System.Action<int, float> hit, int notch = 0)
        {
            var q = new List<Vector2>(); float lo = 99, hi = -99; var lamp = Lamp + Vector3.right * t.LampHome;
            foreach (var h in Hull(st, part, notch)) { var w = h + new Vector3(st.x, 0, st.z) - lamp; float m = -lamp.z / w.z; var a = new Vector2(lamp.x + w.x * m, lamp.y + w.y * m); q.Add(a); lo = Mathf.Min(lo, a.x); hi = Mathf.Max(hi, a.x); }
            for (int i = Mathf.Max(Mid - 140, Mathf.CeilToInt(lo / Dx) + Mid); i <= Mid + 140 && (i - Mid) * Dx <= hi; i++)
            {
                float x = (i - Mid) * Dx, y = -9; foreach (var a in q) if (a.x <= x) foreach (var b in q) if (b.x >= x) y = Mathf.Max(y, b.x - a.x < 1e-6f ? a.y : a.y + (b.y - a.y) * (x - a.x) / (b.x - a.x)); if (y > .02f) hit(i, y);
            }
        }
        /// Hauteurs où l'on peut marcher le long du mur de la table k : les étagères, et le chemin de chaque plateau bien réglé.
        /// built : un bit par plateau réglé ; secret : un bit par plateau tourné vers son second chemin ; lift : hauteur de l'étagère à manivelle (négative : en mouvement, on ne peut pas y monter).
        public static List<float>[] Spans(Level l, int k, int built, float lift, int secret = 0)
        {
            var c = new List<float>[N]; for (int i = 0; i < N; i++) c[i] = new List<float>(2); var t = l.tables[k];
            for (int s = 0; s < t.stands.Length; s++) { var d = t.stands[s]; if (d.Slides) { if ((built >> s & 1) == 1) { if (d.Weighs) { for (int j = 0; j < 2; j++) Shelf(d.Left(j), d.Right(j), d.PadY(j, d.right)); continue; } if (d.make == Make.Toast) Shelf(d.From, d.To, d.low); Shelf(d.From, d.To, d.make == Make.Toast ? d.high : Stand.Step(d.right)); } continue; } bool alt = (secret >> s & 1) == 1; if (alt || (built >> s & 1) == 1) foreach (var part in d.Shape(alt ? d.alt : 0)) Shade(t, t.stands[s], part, (i, y) => c[i].Add(y), alt ? t.stands[s].alt : 0); }
            void Shelf(float a, float b, float y) { if (y > 0) for (int i = 0; i < N; i++) if ((i - Mid) * Dx >= a - .001f && (i - Mid) * Dx <= b + .001f) c[i].Add(y); }
            for (int i = 0; i < t.shelves.Length; i++) Shelf(t.shelves[i][0], t.shelves[i][1], t.lift != null && i == t.crank ? lift : t.shelves[i][2]); if (k < l.tables.Length - 1) Shelf(Edge, 8.6f, t.shelves[0][2]); if (k > 0) Shelf(-8.6f, -Edge, l.tables[k - 1].shelves[0][2]); return c;
        }
        /// Réglage qui mène à un sucre du mur : le chemin principal, ou le second chemin d'un seul plateau. Rend le plateau concerné (-1 : aucun), ou -2 si rien n'y mène.
        public static int Secret(Level l, int k, float x, float y) { if (Route(l, k, Solved(l, k), x, y, walk: true) != null) return -1; var t = l.tables[k]; for (int s = 0; s < t.stands.Length; s++) if (t.stands[s].alt > 0 && Route(l, k, Around(l, k, s), x, y) != null) return s; return Route(l, k, Solved(l, k), x, y) != null ? -1 : -2; }
        public static List<float>[] Around(Level l, int k, int s) => s < 0 ? Solved(l, k) : Spans(l, k, ~(1 << s), l.tables[k].lift?[0] ?? 0, 1 << s);
        /// La table entièrement résolue.
        public static List<float>[] Solved(Level l, int k) => Spans(l, k, ~0, l.tables[k].lift?[0] ?? 0);
        /// Combien de fois souffler sur chaque mécanisme pour tout mettre au cran 0, au plus court ; null si c'est impossible. L'ordre ne compte pas.
        public static int[] Plan(Table t, int[] from, int secret = -1) { var o = Steps(t, from, secret); if (o == null) return null; var n = new int[t.Tools]; foreach (int i in o) n[i]++; return n; }
        /// Le même réglage, geste après geste : avec la cire, l'ordre compte.
        public static List<int> Steps(Table t, int[] from, int secret = -1)
        {
            if (secret >= 0) { from = (int[])from.Clone(); from[secret] -= t.stands[secret].alt; } 
            int n = t.Tools; int Key(int[] s) { int k = 0; for (int i = 0; i < n; i++) k = k * 8 + s[i]; return k; } bool End(int[] s) { if (secret < 0) return t.Done(s); foreach (int v in s) if (v != 0) return false; return true; }
            var seen = new HashSet<int>(); var q = new Queue<(int[] s, List<int> way)>(); var a = new int[n]; for (int i = 0; i < n; i++) a[i] = (from[i] % t.Count(i) + t.Count(i)) % t.Count(i); q.Enqueue((a, new List<int>())); seen.Add(Key(a));
            while (q.Count > 0)
            {
                var (s, way) = q.Dequeue(); if (End(s)) return way;
                for (int i = 0; i < n; i++) { var u = t.After(s, i); if (u == null || !seen.Add(Key(u))) continue; q.Enqueue((u, new List<int>(way) { i })); }
            }
            return null;
        }
        static bool Top(List<float>[] c, int i, float y, out float t) { t = 0; if (i < 0 || i >= N) return false; bool ok = Mathf.Abs(i - Mid) <= 140; foreach (var h in c[i]) if (h <= y + Climb && (h > t || !ok)) { t = h; ok = true; } return ok; }
        /// Un pas d'une colonne. Vrai si l'on passe ; t = nouvelle hauteur (plus basse que y - Climb : on tombe).
        static bool Pass(List<float>[] c, int i, int d, float y, out float t)
        {
            if (!Top(c, i + d, y, out t)) return false; if (t - y <= .09f || Top(c, i + 2 * d, t, out float u) && u - t <= .08f) return true;
            bool ok = y < .09f && Mathf.Abs(i + d - Mid) <= 140; t = 0; foreach (var h in c[i + d]) if (h <= y + .09f && h >= y - .09f && (h > t || !ok)) { t = h; ok = true; } return ok; // trop raide : on reste au même niveau, dessous
        }
        /// Change dès qu'un chemin apparaît, disparaît ou bouge. Fixed : les chemins sans les marches des défis.
        public int Version { get; private set; } public List<float>[] Fixed(int k) => fix[k];
        /// Tous les mécanismes de la table sont au bon cran.
        public bool Ready(int k) { foreach (var p in tools) if (p.table == k && (p.busy || p.tool == Tool.Plate && !p.built)) return false; return L.tables[k].Done(State(k)); }
        /// Crans de tous les mécanismes de la table.
        public int[] State(int k) { var o = new List<int>(); foreach (var p in tools) if (p.table == k) o.Add((p.notch % p.count + p.count) % p.count); return o.ToArray(); }
        /// La cire liée à ce plateau ; peut-elle figer son ombre maintenant ?
        public Plate WaxOf(Plate p) => p != null && p.tool == Tool.Plate && L.tables[p.table].wax == p.index + 1 ? tools.Find(o => o.table == p.table && o.index == p.index + 1) : null;
        public bool Waxes(Plate p) => WaxOf(p) is { } w && p.built && !p.busy && L.tables[p.table].After(State(p.table), w.index) != null;
        /// Couleur que le sirop donne à la lumière de cette table.
        public Color? Tint(int k) { foreach (var p in plates) if (p.table == k && p.Make == Make.Syrup) return Palette.Hex(Food.Syrups[(p.notch % 3 + 3) % 3]); return null; }
        void Cast(int k) { int m = 0, a = 0; foreach (var p in plates) if (p.table == k && p.built && !p.Slides) { if (p.notch == 0) m |= 1 << p.index; else a |= 1 << p.index; } var c = Find(k, Tool.Crank); Version++; fix[k] = Spans(L, k, m, c == null ? 0 : c.busy ? -1 : c.angle, a); foreach (var p in plates) if (p.table == k && p.Slides && (p.Make == Make.Toast || !p.busy)) for (int j = 0; j < p.s.Pads; j++) if (p.Y(j) > 0) for (int i = 0; i < N; i++) if ((i - Mid) * Dx >= p.s.Left(j) - .001f && (i - Mid) * Dx <= p.s.Right(j) + .001f) fix[k][i].Add(p.Y(j)); Merge(k); }
        // ---------- l'ascenseur ----------
        /// Le pain sous les pieds d'Anis, s'il y en a un ; Riding : il est en train de bouger.
        public bool Riding { get; private set; }
        public Plate Lifter(Vector3 f) { int k = Zone(f.x); float x = f.x - k * Pitch; if (f.y > .05f && f.z > -.7f) foreach (var p in plates) if (p.Make == Make.Toast && p.table == k && x >= p.s.From - .03f && x <= p.s.To + .03f && Mathf.Abs(f.y - p.angle) < .09f) return p; return null; }
        /// Le pain bouge : Anis monte ou descend avec lui.
        public bool Heave(ref Vector3 f, float dt) { bool was = Riding; Riding = false; foreach (var p in plates) if (p.s.Weighs && p.shift != 0) for (int j = 0; j < 2; j++) { var q = f; q.y += j == 0 ? p.shift : -p.shift; if (On(p, j, q)) { f.y = p.Y(j); was = true; } } foreach (var p in plates) if (p.Make == Make.Toast && p.shift != 0) { var q = f; q.y += p.shift; if (Lifter(q) == p) { f.y = p.angle; Riding = true; } } return Riding || was; }
        /// Anis se tient sur ce plateau de la balance : elle pèse, il descend un peu.
        static bool On(Plate p, int j, Vector3 f) { float x = f.x - p.table * Pitch; return f.y > .05f && f.z > -.7f && x >= p.s.Left(j) - .03f && x <= p.s.Right(j) + .03f && Mathf.Abs(f.y - p.Y(j)) < .09f; } Vector3 stood; const float Sag = .1f;
        /// Grille-pain d'une table, de gauche à droite.
        public List<Plate> Toasters(int k) => plates.FindAll(p => p.table == k && p.Make == Make.Toast);
        /// Entre ces deux points du chemin, le pain soulève Anis.
        public static bool Rides(Vector2 a, Vector2 b) => Mathf.Abs(b.x - a.x) < .01f && b.y - a.y > .65f;
        /// Ajoute aux chemins les marches des défis.
        void Merge(int k)
        {
            var c = cols[k]; if (c == null) { c = cols[k] = new List<float>[N]; for (int i = 0; i < N; i++) c[i] = new List<float>(3); } for (int i = 0; i < N; i++) { c[i].Clear(); c[i].AddRange(fix[k][i]); }
            foreach (var g in gadgets) if (g.table == k) foreach (var l in g.ledges) if (l.Solid) for (int i = Mathf.Max(0, Mathf.RoundToInt(l.a / Dx) + Mid); i <= Mathf.Min(N - 1, Mathf.RoundToInt(l.b / Dx) + Mid); i++) c[i].Add(l.y);
        }
        /// Fait vivre les défis.
        public void Tricks(float dt) { for (int k = 0; k < cols.Length; k++) { bool hit = false; foreach (var g in gadgets) if (g.table == k) hit |= g.Tick(dt, OnPlank); if (hit) Merge(k); } }
        public Gadget Trick(Vector3 p) { foreach (var g in gadgets) if (g.Near(p)) return g; return null; }
        public bool Hidden(Vector3 p) { foreach (var g in gadgets) if (g.Hides(p)) return true; return false; }
        /// Déplacement de la louche sous les pieds d'Anis.
        public float Carry(Vector3 p) { foreach (var g in gadgets) if (g.Carry != 0 && g.table == Zone(p.x)) foreach (var l in g.ledges) if (!l.always && l.Solid || g.kind == PetiteVapeur.Trick.Ladle && l.b - l.a < .85f && l.b - l.a > .8f) if (Mathf.Abs(p.y - l.y) < .05f && p.x - g.table * Pitch > l.a - .06f && p.x - g.table * Pitch < l.b + .06f) return g.Carry; return 0; }

        // ---------- sauts ----------
        /// Élan du saut, pesanteur et allure : les mêmes nombres servent à la marche et au calcul des chemins.
        public const float Spring = 4.35f, Weight = 15.5f, Pace = 2.7f;
        /// Distance franchie par un saut qui retombe up plus haut (négative : trop haut). hard : le meilleur saut imaginable, pour prouver qu'aucune énigme ne se contourne.
        static float Range(float up, bool hard) => up > (hard ? .61f : .5f) ? -1 : Pace * (Spring + Mathf.Sqrt(Mathf.Max(0, Spring * Spring - 2 * Weight * up))) / Weight * (hard ? 1.05f : .86f) + (hard ? .25f : 0);
        /// Entre ces deux points du chemin, il faut sauter.
        public static bool Leaps(Vector2 a, Vector2 b) => Mathf.Abs(b.x - a.x) > Dx * 1.5f || b.y - a.y > Climb + .01f && !Rides(a, b);
        static bool Under(List<float>[] c, int i, float alt, out float t) { t = 0; if (i < 0 || i >= N) return false; bool ok = Mathf.Abs(i - Mid) <= 140; foreach (var h in c[i]) if (h <= alt + .02f && (h > t || !ok)) { t = h; ok = true; } return ok; }
        /// En l'air, le long du mur : alt est la vraie hauteur des pieds ; p.y devient la hauteur de ce qui est dessous. On traverse les plateformes en montant, on s'y pose en descendant.
        public void Glide(ref Vector3 p, float dx, float alt)
        {
            float want = p.x + dx; int k = Zone(want), i = Mathf.RoundToInt(want / Dx) - k * Step + Mid, d = dx > 0 ? 1 : -1; if (Under(cols[k], i, alt, out float t)) { if (t < p.y - .09f && dx != 0 && Pass(cols[k], i - d, d, p.y, out float s) && s > p.y - .09f) t = s; /* une marche qu'elle monterait à pied : elle s'y pose au lieu de passer dessous */ p.x = want; p.y = t; return; }
            k = Zone(p.x); if (Under(cols[k], Mathf.RoundToInt(p.x / Dx) - k * Step + Mid, alt, out t)) p.y = t;
        }

        /// Chemin le long du mur avec le moins de sauts possible, depuis la table, ou depuis from ; null si aucun.
        /// entry : aussi en arrivant de la table précédente, et avec les meilleurs sauts imaginables.
        public static List<Vector2> Route(Level l, int k, List<float>[] c, float x, float y, bool entry = false, Vector2? from0 = null, bool walk = false)
        {
            (int, int) Key(int i, float h) => (i, Mathf.RoundToInt(h * 1000)); var from = new Dictionary<(int, int), (int i, float y)>(); var q = new Queue<(int i, float y)>();
            void Push(int i, float h, (int, float) p) { if (from.TryAdd(Key(i, h), p)) q.Enqueue((i, h)); }
            var level = new List<(int i, float y)>(); if (from0 is Vector2 f0) Push(Mathf.RoundToInt(f0.x / Dx) + Mid, f0.y, (-1, 0)); else for (int i = Mid - 140; i <= Mid + 140; i++) Push(i, 0, (-1, 0)); if (entry && k > 0 && Top(c, Mid - 139, l.tables[k - 1].shelves[0][2], out float e)) Push(Mid - 139, e, (-1, 0));
            int gi = Mathf.RoundToInt(x / Dx) + Mid;
            while (q.Count > 0)
            {
                var n = q.Dequeue(); level.Add(n); if (n.i == gi && Mathf.Abs(n.y - y) < .02f) { var path = new List<Vector2>(); while (n.i >= 0) { path.Add(new Vector2((n.i - Mid) * Dx, n.y)); n = from[Key(n.i, n.y)]; } path.Reverse(); if (from0 == null) Foot(c, path); return Tight(c, path); }
                for (int d = -1; d < 2; d += 2) if (Pass(c, n.i, d, n.y, out float t)) Push(n.i + d, t, n);
                foreach (var s in l.tables[k].stands) if (s.make == Make.Toast && n.i == Mathf.RoundToInt((s.From + s.To) / 2 / Dx) + Mid && Mathf.Abs(n.y - s.low) < .02f && c[n.i].Exists(h => Mathf.Abs(h - s.high) < .01f)) Push(n.i, s.high, n); // au milieu du pain, elle attend qu'il saute
                if (q.Count > 0) continue; if (walk) return null; // tout ce qui s'atteint à pied est vu : on saute depuis chacun de ces points
                foreach (var a in level) for (int d = -1; d < 2; d += 2) for (int s = 0; s < 60; s++) { int j = a.i + d * s; if (j < 0 || j >= N) break; foreach (var h in c[j]) if (s * Dx <= Range(h - a.y, entry) && (entry || !Caught(c[j], h, a.y + .5f))) Push(j, h, a); } level.Clear();
            }
            return null;
        }
        /// Une plateforme un peu plus haute l'arrêterait avant.
        static bool Caught(List<float> c, float h, float max) { foreach (var o in c) if (o > h + .001f && o <= max) return true; return false; }
        /// On monte sur le chemin dans le sens où il va, sans demi-tour au pied.
        static void Foot(List<float>[] c, List<Vector2> p)
        {
            if (p.Count < 9 || p[0].y > .02f) return; int d = p[8].x > p[0].x ? 1 : -1; if ((p[1].x - p[0].x) * d > 0) return; int s = Mathf.RoundToInt(p[0].x / Dx) + Mid;
            for (int i = s; i > Mid - 140 && i < Mid + 140; i -= d)
            {
                var o = new List<Vector2> { new((i - Mid) * Dx, 0) }; int j = i; float y = 0; while (o.Count < 60 && Pass(c, j, d, y, out float t) && t >= y - .02f) { j += d; y = t; if (o.Count == 1 && y < .02f) break; var v = new Vector2((j - Mid) * Dx, y); int hit = p.FindIndex(1, q => Mathf.Abs(q.x - v.x) < .01f && Mathf.Abs(q.y - y) < .002f && q.y > .5f); if (hit > 0) { p.RemoveRange(0, hit); p.InsertRange(0, o); return; } o.Add(v); }
            }
        }
        /// Rapproche le départ et l'arrivée de chaque saut des bords du vide.
        static List<Vector2> Tight(List<float>[] c, List<Vector2> p)
        {
            var o = new List<Vector2> { p[0] }; int I(Vector2 v) => Mathf.RoundToInt(v.x / Dx) + Mid; Vector2 V(int i, float y) => new((i - Mid) * Dx, y);
            for (int n = 1; n < p.Count; n++)
            {
                if (!Leaps(p[n - 1], p[n]) || I(p[n]) == I(p[n - 1])) { o.Add(p[n]); continue; } int a = I(p[n - 1]), b = I(p[n]), d = b > a ? 1 : -1; float y = p[n - 1].y, h = p[n].y; var back = new List<Vector2> { p[n] };
                while (a + d != b && Pass(c, a, d, y, out float t) && t > y - .3f && h - t < .46f) { a += d; y = t; o.Add(V(a, y)); }
                while (b - d != a && Top(c, b - d, h, out float t) && t > h - .3f && t > .02f && Pass(c, b - d, d, t, out float u) && Mathf.Abs(u - h) < .001f) { b -= d; h = t; back.Add(V(b, h)); }
                back.Reverse(); o.AddRange(back);
            }
            return o;
        }
        public static Vector2 Exit(Table t) => new((t.shelves[0][0] + t.shelves[0][1]) / 2, t.shelves[0][2]);
        /// Éclats d'or posés le long de la bonne ombre : ils montrent où elle doit passer.
        public static Vector3[] Trail(Level l)
        {
            var o = new List<Vector3>();
            for (int k = 0; k < l.tables.Length; k++)
            {
                var e = Exit(l.tables[k]); var r = Route(l, k, Solved(l, k), e.x, e.y); if (r == null) continue; float last = -99;
                for (int n = 1; n < r.Count; n++) if (Leaps(r[n - 1], r[n])) o.Add(new Vector3((r[n - 1].x + r[n].x) / 2 + k * Pitch, (r[n - 1].y + r[n].y) / 2 + .4f, Lane)); // un éclat au-dessus de chaque vide
                foreach (var p in r) if (p.y > .3f && Mathf.Abs(p.x - last) > .85f && p.y < e.y - .05f) { last = p.x; o.Add(new Vector3(p.x + k * Pitch, p.y, Lane)); }
            }
            return o.ToArray();
        }

        // ---------- marche ----------
        /// Avance de dx le long du mur ; drop reçoit la hauteur d'arrivée s'il faut tomber (sinon -1).
        public void Along(ref Vector3 p, float dx, out float drop)
        {
            drop = -1; float want = p.x + dx; int g = Mathf.RoundToInt(p.x / Dx), to = Mathf.RoundToInt(want / Dx), d = dx > 0 ? 1 : -1;
            while (g != to)
            {
                int k = Zone(g * Dx); if (!Pass(cols[k], g - k * Step + Mid, d, p.y, out float t)) return; g += d; p.x = g * Dx; bool fall = t < p.y - Climb; if (fall) { drop = t; return; } p.y = t;
            }
            p.x = want;
        }
        /// Peut-on se tenir ici, sur la table ?
        public bool Free(Vector3 p)
        {
            int k = Zone(p.x); if (Mathf.Abs(p.x - k * Pitch) > Edge - .14f || p.z < -8.1f || p.z > Lane + .001f) return false;
            foreach (var a in tools) { if (Flat(a.at, p) < (a.tool == Tool.Plate ? a.s.apart ? .78f : 1.3f : a.tool == Tool.Crank ? .75f : .6f)) return false; if (a.tool == Tool.Plate && a.s.apart && Mathf.Abs(p.x - k * Pitch - a.s.x) < 1.35f && Mathf.Abs(p.z - a.s.z) < 1.1f) return false; } return true;
        }
        public static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        public Plate Near(Vector3 p) { Plate best = null; float m = Reach; if (p.y > .05f) return null; foreach (var a in tools) { if (a.tool == Tool.Plate && a.Make is Make.Wax or Make.Still) continue; float d = Flat(a.at, p); if (d < m) { m = d; best = a; } } return best; }
        public Table Of(Plate p) => L.tables[p.table];
        /// Ce plateau est-il relié à un autre mécanisme par une courroie ?
        public bool Linked(Plate p) { var t = Of(p); for (int j = 0; j < t.Tools; j++) if (j != p.index && t.Give(p.index, j) != 0) return true; return false; }
        /// Anis a-t-elle encore quelque chose sous les pieds ? Sinon, hauteur où elle retombe.
        public bool Holds(Vector3 p) => Under(p, .1f, out _);
        public float Below(Vector3 p) { Under(p, -.06f, out float y); return y; }
        bool Under(Vector3 p, float slack, out float y) { int k = Zone(p.x), i = Mathf.RoundToInt(p.x / Dx) - k * Step + Mid; y = 0; bool ok = false; if (i >= 0 && i < N) foreach (var h in cols[k][i]) if (h <= p.y + slack && h > y) { y = h; ok = h >= p.y - .1f; } return ok; }
        /// Un obstacle cache-t-il la vue en ce point ?
        public bool Solid(Vector3 p)
        {
            foreach (var a in plates) if (a.Make == Make.Bread) { if (p.y < 1.7f && Mathf.Abs(a.at.x - p.x) < 1.42f && Mathf.Abs(a.at.z - p.z) < .66f) return true; } /* le four est large et peu profond */ else if (p.y < 1.7f && Flat(a.s.apart ? new Vector3(a.table * Pitch + a.s.x, 0, a.s.z) : a.at, p) < .85f) return true;
            int k = Zone(p.x); foreach (var s in L.tables[k].shelves) if (s.Length > 2 && p.z > -.95f && p.y > s[2] - .16f && p.y < s[2] && p.x > k * Pitch + s[0] && p.x < k * Pitch + s[1]) return true; return p.z > 0;
        }
        /// Un souffle sur un mécanisme : il avance d'un cran, et entraîne ceux qui lui sont reliés.
        public void Press(Plate p)
        {
            var t = Of(p); if (p.Make == Make.Toast) { foreach (var o in Toasters(p.table)) if (o.clock <= 0) { o.clock = o.s.wait; o.joy = 1; } return; } // le fil les allume ensemble
            if (p.tool == Tool.Plate && p.s.Runs) { p.joy = 1; if (p.run) Halt(p); else p.run = p.busy = true; return; }
            if (p.Make == Make.Wax) { var u = t.After(State(p.table), p.index); if (u != null) { p.notch = u[p.index]; p.busy = true; p.built = false; p.grow = 0; if (p.planks != null) foreach (var o in p.planks) o.gameObject.SetActive(false); } return; }
            if (p.Make == Make.Bowl) { Toss(p); return; } foreach (var o in tools) if (o.table == p.table)
            {
                int d = t.Give(p.index, o.index); if (d == 0) continue; o.busy = true; o.joy = 1; o.notch += d; if (o.tool != Tool.Plate || !o.s.Wheels) o.notch = (o.notch % o.count + o.count) % o.count; if (t.timed == o.index) o.clock = t.time;
            }
        }
        /// Arrête ce qui avançait tout seul, au cran le plus proche.
        static void Halt(Plate p) { p.run = false; p.busy = true; p.notch = Nearest(p); }
        static int Nearest(Plate p) => p.Make == Make.Spin ? Mathf.RoundToInt(-p.angle / 45) : (Mathf.Clamp(Mathf.RoundToInt(p.angle), 0, 4) - p.s.right + Stand.Bowls) % Stand.Bowls;
        /// Le robinet coule, le présentoir tourne. Trop plein, le verre bascule et se vide.
        void Run(Plate p, float dt)
        {
            if (p.Make == Make.Spin) { p.angle -= 45 * dt; if (p.angle <= -360) p.angle += 360; p.notch = Nearest(p) % 8; } else { p.angle += .55f * dt; p.notch = Nearest(p); if (p.angle > 4.45f) { p.run = false; p.notch = Stand.Bowls - p.s.right; OnRing?.Invoke(p); } } Pose(p);
        }
        /// Met tous les mécanismes au bon cran (essais et photos).
        public void Solve(int only = -1) { foreach (var p in tools) if ((only < 0 || p.table == only) && p.Make != Make.Toast) { p.notch = 0; p.busy = true; p.run = false; } for (int k = 0; k < cols.Length; k++) Stack(k); }
        /// Fait avancer mécanismes, minuteurs et chemins ; vrai pendant un mouvement.
        public bool Turn(float dt)
        {
            bool any = false;
            for (int k = 0; k < cols.Length; k++)
            {
                bool hit = false; var t = L.tables[k]; var lamp = Find(k, Tool.Lamp);
                foreach (var p in tools) if (p.table == k)
                {
                    p.shift = 0; if (p.Make == Make.Toast) { if (p.clock > 0 && (p.clock -= dt) <= 0) OnRing?.Invoke(p); float go = p.clock > 0 ? p.s.low : p.s.high; if (p.angle != go) { float old = p.angle; p.angle = Mathf.MoveTowards(old, go, dt * (p.clock > 0 ? 2.4f : 3)); p.shift = p.angle - old; hit = any = true; } Pose(p); continue; }
                    if (p.run) { Run(p, dt); any |= p.Make == Make.Tap; continue; }
                    if (p.tool == Tool.Plate && p.s.Weighs) { float old = p.dip; p.dip = Mathf.MoveTowards(old, p.busy ? 0 : On(p, 0, stood) ? -Sag : On(p, 1, stood) ? Sag : 0, dt * .5f); if (p.dip != old) { p.shift = p.dip - old; hit = true; Pose(p); } }
                    if (p.clock > 0) { float was = p.clock; p.clock -= dt; if (p.dial) p.dial.localRotation = Quaternion.Euler(0, -300 * Mathf.Max(0, p.clock) / t.time, 0); if (p.Make == Make.Bread && p.built) { p.angle = 1 - .06f * (1 - Mathf.Max(0, p.clock) / t.time); Pose(p); } /* il se dégonfle doucement, puis d'un coup */ if (p.clock <= 0) { if (p.Make != Make.Turn) { if (p.notch != t.start[p.index]) { p.notch = t.start[p.index]; p.busy = true; } } else if ((p.notch % 8 + 8) % 8 != t.start[p.index]) { p.notch = t.start[p.index]; while (p.notch * -45 - p.angle > 180) p.notch += 8; while (p.angle + p.notch * 45 > 180) p.notch -= 8; p.busy = true; } OnRing?.Invoke(p); } }
                    if (p.busy && p.hold > 0) { p.hold -= dt; any = true; } else if (p.busy)
                    {
                        float to = p.tool == Tool.Plate ? p.Goal(p.notch) : p.tool == Tool.Lamp ? t.lamp[p.notch] : t.lift[p.notch]; p.angle = Mathf.MoveTowards(p.angle, to, dt * (p.Slides ? 2.2f : p.Make == Make.Syrup ? 260 : p.Make == Make.Mirror ? 320 : p.tool == Tool.Plate && p.s.Swells ? (Mathf.Abs(to - p.angle) > .3f ? 2.4f : .5f) : p.tool == Tool.Plate ? 105 : p.tool == Tool.Lamp ? 2.6f : 1.5f));
                        if (Mathf.Abs(p.angle - to) < .0005f) { p.busy = false; p.angle = to; if (p.tool == Tool.Plate) { p.notch = (p.notch % p.count + p.count) % p.count; p.angle = p.Goal(p.notch); } } Pose(p); hit = any = true;
                    }
                }
                foreach (var p in plates) if (p.table == k && p.joy > 0) Wobble(p, dt);
                foreach (var p in plates) if (p.table == k && p.Make != Make.Toast)
                {
                    var held = WaxOf(p); bool ok = !p.busy && (p.notch == 0 || p.notch == p.s.alt) && (held == null || held.notch != (p.notch == 0 ? 2 : 0)) /* déjà figé dans la cire */ && (lamp == null || p.Make == Make.Wax || !lamp.busy && lamp.notch == 0); if (ok != p.built) { p.built = ok; hit = true; if (ok && p.sets != null) { foreach (var o in p.planks) o.gameObject.SetActive(false); p.planks = p.sets[p.notch == 0 ? 0 : 1]; p.grow = 0; } OnPath?.Invoke(p, ok); } Grow(p, dt);
                }
                if (hit) Cast(k);
            }
            for (int i = air.Count - 1; i >= 0; i--) { var f = air[i]; f.u += dt / Hopping; float u = Mathf.Min(1, f.u); if (f.t) { f.t.localPosition = Vector3.Lerp(f.a, f.b, u) + Vector3.up * (4 * u * (1 - u) * 1.1f); f.t.localRotation = Quaternion.Euler(0, 0, -360 * Mathf.SmoothStep(0, 1, u)); } if (u >= 1) { air.RemoveAt(i); OnPlank?.Invoke(f.b, f.n); } }
            return any;
        }
        /// Ce qui est posé sur le plateau tremblote quand il démarre, puis se calme.
        static void Wobble(Plate p, float dt)
        {
            p.joy = Mathf.Max(0, p.joy - dt * 1.6f); if (!p.tr) return; int n = 0; foreach (Transform t in p.tr) if (t.name == "Pile") { float w = (1 - p.joy) * 19 + n++ * .8f, s = Mathf.Sin(w) * p.joy * .1f; t.localScale = new Vector3(1 - s * .5f, 1 + s, 1 - s * .5f); }
        }
        Transform trod; float sink, sinkV;
        /// La nourriture s'enfonce un peu sous les pieds d'Anis ; weight : 0 en l'air, 1 debout, davantage à l'atterrissage.
        public void Tread(Vector3 feet, float weight, float dt)
        {
            stood = weight > 0 ? feet : Vector3.down * 9; Transform on = null; int k = Zone(feet.x); if (feet.y > .05f) foreach (var p in plates) if (p.table == k && p.built && p.planks != null) foreach (var t in p.planks) if (Mathf.Abs(t.localPosition.x + k * Pitch - feet.x) < .25f && Mathf.Abs(t.localPosition.y - feet.y) < .3f) on = t;
            if (on != trod) { if (trod) foreach (Transform r in trod) r.localPosition = Vector3.zero; trod = on; sink = 0; sinkV = on ? -.35f : 0; } if (!trod) return; sinkV += ((-.03f * Mathf.Min(1, weight) - sink) * 420 - sinkV * 13) * dt; if (weight > 1) sinkV -= .9f * (weight - 1); sink += sinkV * dt; foreach (Transform r in trod) r.localPosition = Vector3.up * Mathf.Clamp(sink, -.1f, .05f);
        }
        // ---------- bols ----------
        class Flight { public Transform t; public Vector3 a, b; public float u; public int n; } readonly List<Flight> air = new(); const float Hopping = .5f;
        /// Place du n-ième bol d'une pile.
        static Vector3 Seat(Plate p, int n) => p.at + Vector3.up * (p.s.Tall(Stand.Step(1)) - .38f + n * .185f);
        /// Le bol du dessus saute sur la pile suivante.
        void Toss(Plate p)
        {
            var all = tools.FindAll(o => o.table == p.table); var was = all.ConvertAll(o => o.notch).ToArray(); var now = Of(p).After(was, p.index); p.joy = 1; if (now == null) return;
            foreach (var o in all) if (now[o.index] != was[o.index]) { o.notch = now[o.index]; o.busy = true; o.joy = 1; o.hold = o == p ? .05f : Hopping; if (o != p && p.pile.Count > 0) { var b = p.pile[^1]; p.pile.RemoveAt(p.pile.Count - 1); air.Add(new Flight { t = b, a = b.localPosition, b = Seat(o, o.pile.Count), n = o.pile.Count + 2 }); o.pile.Add(b); } }
        }
        /// Range tout de suite les bols selon les crans.
        void Stack(int k) { var a = plates.FindAll(p => p.table == k && p.Make == Make.Bowl); var all = new List<Transform>(); foreach (var p in a) { all.AddRange(p.pile); p.pile.Clear(); } if (all.Count == 0) return; air.Clear(); int i = 0; foreach (var p in a) for (int n = 0; n < p.Bowls && i < all.Count; n++) { var b = all[i++]; p.pile.Add(b); b.localPosition = Seat(p, n); b.localRotation = Quaternion.identity; } }
        void Pose(Plate p)
        {
            if (p.tool == Tool.Plate && p.s.Weighs) { Sway(p); return; } if (p.casts != null) { for (int i = 0; i < p.casts.Length; i++) foreach (var c in p.casts[i]) c.shadowCastingMode = p.Make == Make.Mirror ? i == 0 ? p.notch % 2 == 0 ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.Off : p.notch % 2 == 0 ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On : i == p.notch % 3 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; if (p.Make == Make.Mirror) { foreach (var c in p.casts[0]) c.enabled = p.notch % 2 == 0; if (p.glow) p.glow.intensity = p.notch % 2 == 0 ? 34 : 0; } }
            if (p.Slides) { if (p.slab) { p.slab.localPosition = new Vector3(p.slab.localPosition.x, p.angle, 0); p.slab.gameObject.SetActive(p.angle > .02f); } if (p.Make == Make.Toast) { if (p.tr) p.tr.localPosition = Vector3.up * p.s.Tall(p.angle); if (p.lever) p.lever.localPosition = new Vector3(p.lever.localPosition.x, p.s.Tall(p.s.low) - .36f + .22f * Mathf.InverseLerp(p.s.low, p.s.high, p.angle), 0); } return; }
            if (p.tool == Tool.Lamp) { p.at.x = p.table * Pitch + p.angle; return; } if (!p.tr) return;
            if (p.tool == Tool.Plate && p.s.Swells) { p.tr.localScale = p.s.Scale(p.angle); if (p.glow) p.glow.intensity = p.busy ? 5.5f : 2; return; } if (p.tool == Tool.Plate) { p.tr.localRotation = Quaternion.Euler(0, p.angle, 0); return; } if (L.tables[p.table].caramel) { Flow(p); return; }
            p.tr.localRotation = Quaternion.Euler(0, p.angle * 400, 0); if (p.rise) { p.rise.localPosition = new Vector3(p.rise.localPosition.x, p.angle, 0); foreach (Transform r in p.rise) if (r.name == "Tige") r.localScale = new Vector3(1, 4.95f - p.angle, 1); }
        }

        /// La balance penche : plateaux, chaînes, fléau, pain ou eau suivent le poids.
        void Sway(Plate p)
        {
            for (int j = 0; j < 2; j++) if (p.slabs != null) { p.slabs[j].localPosition = new Vector3(p.slabs[j].localPosition.x, p.Y(j), 0); p.slabs[j].gameObject.SetActive(p.Y(j) > .02f); } if (p.pans == null) return;
            float w = p.angle, l = Mathf.Max(.04f, p.s.Tall(p.Y(0))), r = Mathf.Max(.04f, p.s.Tall(p.Y(1)) - Stand.Load(w)), top = p.tr.localPosition.y, lean = Mathf.Clamp((l - r) * 16, -15, 15); p.tr.localRotation = Quaternion.Euler(0, 0, -lean); p.pans[0].localPosition = new Vector3(-Stand.Arm, l, 0); p.pans[1].localPosition = new Vector3(Stand.Arm, r, 0);
            for (int j = 0; j < 2; j++) { var hook = new Vector3((j == 0 ? -1 : 1) * Stand.Arm * Mathf.Cos(lean * Mathf.Deg2Rad), top + (j == 0 ? 1 : -1) * Stand.Arm * Mathf.Sin(lean * Mathf.Deg2Rad), 0); for (int i = 0; i < 3; i++) { var a = p.pans[j].localPosition + Quaternion.Euler(0, 30 + i * 120, 0) * new Vector3(.4f, .03f, 0); var c = p.chains[j * 3 + i]; c.localPosition = a; c.localRotation = Quaternion.FromToRotation(Vector3.up, hook - a); c.localScale = new Vector3(1, (hook - a).magnitude, 1); } }
            if (p.Make == Make.Scale) p.load.localScale = new Vector3(.62f + .095f * w, Stand.Load(w) / .36f, .62f + .095f * w); else { p.load.localScale = new Vector3(1, .03f + .075f * w, 1); float from = p.stream.localPosition.y, to = r + .04f + .075f * w; p.stream.gameObject.SetActive(p.run); p.stream.localScale = new Vector3(1, Mathf.Max(.01f, from - to), 1); if (p.lever) p.lever.localRotation = Quaternion.Euler(0, p.run ? 90 : 0, 0); }
        }

        // ---------- le chemin sort du mur ----------
        const float Beat = .085f, Slide = .34f;
        /// Les planches sortent l'une après l'autre, de la plus basse à la plus haute ; elles rentrent toutes ensemble.
        void Grow(Plate p, float dt)
        {
            if (p.planks == null) return; int n = p.planks.Length; float full = n * Beat + Slide, was = p.grow; if (p.built ? was >= full : was <= 0) return; p.grow = p.built ? Mathf.Min(full, was + dt) : Mathf.Max(0, Mathf.Min(was, Slide + Beat) - dt * 1.4f);
            for (int i = 0; i < n; i++)
            {
                float a = p.built ? i * Beat : 0, u = Mathf.Clamp01((p.grow - a) / Slide); var t = p.planks[i]; if (t.gameObject.activeSelf != u > 0) t.gameObject.SetActive(u > 0); if (u <= 0) continue;
                float e = u - 1; e = 1 + 2.4f * e * e * e + 1.4f * e * e; t.localPosition = new Vector3(t.localPosition.x, t.localPosition.y, Mathf.LerpUnclamped(.82f, 0, e)); float puff = Mathf.Sin(u * Mathf.PI) * (1 - u * .4f); t.localScale = new Vector3(1 - puff * .16f, 1 + puff * .5f, 1 + puff * .18f); /* elle gonfle en sortant */ if (p.built && was <= a && p.grow > a) OnPlank?.Invoke(t.position + new Vector3(0, 0, -.5f), i);
            }
        }
        /// Plateforme qui suit l'ombre d'un pain ou d'une pile de bols.
        void Slab(Transform root, Plate p)
        {
            if (p.s.Weighs) { p.slabs = new Transform[2]; for (int j = 0; j < 2; j++) { float u = p.s.Left(j), v = p.s.Right(j); p.slabs[j] = Models.Node("Plateau d'ombre", root, new Vector3(p.table * Pitch + (u + v) / 2, p.Y(j), 0)); Food.Salver(p.slabs[j], v - u); Kitchen.Tag(p.slabs[j], Kitchen.WallLayer); } return; }
            float a = p.s.From, b = p.s.To; p.slab = Models.Node("Plateforme", root, new Vector3(p.table * Pitch + (a + b) / 2, p.angle, 0)); if (p.Make == Make.Toast) Food.Tartine(p.slab, b - a); else for (int i = 0; i < 4; i++) Food.Step(Models.Node("Marche", p.slab, new Vector3((b - a) * (i - 1.5f) / 4, 0, 0)), Mood, true, (b - a) / 4 - .03f, i + p.index); Kitchen.Tag(p.slab, Kitchen.WallLayer);
        }
        void Planks(Transform root, Plate p)
        {
            if (p.Slides) { Slab(root, p); Pose(p); return; }
            p.path = Models.Node("Chemin", root, new Vector3(p.table * Pitch, 0, 0)); p.sets = new[] { Planks(p, 0), p.s.alt > 0 ? Planks(p, p.s.alt) : new Transform[0] }; p.planks = p.sets[0]; Kitchen.Tag(p.path, Kitchen.WallLayer);
        }
        Transform[] Planks(Plate p, int notch)
        {
            var t = Of(p); var all = new List<(Vector2 a, Vector2 b, bool pile)>(); var best = new Dictionary<int, float>(); bool Can(float[] v) => v.Length == 4;
            foreach (var part in p.s.Shape(notch)) if (Can(part)) Shade(t, p.s, part, (i, y) => best[i] = Mathf.Max(y, best.TryGetValue(i, out float o) ? o : 0), notch);
            foreach (var part in p.s.Shape(notch))
            {
                var run = new List<Vector2>(); void Flush() { if (run.Count > 2) { float w = run[^1].x - run[0].x; int n = Mathf.Max(1, Mathf.RoundToInt(w / .46f)); for (int j = 0; j < n; j++) all.Add((run[(run.Count - 1) * j / n], run[(run.Count - 1) * (j + 1) / n], Can(part))); } run.Clear(); }
                Shade(t, p.s, part, (i, y) => { var v = new Vector2((i - Mid) * Dx, y); if (Can(part) && y < best[i] - .001f || run.Count > 0 && (v.x - run[^1].x > Dx * 1.5f || Mathf.Abs(y - run[^1].y) > .1f)) Flush(); if (!Can(part) || y >= best[i] - .001f) run.Add(v); }, notch); Flush();
            }
            all.Sort((u, v) => (u.a.y + u.b.y).CompareTo(v.a.y + v.b.y)); var planks = new Transform[all.Count]; int seed = 3 + p.index * 17 + p.table * 7;
            for (int i = 0; i < all.Count; i++)
            {
                var (a, b, pile) = all[i]; var c = (a + b) / 2; var n = Models.Node("Planche", p.path, new Vector3(c.x, c.y, .82f)); var r = Models.Node("Pente", n); r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg); float w = (b - a).magnitude - .03f;
                if (p.Make == Make.Syrup) Food.JellyStep(r, w, Food.Syrups[notch], i); else if (p.Make == Make.Wax) Food.WaxStep(r, w, i); else Food.Step(r, Mood, pile, w, seed + i); planks[i] = n; n.gameObject.SetActive(false);
            }
            return planks;
        }

        // ---------- construction ----------
        public void Build(Transform root, int only = -1)
        {
            for (int k = 0; k < L.tables.Length; k++)
            {
                if (only >= 0 && k != only) continue; var t = L.tables[k]; float ox = k * Pitch;
                for (int i = 0; i < t.shelves.Length; i++) { var s = t.shelves[i]; float a = s[0], b = s[1]; if (i == 0 && only < 0 && k < L.tables.Length - 1) b = Pitch - Edge; var n = t.caramel && i == t.crank ? Bridge(root, Find(k, Tool.Crank), ox + a, ox + b, s[2]) : Kitchen.Shelf(root, ox + a, ox + b, s[2]); if (t.lift != null && i == t.crank && !t.caramel) Lift(n, Find(k, Tool.Crank), b - a); Kitchen.Tag(n, Kitchen.WallLayer); }
                foreach (var p in plates) if (p.table == k) { Dish(root, p); if (t.timed == p.index) Clock(root, p); if (only < 0) Planks(root, p); }
                foreach (var g in gadgets) if (g.table == k && only < 0) g.Build(root); Merge(k); Belts(root, k); if (t.lamp != null) Rail(root, ox, t.lamp); var c = Find(k, Tool.Crank); if (c != null) { if (t.caramel) Pan(root, c); else Mill(root, c); Pose(c); }
            }
        }
        /// Étagère à manivelle : liseré rouge, et deux tiges qui montent jusqu'à leurs poulies.
        static void Lift(Transform shelf, Plate p, float w)
        {
            p.rise = shelf; Kitchen.Block(shelf, Art.Enamel, new Vector3(0, -.07f, -.96f), new Vector3(w - .02f, .1f, .03f), .012f); foreach (int s in new[] { -1, 1 }) { var r = Models.Part(shelf, Shapes.Cylinder(.022f, .022f, 1), Art.Brass, new Vector3(s * (w / 2 - .09f), 0, -.09f), Vector3.one); r.name = "Tige"; Models.Part(shelf.parent, Shapes.Cylinder(.1f, .1f, .08f), Art.Brass, new Vector3(shelf.localPosition.x + s * (w / 2 - .09f), 4.95f, -.05f), Vector3.one, Quaternion.Euler(-90, 0, 0)); }
        }
        /// Pont de caramel : il coule d'une casserole accrochée au mur, s'étale, puis durcit.
        static Transform Bridge(Transform root, Plate p, float a, float b, float y)
        {
            var hold = Models.Node("Pont de caramel", root, new Vector3((a + b) / 2, y, 0)); p.rise = Models.Node("Caramel", hold); Food.Caramel(p.rise, b - a); p.pour = Models.Node("Coulée", hold, new Vector3(0, 0, -.45f)); Models.Part(p.pour, Shapes.Cylinder(.07f, .05f, 1), Food.Mat(Food.Toffee, .92f), default, Vector3.one);
            var pan = Models.Node("Casserole", hold, new Vector3(0, 1.95f, -.45f)); Models.Part(pan, Shapes.Lathe(48, 0, 0, .34f, 0, .38f, .04f, .4f, .34f, .43f, .36f, .37f, .36f, .35f, .06f, 0, .05f), Art.Copper, default, Vector3.one); Models.Part(pan, Shapes.Cylinder(.34f, .34f, .02f), Food.Mat(Food.Toffee, .92f), new Vector3(0, .27f, 0), Vector3.one); Models.Part(pan, Shapes.Tube(.03f, .03f, new Vector3(0, .3f, .38f), new Vector3(0, .34f, .45f)), Art.Brass, default, Vector3.one); return hold;
        }
        void Flow(Plate p)
        {
            var t = L.tables[p.table]; float u = Mathf.InverseLerp(t.lift[1], t.lift[0], p.angle); if (p.rise) { p.rise.gameObject.SetActive(u > .25f); p.rise.localScale = new Vector3(Mathf.Clamp01((u - .25f) / .75f), 1, 1); } if (p.pour) { bool on = u > .02f && u < .98f; p.pour.gameObject.SetActive(on); float len = 1.95f * Mathf.Clamp01(u / .3f); p.pour.localPosition = new Vector3(0, 1.95f - len, -.45f); p.pour.localScale = new Vector3(1, len, 1); }
            if (p.tr) p.tr.localScale = new Vector3(1, 1 - .75f * u, 1);
        }
        /// Réchaud à caramel : un bloc de sucre dans un poêlon, à fondre avec le jet brûlant.
        static void Pan(Transform root, Plate p)
        {
            var one = Vector3.one; var m = Models.Node("Réchaud à caramel", root, p.at); Models.Part(m, Shapes.Lathe(48, 0, 0, .52f, 0, .55f, .04f, .42f, .16f, .42f, .3f, 0, .3f), Art.Brass, default, one); Models.Part(m, Shapes.Lathe(56, 0, .3f, .48f, .3f, .54f, .35f, .57f, .58f, .6f, .6f, .53f, .6f, .5f, .37f, 0, .36f), Art.Copper, default, one); Models.Part(m, Shapes.Tube(.04f, .05f, new Vector3(-.4f, .5f, -.38f), new Vector3(-.66f, .56f, -.62f), new Vector3(-.84f, .6f, -.8f)), Art.Wood, default, one); Models.Part(m, Shapes.Cylinder(.51f, .51f, .02f), Food.Mat(Food.Toffee, .92f), new Vector3(0, .46f, 0), one);
            p.tr = Models.Node("Sucre à fondre", m, new Vector3(0, .45f, 0)); for (int i = 0; i < 5; i++) { var c = Models.Sugar(p.tr); c.localPosition = i < 4 ? Quaternion.Euler(0, i * 90 + 20, 0) * new Vector3(.21f, .12f, 0) : new Vector3(0, .36f, 0); c.localRotation = Quaternion.Euler(0, i * 37, 0); } Kitchen.Tag(m, Kitchen.NearLayer);
        }
        /// Moulin à manivelle, au même rouge que son étagère.
        static void Mill(Transform root, Plate p)
        {
            var one = Vector3.one; var m = Models.Node("Moulin", root, p.at); Kitchen.Block(m, Art.Wood, new Vector3(0, .06f, 0), new Vector3(1, .12f, 1), .03f, 5); Kitchen.Block(m, Art.Wood, new Vector3(0, .4f, 0), new Vector3(.8f, .58f, .8f), .04f, 8); Kitchen.Block(m, Art.Enamel, new Vector3(0, .36f, -.41f), new Vector3(.5f, .26f, .04f), .015f); Models.Part(m, Shapes.Ball, Art.Brass, new Vector3(0, .36f, -.45f), one * .045f); Models.Part(m, Shapes.Lathe(40, 0, .69f, .36f, .69f, .36f, .73f, .26f, .9f, .08f, .98f, 0, .98f), Art.Copper, default, one);
            p.tr = Models.Node("Manivelle", m, new Vector3(0, .98f, 0)); Models.Part(p.tr, Shapes.Cylinder(.035f, .035f, .14f), Art.Brass, default, one); Models.Part(p.tr, Shapes.Tube(.03f, .03f, new Vector3(0, .13f, 0), new Vector3(.3f, .15f, 0), new Vector3(.6f, .13f, 0)), Art.Brass, default, one); Models.Part(p.tr, Shapes.Ball, Art.Enamel, new Vector3(.6f, .25f, 0), new Vector3(.09f, .11f, .09f)); Kitchen.Tag(m, Kitchen.NearLayer);
        }
        /// Minuteur en forme d'œuf posé contre le plateau : son cadran tourne avec le temps qui reste.
        static void Clock(Transform root, Plate p)
        {
            var one = Vector3.one; var m = Models.Node("Minuteur", root, p.at + new Vector3(-1.02f, 0, -.92f)); Models.Part(m, Shapes.Lathe(40, 0, 0, .15f, 0, .22f, .05f, .26f, .16f, .26f, .2f, 0, .2f), Art.Enamel, default, one); p.dial = Models.Node("Cadran", m, new Vector3(0, .205f, 0)); Models.Part(p.dial, Shapes.Lathe(40, .26f, 0, .25f, .07f, .19f, .19f, .09f, .27f, 0, .28f), Art.Porcelain, default, one); Kitchen.Block(p.dial, Art.Ink, new Vector3(0, .13f, -.2f), new Vector3(.035f, .16f, .08f), .01f).localRotation = Quaternion.Euler(28, 0, 0); for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(0, i * 30, 0); Models.Part(m, Shapes.Ball, Art.Gold, q * new Vector3(0, .17f, -.262f), one * .014f); } Kitchen.Tag(m, Kitchen.NearLayer);
        }
        static void Rail(Transform root, float ox, float[] at)
        {
            float a = Mathf.Min(at) - .55f, b = Mathf.Max(at) + .55f; var r = Models.Node("Rail de la lampe", root, new Vector3(ox, 0, Lamp.z - .2f)); foreach (int s in new[] { -1, 1 }) Models.Part(r, Shapes.Cylinder(.03f, .03f, b - a, 16), Art.Brass, new Vector3(b, .035f, s * .2f), Vector3.one, Quaternion.Euler(0, 0, 90)); foreach (float x in new[] { a, b }) Kitchen.Block(r, Art.Wood, new Vector3(x, .07f, 0), new Vector3(.12f, .14f, .6f), .03f, 4); foreach (float x in at) Models.Part(r, Shapes.Cylinder(.07f, .07f, .02f), Art.Porcelain, new Vector3(x, .0f, .42f), Vector3.one); Kitchen.Tag(r, Kitchen.OffLayer);
        }
        /// Tuyau de cuivre entre deux pains, ou entre deux sucres : la vapeur passe de l'un à l'autre.
        static void Pipe(Transform root, Vector3 a, Vector3 b, int n)
        {
            var d = (b - a).normalized; var side = Vector3.Cross(Vector3.up, d); Vector3 A = a + d * .95f - side * .1f, B = b - d * .95f - side * .1f, m = (A + B) / 2 - side * (.32f + n * .16f); var t = Models.Part(root, Shapes.Tube(.055f, .055f, A + Vector3.up * .1f, Vector3.Lerp(A, m, .6f) + Vector3.up * .07f, m + Vector3.up * .06f, Vector3.Lerp(B, m, .6f) + Vector3.up * .07f, B + Vector3.up * .1f), Art.Copper, default, Vector3.one); t.name = "Tuyau"; Kitchen.Tag(t, Kitchen.NearLayer); foreach (var q in new[] { A, B }) { var j = Models.Part(root, Shapes.Ball, Art.Brass, q + Vector3.up * .1f, Vector3.one * .095f); Kitchen.Tag(j, Kitchen.NearLayer); }
        }
        /// Courroies de cuir : droites si les deux tournent dans le même sens, croisées sinon.
        void Belts(Transform root, int k)
        {
            var toast = Toasters(k); for (int i = 1; i < toast.Count; i++) { Vector3 A = toast[i - 1].at + new Vector3(.3f, .03f, .28f), B = toast[i].at + new Vector3(-.3f, .03f, .28f), m = (A + B) / 2 + new Vector3(0, 0, .5f); var w = Models.Part(root, Shapes.Tube(.028f, .028f, A, Vector3.Lerp(A, m, .7f), m, Vector3.Lerp(B, m, .7f), B), Art.Enamel, default, Vector3.one); w.name = "Fil"; Kitchen.Tag(w, Kitchen.NearLayer); }
            var t = L.tables[k]; if (t.link == null) return; var a = tools.FindAll(p => p.table == k); int n = 0;
            for (int i = 0; i < a.Count; i++) for (int j = i + 1; j < a.Count; j++)
            {
                int d = t.Give(i, j) != 0 ? t.Give(i, j) : t.Give(j, i); if (d == 0) continue; Vector3 A = a[i].at, B = a[j].at; if (a[i].Make != Make.Turn) { Pipe(root, A, B, n++); continue; } float ra = a[i].tool == Tool.Plate ? 1.03f : .55f, rb = a[j].tool == Tool.Plate ? 1.03f : .55f, y = .035f + n++ * .055f, len = Stage.Flat(A, B), dir = Mathf.Atan2(B.z - A.z, B.x - A.x), th = Mathf.Acos(Mathf.Clamp((d > 0 ? ra - rb : ra + rb) / len, -1, 1)); var pts = new List<Vector3>();
                void Arc(Vector3 c, float r, float from, float to) { for (int q = 0; q <= 22; q++) { float w = dir + Mathf.Lerp(from, to, q / 22f); pts.Add(new Vector3(c.x + Mathf.Cos(w) * r, y, c.z + Mathf.Sin(w) * r)); } }
                Arc(A, ra, th, 2 * Mathf.PI - th); if (d > 0) Arc(B, rb, -th, th); else Arc(B, rb, Mathf.PI - th, th - Mathf.PI); 
                var b = Models.Part(root, Shapes.Belt(pts, .022f, .05f), Art.Strap, default, Vector3.one); b.name = "Courroie"; Kitchen.Tag(b, Kitchen.NearLayer);
            }
        }
        void Dish(Transform root, Plate p)
        {
            if (p.Make == Make.Toast) { var g = Models.Node("Grille-pain", root, p.at); Food.Toaster(g, p.s.Tall(p.s.low) - .05f, out p.tr, out p.lever); Kitchen.Tag(g, Kitchen.NearLayer); Pose(p); return; }
            if (p.Make == Make.Bowl) { var g = Models.Node("Dessous de bols", root, p.at); Models.Part(g, Shapes.Lathe(56, 0, 0, .4f, 0, .43f, .03f, .43f, .09f, .4f, .11f, 0, .11f), Art.Wood, default, Vector3.one); Kitchen.Tag(g, Kitchen.NearLayer); for (int q = 0; q < p.Bowls; q++) { var bowl = Models.Node("Bol", root, Seat(p, q)); Food.Bowl(bowl, default, new[] { "2F6CA8", "F3EEE2", "D9902A", "B8352B" }[(q + p.index) % 4], .45f); Kitchen.Tag(bowl, Kitchen.NearLayer); p.pile.Add(bowl); } return; }
            if (p.Make == Make.Wax) return;
            if (p.s.Weighs)
            {
                var g = Models.Node("Balance", root, p.at); float high = Mathf.Max(p.s.Tall(p.s.PadY(0, 4)), p.s.Tall(p.s.PadY(1, 0))) + .25f; Food.Balance(g, p, high); Kitchen.Tag(g, Kitchen.NearLayer); Pose(p); return;
            }
            if (p.Make == Make.Syrup)
            {
                var g = Models.Node("Gelées", root, new Vector3(p.table * Pitch + p.s.x, 0, p.s.z)); Kitchen.Block(g, Art.Porcelain, new Vector3(0, .05f, -.2f), new Vector3(2.5f, .1f, 1.5f), .05f); Kitchen.Block(g, Art.Gold, new Vector3(0, .1f, -.2f), new Vector3(2.42f, .012f, 1.42f), .005f); Kitchen.Block(g, Art.Porcelain, new Vector3(0, .104f, -.2f), new Vector3(2.38f, .012f, 1.38f), .005f); p.casts = new Renderer[2][];
                for (int c = 0; c < 2; c++) { var set = Models.Node("Couleur", g); foreach (var v in p.s.Shape(c)) Food.JellyPile(Models.Node("Pile", set, new Vector3(v[0], .1f, v[1])), v[2], v[3] - .1f, Food.Syrups[c]); p.casts[c] = set.GetComponentsInChildren<Renderer>(); } Kitchen.Tag(g, Kitchen.NearLayer);
                var h = Models.Node("Sirops", root, p.at); p.tr = Food.Syrup(h); foreach (var c in h.GetComponentsInChildren<Renderer>()) c.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Kitchen.Tag(h, Kitchen.NearLayer); Pose(p); return;
            }
            if (p.Make == Make.Mirror)
            {
                var g = Models.Node("Couvert", root, new Vector3(p.table * Pitch + p.s.x, 0, p.s.z)); Kitchen.Block(g, Art.Wood, new Vector3(0, .05f, 0), new Vector3(1.9f, .1f, .7f), .04f, 4); p.casts = new Renderer[2][]; for (int c = 0; c < 2; c++) { var set = Models.Node(c == 0 ? "Reflet" : "Cierge", g); foreach (var v in p.s.Shape(c)) { Vector3 a = new(v[0], v[1], v[2]), e = new(v[3], v[4], v[5]); Food.Stick(set, Mood, a, e); foreach (float u in new[] { .2f, .8f }) { var q = Vector3.Lerp(a, e, u); Models.Part(set, Shapes.Cylinder(.02f, .02f, 1), Art.Brass, new Vector3(q.x, .1f, q.z), new Vector3(1, q.y - .1f, 1)); } } p.casts[c] = set.GetComponentsInChildren<Renderer>(); } Kitchen.Tag(g, Kitchen.NearLayer);
                var h = Models.Node("Cloche d'argent", root, p.at); p.tr = Food.Cloche(h); foreach (var c in h.GetComponentsInChildren<Renderer>()) c.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; Kitchen.Tag(h, Kitchen.NearLayer); p.glow = Kitchen.Beam(root, p.at + new Vector3(0, .8f, .2f), new Vector3(p.table * Pitch + p.s.x * 2, 2.2f, 0), "FFE9C4", 50); Pose(p); return;
            }
            if (WaxOf(p) != null) { var w = Models.Node("Cire", root, p.at + new Vector3(-1.05f, 0, -.8f)); Food.WaxPot(w); Kitchen.Tag(w, Kitchen.NearLayer); }
            if (p.Make == Make.Spin) { var c = Models.Node("Caramel", root, p.at + new Vector3(1.05f, 0, -.8f)); Food.ToffeePot(c); Kitchen.Tag(c, Kitchen.NearLayer); }
            var one = Vector3.one; if (p.s.Swells)
            {
                var d = Models.Node(p.Make == Make.Bread ? "Pains" : "Sucre", root, p.at); Transform oven = null; if (p.Make == Make.Bread) { float top = 0; foreach (var v in p.s.parts) top = Mathf.Max(top, v[3]); oven = Food.Oven(d, 1.17f, top * 1.2f + .06f, out p.glow); } else { Food.Dish(d, default, 1.02f); Models.Part(d, Shapes.Ring(1.02f, .012f, 360, 72), Art.Gold, Vector3.up * .152f, one); }
                p.tr = Models.Node("Taille", d, new Vector3(0, .1f, 0)); int c = 0; foreach (var v in p.s.parts) { var t = Models.Node("Pile", p.tr, new Vector3(v[0], 0, v[1])); t.localRotation = Quaternion.Euler(0, c * 97, 0); if (p.Make == Make.Bread) Food.Buns(t, v[2], v[3] - .1f, c); else Food.SugarLoaf(t, v[2], v[3] - .1f, c); c++; } Pose(p); Kitchen.Tag(d, Kitchen.NearLayer); if (oven) foreach (var q in oven.GetComponentsInChildren<Renderer>()) q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; /* seul le pain fait de l'ombre */ return;
            }
            var b = Models.Node("Plateau tournant", root, p.at); Models.Part(b, Shapes.Lathe(64, 0, 0, .9f, 0, .9f, .035f, .8f, .045f), Art.Brass, default, one);
            for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45, 0); Models.Part(b, Shapes.Ball, Art.Gold, q * new Vector3(0, .03f, -1.0f), new Vector3(.035f, .02f, .035f)); }
            p.tr = Models.Node("Plateau", b); p.tr.localRotation = Quaternion.Euler(0, p.angle, 0); Models.Part(p.tr, Shapes.Lathe(72, 0, .045f, .93f, .045f, .965f, .055f, .965f, .09f, .94f, .1f, 0, .1f), Art.Wood, default, one); Models.Part(p.tr, Shapes.Ring(.9f, .008f, 360, 72), Art.Gold, Vector3.up * .1f, one);
            Models.Part(p.tr, Shapes.Octa, Art.Porcelain, new Vector3(0, .1f, -.82f), new Vector3(.06f, .012f, .11f)); int n = 0;
            foreach (var v in p.s.parts)
            {
                if (v.Length == 4)
                {
                    float r = v[2], h = v[3] - .1f; var t = Models.Node("Pile", p.tr, new Vector3(v[0], .1f, v[1])); t.localRotation = Quaternion.Euler(0, n * 97, 0);
                    Food.Pile(t, Mood, r, h, n);
                }
                else
                {
                    var a = new Vector3(v[0], v[1], v[2]); var c = new Vector3(v[3], v[4], v[5]); Food.Stick(p.tr, Mood, a, c);
                    foreach (float u in new[] { .2f, .8f }) { var q = Vector3.Lerp(a, c, u); Models.Part(p.tr, Shapes.Cylinder(.02f, .02f, 1), Art.Brass, new Vector3(q.x, .1f, q.z), new Vector3(1, q.y - .1f, 1)); Models.Part(p.tr, Shapes.Cylinder(.09f, .07f, .025f), Art.Brass, new Vector3(q.x, .1f, q.z), one); }
                }
                n++;
            }
            Kitchen.Tag(b, Kitchen.NearLayer);
        }
    }
}
