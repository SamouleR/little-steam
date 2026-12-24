using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    /// La flèche blanche au sol : elle accompagne Anis et montre où aller. D'abord le mécanisme à souffler, puis le pied du chemin, puis le chemin lui-même, sauts compris.
    /// Elle dit où, jamais combien de fois : l'énigme reste à résoudre.
    public class Guide
    {
        public enum Aim { None, Tool, Near, Foot, Path, Next }
        /// Ce que montre la flèche ; sa direction ; la distance jusqu'au prochain vide à sauter (99 : aucun).
        public Aim To { get; private set; } public Vector3 Way { get; private set; } public float Edge { get; private set; } = 99; public Stage.Plate Tool { get; private set; }
        /// Elle est sur la tartine : il faut attendre qu'elle saute.
        public bool Waiting { get; private set; }
        /// C'est le moment d'agir sur le mécanisme montré : tout de suite, sauf s'il avance tout seul et n'est pas encore au bon cran.
        public bool Now => Tool != null && !Tool.Busy && (!Tool.run || Tool.notch % Tool.count == 0);
        readonly Game g; readonly Transform root; readonly Transform mark; float size;
        Stage b; List<Vector2> path; int pathK = -1, pathV = -1, at, zone; bool own; float wait, look, yaw, time, reach; int[] plan; int planKey = -1;

        public Guide(Transform parent)
        {
            g = parent.GetComponent<Game>(); root = Models.Node("Flèche", parent); Material Glow(string hex, float k) { var c = Palette.Hex(hex); var m = new Material(Food.Mat(hex, 0, .02f, true)) { color = c * .18f }; /* elle brille d'elle-même : même blanc sous la lampe et dans le noir */ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c.linear * k); return m; }
            mark = Models.Node("Icône", root); foreach (var (mat, o, y) in new[] { (Glow("141B30", .6f), .045f, 0f), (Glow("FFFFFF", .8f), 0f, .014f) }) { var r = Models.Part(mark, Icon(o), mat, new Vector3(0, y, 0), Vector3.one).GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.renderingLayerMask = Kitchen.WallLayer | Kitchen.NearLayer; }
            Hide();
        }
        public void Hide() { To = Aim.None; Edge = 99; b = null; path = null; Tool = null; pathK = planKey = -1; size = 0; mark.gameObject.SetActive(false); }

        // ---------- où aller ----------
        /// air : Anis est en l'air ; on garde alors la dernière direction.
        public void Step(float dt, bool air, bool live)
        {
            if (b != g.Board) { Hide(); b = g.Board; } if (b == null) return; time += dt; if (!live) { To = Aim.None; Edge = 99; } else if (!air) Think(dt); else Edge = 99; Draw(dt, air);
        }
        void Think(float dt)
        {
            var f = g.Feet; int k = b.Zone(f.x); float ox = k * Stage.Pitch, x = f.x - ox; bool high = f.y > .05f, last = k == b.L.tables.Length - 1; var t = b.L.tables[k]; var e = Stage.Exit(t); Edge = 99; wait -= dt; if (k != zone) { zone = k; Tool = null; planKey = -1; }
            Waiting = false; if (!b.Ready(k)) { path = null; pathK = -1; Seek(k, f, high); return; }
            Tool = null; if (high && !last && Mathf.Abs(f.y - e.y) < .1f && x > t.shelves[0][0]) { To = Aim.Next; Way = Vector3.right; reach = 9; return; }
            var lifts = b.Toasters(k); bool moves = b.plates.Exists(p => p.table == k && p.Slides); var ground = moves ? Stage.Solved(b.L, k) : b.Fixed(k);
            if (lifts.Count > 0)
            {
                if (b.Riding) { To = Aim.Path; Way = Vector3.zero; Waiting = true; return; } if (pathK != k || own && !high) { path = Stage.Route(b.L, k, ground, last ? e.x : Stage.Edge - .05f, e.y); pathK = k; own = false; at = -1; } if (path == null) { To = Aim.None; return; }
                int here = high ? Here(x, f.y) : 0, ride = -1; for (int i = Mathf.Max(0, here); i < path.Count - 1 && ride < 0; i++) if (Stage.Rides(path[i], path[i + 1])) ride = i; Stage.Plate next = null; if (ride >= 0) foreach (var p in lifts) if (path[ride].x > p.s.From && path[ride].x < p.s.To) next = p;
                if (next != null && next.clock <= 0) { Tool = lifts[0]; foreach (var p in lifts) if (Stage.Flat(p.at, f) < Stage.Flat(Tool.at, f)) Tool = p; if (high) { To = Aim.Tool; Way = Vector3.right; reach = 9; } else if (b.Near(f) is { } n && n.Make == Make.Toast && Stage.Flat(n.at, f) < Stage.Reach - .08f) { Tool = n; To = Aim.Near; Way = Vector3.zero; } else { To = Aim.Tool; Steer(k, f, Tool.at, Tool); } return; } // plus de pain à prendre : il faut rebaisser la manette
                if (next != null && high && Mathf.Abs(path[ride].x - x) < .1f && Mathf.Abs(path[ride].y - f.y) < .13f) { at = ride; To = Aim.Path; Way = Vector3.zero; Waiting = true; return; }
            }
            else if (pathK != k || !moves && pathV != b.Version || own && !high) { path = Stage.Route(b.L, k, ground, last ? e.x : Stage.Edge - .05f, e.y); pathK = k; pathV = b.Version; own = false; at = -1; } if (path == null) { To = Aim.None; return; }
            if (high)
            {
                at = Here(x, f.y); if (at < 0 && wait <= 0) { wait = .25f; var r = Stage.Route(b.L, k, ground, last ? e.x : Stage.Edge - .05f, e.y, false, new Vector2(x, f.y)); if (r != null) { path = r; own = true; at = 0; } }
                if (at < 0) { To = Aim.None; return; }
            }
            else
            {
                float way = path.Count > 1 && path[1].x < path[0].x ? -1 : 1, off = (x - path[0].x) * way; var foot = new Vector3(ox + path[0].x - way * .1f, 0, Stage.Lane); if (off < .06f && off > -.35f && f.z > Stage.Lane - .1f) at = 0; // juste avant le pied : on longe le mur
                else { To = Aim.Foot; Steer(k, f, foot, null); return; }
            }
            To = Aim.Path; float s = 0; for (int i = at; i < path.Count - 1; i++) { if (Stage.Leaps(path[i], path[i + 1])) { Edge = s; break; } s += Mathf.Abs(path[i + 1].x - path[i].x); if (s > 3) break; }
            float d = 0; for (int i = at; i < path.Count - 1 && d == 0; i++) d = path[i + 1].x - path[i].x; Way = Vector3.right * (d < 0 ? -1 : 1);
        }
        /// Place d'Anis sur le chemin ; -1 si elle est ailleurs.
        int Here(float x, float y) { int best = -1; float m = Stage.Dx * 1.2f; for (int i = 0; i < path.Count; i++) { float d = Mathf.Abs(path[i].x - x); if (d < m && Mathf.Abs(path[i].y - y) < .13f) { m = d; best = i; } } return best; }
        /// Quelque chose est encore mal réglé : on montre le mécanisme le plus proche à souffler, le minuteur en dernier.
        void Seek(int k, Vector3 f, bool high)
        {
            var t = b.L.tables[k]; var all = new List<Stage.Plate>(); int key = k + 1; foreach (var p in b.tools) if (p.table == k) { all.Add(p); key = key * 8 + (p.notch % p.count + p.count) % p.count; }
            if (key != planKey) { planKey = key; plan = Stage.Plan(t, all.ConvertAll(p => p.notch).ToArray()); }
            if (plan == null || all.TrueForAll(p => plan[p.index] == 0 && !p.run)) { To = Aim.None; Tool = null; return; } // tout tourne encore : un instant
            var state = all.ConvertAll(p => (p.notch % p.count + p.count) % p.count).ToArray(); bool Can(Stage.Plate p) => p.run || p.Make != Make.Wax && (b.WaxOf(p) == null || t.lamp == null || state[t.stands.Length] == 0) /* la bougie d'abord : sans elle, rien à figer */ && plan[p.index] > 0 && t.After(state, p.index) != null; /* une pile vide n'a rien à donner */ if (Tool == null || !Can(Tool)) { Tool = null; float m = 1e9f; foreach (var p in all) { float d = Stage.Flat(p.at, f) + (p.index == t.timed ? 1000 : 0) - (p.run && p.Make == Make.Tap ? 1000 : 0); if (Can(p) && d < m) { m = d; Tool = p; } } wait = 0; if (Tool == null) { To = Aim.None; return; } }
            if (high) { float d = Tool.at.x - f.x; To = Mathf.Abs(d) < .5f ? Aim.Near : Aim.Tool; Way = Vector3.right * (d < 0 ? -1 : 1); reach = 9; return; }
            if (b.Near(f) == Tool && Stage.Flat(Tool.at, f) < Stage.Reach - .08f) { To = Aim.Near; Way = Vector3.zero; return; }
            To = Aim.Tool; Steer(k, f, Tool.at, Tool);
        }

        // ---------- contourner les plateaux ----------
        const int W = 40, H = 23; const float Cell = .35f; readonly int[] far = new int[W * H]; readonly Queue<int> flood = new(); Vector3 aim, target; int fieldV = -1;
        static Vector3 At(int k, int c) => new(k * Stage.Pitch - 6.825f + c % W * Cell, 0, -8.05f + c / W * Cell);
        void Steer(int k, Vector3 f, Vector3 goal, Stage.Plate tool)
        {
            if ((target - goal).sqrMagnitude > 1e-4f || fieldV != b.Version)
            {
                target = goal; fieldV = b.Version; wait = 0; flood.Clear(); for (int c = 0; c < far.Length; c++) { var p = At(k, c); far[c] = b.Free(p) ? 99999 : -1; if (far[c] > 0 && (tool != null ? b.Near(p) == tool && Stage.Flat(tool.at, p) < Stage.Reach - .15f : Stage.Flat(goal, p) < Cell)) { far[c] = 0; flood.Enqueue(c); } }
                while (flood.Count > 0) { int c = flood.Dequeue(); for (int j = 0; j < 9; j++) if (Next(c, j, out int n) && far[n] > far[c] + 1) { far[n] = far[c] + 1; flood.Enqueue(n); } }
            }
            if ((look -= .016f) <= 0 || wait <= 0)
            {
                look = .1f; wait = .25f; int c = -1; float m = 9; for (int q = 0; q < far.Length; q++) if (far[q] is >= 0 and < 99999) { float d = Stage.Flat(At(k, q), f); if (d < m) { m = d; c = q; } } if (c < 0) { aim = goal; }
                else { aim = At(k, c); bool first = m < Cell * .75f; while (far[c] > 0) { int to = -1; for (int j = 0; j < 9; j++) if (Next(c, j, out int n) && far[n] == far[c] - 1) { to = n; if (j % 2 == 1) break; } if (to < 0) break; c = to; if (first || Clear(f, At(k, c))) aim = At(k, c); first = false; } if (far[c] == 0 && tool == null && Clear(f, goal)) aim = goal; }
            }
            var way = aim - f; way.y = 0; Way = way.magnitude > .04f ? way.normalized : (goal - f).normalized; reach = Stage.Flat(aim, goal) < .5f || tool != null && b.Near(aim) == tool ? Stage.Flat(aim, f) : 9;
        }
        static bool Next(int c, int j, out int n) { int x = c % W + j % 3 - 1, y = c / W + j / 3 - 1; n = y * W + x; return j != 4 && x >= 0 && x < W && y >= 0 && y < H; }
        bool Clear(Vector3 a, Vector3 c) { float d = Stage.Flat(a, c); for (float s = .15f; s < d; s += .15f) if (!b.Free(Vector3.Lerp(a, c, s / d) + Vector3.up * -a.y)) return false; return true; }

        // ---------- dessin ----------
        const float Ahead = .95f; // distance entre Anis et la flèche
        void Draw(float dt, bool air)
        {
            var cam = Camera.main.transform.position; float want = To == Aim.None ? 0 : Mathf.Atan2(Way.x, Way.z) * Mathf.Rad2Deg; yaw = size < .05f ? want : Mathf.LerpAngle(yaw, want, 1 - Mathf.Exp(-dt * 11)); bool on = To != Aim.None; var p = mark.position; var q = mark.rotation;
            if (on && To == Aim.Near) { p = Tool.at + Vector3.up * (Top(Tool) + .6f + Mathf.Abs(Mathf.Sin(time * 3.4f)) * .16f); var c = cam - p; c.y = 0; q = Quaternion.LookRotation(Vector3.down, c); }
            else if (on && !air)
            {
                Vector3 dir; if (Waiting) { dir = Vector3.up; p = g.Feet + new Vector3(0, 1.45f + .1f * Mathf.Sin(time * 5), -.12f); } else if (To == Aim.Path) on = Along(Ahead, out p, out dir); else { dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward; p = g.Feet + dir * Mathf.Clamp(reach, .75f, Ahead); } p.y += .2f;
                var c = cam - p; c.y = 0; q = Waiting ? Quaternion.LookRotation(Vector3.up, c) : To == Aim.Path ? Quaternion.LookRotation(dir, Vector3.up + c.normalized * .8f) : Quaternion.FromToRotation(Vector3.up, (Vector3.up + c.normalized * .62f).normalized) * Quaternion.LookRotation(dir); // un peu tournée vers la caméra, sinon on ne la verrait que par la tranche
            }
            size = Mathf.MoveTowards(size, on ? 1 : 0, dt * 6); mark.gameObject.SetActive(size > .01f); mark.SetPositionAndRotation(p, q); mark.localScale = Vector3.one * (size * (.62f + .035f * Mathf.Sin(time * 5)));
        }
        static float Top(Stage.Plate p) { if (p.tool != PetiteVapeur.Tool.Plate) return 1; if (p.s.Weighs) return p.tr ? p.tr.localPosition.y + .1f : 2; if (p.s.apart) return p.Make == Make.Mirror ? 1.25f : .75f; if (p.Slides) return p.s.Tall(p.Make == Make.Toast ? p.s.high : Mathf.Max(.36f, p.angle)); float y = 0; foreach (var v in p.s.parts) y = Mathf.Max(y, v.Length == 4 ? v[3] : Mathf.Max(v[1], v[4])); return y; }
        /// Un point du chemin, s plus loin qu'Anis ; au-dessus d'un vide, il décrit l'arc du saut.
        bool Along(float s, out Vector3 p, out Vector3 dir)
        {
            float ox = pathK * Stage.Pitch; p = g.Feet; dir = Way; if (path == null || at < 0) return false;
            for (int i = at; i < path.Count - 1; i++)
            {
                Vector2 a = path[i], c = path[i + 1]; float l = Mathf.Max(.001f, Mathf.Abs(c.x - a.x)); if (s > l) { s -= l; continue; } bool leap = Stage.Leaps(a, c); float u = s / l, up = leap ? 4 * u * (1 - u) * .5f : 0; var v = Vector2.Lerp(a, c, u); p = new Vector3(ox + v.x, v.y + up, Stage.Lane - .12f);
                Vector2 w = c - a; if (leap) w.y += 4 * (1 - 2 * u) * .5f; else { var far = path[Mathf.Min(path.Count - 1, i + 5)]; var near = path[Mathf.Max(0, i - 3)]; if (Mathf.Abs(far.x - near.x) < .6f) w = far - near; } if (Mathf.Abs(w.x) < .01f) w.x = Way.x * .01f; dir = new Vector3(w.x, Mathf.Clamp(w.y, -Mathf.Abs(w.x), Mathf.Abs(w.x)), 0).normalized; return true;
            }
            return false;
        }

        // ---------- formes ----------
        /// Une flèche toute simple : une pointe et une tige ; o : épaisseur du contour.
        static Mesh Icon(float o) => Flat(new[] { new Vector2(0, .46f + o * 1.7f), new Vector2(.4f + o * 2.1f, -o), new Vector2(-.4f - o * 2.1f, -o) }, new[] { new Vector2(-.14f - o, .02f), new Vector2(.14f + o, .02f), new Vector2(.14f + o, -.38f - o), new Vector2(-.14f - o, -.38f - o) });
        /// Pièces plates et convexes, posées dans le plan du sol, pointe vers l'avant.
        static Mesh Flat(params Vector2[][] parts)
        {
            var v = new List<Vector3>(); var n = new List<int>(); foreach (var p in parts) { float turn = 0; for (int i = 0; i < p.Length; i++) { var a = p[i]; var c = p[(i + 1) % p.Length]; turn += a.x * c.y - c.x * a.y; } int o = v.Count; foreach (var q in p) v.Add(new Vector3(q.x, 0, q.y)); for (int i = 2; i < p.Length; i++) { n.Add(o); if (turn < 0) { n.Add(o + i - 1); n.Add(o + i); } else { n.Add(o + i); n.Add(o + i - 1); } } }
            var m = new Mesh { name = "Flèche" }; m.SetVertices(v); m.SetNormals(v.ConvertAll(_ => Vector3.up)); m.SetTangents(v.ConvertAll(_ => new Vector4(1, 0, 0, 1))); m.SetUVs(0, v.ConvertAll(q => new Vector2(q.x, q.z))); m.SetTriangles(n, 0); m.RecalculateBounds(); return m;
        }
    }
}
