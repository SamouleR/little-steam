using UnityEngine;

namespace PetiteVapeur
{
    /// Le mobilier de la cuisine, à l'échelle du jeu (1 = 20 cm) : meubles, cuisinière, hotte, évier, réfrigérateur, vaisselier, ustensiles et aliments.
    /// Rien ne dépasse devant la partie basse du mur (0 à 5 de haut) au-dessus des tables : c'est l'écran des ombres.
    public static class Furniture
    {
        static Material paint, cream, steel, chrome, black, glass, warm, tomato, carrot, onion, egg, herb, cheese, rind, towel, dough, apple, water;
        static readonly Vector3 One = Vector3.one; const float Ground = -4.5f;
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Material Of(Material m, string hex, float metal = -1, float smooth = -1) { var n = new Material(m) { color = Palette.Hex(hex) }; if (metal >= 0) n.SetFloat("_Metallic", metal); if (smooth >= 0) n.SetFloat("_Smoothness", smooth); return n; }
        static void Init()
        {
            if (paint) return; paint = Of(Art.Paper, "7E9F8E", 0, .42f); cream = Of(Art.Paper, "EFE6D2", 0, .7f); steel = Of(Art.Iron, "C2C6C8", .55f, .6f); chrome = Of(Art.Iron, "D5D8DA", 1, .88f); black = Of(Art.Iron, "17181B", .3f, .55f); glass = Of(Art.Iron, "0C0E12", .1f, .96f);
            tomato = Of(Art.Lemon, "C22A1B", 0, .8f); carrot = Of(Art.Lemon, "DE6A1C", 0, .35f); onion = Of(Art.Lemon, "B9743A", 0, .6f); egg = Of(Art.Lemon, "E6C3A0", 0, .3f); herb = Of(Art.Lemon, "4C7A34", 0, .25f); cheese = Of(Art.Lemon, "F0C050", 0, .4f); rind = Of(Art.Lemon, "C98A2C", 0, .35f); towel = Of(Art.Paper, "C95B4A", 0, .05f); dough = Of(Art.Lemon, "F1E0BF", 0, .15f); apple = Of(Art.Lemon, "7FA136", 0, .7f); water = Of(Art.Iron, "8FB4C4", 0, .97f);
            warm = new Material(Art.Flame); warm.SetColor("_EmissionColor", new Color(1.5f, .75f, .28f));
        }
        static Transform B(Transform p, Material m, float x, float y, float z, float sx, float sy, float sz, float bevel = .03f, int seed = 0) => Kitchen.Block(p, m, V(x, y, z), V(sx, sy, sz), bevel, seed);
        static Transform P(Transform p, Mesh mesh, Material m, Vector3 at, Quaternion? q = null, float k = 1) => Models.Part(p, mesh, m, at, One * k, q);
        static Transform Ball(Transform p, Material m, float x, float y, float z, float sx, float sy, float sz) => Models.Part(p, Shapes.Ball, m, V(x, y, z), V(sx, sy, sz));
        /// Barre droite sur deux pattes : poignées et tringles.
        static void Bar(Transform p, Material m, Vector3 c, float half, float r, float outward)
        {
            Models.Part(p, Shapes.Cylinder(r, r, half * 2, 20), m, c + V(half, 0, -outward), One, Quaternion.Euler(0, 0, 90)); foreach (int s in new[] { -1, 1 }) { Ball(p, m, c.x + s * half, c.y, c.z - outward, r * 1.35f, r * 1.35f, r * 1.35f); if (outward > .01f) Models.Part(p, Shapes.Cylinder(r * .85f, r * .85f, outward, 16), m, c + V(s * half * .86f, 0, 0), One, Quaternion.Euler(-90, 0, 0)); }
        }
        static Transform Node(Transform p, string n, float x, float y, float z, float yaw = 0) { var t = Models.Node(n, p, V(x, y, z)); t.localRotation = Quaternion.Euler(0, yaw, 0); return t; }

        /// Porte ou façade de tiroir à cadre mouluré. Face visible vers -z.
        static void Panel(Transform p, float x, float y, float z, float w, float h, bool knobLeft, bool drawer, Material m = null)
        {
            m = m ? m : paint; float r = drawer ? .13f : .2f; B(p, m, x, y, z, w, h, .06f, .015f); foreach (int s in new[] { -1, 1 }) { B(p, m, x + s * (w - r) / 2, y, z - .055f, r, h, .06f, .02f); B(p, m, x, y + s * (h - r) / 2, z - .055f, w - r * 2 + .02f, r, .06f, .02f); }
            if (drawer) { Bar(p, Art.Brass, V(x, y, z - .03f), .32f, .032f, .14f); return; }
            float k = x + (knobLeft ? -1 : 1) * (w / 2 - .1f); P(p, Shapes.Lathe(24, 0, 0, .05f, 0, .03f, .03f, .03f, .07f, .075f, .1f, .07f, .14f, 0, .155f), Art.Brass, V(k, y + h * .28f, z - .08f), Quaternion.Euler(-90, 0, 0)); foreach (int s in new[] { -1, 1 }) B(p, Art.Brass, x - (k - x) * 1.02f, y + s * h * .32f, z - .03f, .05f, .22f, .08f, .01f);
        }

