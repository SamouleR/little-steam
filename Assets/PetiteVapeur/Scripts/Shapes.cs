using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    /// Accumule de la géométrie, puis en fait un seul Mesh.
    public class MeshBuilder
    {
        readonly List<Vector3> v = new(), n = new();
        readonly List<Vector2> uv = new();
        readonly List<int> t = new();

        public void Face(Vector3 center, Vector3 normal, Vector3 up, float w, float h)
        {
            var right = Vector3.Cross(normal, up);
            int i = v.Count;
            for (int k = 0; k < 4; k++)
            {
                float a = k == 1 || k == 2 ? .5f : -.5f, b = k > 1 ? .5f : -.5f;
                v.Add(center + right * (a * w) + up * (b * h)); n.Add(normal); uv.Add(new Vector2(a + .5f, b + .5f));
            }
            Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
        }

        /// Triangle et quadrilatère plats ; hint donne le côté visible.
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 hint, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            var m = Vector3.Cross(b - a, c - a).normalized; if (m == Vector3.zero) return; if (Vector3.Dot(m, hint) < 0) m = -m; int i = v.Count; v.Add(a); v.Add(b); v.Add(c); uv.Add(ua); uv.Add(ub); uv.Add(uc); for (int k = 0; k < 3; k++) n.Add(m); Tri(i, i + 1, i + 2);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud) { Triangle(a, b, c, hint, ua, ub, uc); Triangle(a, c, d, hint, ua, uc, ud); }

        public void Box(Vector3 c, Vector3 s, Quaternion q)
        {
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                Face(c + q * Vector3.Scale(d, s) * .5f, q * d, Vector3.up, Mathf.Abs(d.x) > 0 ? s.z : s.x, s.y);
            Face(c + Vector3.up * s.y / 2, Vector3.up, q * Vector3.forward, s.x, s.z);
            Face(c + Vector3.down * s.y / 2, Vector3.down, q * Vector3.forward, s.x, s.z);
        }

        /// Face d un bloc aux arêtes usées. tile : case (0..15) dans une texture 4 x 4 ; world : placage continu à la place.
        public void Patch(Vector3 center, Vector3 size, Vector3 d, Vector3 up, float bevel, int tile, bool world = false)
        {
            var r = Vector3.Cross(d, up); float D(Vector3 a) => Mathf.Abs(Vector3.Dot(a, size)); float w = D(r) / 2, h = D(up) / 2, z = D(d) / 2;
            float[] K(float s) => new[] { -s, -s + bevel * .35f, -s + bevel, s - bevel, s - bevel * .35f, s }; var kx = K(w); var ky = K(h);
            int o = v.Count;
            for (int j = 0; j < 6; j++) for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(kx[i], ky[j], z); var q = new Vector3(Mathf.Clamp(p.x, bevel - w, w - bevel), Mathf.Clamp(p.y, bevel - h, h - bevel), z - bevel); var m = (p - q).normalized; p = q + m * bevel;
                Vector3 W(Vector3 a) => r * a.x + up * a.y + d * a.z; var P = center + W(p); v.Add(P); n.Add(W(m));
                float a = (kx[i] / w + 1) / 2 * .97f + .015f, b = (ky[j] / h + 1) / 2 * .97f + .015f;
                uv.Add(world ? new Vector2(Vector3.Dot(P, r) / 2, up.y > .5f ? P.y / 2 : Vector3.Dot(P, up) / 2) : new Vector2((tile % 4 + a) / 4, (tile / 4 + b) / 4));
            }
            for (int j = 0; j < 5; j++) for (int i = 0; i < 5; i++) { int k = o + j * 6 + i; Tri(k, k + 1, k + 7); Tri(k, k + 7, k + 6); }
        }
        public void Block(Vector3 c, Vector3 s, float bevel, int tile, bool world = false)
        {
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) Patch(c, s, d, Vector3.up, bevel, tile, world);
            Patch(c, s, Vector3.up, Vector3.forward, bevel, tile, world); Patch(c, s, Vector3.down, Vector3.forward, bevel, tile, world);
        }

        /// Feuille pliée : at = attache, q = orientation (z le long de la feuille), dome = normale adoucie.
        public void Leaf(Vector3 at, Quaternion q, float len, float wid, int tile, Vector3 dome, float bend = .3f)
        {
            Grid(4, 3, (r, c) => { float f = r / 3f, x = (c - 1) * Mathf.Sin(Mathf.PI * Mathf.Clamp(f, .06f, .97f)) * wid; return (at + q * new Vector3(x, Mathf.Abs(x) * .5f - f * f * len * bend, f * len), (q * new Vector3(-(c - 1) * .5f, 1, .2f) + dome).normalized); }, (tile % 4 + .02f) / 4, (tile / 4 + .02f) / 4, .24f);
        }
        public void Append(Mesh m, Matrix4x4 x, float tall = 1)
        {
            int o = v.Count; var inv = x.inverse.transpose;
            foreach (var p in m.vertices) v.Add(x.MultiplyPoint3x4(p));
            foreach (var p in m.normals) n.Add(inv.MultiplyVector(p).normalized);
            foreach (var p in m.uv) uv.Add(new Vector2(p.x, p.y * tall));
            foreach (var i in m.triangles) t.Add(i + o);
        }

        // La face avant suit toujours la normale : pas de triangle à l'envers possible.
        void Tri(int a, int b, int c)
        {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) < 0) (b, c) = (c, b);
            t.Add(a); t.Add(b); t.Add(c);
        }

        /// Grille de points (rangées x colonnes).
        public void Grid(int rows, int cols, System.Func<int, int, (Vector3 p, Vector3 n)> f, float u0 = 0, float v0 = 0, float span = 1)
        {
            int o = v.Count;
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++)
            { var q = f(r, c); v.Add(q.p); n.Add(q.n); uv.Add(new Vector2(u0 + span * c / (cols - 1f), v0 + span * r / (rows - 1f))); }
            for (int r = 0; r < rows - 1; r++) for (int c = 0; c < cols - 1; c++)
            { int i = o + r * cols + c; Tri(i, i + 1, i + cols + 1); Tri(i, i + cols + 1, i + cols); }
        }

        public bool Empty => v.Count == 0;
        public Mesh Build()
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }
    }

    /// Formes de base, toutes générées par le code.
    public static class Shapes
    {
        static Mesh ball, box, octa;
        public static Mesh Ball => ball ? ball : ball = MakeBall();
        public static Mesh Cube => box ? box : box = MakeBox();
        static Mesh rounded, nugget; static readonly Mesh[] foliage = new Mesh[3];
        public static Mesh Rounded { get { if (!rounded) { var b = new MeshBuilder(); b.Block(Vector3.zero, Vector3.one, .1f, 0, true); rounded = b.Build(); } return rounded; } }
        /// Pépite irrégulière.
        public static Mesh Nugget { get { if (!nugget) { nugget = Object.Instantiate(Ball); var p = nugget.vertices; for (int i = 0; i < p.Length; i++) { var q = p[i] * 1.7f; p[i] *= .72f + .55f * Mathf.PerlinNoise(q.x + q.y * .7f + 9, q.z - q.y * .6f + 5); } nugget.vertices = p; nugget.RecalculateNormals(); } return nugget; } }
        /// Boule de buis : plusieurs centaines de vraies feuilles pliées.
        public static Mesh Foliage(int k)
        {
            if (foliage[k %= 3]) return foliage[k]; var b = new MeshBuilder(); var rnd = new System.Random(k + 11); float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            for (int i = 0; i < 620; i++)
            {
                float y = 1 - 2 * (i + .5f) / 620 * .86f, a = i * 2.39996f, s = Mathf.Sqrt(1 - y * y); var dir = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
                float rad = (.2f + .05f * Mathf.PerlinNoise(dir.x * 2 + 5, dir.z * 2 + dir.y + 5)) * R(.72f, 1.08f); var q = Quaternion.LookRotation(Vector3.Slerp(dir, new Vector3(R(-1, 1), R(-.2f, 1), R(-1, 1)).normalized, .55f)) * Quaternion.Euler(R(20, 80), R(-60, 60), R(0, 360));
                float len = R(.06f, .1f), wid = len * .3f; var at = dir * rad; int t = rnd.Next(16);
                b.Grid(4, 3, (r, c) => { float f = r / 3f, x = (c - 1) * Mathf.Sin(Mathf.PI * Mathf.Clamp(f, .06f, .97f)) * wid; var l = new Vector3(x, Mathf.Abs(x) * .6f - f * f * len * .3f, f * len); return (at + q * l, (q * new Vector3(-(c - 1) * .5f, 1, .3f) + dir * .8f).normalized); }, (t % 4 + .02f) / 4, (t / 4 + .02f) / 4, .24f);
            }
            return foliage[k] = b.Build();
        }
        public static Mesh Octa => octa ? octa : octa = Lathe(4, 0, -1, 1, 0, 1, 0, 0, 1);

        static Mesh MakeBall()
        {
            var b = new MeshBuilder();
            b.Grid(15, 25, (r, c) => { float a = Mathf.PI * (r / 14f - .5f), o = c / 24f * Mathf.PI * 2; var p = new Vector3(Mathf.Cos(a) * Mathf.Sin(o), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Cos(o)); return (p, p); });
            return b.Build();
        }
        static Mesh MakeBox() { var b = new MeshBuilder(); b.Box(Vector3.zero, Vector3.one, Quaternion.identity); return b.Build(); }

        /// Tour de potier : profil (r0,y0, r1,y1...) de bas en haut. Un point doublé donne une arête vive.
        public static Mesh Lathe(int seg, params float[] prof)
        {
            int k = prof.Length / 2;
            Vector2 At(int i) { i = Mathf.Clamp(i, 0, k - 1); return new Vector2(prof[i * 2], prof[i * 2 + 1]); }
            var b = new MeshBuilder();
            b.Grid(k, seg + 1, (r, c) =>
            {
                var p = At(r); var d = (p - At(r - 1)).normalized + (At(r + 1) - p).normalized;
                float o = c / (float)seg * Mathf.PI * 2, s = Mathf.Sin(o), z = Mathf.Cos(o);
                return (new Vector3(p.x * s, p.y, p.x * z), new Vector3(d.y * s, -d.x, d.y * z).normalized);
            });
            return b.Build();
        }

        public static Mesh Cylinder(float r0, float r1, float h, int seg = 28) => Lathe(seg, 0, 0, r0, 0, r0, 0, r1, h, r1, h, 0, h);

        /// Anneau (ou arc) dans le plan horizontal.
        public static Mesh Ring(float R, float r, float arc = 360, int seg = 36)
        {
            var b = new MeshBuilder();
            b.Grid(11, seg + 1, (i, j) =>
            {
                float a = i / 10f * Mathf.PI * 2, o = j / (float)seg * arc * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(o), 0, Mathf.Cos(o)); var n = dir * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                return (dir * R + n * r, n);
            });
            return b.Build();
        }

        /// Courroie plate et fermée : bande debout de l'épaisseur et de la hauteur demandées, le long des points.
        public static Mesh Belt(List<Vector3> p, float thick, float tall)
        {
            int n = p.Count; var b = new MeshBuilder(); Vector3 Side(int i) { var d = (p[(i + 1) % n] - p[(i + n - 1) % n]).normalized; return new Vector3(d.z, 0, -d.x); }
            foreach (var (s0, y0, s1, y1) in new[] { (1f, -1f, 1f, 1f), (1f, 1f, -1f, 1f), (-1f, 1f, -1f, -1f) }) b.Grid(n + 1, 2, (r, c) => { var o = Side(r % n); return (p[r % n] + o * ((c == 0 ? s0 : s1) * thick) + Vector3.up * ((c == 0 ? y0 : y1) * tall / 2), s0 == s1 ? o * s0 : Vector3.up); });
            return b.Build();
        }

        /// Tube lisse passant par des points du plan YZ.
        public static Mesh Tube(float r0, float r1, params Vector3[] pts)
        {
            Vector3 P(float t)
            {
                t *= pts.Length - 1; int i = Mathf.Min((int)t, pts.Length - 2); t -= i;
                Vector3 a = pts[Mathf.Max(0, i - 1)], b = pts[i], c = pts[i + 1], d = pts[Mathf.Min(pts.Length - 1, i + 2)];
                return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            }
            var m = new MeshBuilder();
            m.Grid(17, 15, (i, j) =>
            {
                float t = i / 16f, a = j / 14f * Mathf.PI * 2; var d = (P(Mathf.Min(1, t + .02f)) - P(Mathf.Max(0, t - .02f))).normalized;
                var n = Vector3.right * Mathf.Cos(a) + Vector3.Cross(d, Vector3.right).normalized * Mathf.Sin(a);
                return (P(t) + n * Mathf.Lerp(r0, r1, t), n);
            });
            return m.Build();
        }
    }
}
