using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    /// La nourriture, modélisée par le code : ce qui sort du mur, ce qui fait l'ombre, et ce qui garnit la table.
    public static class Food
    {
        static readonly Dictionary<string, Material> mats = new(); static Material lit; static readonly Dictionary<string, Mesh> meshes = new();
        static Vector3 V(float x, float y, float z) => new(x, y, z); static readonly Vector3 One = Vector3.one;
        /// Matière unie ; gardée en mémoire d'un niveau à l'autre.
        public static Material Mat(string hex, float smooth = .35f, float metal = 0, bool twoSided = false)
        {
            string id = $"{hex} {smooth} {metal} {twoSided}"; if (mats.TryGetValue(id, out var m) && m) return m; if (!lit) lit = Resources.Load<Material>("PVLit");
            m = new Material(lit) { color = Palette.Hex(hex) }; m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); if (twoSided) m.SetFloat("_Cull", 0); return mats[id] = m;
        }
        static Mesh Once(string id, System.Func<Mesh> make) { if (meshes.TryGetValue(id, out var m) && m) return m; m = make(); m.name = id; return meshes[id] = m; }
        static Transform P(Transform p, Mesh m, Material a, Vector3 at, Vector3? s = null, Quaternion? q = null) => Models.Part(p, m, a, at, s ?? One, q);
        static Transform Ball(Transform p, Material m, Vector3 at, Vector3 s, Quaternion? q = null) => Models.Part(p, Shapes.Ball, m, at, s, q);

        /// Galette plate : un contour (x, z) étiré vers le bas sur l'épaisseur voulue ; le dessus est à y = 0.
        static Mesh Slab(Vector2[] o, float thick)
        {
            var b = new MeshBuilder(); var c = Vector2.zero; foreach (var p in o) c += p / o.Length; Vector3 T(Vector2 p, float y) => V(p.x, y, p.y); int n = o.Length; float e = Mathf.Min(.018f, thick * .3f);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = o[i], q = o[(i + 1) % n], pi = Vector2.Lerp(p, c, .05f), qi = Vector2.Lerp(q, c, .05f); var mid = (p + q) / 2 - c; var side = V(mid.x, 0, mid.y); // bord arrondi, dessus, tranche, dessous
                b.Triangle(T(c, 0), T(pi, 0), T(qi, 0), Vector3.up, c, pi, qi); b.Quad(T(pi, 0), T(qi, 0), T(q, -e), T(p, -e), side + Vector3.up, pi, qi, q, p); b.Quad(T(p, -e), T(q, -e), T(q, -thick), T(p, -thick), side, p, q, q, p); b.Triangle(T(c, -thick), T(p, -thick), T(q, -thick), Vector3.down, c, p, q);
            }
            return b.Build();
        }
        /// Tranche de pain de mie : bords droits côté mur, et la croûte bombée qui dépasse.
        static Vector2[] Toast(float k)
        {
            var o = new List<Vector2> { new(-.46f, 0), new(-.46f, -.46f) }; for (int i = 0; i <= 14; i++) { float a = Mathf.PI * (1 - i / 14f); o.Add(new Vector2(Mathf.Cos(a) * .5f, -.53f - Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), .7f) * .19f)); } o.Add(new Vector2(.46f, -.46f)); o.Add(new Vector2(.46f, 0));
            var r = o.ToArray(); for (int i = 0; i < r.Length; i++) r[i] = new Vector2(r[i].x * k, (r[i].y + .36f) * k - .36f); return r;
        }
        static Vector2[] Oval(float k) { var o = new Vector2[26]; for (int i = 0; i < 26; i++) { float a = i / 26f * Mathf.PI * 2, w = 1 + .035f * Mathf.Sin(a * 3 + 1); o[i] = new Vector2(Mathf.Cos(a) * .5f * k * w, -.34f + Mathf.Sin(a) * .39f * k * w); } return o; }

        static readonly string[] Pastel = { "F2A0B5", "A6D6A8", "F6DA78", "B9A0DC", "94C8E6", "F2AE74" };
        /// L'aliment qui fait l'ombre est aussi celui qui sort du mur : on marche dessus. Le dessus est à y = 0 et il dépasse de 0,72 vers la pièce.
        /// pile : l'ombre vient d'une pile (crêpes, fromages, macarons, bougies) ; sinon, d'une baguette (tartines, pain, sucre d'orge, cierge).
        public static void Step(Transform r, int theme, bool pile, float w, int i)
        {
            Vector3 O(float k = 1) => V(w * k, 1, .74f * k); var mid = V(0, 0, -.35f);
            if (pile)
            { // une marche pleine, assez large et assez haute pour toucher ses voisines : aucun jour dans le chemin
                float full = w + .13f; void Slice(string hex, float shine, float top, float tall, float deep) => Kitchen.Block(r, Mat(hex, shine), V(0, top - tall / 2, -deep / 2 + .02f), V(full, tall, deep), .035f, i);
                if (theme == 1) { Slice("DDA456", .22f, -.05f, .37f, .74f); Slice("B26A28", .42f, 0, .1f, .77f); for (int k = 0; k < 3; k++) Ball(r, Mat("F3DDB0", .1f), V(w * (-.3f + k * .3f), -.001f, -.36f), V(.02f, .007f, .2f), Quaternion.Euler(0, 24, 0)); return; }
                if (theme == 2) { var ice = Mat(Pastel[i / 2 % 6], .8f); Slice("FBF7F0", .5f, -.05f, .37f, .74f); Kitchen.Block(r, ice, V(0, -.045f, -.365f), V(full, .09f, .77f), .035f, i); for (int k = 0; k < 4; k++) Ball(r, ice, V(w * (-.36f + k * .24f), -.09f - (k * 3 + i) % 4 * .02f, -.735f), V(.04f, .06f + (k * 3 + i) % 4 * .025f, .03f)); return; }
                Slice(theme == 0 ? "D9A05A" : "5A2A20", .3f, -.06f, .36f, .66f);
            }
            switch (theme * 2 + (pile ? 1 : 0))
            {
                case 0: // tartine grillée
                    P(r, Once("Croûte", () => Slab(Toast(1), .15f)), Mat("A8622A", .3f), V(0, -.006f, .01f), V(w, 1, 1)); P(r, Once("Mie", () => Slab(Toast(.86f), .02f)), Mat("EBC07C", .12f), V(0, 0, .0f), V(w, 1, 1));
                    if (i % 3 == 1) Models.Part(r, Shapes.Rounded, Mat("F8DC6A", .55f), V(0, .012f, -.36f), V(w * .42f, .03f, .17f), Quaternion.Euler(0, 14, 0)); break;
                case 1: // crêpes
                    for (int k = 0; k < 2; k++) P(r, Once("Crêpe du mur", () => Shapes.Lathe(44, 0, -.1f, .44f, -.1f, .5f, -.07f, .5f, -.03f, .46f, 0, 0, 0)), Mat((i + k) % 2 == 0 ? "D9943E" : "E8B061", .3f), mid + V(0, -.1f * k, 0), O()); Models.Part(r, Shapes.Rounded, Mat("F8DC6A", .6f), mid + V(0, .008f, 0), V(w * .3f, .025f, .15f), Quaternion.Euler(0, i * 40, 0)); break;
                case 2: // bout de baguette
                    var crust = Once("Baguette", () => Shapes.Lathe(36, 1, -.02f, 1, .45f, .96f, .56f, .82f, .67f, .56f, .74f, .25f, .775f, 0, .78f)); P(r, crust, Mat("C48438", .34f), V(0, -.13f, 0), V(w * .53f, 1, .13f), Quaternion.Euler(-90, 0, 0));
                    for (int k = 0; k < 2; k++) Ball(r, Mat("F0D29A", .12f), V(0, -.014f, -.2f - k * .27f), V(w * .32f, .022f, .045f), Quaternion.Euler(0, 32, 0)); break;
                case 3: // meule de fromage
                    P(r, Once("Meule du mur", () => Shapes.Lathe(44, 0, -.27f, .45f, -.27f, .5f, -.22f, .5f, -.05f, .47f, -.004f, .42f, 0, 0, -.004f)), Mat(i % 2 == 0 ? "B4231A" : "E39A22", .55f), mid, O()); P(r, Shapes.Cylinder(.43f, .43f, .006f, 40), Mat(i % 2 == 0 ? "F6CF57" : "FBE7A6", .3f), mid + V(0, -.004f, 0), O());
                    for (int k = 0; k < 5; k++) Ball(r, Mat(i % 2 == 0 ? "D39A28" : "DDB65E", .2f), mid + V(w * .3f * Mathf.Cos(k * 2.4f + i), .001f, .2f * Mathf.Sin(k * 2.4f + i)), V(.03f + k % 3 * .012f, .004f, .026f + k % 3 * .01f)); break;
                case 4: // sucre d'orge
                    P(r, Once("Sucre d'orge", () => Shapes.Lathe(32, .5f, -.02f, .5f, .66f, .42f, .74f, .2f, .775f, 0, .78f)), Mat("FFF6F0", .85f), V(0, -.12f, 0), V(w, 1, .24f), Quaternion.Euler(-90, 0, 0)); for (int k = 0; k < 4; k++) P(r, Shapes.Ring(.485f, .035f, 360, 32), Mat("D6243A", .85f), V(0, -.12f, -.1f - k * .17f), V(w, 1.1f, .24f), Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(0, 0, 9)); break;
                case 5: // macaron
                    var c = Mat(Pastel[i % 6], .42f); var top = Once("Coque", () => Shapes.Lathe(40, .47f, -.09f, .5f, -.08f, .5f, -.05f, .44f, -.018f, .3f, -.002f, 0, 0)); P(r, top, c, mid, O()); P(r, Shapes.Cylinder(.46f, .46f, .045f, 36), Mat("FFF1DE", .3f), mid + V(0, -.128f, 0), O()); P(r, top, c, mid + V(0, -.21f, 0), V(w, -1, .74f)); break;
                case 6: // cierge couché
                    P(r, Once("Cierge", () => Shapes.Lathe(32, .5f, -.02f, .5f, .6f, .47f, .66f, .3f, .67f, 0, .64f)), Mat("8E1A22", .55f), V(0, -.11f, 0), V(w, 1, .22f), Quaternion.Euler(-90, 0, 0)); P(r, Shapes.Ring(.49f, .03f, 360, 32), Art.Brass, V(0, -.11f, -.08f), V(w, 1, .22f), Quaternion.Euler(-90, 0, 0)); Flame(r, V(0, -.1f, -.69f), .55f); break;
                default: // grosse bougie
                    P(r, Once("Bougie du mur", () => Shapes.Lathe(40, 0, -.34f, .47f, -.34f, .47f, -.03f, .43f, 0, .3f, -.012f, 0, -.014f)), Mat(i % 2 == 0 ? "F1E4C6" : "8E1A22", .5f), mid, O()); P(r, Shapes.Lathe(40, 0, -.42f, .5f, -.42f, .52f, -.38f, .5f, -.33f, 0, -.33f), Art.Brass, mid, O()); for (int k = 0; k < 3; k++) Ball(r, Mat(i % 2 == 0 ? "F1E4C6" : "8E1A22", .5f), V(w * (-.3f + k * .28f), -.1f - k % 2 * .05f, -.66f + (k == 1 ? -.03f : 0.03f)), V(.035f, .1f, .03f)); Flame(r, V(w * .3f, -.02f, -.08f), .7f); break;
            }
        }
        /// Grande tartine beurrée, large de w : la plateforme du grille-pain.
        public static void Tartine(Transform r, float w)
        {
            Kitchen.Block(r, Mat("9C5A26", .32f), V(0, -.085f, -.36f), V(w, .15f, .76f), .05f, 3); Kitchen.Block(r, Mat("EBC07C", .12f), V(0, -.012f, -.36f), V(w - .1f, .024f, .66f), .012f, 5); Kitchen.Block(r, Mat("F8DC6A", .6f), V(w * .1f, .006f, -.38f), V(w * .34f, .026f, .26f), .012f).localRotation = Quaternion.Euler(0, 9, 0);
        }
        /// Grille-pain chromé, dont le dessus arrive à top ; il est posé sur une boîte à pain s'il doit être plus haut. bread : le pain, repéré par son dessus.
        public static void Toaster(Transform p, float top, out Transform bread, out Transform lever)
        {
            float h = .42f, y = top - h; var steel = Mat("C6CCD0", .86f, .85f); if (y > .06f) { Kitchen.Block(p, Mat("F1E6CC", .55f), V(0, y / 2, 0), V(1.12f, y, .74f), .06f, 2); Kitchen.Block(p, Mat("B8352B", .6f), V(0, y - .07f, 0), V(1.14f, .07f, .76f), .02f, 2); Models.Part(p, Shapes.Ball, Art.Brass, V(0, y * .5f, -.39f), One * .05f); } y = Mathf.Max(0, y);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) P(p, Shapes.Cylinder(.05f, .05f, .05f, 16), Art.Ink, V(a * .34f, y, b * .16f)); Kitchen.Block(p, steel, V(0, y + .04f + (h - .04f) / 2, 0), V(.95f, h - .04f, .5f), .09f, 0); Kitchen.Block(p, Mat("B8352B", .7f), V(0, y + .1f, 0), V(.97f, .07f, .52f), .02f); Kitchen.Block(p, Art.Ink, V(0, top - .004f, 0), V(.76f, .014f, .15f), .004f);
            Kitchen.Block(p, Art.Ink, V(.474f, top - .2f, 0), V(.012f, .27f, .05f), .004f); lever = N(p, "Manette", V(.53f, top - .1f, 0)); Kitchen.Block(lever, Mat("1C1C1E", .6f), default, V(.13f, .06f, .17f), .02f); P(p, Shapes.Cylinder(.06f, .05f, .03f, 24), Mat("1C1C1E", .6f), V(-.28f, y + .23f, -.25f), One, Quaternion.Euler(-90, 0, 0));
            bread = N(p, "Pain", V(0, top + .05f, 0)); Kitchen.Block(bread, Mat("A8622A", .3f), V(0, -.35f, 0), V(.7f, .7f, .1f), .035f, 1); Kitchen.Block(bread, Mat("EBC07C", .12f), V(0, -.35f, 0), V(.6f, .6f, .108f), .03f, 4);
        }
        /// Rouge, bleu, jaune : les trois sirops, dans l'ordre des crans.
        public static readonly string[] Syrups = { "F0283C", "2F7BFF", "FFC21E" };
        /// Marche en gelée, teintée comme le sirop qui la fait apparaître.
        public static void JellyStep(Transform r, float w, string hex, int i)
        {
            float full = w + .13f; Kitchen.Block(r, Mat(hex, .96f), V(0, -.21f, -.35f), V(full, .42f, .76f), .06f, i); for (int k = 0; k < 3; k++) Ball(r, Mat("FFFFFF", .5f), V(w * (-.3f + k * .3f), .002f, -.2f - (k * 3 + i) % 4 * .12f), V(.022f, .012f, .022f));
        }
        /// Pile de gelées cannelées, au rayon et à la hauteur exacts de l'énigme.
        public static void JellyPile(Transform t, float r, float h, string hex)
        {
            int c = Mathf.Max(1, Mathf.RoundToInt(h / .3f)); for (int i = 0; i < c; i++) { P(t, Once("Gelée empilée", () => Shapes.Lathe(16, 0, 0, .96f, 0, 1, .08f, .93f, .5f, .97f, .9f, .9f, 1, 0, 1)), Mat(hex, .97f), V(0, h * i / c, 0), V(r, h / c, r), Quaternion.Euler(0, i * 11, 0)); P(t, Shapes.Cylinder(.88f, .88f, .012f, 24), Mat("FFF6EC", .5f), V(0, h * (i + 1) / c - .012f, 0), V(r, 1, r)); }
        }
        /// Marche de cire blanche, avec ses coulures figées.
        public static void WaxStep(Transform r, float w, int i)
        {
            var m = Mat("F6EBD2", .62f); float full = w + .1f; Kitchen.Block(r, m, V(0, -.09f, -.36f), V(full, .18f, .78f), .05f, i); for (int k = 0; k < 3; k++) { float l = .1f + .07f * ((i * 3 + k * 5) % 5); Ball(r, m, V(w * (-.32f + k * .32f), -.12f - l * .6f, -.72f), V(.045f, l, .04f)); }
        }
        /// Plateau de balance vu en ombre : porcelaine bordée d'or.
        public static void Salver(Transform r, float w) { Kitchen.Block(r, Art.Gold, V(0, -.09f, -.36f), V(w, .12f, .76f), .04f); Kitchen.Block(r, Art.Porcelain, V(0, -.018f, -.36f), V(w - .05f, .036f, .72f), .012f); }
        /// Balance de cuisine à plateaux suspendus. high : hauteur que rien ne dépasse. Le plateau de droite porte un pain, ou un verre sous un robinet.
        public static void Balance(Transform g, Stage.Plate p, float high)
        {
            float top = high + .3f; P(g, Shapes.Lathe(48, 0, 0, .3f, 0, .32f, .04f, .26f, .08f, .1f, .14f, .06f, .24f, 0, .24f), Art.Brass, default); P(g, Shapes.Cylinder(.045f, .035f, top - .1f, 20), Art.Brass, V(0, .1f, 0)); Ball(g, Art.Gold, V(0, top + .1f, 0), One * .075f);
            p.tr = N(g, "Fléau", V(0, top, 0)); P(p.tr, Shapes.Tube(.03f, .042f, V(-Stand.Arm, 0, 0), V(-.35f, .035f, 0), V(0, .05f, 0), V(.35f, .035f, 0), V(Stand.Arm, 0, 0)), Art.Brass, default); foreach (int s in new[] { -1, 1 }) Ball(p.tr, Art.Gold, V(s * Stand.Arm, 0, 0), One * .05f);
            p.pans = new Transform[2]; p.chains = new Transform[6]; for (int j = 0; j < 2; j++) { p.pans[j] = N(g, "Plateau", default); P(p.pans[j], Shapes.Lathe(52, 0, -.035f, .3f, -.03f, .43f, -.01f, .45f, .01f, .43f, .01f, .3f, -.012f, 0, -.015f), j == 0 ? Art.Porcelain : Art.Copper, default); P(p.pans[j], Shapes.Ring(.44f, .012f, 360, 48), Art.Gold, V(0, .005f, 0)); for (int i = 0; i < 3; i++) p.chains[j * 3 + i] = P(g, Shapes.Cylinder(.009f, .009f, 1, 8), Art.Brass, default); }
            p.load = N(p.pans[1], "Poids", default); if (p.Make == Make.Scale) { Buns(p.load, .4f, .36f, 1); return; }
            P(p.pans[1], Shapes.Lathe(40, 0, 0, .3f, 0, .32f, .03f, .34f, .36f, .36f, .37f, .37f, .36f, .355f, .02f), Mat("DDEBF2", .96f), default); P(p.load, Shapes.Cylinder(.325f, .325f, 1, 36), Mat("6FC3EE", .95f), default);
            float y = high + .5f; var from = V(Stand.Arm, y, .75f); P(g, Shapes.Lathe(36, 0, 0, .2f, 0, .21f, .05f, .08f, .09f, 0, .09f), Art.Copper, V(Stand.Arm, 0, .75f)); P(g, Shapes.Tube(.05f, .05f, V(Stand.Arm, .05f, .75f), V(Stand.Arm, y * .5f, .75f), from, V(Stand.Arm, y + .1f, .6f), V(Stand.Arm, y + .12f, .3f), V(Stand.Arm, y + .08f, .06f), V(Stand.Arm, y - .06f, 0)), Art.Copper, default); p.lever = N(g, "Robinet", from + V(0, .12f, 0)); P(p.lever, Shapes.Cylinder(.03f, .03f, .12f, 12), Art.Brass, default); P(p.lever, Shapes.Tube(.035f, .035f, V(-.2f, .13f, 0), V(.2f, .13f, 0)), Art.Enamel, default); P(p.lever, Shapes.Tube(.035f, .035f, V(0, .13f, -.2f), V(0, .13f, .2f)), Art.Enamel, default);
            p.stream = N(g, "Eau", V(Stand.Arm, y - .07f, 0)); P(p.stream, Shapes.Cylinder(.035f, .045f, 1, 14), Mat("8AD2F5", .95f), V(0, -1, 0)); p.stream.gameObject.SetActive(false);
        }
        /// Tourniquet à sirops : celui qui est devant la lampe la colore.
        public static Transform Syrup(Transform g)
        {
            P(g, Shapes.Lathe(48, 0, 0, .5f, 0, .52f, .03f, .3f, .06f, 0, .06f), Art.Brass, default); var t = N(g, "Tourniquet", V(0, .06f, 0)); P(t, Shapes.Cylinder(.5f, .5f, .035f, 48), Art.Wood, default); P(t, Shapes.Cylinder(.02f, .02f, .62f, 12), Art.Brass, default); Ball(t, Art.Gold, V(0, .64f, 0), One * .045f);
            for (int i = 0; i < 3; i++) { var b = N(t, "Sirop", Quaternion.Euler(0, i * 120, 0) * V(0, .035f, -.29f)); P(b, Once("Bouteille de sirop", () => Shapes.Lathe(32, 0, 0, .13f, 0, .15f, .02f, .15f, .26f, .13f, .32f, .05f, .4f, .045f, .5f, .055f, .51f, .055f, .53f, 0, .53f)), Mat(Syrups[i], .97f), default); P(b, Shapes.Cylinder(.04f, .035f, .07f, 16), Mat("B98A54", .2f), V(0, .52f, 0)); P(b, Shapes.Cylinder(.153f, .153f, .12f, 32), Mat("FFF4E0", .2f), V(0, .08f, 0)); } return t;
        }
        /// Cloche d'argent poli : tournée vers le mur, elle renvoie l'ombre à l'envers.
        public static Transform Cloche(Transform g)
        {
            P(g, Shapes.Lathe(44, 0, 0, .42f, 0, .44f, .04f, .1f, .1f, .06f, .3f, 0, .3f), Art.Brass, default); var t = N(g, "Cloche", V(0, .72f, 0)); var up = Quaternion.Euler(78, 0, 0); P(t, Once("Cloche d'argent", () => Shapes.Lathe(64, .56f, -.02f, .58f, 0, .56f, .03f, .54f, .16f, .45f, .32f, .28f, .43f, 0, .47f)), Mat("EEF2F6", .985f, 1), default, One, up); P(t, Shapes.Cylinder(.55f, .55f, .02f, 56), Mat("F6F9FC", .99f, 1), default, One, up); P(t, Shapes.Ring(.57f, .025f, 360, 56), Art.Gold, default, One, up); Ball(t, Art.Gold, up * V(0, .52f, 0), One * .07f); return t;
        }
        public static void WaxPot(Transform g) { P(g, Shapes.Lathe(36, 0, 0, .2f, 0, .23f, .03f, .24f, .22f, .26f, .24f, .22f, .24f, .21f, .05f, 0, .04f), Art.Copper, default); P(g, Shapes.Cylinder(.215f, .215f, .02f, 32), Mat("F6EBD2", .8f), V(0, .18f, 0)); for (int i = 0; i < 4; i++) Ball(g, Mat("F6EBD2", .7f), Quaternion.Euler(0, i * 80, 0) * V(.245f, .16f - i % 2 * .03f, 0), V(.03f, .08f, .03f)); }
        public static void ToffeePot(Transform g) { P(g, Shapes.Lathe(36, 0, 0, .2f, 0, .23f, .03f, .24f, .22f, .26f, .24f, .22f, .24f, .21f, .05f, 0, .04f), Art.Porcelain, default); P(g, Shapes.Cylinder(.215f, .215f, .02f, 32), Mat(Toffee, .95f), V(0, .19f, 0)); for (int i = 0; i < 4; i++) Ball(g, Mat(Toffee, .95f), Quaternion.Euler(0, i * 80, 0) * V(.245f, .15f - i % 2 * .03f, 0), V(.03f, .09f, .03f)); }
        /// Petite rangée d'aliments de plus en plus hauts, pour les défis.
        public static void Rack(Transform t, int theme, bool pile, int n)
        {
            Kitchen.Block(t, Art.Wood, V(0, .04f, 0), V(n * .3f + .2f, .08f, .5f), .03f, 7);
            for (int i = 0; i < n; i++) { var k = Models.Node("Aliment", t, V((i - (n - 1) / 2f) * .3f, .08f, 0)); float h = .22f + i * .14f; if (pile) Pile(k, theme, .13f, h, i); else { P(k, Shapes.Cylinder(.015f, .015f, h, 8), Art.Brass, default); var q = Models.Node("Tranche", k, V(0, h + .04f, 0)); q.localRotation = Quaternion.Euler(-90, 0, 0); q.localScale = V(.55f, .55f, .55f); Step(q, theme, false, .46f, i); } }
        }

        /// Pile ronde posée sur un plateau tournant : elle garde exactement le rayon et la hauteur de l'énigme.
        public static void Pile(Transform t, int theme, float r, float h, int n)
        {
            void Layers(float thick, System.Action<float, float, int> layer) { int c = Mathf.Max(1, Mathf.RoundToInt(h / thick)); for (int i = 0; i < c; i++) layer(h * i / c, h / c, i); }
            switch (theme)
            {
                case 0: Layers(.085f, (y, e, i) => P(t, Once("Crêpe", () => Shapes.Lathe(44, 0, 0, .9f, 0, 1, .3f, 1, .7f, .92f, 1, 0, 1)), Mat(i % 2 == 0 ? "D9943E" : "E8B061", .3f), V(.012f * (i % 3 - 1), y, 0), V(r * .985f, e, r * .985f))); Models.Part(t, Shapes.Rounded, Mat("F8DC6A", .6f), V(0, h - .012f, 0), V(r * .7f, .024f, r * .7f), Quaternion.Euler(0, 20, 0)); break;
                case 1: Layers(.2f, (y, e, i) => { P(t, Once("Fromage", () => Shapes.Lathe(48, 0, 0, .95f, 0, 1, .12f, 1, .88f, .95f, 1, 0, 1)), Mat(i % 2 == 0 ? "B4231A" : "E39A22", .55f), V(0, y, 0), V(r, e, r)); P(t, Shapes.Cylinder(.86f, .86f, .006f, 40), Mat(i % 2 == 0 ? "F6CF57" : "FBE7A6", .3f), V(0, y + e - .002f, 0), V(r, 1, r)); }); break;
                case 2: Layers(.17f, (y, e, i) => { var c = Mat(Pastel[(i + n) % 6], .42f); P(t, Once("Macaron", () => Shapes.Lathe(44, 0, 0, .7f, .02f, .97f, .16f, 1, .34f, .97f, .4f, .86f, .42f, .86f, .58f, .97f, .6f, 1, .66f, .97f, .84f, .7f, .98f, 0, 1)), c, V(0, y, 0), V(r, e, r)); P(t, Shapes.Cylinder(.93f, .93f, .14f, 40), Mat("FFF1DE", .3f), V(0, y + e * .43f, 0), V(r, e, r)); }); break;
                default: P(t, Shapes.Lathe(44, 0, 0, r, 0, r, .05f, r * .94f, .07f, 0, .07f), Art.Brass, default); P(t, Shapes.Lathe(44, r * .93f, .06f, r * .93f, h - .03f, r * .88f, h, r * .7f, h - .012f, 0, h - .03f), Mat(n % 2 == 0 ? "F1E4C6" : "8E1A22", .45f), default); Flame(t, V(0, h - .02f, 0), .8f); break;
            }
        }
        public const string Toffee = "B5651D";
        /// Colonne de petits pains dorés, collés les uns sur les autres : elle gonfle avec la vapeur.
        public static void Buns(Transform t, float r, float h, int n)
        {
            int c = Mathf.Max(1, Mathf.RoundToInt(h / .27f)); float e = h / c; for (int i = 0; i < c; i++)
            {
                var b = N(t, "Petit pain", V(0, e * i, 0), i * 71 + n * 40); P(b, Once("Mie du pain", () => Shapes.Lathe(44, 0, 0, .8f, 0, .95f, .12f, 1, .34f, .97f, .55f, .9f, .74f)), Mat("DDA456", .22f), default, V(r, e, r)); P(b, Once("Croûte du pain", () => Shapes.Lathe(44, .985f, .42f, .985f, .56f, .92f, .76f, .76f, .91f, .5f, .985f, 0, 1)), Mat(i % 2 == 0 ? "B26A28" : "A65E22", .42f), default, V(r * 1.01f, e, r * 1.01f));
                for (int k = 0; k < 3; k++) Ball(b, Mat("F3DDB0", .1f), V((k - 1) * r * .42f, e * .93f, 0), V(.022f, .016f, r * .34f), Quaternion.Euler(0, 24, 0)); if (i == c - 1) for (int k = 0; k < 9; k++) { float a = k * 2.4f; Ball(b, Mat("FBEFD2", .3f), V(Mathf.Cos(a) * r * (.2f + .05f * k), e * (1 - .012f * k), Mathf.Sin(a) * r * (.2f + .05f * k)), V(.016f, .01f, .024f), Quaternion.Euler(0, a * 50, 0)); }
            }
        }
        /// Four de comptoir en émail, vitré devant et derrière : la lampe éclaire les pains à travers. w : demi-largeur intérieure, h : hauteur intérieure.
        public static Transform Oven(Transform p, float w, float h, out Light glow)
        {
            var o = N(p, "Four", default); var body = Mat("F1E6CC", .75f); var red = Mat("B8352B", .7f); var steel = Mat("C6CCD0", .8f, .85f); const float z = .44f, t = .09f; float W = w + t / 2;
            Kitchen.Block(o, body, V(0, .045f, 0), V(w * 2 + t * 2, .09f, z * 2 + .06f), .03f, 1); Kitchen.Block(o, Art.Ink, V(0, .092f, 0), V(w * 2 - .02f, .012f, z * 2 - .06f), .004f);
            foreach (int a in new[] { -1, 1 }) { Kitchen.Block(o, body, V(a * W, h / 2 + .06f, 0), V(t, h, z * 2 + .04f), .03f, 2); Kitchen.Block(o, Mat("2A2622", .5f), V(a * (w - .004f), h / 2 + .06f, 0), V(.012f, h - .06f, z * 2 - .06f), .004f); for (int k = 0; k < 2; k++) P(o, Shapes.Cylinder(.012f, .012f, z * 2 - .1f, 10), steel, V(a * (w - .01f), h * (.42f + .3f * k), -z + .05f), One, Quaternion.Euler(90, 0, 0)); }
            Kitchen.Block(o, body, V(0, h + .17f, 0), V(w * 2 + t * 2, .22f, z * 2 + .06f), .05f, 4); Kitchen.Block(o, red, V(0, h + .29f, 0), V(w * 2 + t * 2 + .04f, .045f, z * 2 + .1f), .02f, 5);
            for (int k = 0; k < 3; k++) { var q = V(-w + .24f + k * .26f, h + .165f, -z - .03f); P(o, Shapes.Lathe(24, 0, 0, .085f, 0, .08f, .02f, .062f, .03f, .056f, .075f, 0, .08f), Art.Brass, q, One, Quaternion.Euler(-90, 0, 0)); Kitchen.Block(o, Art.Ink, q + V(0, .03f, -.08f), V(.012f, .045f, .008f), .002f); }
            var c = V(w - .26f, h + .165f, -z - .03f); P(o, Shapes.Lathe(32, 0, 0, .1f, 0, .1f, .03f, .086f, .035f, .086f, .026f, 0, .026f), Art.Brass, c, One, Quaternion.Euler(-90, 0, 0)); P(o, Shapes.Cylinder(.084f, .084f, .004f, 32), Mat("FBF6E8", .5f), c + V(0, 0, -.026f), One, Quaternion.Euler(-90, 0, 0)); Kitchen.Block(o, red, c + V(.016f, .02f, -.036f), V(.012f, .06f, .006f), .002f);
            // porte vitrée : cadre d'acier et poignée de laiton
            foreach (int a in new[] { -1, 1 }) Kitchen.Block(o, steel, V(a * (w - .03f), h / 2 + .08f, -z - .03f), V(.11f, h - .04f, .06f), .02f); foreach (float y in new[] { .07f, h + .02f }) Kitchen.Block(o, steel, V(0, y, -z - .03f), V(w * 2 + .05f, .11f, .06f), .02f);
            P(o, Shapes.Tube(.03f, .03f, V(-w * .62f, h + .02f, -z - .03f), V(-w * .62f, h + .02f, -z - .16f), V(w * .62f, h + .02f, -z - .16f), V(w * .62f, h + .02f, -z - .03f)), Art.Brass, default);
            // résistances rougies, devant et derrière les pains
            foreach (float b in new[] { -.36f, .36f }) P(o, Shapes.Cylinder(.014f, .014f, w * 2 - .1f, 12), Art.Flame, V(w - .05f, .125f, b), One, Quaternion.Euler(0, 0, 90));
            glow = Models.Node("Chaleur", o, V(0, .3f, -.36f)).gameObject.AddComponent<Light>(); glow.type = LightType.Point; glow.range = 1.9f; glow.color = Palette.Hex("FF7A2A"); glow.intensity = 2; glow.shadows = LightShadows.None; Kitchen.Layers(glow, Kitchen.NearLayer); return o;
        }
        /// Pain de sucre nappé de glaçage : il fond au jet brûlant.
        public static void SugarLoaf(Transform t, float r, float h, int n)
        {
            var ice = Mat(Pastel[n % 6], .85f); P(t, Once("Pain de sucre", () => Shapes.Lathe(48, 0, 0, 1.08f, 0, 1.06f, .03f, .98f, .08f, .97f, .9f, .93f, .97f, .8f, 1, 0, 1)), Mat("FBF7F0", .55f), default, V(r, h, r)); P(t, Once("Glaçage", () => Shapes.Lathe(48, 1.0f, .86f, 1.03f, .9f, 1, .96f, .84f, 1, 0, 1.004f)), ice, default, V(r, h, r));
            for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9 + n, l = h * (.1f + .09f * ((i * 5 + n * 3) % 4)); Ball(t, ice, V(Mathf.Cos(a) * r * .97f, h * .9f - l * .5f, Mathf.Sin(a) * r * .97f), V(.036f, l * .62f, .036f)); } P(t, Shapes.Cylinder(r * 1.12f, r * 1.05f, .014f, 40), Mat("FFF4EA", .9f), default);
        }
        /// Dalle de caramel dur, avec des coulures figées ; le dessus est à y = 0.
        public static void Caramel(Transform p, float w)
        {
            var m = Mat(Toffee, .92f); Kitchen.Block(p, m, V(0, -.06f, -.45f), V(w, .12f, .8f), .05f, 3); int c = Mathf.RoundToInt(w / .24f); for (int i = 0; i < c; i++) { float l = .07f + .055f * ((i * 7) % 5); Ball(p, m, V(-w / 2 + (i + .5f) * w / c, -.1f - l * .5f, -.83f), V(.05f, l, .045f)); } for (int i = 0; i < c / 2; i++) Ball(p, Mat("E9A84C", .95f), V(-w / 2 + (i + .7f) * w / (c / 2f), -.004f, -.3f - .07f * (i * 5 % 6)), V(.09f, .008f, .05f));
        }
        /// Baguette fine d'une énigme (celle qui projette la pente).
        public static void Stick(Transform p, int theme, Vector3 a, Vector3 c)
        {
            var d = (c - a).normalized; var q = Quaternion.FromToRotation(Vector3.up, d); float len = (c - a).magnitude + .08f; var from = a - d * .04f;
            if (theme == 0)
            { // brochette de tartines
                P(p, Shapes.Cylinder(.022f, .022f, 1), Art.Wood, from, V(1, len, 1), q); int k = Mathf.RoundToInt(len / .21f); for (int i = 0; i < k; i++) { var n = Models.Node("Tranche", p, from + d * (len * (i + .5f) / k)); n.localRotation = q * Quaternion.Euler(0, 0, 0); n.localScale = V(.16f, .55f, .22f); P(n, Once("Croûte", () => Slab(Toast(1), .15f)), Mat("A8622A", .3f), V(0, .07f, .36f), One); P(n, Once("Mie", () => Slab(Toast(.86f), .02f)), Mat("EBC07C", .12f), V(0, .078f, .36f), One); }
                return;
            }
            if (theme == 1) { P(p, Once("Gressin", () => Shapes.Lathe(24, 0, 0, .035f, .01f, .056f, .05f, .058f, .5f, .056f, .95f, .035f, .99f, 0, 1)), Mat("C48438", .3f), from, V(1, len, 1), q); for (int i = 1; i < 8; i++) Ball(p, Mat("F0D29A", .1f), from + d * (len * i / 8f) + Vector3.up * .05f, V(.03f, .014f, .03f)); return; }
            if (theme == 2) { P(p, Shapes.Cylinder(.05f, .05f, 1), Mat("FFF6F0", .8f), from, V(1, len, 1), q); int k = Mathf.RoundToInt(len / .16f); for (int i = 0; i < k; i++) P(p, Shapes.Ring(.043f, .014f, 360, 20), Mat("D6243A", .8f), from + d * (len * (i + .5f) / k), V(1, 2.2f, 1), q * Quaternion.Euler(0, 0, 24)); return; }
            P(p, Shapes.Lathe(28, 0, 0, .056f, 0, .044f, 1, 0, 1), Mat("8E1A22", .5f), from, V(1, len, 1), q);
        }
        public static void Flame(Transform p, Vector3 at, float k) { P(p, Shapes.Cylinder(.008f, .006f, .06f, 8), Art.Ink, at).name = "Mèche"; var f = Ball(p, Art.Flame, at + V(0, .11f * k, 0), V(.032f, .075f, .032f) * k); f.name = "Flamme"; foreach (var r in p.GetComponentsInChildren<Renderer>()) if (r.name is "Flamme" or "Mèche") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        // ---------- la table garnie ----------
        static Transform N(Transform p, string n, Vector3 at, float yaw = 0, float s = 1) { var t = Models.Node(n, p, at); t.localRotation = Quaternion.Euler(0, yaw, 0); t.localScale = One * s; return t; }
        public static void Dish(Transform p, Vector3 at, float r) => P(p, Once("Assiette", () => Shapes.Lathe(56, 0, 0, .55f, 0, .62f, .03f, 1, .13f, 1.01f, .15f, .96f, .15f, .6f, .06f, 0, .055f)), Art.Porcelain, at, One * r);
        public static void Croissant(Transform p, Vector3 at, float yaw, float s = 1)
        {
            var g = N(p, "Croissant", at, yaw, s); for (int i = -4; i <= 4; i++) { float a = i * .29f, r = .2f * (1 - Mathf.Abs(i) * .155f); Ball(g, Mat(i % 2 == 0 ? "C67A28" : "D58C36", .5f), V(.46f * Mathf.Sin(a), r * .8f, .46f * Mathf.Cos(a) - .3f), V(.115f, r, r * 1.05f), Quaternion.Euler(0, a * Mathf.Rad2Deg, 0)); }
        }
        public static void EggCup(Transform p, Vector3 at, string shell) { var g = N(p, "Œuf à la coque", at); P(g, Shapes.Lathe(36, 0, 0, .17f, 0, .16f, .03f, .05f, .08f, .05f, .15f, .15f, .24f, .19f, .36f, .175f, .36f, .13f, .24f, 0, .2f), Mat("4F86B8", .8f), default); Ball(g, Mat(shell, .4f), V(0, .42f, 0), V(.165f, .21f, .165f)); }
        public static void Glass(Transform p, Vector3 at, string drink, float h = .8f) { var g = N(p, "Verre", at); P(g, Shapes.Cylinder(.17f, .2f, h * .82f, 36), Mat(drink, .9f), V(0, .02f, 0)); P(g, Shapes.Ring(.215f, .014f, 360, 36), Mat("E8F2F6", .95f), V(0, h, 0)); P(g, Shapes.Lathe(36, .19f, 0, .2f, .02f, .21f, .05f, .19f, .05f), Mat("E8F2F6", .95f), default); for (int i = 0; i < 6; i++) P(g, Shapes.Cylinder(.008f, .008f, h, 6), Mat("E8F2F6", .95f), Quaternion.Euler(0, i * 60, 0) * V(0, 0, .205f)); }
        public static void Jam(Transform p, Vector3 at, string fruit, string cap = "C8322A") { var g = N(p, "Confiture", at); P(g, Shapes.Lathe(36, 0, 0, .19f, 0, .21f, .03f, .21f, .32f, .17f, .37f, 0, .37f), Mat(fruit, .92f), default); P(g, Shapes.Cylinder(.21f, .2f, .09f, 36), Mat(cap, .15f), V(0, .37f, 0)); P(g, Shapes.Lathe(28, .19f, .37f, .27f, .3f, .275f, .29f, .19f, .36f), Mat(cap, .15f, 0, true), default); Kitchen.Block(g, Art.Paper, V(0, .18f, -.205f), V(.2f, .15f, .02f), .006f); }
        public static void Slice(Transform p, Vector3 at, float yaw) { var g = N(p, "Tartine", at, yaw); P(g, Once("Croûte", () => Slab(Toast(1), .15f)), Mat("A8622A", .3f), V(0, .1f, .36f), V(.8f, .6f, 1)); P(g, Once("Mie", () => Slab(Toast(.86f), .02f)), Mat("EBC07C", .12f), V(0, .106f, .36f), V(.8f, 1, 1)); }
        public static void Butter(Transform p, Vector3 at) { Kitchen.Block(p, Mat("F8DC6A", .5f), at + V(0, .11f, 0), V(.55f, .2f, .34f), .03f); }
        public static void Loaf(Transform p, Vector3 at, float yaw, float len = 2)
        {
            var g = N(p, "Baguette", at, yaw); P(g, Shapes.Lathe(36, 0, 0, .06f, .01f, .13f, .07f, .165f, .2f, .17f, len / 2, .165f, len - .2f, .13f, len - .07f, .06f, len - .01f, 0, len), Mat("C48438", .34f), V(-len / 2, .165f, 0), One, Quaternion.Euler(0, 0, -90)); for (int i = 0; i < 6; i++) Ball(g, Mat("F0D29A", .12f), V(-len * .36f + i * len * .145f, .315f, 0), V(.13f, .03f, .05f), Quaternion.Euler(0, 28, 0));
        }
        public static void Tomato(Transform p, Vector3 at, float r = .24f) { var g = N(p, "Tomate", at); Ball(g, Mat("C81F14", .85f), V(0, r * .84f, 0), V(r, r * .84f, r)); for (int i = 0; i < 5; i++) Ball(g, Mat("3F7A2C", .3f), Quaternion.Euler(0, i * 72, 0) * V(0, r * 1.66f, .075f), V(.02f, .012f, .075f), Quaternion.Euler(14, i * 72, 0)); P(g, Shapes.Cylinder(.012f, .016f, .08f, 10), Mat("3F7A2C", .3f), V(0, r * 1.62f, 0)); }
        public static void Pot(Transform p, Vector3 at, float s = 1) { var g = N(p, "Cocotte", at, 0, s); P(g, Shapes.Lathe(56, 0, 0, .62f, 0, .66f, .04f, .66f, .62f, .69f, .65f, .62f, .65f, .6f, .58f, 0, .58f), Art.Copper, default); var l = N(g, "Couvercle", default); P(l, Shapes.Lathe(56, 0, .64f, .66f, .64f, .64f, .67f, .4f, .8f, 0, .87f), Art.Copper, default); Ball(l, Art.Brass, V(0, .93f, 0), One * .08f); foreach (int q in new[] { -1, 1 }) P(g, Shapes.Ring(.13f, .03f, 360, 24), Art.Brass, V(q * .74f, .48f, 0)); }
        public static void Cheese(Transform p, Vector3 at, float yaw) { var g = N(p, "Fromage", at, yaw); var o = new[] { new Vector2(-.5f, 0), new Vector2(.5f, -.3f), new Vector2(.54f, 0), new Vector2(.5f, .3f) }; P(g, Once("Part de fromage", () => Slab(o, .42f)), Mat("EEB63A", .4f), V(0, .42f, 0)); foreach (var q in new[] { V(0, .422f, .05f), V(.3f, .422f, -.08f), V(.36f, .422f, .14f) }) Ball(g, Mat("B97E16", .2f), q, V(.06f, .004f, .05f)); }
        public static void Cake(Transform p, Vector3 at, float s = 1)
        {
            var g = N(p, "Gâteau", at, 0, s); P(g, Shapes.Lathe(56, 0, 0, .38f, 0, .4f, .03f, .09f, .08f, .09f, .32f, .86f, .36f, .88f, .4f, 0, .4f), Art.Porcelain, default); foreach (var (y, h, c) in new[] { (.4f, .19f, "8A5030"), (.59f, .06f, "FFF0E0"), (.65f, .19f, "8A5030"), (.84f, .1f, "F290AE") }) P(g, Shapes.Cylinder(.68f, .68f, h, 56), Mat(c, .3f), V(0, y, 0)); for (int i = 0; i < 9; i++) Ball(g, Mat("F290AE", .3f), Quaternion.Euler(0, i * 40, 0) * V(0, .84f - i % 3 * .035f, .675f), V(.07f, .1f, .04f), Quaternion.Euler(0, i * 40, 0));
            for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45, 0); Ball(g, Mat("FFF6F0", .3f), q * V(0, .97f, .52f), One * .1f); Ball(g, Mat("C4121E", .95f), q * V(0, 1.08f, .52f), One * .065f); }
        }
        public static void Cupcake(Transform p, Vector3 at, string cream) { var g = N(p, "Cupcake", at); P(g, Shapes.Cylinder(.2f, .27f, .27f, 24), Mat("F0DCC0", .2f), default); float y = .27f; foreach (float r in new[] { .27f, .215f, .15f, .08f }) { P(g, Shapes.Ring(r * .55f, r * .5f, 360, 32), Mat(cream, .4f), V(0, y + r * .3f, 0)); Ball(g, Mat(cream, .4f), V(0, y + r * .3f, 0), One * r * .6f); y += r * .52f; } Ball(g, Mat("C4121E", .95f), V(0, y + .05f, 0), One * .085f); }
        public static void Donut(Transform p, Vector3 at, string icing, int seed) { var g = N(p, "Donut", at); P(g, Shapes.Ring(.24f, .13f, 360, 40), Mat("C98A45", .25f), V(0, .13f, 0)); P(g, Shapes.Ring(.24f, .129f, 360, 40), Mat(icing, .85f), V(0, .17f, 0), V(1, .82f, 1)); string[] c = { "FFE14A", "4AB3E8", "FFFFFF", "E84A6A" }; for (int i = 0; i < 16; i++) { float a = (i * 137 + seed * 40) * Mathf.Deg2Rad, r = .24f + (i % 3 - 1) * .06f; Ball(g, Mat(c[i % 4], .5f), V(r * Mathf.Cos(a), .27f - Mathf.Abs(i % 3 - 1) * .012f, r * Mathf.Sin(a)), V(.012f, .012f, .035f), Quaternion.Euler(0, i * 71, 0)); } }
        public static void Macaron(Transform p, Vector3 at, int c, float s = 1) { var g = N(p, "Macaron", at, 0, s); Pile(g, 2, .27f, .17f, c); }
        public static void Candle(Transform p, Vector3 at, float h, string wax = "F1E4C6") { var g = N(p, "Bougie", at); P(g, Shapes.Lathe(36, 0, 0, .24f, 0, .25f, .03f, .1f, .07f, .08f, .1f, .15f, .13f, 0, .13f), Art.Brass, default); P(g, Shapes.Cylinder(.125f, .12f, h, 28), Mat(wax, .45f), V(0, .12f, 0)); Flame(g, V(0, .12f + h, 0), 1.5f); }
        public static void Wine(Transform p, Vector3 at) { var g = N(p, "Verre à pied", at); P(g, Shapes.Lathe(40, 0, 0, .2f, .01f, .03f, .04f, .022f, .42f, .1f, .47f), Mat("DDE8EE", .95f), default); P(g, Shapes.Lathe(40, 0, .45f, .13f, .5f, .2f, .66f, 0, .66f), Mat("5A0814", .95f), default); P(g, Shapes.Ring(.175f, .01f, 360, 36), Mat("DDE8EE", .95f), V(0, .93f, 0)); for (int i = 0; i < 6; i++) P(g, Shapes.Tube(.006f, .006f, V(0, .64f, .2f), V(0, .78f, .2f), V(0, .93f, .175f)), Mat("DDE8EE", .95f), default, One, Quaternion.Euler(0, i * 60, 0)); }
        public static void Roast(Transform p, Vector3 at, float yaw)
        {
            var g = N(p, "Rôti", at, yaw); var m = Mat("A2551B", .62f); Ball(g, m, V(0, .4f, 0), V(.62f, .36f, .46f)); foreach (int q in new[] { -1, 1 }) { Ball(g, m, V(-.12f, .47f, q * .45f), V(.25f, .1f, .1f), Quaternion.Euler(0, q * 24, 0)); /* aile */ Ball(g, m, V(.32f, .36f, q * .36f), V(.34f, .2f, .17f), Quaternion.Euler(0, -q * 17, 0)); P(g, Shapes.Lathe(16, 0, 0, .05f, 0, .034f, .1f, .034f, .26f, 0, .28f), Mat("F0E0C4", .3f), V(.58f, .4f, q * .43f), One, Quaternion.Euler(0, 0, -62)); Ball(g, Mat("F0E0C4", .3f), V(.83f, .53f, q * .43f), One * .065f); } for (int i = 0; i < 6; i++) Ball(g, Mat("5E8A34", .3f), Quaternion.Euler(0, i * 60 + 20, 0) * V(0, .13f, .72f), V(.14f, .05f, .2f), Quaternion.Euler(0, i * 60, 0));
        }
        public static void Bowl(Transform p, Vector3 at, string c, float r = .4f) => P(p, Shapes.Lathe(48, 0, 0, r * .4f, 0, r * .45f, .03f, r * .85f, r * .5f, r, r * .85f, r * .94f, r * .85f, r * .78f, r * .5f, 0, r * .15f), Mat(c, .8f), at);
        public static void Mug(Transform p, Vector3 at, string c, bool hung) { var g = N(p, "Bol à anse", at, hung ? 0 : 35); if (hung) g.localRotation = Quaternion.Euler(0, 0, 118); P(g, Shapes.Lathe(40, 0, 0, .2f, 0, .24f, .04f, .25f, .46f, .225f, .46f, .215f, .05f, 0, .045f), Mat(c, .85f), default); P(g, Shapes.Ring(.13f, .03f, 360, 28), Mat(c, .85f), V(.27f, .24f, 0), One, Quaternion.Euler(90, 0, 0)); }
    }
}