        /// Meubles bas sous un plan de travail. kind : 0 tiroirs et portes, 1 four encastré, 2 niches avec vaisselle et paniers.
        public static void Counter(Transform p, int kind)
        {
            Init(); var c = Models.Node("Meubles bas", p); const float w = 13.6f, front = -9.75f; B(c, paint, 0, -2.5f, -5.2f, w, 3.9f, 8.9f, .03f); B(c, black, 0, -4.45f, -5.1f, w - .3f, .3f, 8.7f, .01f); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { var side = Node(c, "Côté", s * (w / 2 + .01f), 0, -2.4f - i * 2.9f, s > 0 ? -90 : 90); Panel(side, 0, -2.45f, -.02f, 2.6f, 3.4f, false, false); }
            float bay = w / 5; for (int i = 0; i < 5; i++)
            {
                float x = -w / 2 + bay * (i + .5f); if (i == 2 && kind == 1) { Oven(Node(c, "Four", x, -2.4f, front), bay - .12f, 3.4f); continue; }
                if (kind == 2 && i is 1 or 3) { Niche(c, x, front, bay - .1f, i); continue; }
                Panel(c, x, -1.12f, front, bay - .1f, .85f, false, true); if (i % 2 == 0) foreach (int s in new[] { -1, 1 }) Panel(c, x + s * bay / 4, -3, front, bay / 2 - .08f, 2.65f, s > 0, false); else { Panel(c, x, -2.3f, front, bay - .1f, 1.25f, false, true); Panel(c, x, -3.65f, front, bay - .1f, 1.3f, false, true); }
            }
            var rail = Node(c, "Torchon", kind == 1 ? -5.4f : 5.4f, -1.15f, front - .22f); var sheet = new MeshBuilder(); sheet.Grid(6, 9, (r, q) => { float u = q / 8f - .5f, v = r / 5f; return (V(u * .95f, .1f - v * 1.5f, -.05f - Mathf.Sin(u * 14) * .035f * v), Vector3.back); }); P(rail, sheet.Build(), towel, default); sheet = new MeshBuilder(); sheet.Grid(2, 9, (r, q) => (V((q / 8f - .5f) * .95f, -1.05f - r * .14f, -.085f - Mathf.Sin((q / 8f - .5f) * 14) * .026f), Vector3.back)); P(rail, sheet.Build(), cream, default);
        }
        static void Niche(Transform p, float x, float z, float w, int k)
        {
            B(p, black, x, -2.5f, z + .02f, w - .1f, 3.6f, .02f, .004f); foreach (float y in new[] { -.75f, -2.45f, -4.2f }) B(p, Art.Wood, x, y, z - .32f, w, .12f, .7f, .02f, k); foreach (int s in new[] { -1, 1 }) B(p, Art.Wood, x + s * (w / 2 - .05f), -2.48f, z - .32f, .1f, 3.5f, .7f, .02f, k + 3);
            for (int i = 0; i < 4; i++) P(p, Shapes.Lathe(40, 0, 0, .3f, 0, .56f, .1f, .57f, .12f, .54f, .12f, .3f, .04f, 0, .04f), i % 2 == 0 ? Art.Porcelain : Art.TinBlue, V(x - .55f, -2.39f + i * .07f, z - .36f), null, .55f); Pot(p, V(x + .55f, -2.39f, z - .36f), .32f, .42f, Art.Copper, true); Basket(p, V(x, -4.14f, z - .36f), k);
        }
        static void Basket(Transform p, Vector3 at, int k)
        {
            var b = Models.Node("Panier", p, at); for (int i = 0; i < 6; i++) Models.Part(b, Shapes.Ring(.62f + i * .025f, .045f, 360, 36), Art.Bread, V(0, .06f + i * .085f, 0), V(1.2f, 1, .5f)); var mat = k == 1 ? onion : apple; for (int i = 0; i < 7; i++) Ball(b, mat, -.5f + i % 4 * .33f, .5f + (i > 3 ? .16f : 0), i % 2 * .12f - .06f, .18f, .17f, .17f);
        }
        static void Pot(Transform p, Vector3 at, float r, float h, Material m, bool lid, float yaw = 20)
        {
            var t = Models.Node("Marmite", p, at); t.localRotation = Quaternion.Euler(0, yaw, 0); P(t, Shapes.Lathe(48, 0, 0, r * .92f, 0, r, r * .1f, r, h, r * 1.05f, h, r * 1.05f, h + .025f, r * .96f, h + .025f, r * .95f, .05f, 0, .04f), m, default); foreach (int s in new[] { 0, 180 }) P(t, Shapes.Tube(.028f, .028f, V(-.14f, h * .75f, r * .97f), V(-.12f, h * .8f, r + .16f), V(.12f, h * .8f, r + .16f), V(.14f, h * .75f, r * .97f)), Art.Brass, default, Quaternion.Euler(0, s, 0));
            if (lid) { P(t, Shapes.Lathe(48, r * 1.04f, h + .02f, r * 1.04f, h + .05f, r * .7f, h + .13f, 0, h + .17f), m, default); P(t, Shapes.Lathe(24, 0, 0, .04f, 0, .03f, .05f, .08f, .09f, .07f, .13f, 0, .14f), Art.Brass, V(0, h + .16f, 0)); }
        }
        static void Oven(Transform p, float w, float h)
        {
            B(p, black, 0, 0, 0, w, h, .1f, .03f); B(p, steel, 0, h / 2 - .33f, -.06f, w - .06f, .6f, .08f, .02f); for (int i = 0; i < 4; i++) Dial(p, V(-w * .33f + i * w * .22f, h / 2 - .33f, -.1f), .12f); B(p, steel, 0, -.32f, -.07f, w - .06f, h - .75f, .08f, .03f); B(p, glass, 0, -.42f, -.115f, w - .5f, h - 1.45f, .02f, .008f); B(p, warm, 0, -.95f, -.128f, w - .9f, .035f, .004f, .001f);
            for (int i = 0; i < 3; i++) B(p, steel, 0, -.75f + i * .3f, -.127f, w - .6f, .012f, .004f, .001f); Bar(p, chrome, V(0, h / 2 - .87f, -.1f), w * .4f, .055f, .2f);
        }
        static void Dial(Transform p, Vector3 at, float r) { P(p, Shapes.Lathe(28, 0, 0, r * 1.25f, 0, r * 1.2f, .02f, r, .03f, r * .9f, .13f, 0, .14f), black, at, Quaternion.Euler(-90, 0, 0)); B(p, cream, at.x, at.y + r * .55f, at.z - .142f, .02f, r * .7f, .01f, .003f); }

