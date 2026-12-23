using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    /// Le logo du jeu, en volume : un coin de cuisine en blocs de céramique, des lettres émaillées taillées à la main, Anis assise dessus.
    /// Le dessin des lettres est propre au jeu (contours ci-dessous, hauteur 1).
    public static class Logo
    {
        static float[] C(params float[] v) => v;
        static readonly Dictionary<char, float[][]> Font = new()
        {
            ['V'] = new[] { C(.3f, 0, .6f, 0, .92f, 1, .6f, 1, .455f, .44f, .3f, 1, -.02f, 1) },
            ['A'] = new[] { C(0, 0, .3f, 0, .355f, .2f, .6f, .2f, .655f, 0, .96f, 0, .68f, 1, .28f, 1), C(.375f, .42f, .44f, .78f, .52f, .78f, .585f, .42f) },
            ['P'] = new[] { C(0, 0, .32f, 0, .32f, .28f, .6f, .28f, .82f, .46f, .82f, .84f, .62f, 1, 0, 1), C(.3f, .5f, .3f, .79f, .48f, .79f, .55f, .72f, .55f, .58f, .48f, .5f) },
            ['E'] = new[] { C(0, 0, .72f, 0, .72f, .24f, .32f, .24f, .32f, .4f, .62f, .4f, .62f, .6f, .32f, .6f, .32f, .76f, .72f, .76f, .72f, 1, 0, 1) },
            ['U'] = new[] { C(.2f, 0, .66f, 0, .86f, .2f, .86f, 1, .56f, 1, .56f, .3f, .3f, .3f, .3f, 1, 0, 1, 0, .2f) },
            ['R'] = new[] { C(0, 0, .3f, 0, .37f, .33f, .54f, 0, .9f, 0, .67f, .37f, .84f, .52f, .84f, .85f, .66f, 1, 0, 1), C(.29f, .56f, .29f, .8f, .5f, .8f, .56f, .73f, .56f, .63f, .5f, .56f) },
            ['T'] = new[] { C(.28f, 0, .58f, 0, .58f, .7f, .86f, .7f, .86f, 1, 0, 1, 0, .7f, .28f, .7f) },
            ['I'] = new[] { C(0, 0, .3f, 0, .32f, 1, .02f, 1) },
            ['C'] = new[] { C(.2f, 0, .6f, 0, .78f, .16f, .78f, .36f, .5f, .36f, .46f, .27f, .34f, .27f, .3f, .34f, .3f, .68f, .35f, .74f, .46f, .74f, .5f, .65f, .78f, .65f, .78f, .84f, .6f, 1, .2f, 1, 0, .82f, 0, .18f) },
            ['N'] = new[] { C(0, 0, .28f, 0, .28f, .48f, .56f, 0, .84f, 0, .84f, 1, .56f, 1, .56f, .52f, .28f, 1, 0, 1) },
            ['D'] = new[] { C(0, 0, .55f, 0, .82f, .25f, .82f, .75f, .55f, 1, 0, 1), C(.3f, .27f, .3f, .73f, .46f, .73f, .54f, .62f, .54f, .38f, .46f, .27f) },
            ['O'] = new[] { C(.22f, 0, .64f, 0, .86f, .22f, .86f, .78f, .64f, 1, .22f, 1, 0, .78f, 0, .22f), C(.36f, .28f, .5f, .28f, .57f, .38f, .57f, .62f, .5f, .72f, .36f, .72f, .29f, .62f, .29f, .38f) },
            ['M'] = new[] { C(0, 0, .28f, 0, .28f, .5f, .5f, .2f, .72f, .5f, .72f, 0, 1, 0, 1, 1, .74f, 1, .5f, .62f, .26f, 1, 0, 1) },
            ['B'] = new[] { C(0, 0, .6f, 0, .8f, .15f, .8f, .4f, .68f, .52f, .76f, .62f, .76f, .86f, .58f, 1, 0, 1), C(.3f, .22f, .3f, .42f, .5f, .42f, .5f, .22f), C(.3f, .6f, .3f, .79f, .48f, .79f, .48f, .6f) },
            ['F'] = new[] { C(0, 0, .31f, 0, .31f, .36f, .6f, .36f, .6f, .6f, .31f, .6f, .31f, .75f, .72f, .75f, .72f, 1, 0, 1) },
            ['G'] = new[] { C(.2f, 0, .62f, 0, .82f, .16f, .82f, .54f, .46f, .54f, .46f, .34f, .53f, .34f, .53f, .27f, .36f, .27f, .3f, .34f, .3f, .68f, .35f, .74f, .8f, .74f, .76f, .9f, .6f, 1, .2f, 1, 0, .82f, 0, .18f) },
            ['J'] = new[] { C(.14f, 0, .5f, 0, .7f, .2f, .7f, 1, .4f, 1, .4f, .32f, .36f, .27f, .26f, .27f, .24f, .4f, 0, .4f, 0, .14f) },
            ['Q'] = new[] { C(.22f, 0, .6f, 0, .72f, -0.12f, .92f, .04f, .82f, .18f, .86f, .24f, .86f, .78f, .64f, 1, .22f, 1, 0, .78f, 0, .22f), C(.36f, .28f, .5f, .28f, .57f, .38f, .57f, .62f, .5f, .72f, .36f, .72f, .29f, .62f, .29f, .38f) },
            ['X'] = new[] { C(0, 0, .33f, 0, .46f, .28f, .6f, 0, .93f, 0, .64f, .51f, .9f, 1, .58f, 1, .46f, .74f, .34f, 1, .02f, 1, .29f, .51f) },
            ['Y'] = new[] { C(.3f, 0, .6f, 0, .6f, .4f, .92f, 1, .6f, 1, .455f, .68f, .31f, 1, -0.02f, 1, .3f, .4f) },
            ['Z'] = new[] { C(0, 0, .8f, 0, .8f, .27f, .4f, .27f, .8f, .76f, .8f, 1, .02f, 1, .02f, .74f, .4f, .74f, 0, .24f) },
            ['0'] = new[] { C(.22f, 0, .64f, 0, .86f, .22f, .86f, .78f, .64f, 1, .22f, 1, 0, .78f, 0, .22f), C(.36f, .28f, .5f, .28f, .57f, .38f, .57f, .62f, .5f, .72f, .36f, .72f, .29f, .62f, .29f, .38f) },
            ['1'] = new[] { C(.14f, 0, .44f, 0, .44f, 1, .2f, 1, 0, .8f, .02f, .66f, .14f, .7f) },
            ['2'] = new[] { C(0, 0, .76f, 0, .76f, .27f, .42f, .27f, .76f, .58f, .76f, .84f, .6f, 1, .16f, 1, 0, .84f, 0, .62f, .28f, .62f, .31f, .74f, .45f, .74f, .46f, .64f, 0, .24f) },
            ['3'] = new[] { C(.16f, 0, .6f, 0, .78f, .16f, .78f, .42f, .66f, .52f, .76f, .62f, .76f, .86f, .6f, 1, .02f, 1, .02f, .75f, .46f, .75f, .46f, .62f, .18f, .62f, .18f, .41f, .47f, .41f, .47f, .26f, .3f, .26f, .27f, .34f, 0, .34f, 0, .14f) },
            ['4'] = new[] { C(.44f, 0, .74f, 0, .74f, .18f, .88f, .18f, .88f, .42f, .74f, .42f, .74f, 1, .4f, 1, 0, .42f, 0, .18f, .44f, .18f), C(.27f, .42f, .46f, .7f, .46f, .42f) },
            ['5'] = new[] { C(0, 0, .58f, 0, .78f, .17f, .78f, .5f, .6f, .66f, .31f, .66f, .31f, .75f, .72f, .75f, .72f, 1, .02f, 1, .02f, .42f, .46f, .42f, .48f, .36f, .48f, .3f, .44f, .26f, 0, .26f) },
            ['6'] = new[] { C(.2f, 0, .6f, 0, .8f, .18f, .8f, .48f, .62f, .63f, .31f, .63f, .36f, .74f, .68f, .74f, .68f, 1, .24f, 1, 0, .78f, 0, .18f), C(.3f, .25f, .3f, .41f, .46f, .41f, .51f, .36f, .51f, .3f, .46f, .25f) },
            ['7'] = new[] { C(.12f, 0, .44f, 0, .78f, .76f, .78f, 1, 0, 1, 0, .73f, .42f, .73f) },
            ['8'] = new[] { C(.18f, 0, .62f, 0, .8f, .16f, .8f, .42f, .69f, .52f, .77f, .62f, .77f, .86f, .6f, 1, .2f, 1, .03f, .86f, .03f, .62f, .11f, .52f, 0, .42f, 0, .16f), C(.3f, .21f, .3f, .41f, .5f, .41f, .5f, .21f), C(.31f, .61f, .31f, .79f, .49f, .79f, .49f, .61f) },
            ['9'] = new[] { C(.12f, 0, .56f, 0, .8f, .22f, .8f, .82f, .6f, 1, .2f, 1, 0, .82f, 0, .52f, .18f, .37f, .49f, .37f, .44f, .26f, .12f, .26f), C(.34f, .59f, .29f, .64f, .29f, .7f, .34f, .75f, .5f, .75f, .5f, .59f) },
            ['-'] = new[] { C(0, .36f, .46f, .36f, .46f, .62f, 0, .62f) },
            ['!'] = new[] { C(.02f, .34f, .28f, .34f, .34f, 1, -0.04f, 1), C(.02f, 0, .28f, 0, .28f, .24f, .02f, .24f) },
            ['.'] = new[] { C(0, 0, .27f, 0, .27f, .26f, 0, .26f) },
            [','] = new[] { C(0.02f, -0.16f, 0.16f, -0.16f, 0.3f, 0.1f, 0.3f, 0.26f, 0.03f, 0.26f, 0.03f, 0, 0.1f, 0) },
            [':'] = new[] { C(0, 0.08f, 0.27f, 0.08f, 0.27f, 0.34f, 0, 0.34f), C(0, 0.5f, 0.27f, 0.5f, 0.27f, 0.76f, 0, 0.76f) },
            ['?'] = new[] { C(0.2f, 0.34f, 0.48f, 0.34f, 0.48f, 0.45f, 0.74f, 0.6f, 0.74f, 0.86f, 0.58f, 1, 0.04f, 1, 0.04f, 0.75f, 0.42f, 0.75f, 0.42f, 0.66f, 0.2f, 0.52f), C(0.2f, 0, 0.48f, 0, 0.48f, 0.24f, 0.2f, 0.24f) },
            ['/'] = new[] { C(0, -0.06f, 0.26f, -0.06f, 0.6f, 1.06f, 0.34f, 1.06f) },
            ['+'] = new[] { C(0.2f, 0.14f, 0.42f, 0.14f, 0.42f, 0.38f, 0.64f, 0.38f, 0.64f, 0.6f, 0.42f, 0.6f, 0.42f, 0.84f, 0.2f, 0.84f, 0.2f, 0.6f, 0, 0.6f, 0, 0.38f, 0.2f, 0.38f) },
            ['L'] = new[] { C(0, 0, .74f, 0, .74f, .27f, .31f, .27f, .31f, 1, 0, 1) },
            ['H'] = new[] { C(0, 0, .3f, 0, .3f, .36f, .54f, .36f, .54f, 0, .84f, 0, .84f, 1, .54f, 1, .54f, .62f, .3f, .62f, .3f, 1, 0, 1) },
            ['W'] = new[] { C(.16f, 0, .46f, 0, .57f, .42f, .68f, 0, .98f, 0, 1.14f, 1, .85f, 1, .8f, .5f, .68f, .86f, .46f, .86f, .34f, .5f, .29f, 1, 0, 1) },
            ['K'] = new[] { C(0, 0, .3f, 0, .3f, .32f, .36f, .38f, .54f, 0, .9f, 0, .6f, .56f, .88f, 1, .54f, 1, .3f, .64f, .3f, 1, 0, 1) },
            ['S'] = new[] { C(0, 0, .6f, 0, .78f, .17f, .78f, .45f, .6f, .6f, .32f, .6f, .32f, .74f, .74f, .74f, .74f, 1, .18f, 1, 0, .84f, 0, .53f, .18f, .38f, .47f, .38f, .47f, .26f, 0, .26f) },
            ['\''] = new[] { C(0, .6f, .15f, .6f, .27f, 1, 0, 1) },
        };

        /// Toutes les lettres de ce texte sont-elles dessinées ?
        public static bool Has(string s) { foreach (char c in s.ToUpperInvariant().Normalize(System.Text.NormalizationForm.FormD)) if (c != ' ' && c is not ('\u0301' or '\u0300' or '\u0302') && !Font.ContainsKey(c)) return false; return s.Length > 0; }
        /// Les contours d'un texte, à plat, pour l'interface (y vers le bas, hauteur h) ; rend la largeur.
        public static float Trace(string s, float h, System.Action<List<Vector2[]>> letter)
        {
            float x = 0, mid = 0; int n = 0; foreach (char c in s.Normalize(System.Text.NormalizationForm.FormD))
            {
                if (c is '\u0301' or '\u0300' or '\u0302') // accents aigu, grave, circonflexe, au-dessus de la lettre précédente
                {
                    var t = c == '\u0302' ? new[] { -.24f, .08f, -.06f, .3f, .06f, .3f, .24f, .08f, .07f, .08f, 0, .17f, -.07f, .08f } : new[] { -.13f, .08f, .02f, .3f, .24f, .3f, .05f, .08f }; var q = new Vector2[t.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new Vector2(mid + (c == '\u0300' ? -1 : 1) * t[i * 2] * h, -t[i * 2 + 1] * h); letter?.Invoke(new List<Vector2[]> { q }); continue;
                }
                if (!Font.TryGetValue(c, out var f)) { x += h * .34f; n++; continue; } float w = 0; foreach (var p in f) for (int i = 0; i < p.Length; i += 2) w = Mathf.Max(w, p[i]);
                if (letter != null) { float a = Mathf.Sin(n * 2.3f + s.Length) * .045f, ca = Mathf.Cos(a), sa = Mathf.Sin(a); var o = new List<Vector2[]>(); foreach (var p in f) { var q = new Vector2[p.Length / 2]; for (int i = 0; i < q.Length; i++) { float u = (p[i * 2] - w / 2) * .86f, v = p[i * 2 + 1] - .5f; q[i] = new Vector2(x + (w * .43f + u * ca - v * sa) * h, h * (.5f - u * sa - v * ca)); } o.Add(q); } letter(o); }
                mid = x + w * .43f * h; x += (w * .86f + .11f) * h; n++;
            }
            return Mathf.Max(0, x - .11f * h);
        }

        /// Place de chaque lettre d'un texte : caractère, centre et angle ; mêmes écarts que Trace.
        public static void Glyphs(string s, float h, System.Action<char, Vector2, float> put)
        {
            float x = 0, mid = 0; int n = 0; foreach (char c in s.Normalize(System.Text.NormalizationForm.FormD))
            {
                if (c is '\u0301' or '\u0300' or '\u0302') { put(c, new Vector2(mid, -.19f * h), 0); continue; } if (!Font.ContainsKey(c)) { x += h * .34f; n++; continue; } float w = Width(c); put(c, new Vector2(x + w * .43f * h, h / 2), Mathf.Sin(n * 2.3f + s.Length) * -.045f); mid = x + w * .43f * h; x += (w * .86f + .11f) * h; n++;
            }
        }
        static float Width(char c) { float w = 0; foreach (var p in Font[c]) for (int i = 0; i < p.Length; i += 2) w = Mathf.Max(w, p[i]); return w; }
        static bool Within(Vector2[] c, Vector2 p) { bool r = false; for (int i = 0, j = c.Length - 1; i < c.Length; j = i++) if (c[i].y > p.y != c[j].y > p.y && p.x < (c[j].x - c[i].x) * (p.y - c[i].y) / (c[j].y - c[i].y) + c[i].x) r = !r; return r; }
        /// Une lettre seule en volume, centrée, accent compris ; rim > 0 : bord émaillé d'une autre couleur.
        public static void Glyph(Transform to, char ch, float h, float depth, float rim, Material face, Material edge)
        {
            foreach (char c in ch.ToString().Normalize(System.Text.NormalizationForm.FormD))
            {
                if (c is '\u0301' or '\u0300' or '\u0302')
                {
                    bool alone = ch == c; var t = c == '\u0302' ? new[] { -.24f, .08f, -.06f, .3f, .06f, .3f, .24f, .08f, .07f, .08f, 0, .17f, -.07f, .08f } : new[] { -.13f, .08f, .02f, .3f, .24f, .3f, .05f, .08f }; var q = new Vector2[t.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new Vector2((c == '\u0300' ? -1 : 1) * t[i * 2] * h, (t[i * 2 + 1] + (alone ? -.19f : .5f + rim * .6f / h)) * h); Solid(to, new List<Vector2[]> { q }, h, depth, rim, face, edge); continue;
                }
                float w = Width(c); var groups = new List<List<Vector2[]>>(); foreach (var f in Font[c]) { var q = new Vector2[f.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new Vector2((f[i * 2] - w / 2) * .86f * h, (f[i * 2 + 1] - .5f) * h); if (groups.Count > 0 && Within(groups[0][0], q[0])) groups[0].Add(q); else groups.Add(new List<Vector2[]> { q }); } foreach (var g in groups) Solid(to, g, h, depth, rim, face, edge);
            }
        }
        /// Une forme libre en volume, à bord émaillé.
        public static void Cut(Transform to, Vector2[] c, float h, float depth, float rim, Material face, Material edge) => Solid(to, new List<Vector2[]> { (Vector2[])c.Clone() }, h, depth, rim, face, edge);
        /// Un jonc : anneau à section ronde, de rayon r et d'épaisseur 2t.
        public static void Ring(Transform to, float r, float t, Material m)
        {
            const int N = 160; var c = new Vector2[N]; for (int i = 0; i < N; i++) c[i] = new Vector2(Mathf.Sin(i * Mathf.PI * 2 / N), Mathf.Cos(i * Mathf.PI * 2 / N)) * r; if (Area(c) < 0) System.Array.Reverse(c); var b = new MeshBuilder();
            for (int i = 0; i < 16; i++) { float a0 = i * Mathf.PI / 16, a1 = (i + 1) * Mathf.PI / 16, am = (a0 + a1) / 2; Strip(b, c, t * Mathf.Cos(a0), -t * Mathf.Sin(a0), t * Mathf.Cos(a1), -t * Mathf.Sin(a1), Mathf.Cos(am), Mathf.Sin(am)); } Models.Part(to, b.Build(), m, default, Vector3.one);
        }
        /// Un disque bombé : rayon, épaisseur, largeur du bord arrondi.
        public static void Disc(Transform to, float r, float depth, float round, Material m)
        {
            const int N = 128; var c = new Vector2[N]; for (int i = 0; i < N; i++) c[i] = new Vector2(Mathf.Sin(i * Mathf.PI * 2 / N), Mathf.Cos(i * Mathf.PI * 2 / N)) * r; if (Area(c) < 0) System.Array.Reverse(c); var b = new MeshBuilder(); Strip(b, c, 0, 0, 0, round - depth, 1, 0);
            for (int i = 0; i < 12; i++) { float a0 = i * Mathf.PI / 24, a1 = (i + 1) * Mathf.PI / 24, am = (a0 + a1) / 2; Strip(b, c, round * (Mathf.Cos(a0) - 1), round - depth - round * Mathf.Sin(a0), round * (Mathf.Cos(a1) - 1), round - depth - round * Mathf.Sin(a1), Mathf.Cos(am), Mathf.Sin(am)); }
            var top = Off(c, -round); for (int i = 0; i < N; i++) b.Triangle(new Vector3(0, 0, -depth), new Vector3(top[i].x, top[i].y, -depth), new Vector3(top[(i + 1) % N].x, top[(i + 1) % N].y, -depth), Vector3.back, default, default, default); Models.Part(to, b.Build(), m, default, Vector3.one);
        }

        /// Contour écarté de r vers l'extérieur de la matière (négatif : vers l'intérieur).
        static Vector2[] Off(Vector2[] c, float r)
        {
            int n = c.Length; var o = new Vector2[n]; Vector2 N(int i) { var d = (c[(i + 1) % n] - c[i % n]).normalized; return new Vector2(d.y, -d.x); }
            for (int i = 0; i < n; i++) { var a = N(i + n - 1); var b = N(i); o[i] = c[i] + Vector2.ClampMagnitude((a + b) / (1 + Vector2.Dot(a, b)), 2.2f) * r; } return o;
        }
        static float Area(Vector2[] c) { float s = 0; for (int i = 0; i < c.Length; i++) { var a = c[i]; var b = c[(i + 1) % c.Length]; s += a.x * b.y - b.x * a.y; } return s / 2; }
        static float X(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d) => X(a, b, c) * X(a, b, d) < -1e-9f && X(c, d, a) * X(c, d, b) < -1e-9f;

        /// Bande entre deux écartements du contour, à deux profondeurs ; side et front orientent la face.
        static void Strip(MeshBuilder m, Vector2[] c, float r0, float z0, float r1, float z1, float side, float front)
        {
            var a = Off(c, r0); var b = Off(c, r1); int n = c.Length; float run = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; var d = (c[j] - c[i]).normalized; var hint = new Vector3(d.y * side, -d.x * side, -front).normalized; float len = (c[j] - c[i]).magnitude, h = Mathf.Abs(z1 - z0) + Mathf.Abs(r1 - r0);
                Vector2 U(Vector2 p, float q, float v) => front > .9f ? p * .4f : new Vector2(q, v) * .4f;
                m.Quad(new Vector3(a[i].x, a[i].y, z0), new Vector3(a[j].x, a[j].y, z0), new Vector3(b[j].x, b[j].y, z1), new Vector3(b[i].x, b[i].y, z1), hint, U(a[i], run, 0), U(a[j], run + len, 0), U(b[j], run + len, h), U(b[i], run, h)); run += len;
            }
        }
        /// Face pleine : les trous sont reliés au contour, puis on coupe les oreilles.
        static void Fill(MeshBuilder m, List<Vector2[]> cs, float z)
        {
            var p = new List<Vector2>(cs[0]);
            for (int h = 1; h < cs.Count; h++)
            {
                var q = cs[h]; int bi = 0, bj = 0; float best = 1e9f;
                for (int i = 0; i < p.Count; i++) for (int j = 0; j < q.Length; j++)
                {
                    float d = (p[i] - q[j]).sqrMagnitude; if (d >= best) continue; var u = p[(i + p.Count - 1) % p.Count]; var w = p[(i + 1) % p.Count]; bool l = X(u, p[i], q[j]) > 0, r = X(p[i], w, q[j]) > 0; if (X(u, p[i], w) >= 0 ? !(l && r) : !(l || r)) continue; /* le pont part vers la matière, même d'un point doublé */ bool clear = true; for (int k = 0; k < p.Count && clear; k++) clear = !Cross(p[i], q[j], p[k], p[(k + 1) % p.Count]); for (int o = h; o < cs.Count && clear; o++) for (int k = 0; k < cs[o].Length && clear; k++) clear = !Cross(p[i], q[j], cs[o][k], cs[o][(k + 1) % cs[o].Length]); if (clear) (best, bi, bj) = (d, i, j);
                }
                var add = new List<Vector2>(); for (int k = 0; k <= q.Length; k++) add.Add(q[(bj + k) % q.Length]); add.Add(p[bi]); p.InsertRange(bi + 1, add);
            }
            void T(Vector2 a, Vector2 b, Vector2 c) => m.Triangle(new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z), new Vector3(c.x, c.y, z), Vector3.back, a * .4f, b * .4f, c * .4f);
            for (int guard = 0; p.Count > 3 && guard < 400; guard++)
            {
                int n = p.Count, pick = -1; float good = -1;
                for (int i = 0; i < n; i++)
                {
                    var a = p[(i + n - 1) % n]; var b = p[i]; var c = p[(i + 1) % n]; float s = X(a, b, c); if (s < -1e-7f) continue; bool ear = true;
                    foreach (var q in p) if (q != a && q != b && q != c && X(a, b, q) > -1e-6f && X(b, c, q) > -1e-6f && X(c, a, q) > -1e-6f) { ear = false; break; }
                    float w = s < 1e-6f ? 1e6f : s / ((a - b).sqrMagnitude + (b - c).sqrMagnitude + (c - a).sqrMagnitude); if (ear && w > good) (good, pick) = (w, i);
                }
                if (pick < 0) break; if (good < 1e5f) T(p[(pick + n - 1) % n], p[pick], p[(pick + 1) % n]); p.RemoveAt(pick);
            }
            if (p.Count == 3) T(p[0], p[1], p[2]);
        }

        /// Une lettre : bord épais biseauté et face en creux si rim > 0, sinon un simple relief.
        static void Letter(Transform to, char ch, float h, float squash, float depth, float rim, Material face, Material edge)
        {
            var cs = new List<Vector2[]>(); foreach (var f in Font[ch]) { var c = new Vector2[f.Length / 2]; for (int i = 0; i < c.Length; i++) c[i] = new Vector2(f[i * 2] * h * squash, f[i * 2 + 1] * h); cs.Add(c); } Solid(to, cs, h, depth, rim, face, edge);
        }
        /// Un contour et ses trous, mis en relief.
        static void Solid(Transform to, List<Vector2[]> cs, float h, float depth, float rim, Material face, Material edge)
        {
            for (int i = 0; i < cs.Count; i++) if (Area(cs[i]) > 0 == i > 0) System.Array.Reverse(cs[i]);
            var a = new MeshBuilder(); var b = new MeshBuilder(); float v = h * (rim > 0 ? .016f : .03f);
            if (rim <= 0) { var top = new List<Vector2[]>(); foreach (var c in cs) { Strip(a, c, 0, 0, 0, v - depth, 1, 0); Strip(a, c, 0, v - depth, -v, -depth, 1, 1); top.Add(Off(c, -v)); } Fill(a, top, -depth); Models.Part(to, a.Build(), face, default, Vector3.one); return; }
            for (int i = 0; i < cs.Count; i++)
            {
                var c = cs[i]; float r = i == 0 ? rim : rim * .5f, cut = h * .035f; Strip(a, c, r, 0, r, v - depth, 1, 0); Strip(a, c, r, v - depth, r - v, -depth, 1, 1); Strip(a, c, r - v, -depth, v * .7f, -depth, 0, 1); Strip(a, c, v * .7f, -depth, 0, v * .7f - depth, -1, 1); Strip(a, c, 0, v * .7f - depth, 0, cut - depth, -1, 0);
            }
            Fill(b, cs, h * .035f - depth); Models.Part(to, a.Build(), edge, default, Vector3.one); Models.Part(to, b.Build(), face, default, Vector3.one);
        }
        /// Un mot centré entre x0 et x1 ; il est réduit s'il dépasse, pour rester toujours dans son bloc.
        static void Word(Transform p, string s, float x0, float x1, float y, float z, float h, float squash, float gap, float depth, float rim, float wild, Material face, Material edge)
        {
            float W(char c) { float m = 0; foreach (var f in Font[c]) for (int i = 0; i < f.Length; i += 2) m = Mathf.Max(m, f[i]); return m * squash; }
            float all = 0; foreach (char c in s) all += W(c); float k = Mathf.Min(h, (x1 - x0 - 2 * rim) / (all + gap * (s.Length - 1))), x = (x0 + x1 - (all + gap * (s.Length - 1)) * k) / 2;
            for (int i = 0; i < s.Length; i++) { float w = W(s[i]) * k, t = Mathf.Sin(i * 2.3f + s.Length) * wild; var n = Models.Node(s[i].ToString(), p, new Vector3(x + w / 2, y + (h - k) / 2 + k / 2 + t * .012f * k, z)); n.localRotation = Quaternion.Euler(0, 0, t); var o = Models.Node("Relief", n, new Vector3(-w / 2, -k / 2, 0)); Letter(o, s[i], k, squash, depth, rim, face, edge); x += w + gap * k; }
        }

        public const float Wide = 5.6f, Tall = 3.3f;
        public static Transform Build(Transform parent, bool top = true)
        {
            Material Mat(string c, float shine) { var m = new Material(Art.Porcelain) { color = Palette.Hex(c) }; m.SetFloat("_Smoothness", shine); return m; }
            Material ivory = Mat("FFF6E2", .55f), blue = Mat("1E4A9E", .8f), mint = Mat("6FC9B4", .62f), honey = Mat("F3B13C", .62f), cream = Mat("FFDC8A", .5f); var root = Models.Node("Logo", parent); var one = Vector3.one;
            foreach (int s in new[] { -1, 1 })
            {
                var f = Models.Node(s < 0 ? "Gauche" : "Droite", root); f.localRotation = Quaternion.Euler(0, -31 * s, 0); float cut = s < 0 ? .56f : .5f, row = s < 0 ? 1.45f : 1.9f;
                // quatre blocs de céramique par face, aux couleurs alternées
                for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) { float a = i == 0 ? 0 : Wide * cut, b = i == 0 ? Wide * cut : Wide, lo = j == 0 ? 0 : i == 0 ? row : 3.3f - row, hi = j == 0 ? i == 0 ? row : 3.3f - row : Tall; Kitchen.Block(f, i == 0 ? honey : mint, new Vector3(s * (a + b) / 2, (lo + hi) / 2, .8f + (i + j) % 2 * .05f), new Vector3(b - a - .02f, hi - lo - .02f, 1.6f), .09f, i * 3 + j + 2 + s); }
                Kitchen.Block(f, Art.Wood, new Vector3(s * (Wide + .12f) / 2, -.5f, .7f), new Vector3(Wide + .12f, 1, 1.9f), .05f, 7 + s); foreach (float x in new[] { .22f, Wide - .1f }) foreach (float y in new[] { -.2f, -.8f }) Models.Part(f, Shapes.Ball, Art.Brass, new Vector3(s * x, y, -.25f), new Vector3(.06f, .06f, .035f));
                float A(float u, float v) => s < 0 ? -v : u; Word(f, s < 0 ? "STE" : "AM", A(.1f, Wide - .3f), s < 0 ? -.1f : Wide - .3f, .36f, 0, 2.6f, s < 0 ? .69f : .87f, .15f, .5f, .14f, 2, ivory, blue);
                Word(f, s < 0 ? "CARNET" : "D'OMBRES", A(.38f, Wide - .25f), s < 0 ? -.38f : Wide - .25f, -.8f, -.24f, .62f, 1, .16f, .14f, 0, 2, cream, cream);
            }
            var left = root.Find("Gauche"); Word(left, "LITTLE", -Wide + .1f, -.75f, Tall + .02f, .55f, 1.2f, .84f, .18f, .4f, .085f, 3, ivory, blue);
            if (!top) return root; var right = root.Find("Droite"); var pot = Models.Anis(right); pot.root.localPosition = new Vector3(2.15f, Tall, .8f); pot.root.localScale = one * 1.75f; pot.root.localRotation = Quaternion.Euler(0, 150, 0); foreach (var r in pot.root.GetComponentsInChildren<Renderer>()) r.sharedMaterials = new[] { r.sharedMaterials[0] }; // pas de silhouette à travers les lettres
            foreach (var (x, y, z, r) in new[] { (3.85f, .3f, .75f, 14f), (4.62f, .3f, .85f, -22f), (4.2f, .87f, .8f, 34f) }) { var c = Models.Sugar(right); c.localPosition = new Vector3(x, Tall + y, z); c.localRotation = Quaternion.Euler(0, r, 0); c.localScale = one * 1.8f; }
            return root;
        }
    }
}