        /// Cuisinière à gaz, casseroles sur le feu, hotte de cuivre au-dessus.
        public static void Range(Transform p, float x)
        {
            Init(); var r = Node(p, "Cuisinière", x, 0, 0); const float w = 6.4f; B(r, cream, 0, -2.45f, -2.35f, w, 4, 4.4f, .05f); B(r, black, 0, -4.45f, -2.3f, w - .3f, .3f, 4.2f, .01f); B(r, steel, 0, -.36f, -2.35f, w + .1f, .16f, 4.6f, .04f); B(r, steel, 0, .1f, -.16f, w, .8f, .12f, .03f); Oven(Node(r, "Grand four", -.95f, -2.45f, -4.6f), 4.2f, 3.5f); Oven(Node(r, "Petit four", 2.15f, -2.45f, -4.6f), 1.75f, 3.5f); Bar(r, Art.Brass, V(0, -.42f, -4.6f), w * .49f, .055f, .26f);
            for (int i = 0; i < 6; i++)
            {
                float bx = -2.05f + i % 3 * 2.05f, bz = i < 3 ? -3.45f : -1.35f; P(r, Shapes.Lathe(36, 0, 0, .42f, 0, .4f, .05f, .3f, .06f, .28f, .12f, 0, .13f), black, V(bx, -.28f, bz)); for (int k = 0; k < 4; k++) { var q = Quaternion.Euler(0, k * 90 + 45, 0); var g = B(r, black, 0, 0, 0, .06f, .06f, .62f, .015f); g.localPosition = V(bx, -.06f, bz) + q * V(0, 0, .5f); g.localRotation = q; } P(r, Shapes.Ring(.8f, .035f, 360, 36), black, V(bx, -.08f, bz));
                if (i is 1 or 3) for (int k = 0; k < 14; k++) { var q = Quaternion.Euler(0, k * 25.7f, 0); Models.Part(r, Shapes.Ball, Art.Dusk, V(bx, -.17f, bz) + q * V(0, 0, .34f), V(.025f, .07f, .025f)); }
            }
            Pot(r, V(0, -.03f, -3.45f), .78f, 1, Art.Copper, true); Pot(r, V(-2.05f, -.03f, -1.35f), .7f, .75f, Art.TinBlue, false, 60); P(r, Shapes.Cylinder(.66f, .66f, .01f, 40), tomato, V(-2.05f, .55f, -1.35f)); P(r, Shapes.Tube(.04f, .035f, V(0, 0, 0), V(.35f, .7f, .1f), V(.75f, 1.4f, .2f)), Art.Wood, V(-2.05f, .5f, -1.35f));
            var pan = Node(r, "Poêle", 2.05f, -.03f, -3.45f, 25); P(pan, Shapes.Lathe(48, 0, 0, .62f, 0, .8f, .2f, .82f, .22f, .78f, .21f, .6f, .04f, 0, .04f), Art.Iron, default); P(pan, Shapes.Tube(.06f, .05f, V(0, .18f, -.78f), V(0, .3f, -1.2f), V(0, .34f, -1.9f)), black, default); for (int i = 0; i < 2; i++) { Ball(pan, cream, -.25f + i * .5f, .05f, i * .2f - .1f, .26f, .02f, .24f); Ball(pan, cheese, -.25f + i * .5f, .07f, i * .2f - .1f, .1f, .06f, .1f); }
            // hotte
            var h = Node(r, "Hotte", 0, 5.2f, 0); B(h, Art.Copper, 0, .2f, -2.2f, 6.3f, .4f, 4.3f, .05f); Taper(h, Art.Copper, .38f, 3.1f, 2.1f, 2.2f, .95f, .8f); B(h, Art.Copper, 0, 4.2f, -.85f, 1.9f, 4.1f, 1.6f, .04f); B(h, Art.Brass, 0, 2.2f, -.86f, 2.05f, .14f, 1.75f, .04f); B(h, Art.Brass, 0, .4f, -2.2f, 6.38f, .06f, 4.38f, .02f); Bar(h, Art.Brass, V(0, .1f, -4.35f), 2.8f, .045f, .12f); for (int i = 0; i < 5; i++) Utensil(h, V(-2.2f + i * 1.1f, .08f, -4.47f), i);
        }
        /// Tronc de pyramide de la hotte, adossé au mur.
        static void Taper(Transform p, Material m, float y0, float hx, float hz, float y1, float tx, float tz)
        {
            var b = new MeshBuilder(); Vector3 A(int sx, int sz) => V(sx * hx, y0, -2.2f + sz * hz); Vector3 T(int sx, int sz) => V(sx * tx, y1, sz < 0 ? -.05f - tz * 2 : -.05f); foreach (var (a, c, e, f) in new[] { (A(-1, -1), A(1, -1), T(1, -1), T(-1, -1)), (A(1, -1), A(1, 1), T(1, 1), T(1, -1)), (A(-1, 1), A(-1, -1), T(-1, -1), T(-1, 1)) }) { var n = Vector3.Cross(f - a, c - a).normalized; b.Grid(6, 6, (r, q) => (Vector3.Lerp(Vector3.Lerp(a, c, q / 5f), Vector3.Lerp(f, e, q / 5f), r / 5f), n)); } P(p, b.Build(), m, default);
        }
        /// Louche, écumoire, fouet, spatule, passoire, pendus à une barre.
        static void Utensil(Transform p, Vector3 at, int k)
        {
            var u = Models.Node("Ustensile", p, at); P(u, Shapes.Ring(.06f, .014f, 360, 16), steel, V(0, -.06f, 0), Quaternion.Euler(90, 0, 0)); P(u, Shapes.Tube(.03f, .025f, V(0, -.1f, 0), V(0, -.9f, 0), V(0, -1.5f, 0)), k == 3 ? Art.Wood : steel, default);
            if (k == 0) P(u, Shapes.Lathe(32, 0, -.2f, .14f, -.17f, .22f, 0, .24f, 0, .16f, -.14f, 0, -.17f), steel, V(0, -1.6f, -.18f)); else if (k == 1) P(u, Shapes.Lathe(32, 0, 0, .3f, .03f, .31f, .05f, 0, .02f), steel, V(0, -1.72f, 0), Quaternion.Euler(-80, 0, 0)); else if (k == 2) for (int i = 0; i < 5; i++) P(u, Shapes.Tube(.01f, .01f, V(0, -1.45f, 0), V(0, -1.75f, .17f), V(0, -2.1f, .15f), V(0, -2.22f, 0), V(0, -2.1f, -.15f), V(0, -1.75f, -.17f), V(0, -1.45f, 0)), steel, default, Quaternion.Euler(0, i * 36, 0)); else if (k == 3) B(u, Art.Wood, 0, -1.8f, 0, .32f, .7f, .05f, .02f, 2); else P(u, Shapes.Lathe(32, 0, -.3f, .2f, -.24f, .33f, 0, .36f, 0, .22f, -.21f, 0, -.27f), steel, V(0, -1.75f, -.05f), Quaternion.Euler(70, 0, 0));
        }

        /// Réfrigérateur émaillé à l'ancienne.
        public static void Fridge(Transform p, float x)
        {
            Init(); var f = Node(p, "Réfrigérateur", x, Ground, 0); B(f, cream, 0, 4.9f, -2, 4.4f, 9.3f, 3.8f, .38f); B(f, cream, 0, 7.6f, -4, 4.3f, 3.2f, .5f, .2f); B(f, cream, 0, 3.3f, -4, 4.3f, 5.1f, .5f, .2f); foreach (float y in new[] { 6.9f, 4.7f }) P(f, Shapes.Tube(.07f, .07f, V(0, -.55f, 0), V(0, -.5f, -.22f), V(0, .5f, -.22f), V(0, .55f, 0)), chrome, V(-1.75f, y, -4.24f)); B(f, chrome, 0, 5.95f, -4.05f, 4.25f, .07f, .45f, .02f); B(f, chrome, 1, 8.5f, -4.27f, 1.1f, .22f, .05f, .02f); foreach (int s in new[] { -1, 1 }) P(f, Shapes.Cylinder(.16f, .12f, .3f), black, V(s * 1.7f, 0, -3.3f));
            B(f, Art.Paper, .5f, 7.3f, -4.27f, .8f, 1.05f, .01f, .003f).localRotation = Quaternion.Euler(0, 0, 4); Ball(f, tomato, .5f, 7.75f, -4.3f, .08f, .08f, .04f); B(f, Art.Lemon, 1.25f, 6.8f, -4.27f, .55f, .55f, .01f, .003f).localRotation = Quaternion.Euler(0, 0, -7); Ball(f, herb, 1.25f, 7, -4.3f, .07f, .07f, .04f); Basket(f, V(0, 9.55f, -2), 1);
        }

        /// Évier de grès, robinet de laiton, égouttoir ; meuble dessous, fenêtre au-dessus.
        public static void Sink(Transform p, float x)
        {
            Init(); var s = Node(p, "Évier", x, 0, 0); const float w = 7.4f; B(s, paint, 0, -2.6f, -2.3f, w, 3.7f, 4.3f, .03f); B(s, black, 0, -4.45f, -2.2f, w - .3f, .3f, 4, .01f); for (int i = 0; i < 4; i++) Panel(s, -w / 2 + w / 8 + i * w / 4, -2.85f, -4.5f, w / 4 - .08f, 2.9f, i % 2 == 1, false);
            B(s, Art.Wood, -3, -.16f, -2.35f, 1.6f, .32f, 4.7f, .03f, 4); B(s, Art.Wood, 2.4f, -.16f, -2.35f, 2.8f, .32f, 4.7f, .03f, 6); B(s, Art.Wood, -.6f, -.16f, -.45f, 3.3f, .32f, .9f, .03f, 8);
            // cuve
            foreach (int k in new[] { -1, 1 }) { B(s, cream, -.6f + k * 1.5f, -.75f, -2.85f, .22f, 1.6f, 3.9f, .06f); B(s, cream, -.6f, -.75f, -2.85f + k * 1.85f, 3.2f, 1.6f, .22f, .06f); } B(s, cream, -.6f, -1.45f, -2.85f, 3, .16f, 3.6f, .03f); P(s, Shapes.Lathe(28, 0, 0, .2f, 0, .22f, .02f, .16f, .03f, 0, .01f), chrome, V(-.6f, -1.36f, -2.85f));
            P(s, Shapes.Tube(.085f, .07f, V(0, 0, 0), V(0, 1.1f, 0), V(0, 1.75f, -.25f), V(0, 1.85f, -.85f), V(0, 1.45f, -1.3f), V(0, 1.2f, -1.32f)), Art.Brass, V(-.6f, 0, -.55f)); P(s, Shapes.Lathe(28, 0, 0, .2f, 0, .18f, .05f, .1f, .09f, .1f, .2f, 0, .2f), Art.Brass, V(-.6f, 0, -.55f)); foreach (int k in new[] { -1, 1 }) { P(s, Shapes.Cylinder(.07f, .06f, .4f), Art.Brass, V(-.6f + k * .6f, 0, -.5f)); for (int i = 0; i < 2; i++) P(s, Shapes.Tube(.035f, .035f, V(-.2f, 0, 0), V(0, .01f, 0), V(.2f, 0, 0)), Art.Porcelain, V(-.6f + k * .6f, .43f, -.5f), Quaternion.Euler(0, i * 90 + 20, 0)); }
            // égouttoir et savon
            var d = Node(s, "Égouttoir", 2.5f, 0, -2.4f); for (int i = 0; i < 9; i++) P(d, Shapes.Tube(.02f, .02f, V(-1.05f + i * .26f, .5f, -.75f), V(-1.05f + i * .26f, .1f, -.7f), V(-1.05f + i * .26f, .1f, .7f), V(-1.05f + i * .26f, .5f, .75f)), steel, default); foreach (int k in new[] { -1, 1 }) Bar(d, steel, V(0, .5f, k * .75f), 1.15f, .025f, 0); for (int i = 0; i < 6; i++) P(d, Shapes.Lathe(40, 0, 0, .35f, 0, .62f, .1f, .63f, .115f, .6f, .115f, .38f, .045f, 0, .04f), i % 3 == 1 ? Art.TinBlue : Art.Porcelain, V(-.9f + i * .27f, .72f, 0), Quaternion.Euler(0, 0, -78));
            P(s, Shapes.Lathe(32, 0, 0, .16f, 0, .18f, .05f, .18f, .5f, .08f, .62f, .06f, .72f, 0, .72f), Art.Glass, V(-2.6f, 0, -.8f)); P(s, Shapes.Tube(.025f, .02f, V(0, .7f, 0), V(0, .9f, 0), V(0, .9f, -.22f)), Art.Brass, V(-2.6f, 0, -.8f)); B(s, cheese, -3.15f, .08f, -1.2f, .5f, .16f, .34f, .05f); var c = Node(s, "Torchon", -2.7f, -.9f, -4.72f); B(c, towel, 0, 0, 0, .8f, 1.4f, .03f, .012f); B(c, cream, 0, -.45f, -.02f, .8f, .1f, .012f, .004f);
        }

        /// Vaisselier : assiettes dressées, tasses pendues, bocaux.
        public static void Dresser(Transform p, float x)
        {
            Init(); var d = Node(p, "Vaisselier", x, 0, 0); const float w = 6.6f; B(d, paint, 0, -2.5f, -1.7f, w, 4, 3.2f, .04f); B(d, Art.Wood, 0, -.42f, -1.75f, w + .2f, .2f, 3.5f, .04f, 5); for (int i = 0; i < 3; i++) { float px = -w / 3 + i * w / 3; Panel(d, px, -1.05f, -3.35f, w / 3 - .1f, .85f, false, true); Panel(d, px, -3, -3.35f, w / 3 - .1f, 2.8f, i == 2, false); }
            B(d, paint, 0, 3, -.2f, w, 6.6f, .1f, .02f); foreach (int s in new[] { -1, 1 }) B(d, paint, s * (w / 2 - .06f), 3, -.75f, .14f, 6.6f, 1.2f, .03f); B(d, paint, 0, 6.4f, -.85f, w + .4f, .25f, 1.6f, .08f);
            for (int r = 0; r < 3; r++)
            {
                float y = .9f + r * 1.85f; B(d, Art.Wood, 0, y, -.75f, w - .25f, .1f, 1.15f, .02f, r + 2); Bar(d, Art.Brass, V(0, y + .3f, -1.25f), w / 2 - .12f, .025f, 0);
                for (int i = 0; i < 5; i++) if (r != 1) P(d, Shapes.Lathe(44, 0, 0, .35f, 0, .62f, .1f, .63f, .115f, .6f, .115f, .38f, .045f, 0, .04f), (i + r) % 2 == 0 ? Art.Porcelain : Art.TinBlue, V(-2.5f + i * 1.25f, y + .66f, -.45f), Quaternion.Euler(-78, 0, 0)); else Jam(d, V(-2.6f + i * 1.3f, y + .05f, -.7f), i);
                for (int i = 0; i < 6; i++) if (r == 1) Mug(d, V(-2.6f + i * 1.05f, y - .1f, -1.05f), i);
            }
            Jam(d, V(-2.4f, -.3f, -2.4f), 1); Pot(d, V(.2f, -.32f, -2.2f), .6f, .7f, Art.TinBlue, true); Scale(d, V(2.2f, -.32f, -2.2f));
        }
        /// Tasse pendue à un crochet par son anse.
        static void Mug(Transform p, Vector3 at, int k)
        {
            var c = Models.Node("Tasse pendue", p, at); P(c, Shapes.Tube(.02f, .02f, V(0, .06f, 0), V(0, -.02f, -.05f), V(0, -.09f, 0)), Art.Brass, default); var m = Models.Node("Tasse", c, V(.03f, -.12f, 0)); m.localRotation = Quaternion.Euler(0, 0, -72); P(m, Shapes.Lathe(40, 0, 0, .19f, 0, .21f, .03f, .22f, .4f, .2f, .4f, .19f, .05f, 0, .04f), k % 2 == 0 ? Art.Porcelain : Art.TinBlue, V(.33f, -.2f, 0)); P(m, Shapes.Ring(.11f, .028f, 360, 24), k % 2 == 0 ? Art.Porcelain : Art.TinBlue, V(.06f, 0, 0), Quaternion.Euler(90, 0, 0));
        }
        static void Jam(Transform p, Vector3 at, int k)
        {
            var j = Models.Node("Bocal", p, at); var fill = new[] { tomato, cheese, herb, carrot, Art.Tea }[k % 5]; P(j, Shapes.Lathe(36, 0, 0, .3f, 0, .33f, .04f, .33f, .62f, .26f, .72f, 0, .72f), fill, default); P(j, Shapes.Lathe(36, .27f, .7f, .28f, .72f, .28f, .84f, .25f, .87f, 0, .87f), k % 2 == 0 ? Art.Brass : towel, default); B(j, cream, 0, .34f, -.325f, .34f, .28f, .03f, .008f);
        }
        static void Scale(Transform p, Vector3 at)
        {
            var s = Models.Node("Balance", p, at); B(s, Art.TinBlue, 0, .35f, 0, .95f, .7f, .7f, .12f); P(s, Shapes.Cylinder(.27f, .27f, .02f, 36), cream, V(0, .36f, -.345f), Quaternion.Euler(-90, 0, 0)); P(s, Shapes.Ring(.27f, .02f, 360, 36), Art.Brass, V(0, .36f, -.36f), Quaternion.Euler(90, 0, 0)); B(s, tomato, .06f, .44f, -.375f, .02f, .2f, .01f, .003f).localRotation = Quaternion.Euler(0, 0, -35); P(s, Shapes.Cylinder(.06f, .06f, .14f), Art.Brass, V(0, .7f, 0)); P(s, Shapes.Lathe(40, 0, 0, .3f, .02f, .62f, .16f, .63f, .18f, .3f, .05f, 0, .03f), Art.Brass, V(0, .84f, 0));
        }

        /// Horloge, tresses d'ail et bouquets secs, haut sur le mur.
        public static void Hang(Transform p, int k)
        {
            Init(); if (k == 1) { var c = Models.Node("Horloge", p, V(-.1f, 6, -.12f)); P(c, Shapes.Lathe(56, 0, 0, .72f, 0, .78f, .06f, .74f, .14f, .66f, .1f, 0, .09f), Art.Brass, default, Quaternion.Euler(-90, 0, 0)); P(c, Shapes.Cylinder(.65f, .65f, .01f, 48), cream, V(0, 0, -.095f), Quaternion.Euler(-90, 0, 0)); for (int i = 0; i < 12; i++) { var q = Quaternion.Euler(0, 0, i * 30); var t = B(c, black, 0, 0, 0, i % 3 == 0 ? .045f : .02f, i % 3 == 0 ? .14f : .08f, .012f, .004f); t.localPosition = q * V(0, .53f, -.112f); t.localRotation = q; } foreach (var (a, l) in new[] { (-305f, .32f), (-60f, .48f) }) { var q = Quaternion.Euler(0, 0, a); var t = B(c, black, 0, 0, 0, .035f, l, .012f, .005f); t.localPosition = q * V(0, l / 2 - .04f, -.125f); t.localRotation = q; } }
            var g = Models.Node("Tresse d'ail", p, V(-7.2f, 6.5f, -.2f)); P(g, Shapes.Tube(.04f, .03f, V(0, .1f, 0), V(0, -1.6f, -.05f)), Art.Bread, default); for (int i = 0; i < 9; i++) { float s = i % 2 == 0 ? -1 : 1; P(g, Shapes.Lathe(20, 0, -.13f, .1f, -.11f, .15f, 0, .1f, .1f, .03f, .17f, 0, .2f), k == 1 ? onion : cream, V(s * .13f, -.2f - i * .17f, -.13f), Quaternion.Euler(0, 0, s * -35)); }
            var h = Models.Node("Herbes sèches", p, V(7.25f, 6.6f, -.2f)); P(h, Shapes.Ring(.05f, .03f, 360, 16), towel, V(0, -.3f, 0)); for (int i = 0; i < 7; i++) { float a = i * 51 * Mathf.Deg2Rad; P(h, Shapes.Tube(.014f, .012f, V(0, .05f, 0), V(0, -.35f, 0), V(Mathf.Cos(a) * .12f, -.75f, Mathf.Sin(a) * .07f)), herb, default); } var bunch = P(h, Shapes.Foliage(k + 3), Art.Leaf, V(0, -.95f, -.05f), Quaternion.Euler(180, k * 70, 0)); bunch.localScale = V(.85f, 1.5f, .75f);
        }

        /// Premier plan, derrière la lampe : la recette en préparation, différente à chaque table.
        public static void Prep(Transform p, int k)
        {
            Init(); float s = k == 1 ? -1 : 1;
            var block = Node(p, "Bloc à couteaux", 5.9f * -s, 0, -8.75f, 25 * s); if (k != 0) { B(block, Art.Wood, 0, .5f, 0, .5f, 1, .8f, .05f, 12).localRotation = Quaternion.Euler(-14, 0, 0); for (int i = 0; i < 4; i++) B(block, black, -.15f + i % 2 * .3f, 1.18f, .02f - i / 2 * .3f, .09f, .5f, .14f, .035f).localRotation = Quaternion.Euler(-14, 0, 0); } else Mill(block, 0, 0);
            if (k == 0) { var r = Node(p, "Œufs", 1.9f, 0, -9.55f, 8); B(r, Art.Bread, 0, .1f, 0, 1.35f, .2f, .75f, .06f); for (int i = 0; i < 6; i++) P(r, Shapes.Lathe(24, 0, -.2f, .1f, -.17f, .16f, -.05f, .15f, .06f, .08f, .19f, 0, .22f), egg, V(-.42f + i % 3 * .42f, .3f, -.17f + i / 3 * .34f)); Butter(p, V(-1.6f, 0, -9.55f)); }
            if (k == 1) { var b = Node(p, "Saladier", 1.9f, 0, -9.45f); P(b, Shapes.Lathe(56, 0, 0, .35f, 0, .4f, .05f, .8f, .55f, .84f, .6f, .78f, .58f, .4f, .1f, 0, .08f), Art.Tin, default); P(b, Shapes.Lathe(48, 0, .5f, .4f, .47f, .7f, .43f), dough, default); var w = Models.Node("Fouet", b, V(.2f, .55f, 0)); w.localRotation = Quaternion.Euler(10, 0, -55); P(w, Shapes.Cylinder(.06f, .05f, .9f), Art.Wood, V(0, .5f, 0)); for (int i = 0; i < 4; i++) P(w, Shapes.Tube(.012f, .012f, V(0, .5f, 0), V(0, .2f, .16f), V(0, -.1f, 0), V(0, .2f, -.16f), V(0, .5f, 0)), steel, default, Quaternion.Euler(0, i * 45, 0)); var r = Node(p, "Rouleau", -1.7f, .17f, -9.5f, 14); P(r, Shapes.Cylinder(.17f, .17f, 1.5f), Art.Wood, V(-.75f, 0, 0), Quaternion.Euler(0, 0, -90)); foreach (int q in new[] { -1, 1 }) Ball(r, Art.Wood, q * .92f, 0, 0, .2f, .07f, .07f); }
            if (k == 2) { var b = Node(p, "Légumes", 1.8f, 0, -9.5f, -6); B(b, Art.Wood, 0, .06f, 0, 2.1f, .12f, 1.2f, .05f, 31); for (int i = 0; i < 3; i++) { P(b, Shapes.Lathe(24, 0, -.65f, .05f, -.55f, .12f, 0, .13f, .12f, .05f, .18f, 0, .18f), carrot, V(-.55f + i * .2f, .24f, 0), Quaternion.Euler(80, 10 * i - 10, 0)); for (int j = 0; j < 3; j++) P(b, Shapes.Tube(.02f, .008f, V(0, 0, 0), V((j - 1) * .08f, .1f, .25f), V((j - 1) * .2f, .08f, .5f)), herb, V(-.55f + i * .2f, .24f, .16f)); } for (int i = 0; i < 3; i++) { Ball(b, tomato, .35f + i % 2 * .42f, .32f, -.25f + i * .24f, .23f, .2f, .23f); Models.Part(b, Shapes.Octa, herb, V(.35f + i % 2 * .42f, .52f, -.25f + i * .24f), V(.12f, .02f, .12f)); } Mill(Node(p, "Moulin", -1.6f, 0, -9.5f), 0, 0); }
        }
        static void Mill(Transform p, float x, float z)
        {
            P(p, Shapes.Lathe(32, 0, 0, .22f, 0, .23f, .05f, .16f, .3f, .13f, .5f, .18f, .72f, .16f, .78f, 0, .78f), Art.Wood, V(x, 0, z)); P(p, Shapes.Lathe(32, 0, .79f, .16f, .79f, .2f, .92f, .13f, 1.05f, 0, 1.08f), Art.Wood, V(x, 0, z)); Ball(p, Art.Brass, x, 1.13f, z, .05f, .06f, .05f); P(p, Shapes.Lathe(28, 0, 0, .17f, 0, .18f, .04f, .15f, .42f, 0, .42f), Art.Porcelain, V(x + .55f, 0, z - .15f)); P(p, Shapes.Lathe(28, .15f, .42f, .16f, .44f, .1f, .56f, 0, .58f), steel, V(x + .55f, 0, z - .15f));
        }
        static void Butter(Transform p, Vector3 at) { var b = Models.Node("Beurre et fromage", p, at); P(b, Shapes.Lathe(44, 0, 0, .7f, 0, .8f, .06f, .81f, .08f, .7f, .06f, 0, .05f), Art.Porcelain, default); B(b, cheese, -.2f, .22f, 0, .75f, .32f, .4f, .04f); var c = Node(b, "Couteau", .3f, .1f, -.1f, 60); B(c, chrome, 0, .02f, 0, .9f, .015f, .13f, .005f); B(c, black, .65f, .03f, 0, .45f, .07f, .1f, .025f); }

        /// Au sol et contre les murs de côté : tapis, tabouret, cagette, poubelle, porte.
        public static void Floor(Transform p, float x0, float x1)
        {
            Init(); foreach (float x in new[] { -11.6f, 41.5f }) { var t = Node(p, "Tabouret", x, Ground, -8.2f, 20); P(t, Shapes.Lathe(44, 0, 3.1f, .8f, 3.1f, .86f, 3.18f, .84f, 3.3f, 0, 3.34f), Art.Wood, default); for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90 + 45, 0); P(t, Shapes.Tube(.09f, .07f, q * V(0, 3.15f, .5f), q * V(0, 1.5f, .72f), q * V(0, 0, .92f)), Art.Wood, default); } P(t, Shapes.Ring(.74f, .04f, 360, 36), Art.Brass, V(0, 1.2f, 0)); }
            var c = Node(p, "Cagette", -9.6f, Ground, -11, -12); for (int i = 0; i < 3; i++) { foreach (int s in new[] { -1, 1 }) { B(c, Art.Wood, 0, .3f + i * .5f, s * .95f, 2.8f, .4f, .08f, .02f, i + s + 5); B(c, Art.Wood, s * 1.4f, .3f + i * .5f, 0, .08f, .4f, 1.9f, .02f, i + s + 9); } } for (int i = 0; i < 12; i++) Ball(c, i % 3 == 0 ? tomato : i % 3 == 1 ? onion : apple, -1.05f + i % 4 * .7f, 1.5f, -.55f + i / 4 * .55f, .32f, .3f, .32f);
            foreach (var (x, side) in new[] { (x0 + .05f, 90f), (x1 - .05f, -90f) }) { var d = Node(p, "Porte", x, Ground, -9, -side); B(d, cream, 0, 5.2f, 0, 5, 10.6f, .16f, .04f); B(d, paint, 0, 5, -.1f, 4.2f, 9.8f, .16f, .04f); Panel(d, 0, 2.6f, -.2f, 3.6f, 4.4f, true, false); Panel(d, 0, 7.4f, -.2f, 3.6f, 4.2f, true, false); }
        }
    }
}
