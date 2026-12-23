using UnityEngine;

namespace PetiteVapeur
{
    /// L'ambiance d'un repas : couleur des murs, lumière du moment, heure à l'horloge, nappe, et de vrais objets au mur et sur la table.
    public class Theme
    {
        public string name, tile, plaster, day, lamp, sky, side, ground; public float hour, room; public Color window;
        public static readonly Theme[] All =
        {
            new() { name = "Petit-déjeuner", hour = 8, tile = "FFE29A", plaster = "FFF0C4", day = "FFEFCB", room = 1.05f, lamp = "FFE0B0", sky = "8C97A6", side = "867C68", ground = "6E6048", window = new Color(.75f, .95f, 1.25f) },
            new() { name = "Déjeuner", hour = 12.5f, tile = "C3E0B4", plaster = "E4EED6", day = "FFFFFF", room = 1.15f, lamp = "FFE6C2", sky = "949CA4", side = "80867A", ground = "66645A", window = new Color(1.05f, 1.2f, 1.35f) },
            new() { name = "Goûter", hour = 16.5f, tile = "F9BCC8", plaster = "FFD9C2", day = "FFC288", room = 1f, lamp = "FFD0A0", sky = "8A7684", side = "8A6E66", ground = "6C5048", window = new Color(1.5f, .72f, .3f) },
            new() { name = "Dîner", hour = 20.5f, tile = "7F93C8", plaster = "4A567E", day = "8FA6EA", room = .5f, lamp = "FFBE78", sky = "444E70", side = "4A4454", ground = "44352E", window = new Color(.03f, .05f, .15f) },
        };
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static readonly Material[] cloths = new Material[4];

        /// Nappe tissée par le code : vichy jaune, torchon rayé, pois roses ou losanges bordeaux.
        static Material Cloth(int i)
        {
            if (cloths[i]) return cloths[i]; const int S = 256; var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Nappe", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; var px = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                Color c; float u = x / (float)S, v = y / (float)S; if (i == 0) { int k = (x / 32 + 0) % 2 + y / 32 % 2; c = Color.Lerp(Palette.Hex("FFFBEE"), Palette.Hex("EDB51E"), k * .42f); }
                else if (i == 1) c = v is > .1f and < .2f or > .26f and < .3f or > .36f and < .46f ? Palette.Hex("B8322A") : Palette.Hex("EFE6D2");
                else if (i == 2) { float a = Mathf.Repeat(u * 4 + (Mathf.Floor(v * 4) % 2) * .5f, 1) - .5f, b = Mathf.Repeat(v * 4, 1) - .5f; c = Color.Lerp(Palette.Hex("FFF8F2"), Palette.Hex("F29CB0"), Mathf.Clamp01((a * a + b * b - .035f) * 90)); }
                else { float a = Mathf.Abs(Mathf.Repeat(u * 2 + v * 2, 1) - .5f), b = Mathf.Abs(Mathf.Repeat(u * 2 - v * 2, 1) - .5f); c = Mathf.Min(a, b) < .022f ? Palette.Hex("B9863C") : Palette.Hex("5E101E"); }
                px[y * S + x] = c * (.96f + .04f * ((x + y) % 2)); px[y * S + x].a = 1;
            }
            t.SetPixels(px); t.Apply(); var m = new Material(Resources.Load<Material>("PVLit")) { color = Color.white }; m.SetTexture("_BaseMap", t); m.SetFloat("_Smoothness", .12f); m.SetFloat("_Metallic", 0); return cloths[i] = m;
        }
        static void Clock(Transform p, float hour)
        {
            var c = Models.Node("Horloge", p, V(.05f, 5.98f, -.12f)); var up = Quaternion.Euler(-90, 0, 0); var one = Vector3.one; Models.Part(c, Shapes.Lathe(56, 0, 0, .64f, 0, .7f, .06f, .66f, .13f, .59f, .1f, 0, .09f), Art.Brass, default, one, up); Models.Part(c, Shapes.Cylinder(.58f, .58f, .01f, 48), Food.Mat("FBF4E2", .5f), V(0, 0, -.095f), one, up);
            void Bar(float turn, float from, float len, float w) { var h = Models.Node("Aiguille", c, V(0, 0, -.115f)); h.localRotation = Quaternion.Euler(0, 0, -turn * 360); Kitchen.Block(h, Art.Ink, V(0, from + len / 2, 0), V(w, len, .012f), .004f); }
            for (int i = 0; i < 12; i++) Bar(i / 12f, i % 3 == 0 ? .4f : .45f, i % 3 == 0 ? .13f : .08f, i % 3 == 0 ? .04f : .02f); Bar(hour / 12 % 1, -.06f, .36f, .05f); Bar(hour % 1, -.08f, .5f, .032f); Models.Part(c, Shapes.Ball, Art.Brass, V(0, 0, -.125f), one * .035f);
        }
        /// Habille la table k : nappe, mur du fond et premier plan. Rend le premier plan (la lampe peut avoir besoin de la place).
        public static Transform Dress(Transform root, int i, int k, Lively life = null)
        {
            var o = Models.Node($"{All[i].name}, table {k + 1}", root, V(k * Stage.Pitch, 0, 0)); Kitchen.Block(o, Cloth(i), V(0, .003f, -4.95f), V(11, .012f, 6.9f), .004f, 0).name = "Nappe"; var w = Models.Node("Décor du mur", o); Clock(w, All[i].hour); float y = 5.15f, z = -.5f; Kitchen.Shelf(w, 1.1f, 6.6f, y); int s = k == 1 ? -1 : 1;
            var f = Models.Node("Premier plan", o); float F = -9.35f; void Rail() => Models.Part(w, Shapes.Cylinder(.035f, .035f, 5.4f), Art.Brass, V(-6.2f, 6.45f, -.25f), Vector3.one, Quaternion.Euler(0, 0, -90)).name = "Barre";
            if (i == 0)
            {
                Rail(); string[] mug = { "3F7FB8", "F2F0E6", "E9A62A", "D2503A", "5FA08C" }; for (int m = 0; m < 5; m++) { float x = -5.7f + m * 1.1f; Models.Part(w, Shapes.Ring(.07f, .014f, 360, 20), Art.Brass, V(x, 6.36f, -.25f), Vector3.one, Quaternion.Euler(90, 0, 0)); Food.Mug(w, V(x + .27f, 6.12f, -.3f), mug[(m + k) % 5], true); }
                Food.Jam(w, V(1.6f, y, z), "B01228"); Food.Jam(w, V(2.15f, y, z), "E08A10", "2F6E9E"); Food.Jam(w, V(2.7f, y, z), "5A1E5E"); Food.Bowl(w, V(3.55f, y, z), "3F7FB8"); Food.Bowl(w, V(3.55f, y + .2f, z), "F2F0E6"); Food.Glass(w, V(4.4f, y, z), "F6F4EC", .95f); Food.Loaf(w, V(5.5f, y, z), 12, 1.5f);
                Food.Dish(f, V(-4.9f * s, 0, F), .85f); Food.Croissant(f, V(-5.1f * s, .12f, F), 25); Food.Croissant(f, V(-4.6f * s, .12f, F - .25f), -70, .9f); Food.EggCup(f, V(-3.5f * s, 0, F - .1f), "E2B58C"); Food.Glass(f, V(-6.2f * s, 0, F + .3f), "F28A12"); Food.Dish(f, V(4.2f * s, 0, F), .8f); Food.Slice(f, V(4.05f * s, .1f, F), 20); Food.Butter(f, V(4.55f * s, .1f, F - .1f)); Food.Jam(f, V(5.4f * s, 0, F), "B01228"); Food.Jam(f, V(5.95f * s, 0, F + .35f), "E08A10", "2F6E9E"); if (k > 0) { Food.EggCup(f, V(1.6f, 0, F - .2f), "F3DCC2"); Food.EggCup(f, V(2.1f, 0, F - .2f), "E2B58C"); }
            }
            else if (i == 1)
            {
                Rail(); for (int m = 0; m < 5; m++) { float x = -5.7f + m * 1.1f; if (m % 2 == k % 2) { Models.Part(w, Shapes.Tube(.02f, .02f, V(0, .02f, 0), V(0, -.4f, -.04f), V(0, -1.15f, -.05f)), Food.Mat("6B8E3A", .3f), V(x, 6.42f, -.25f), Vector3.one); for (int q = 0; q < 6; q++) Food.Tomato(w, V(x + (q % 2 == 0 ? -.11f : .11f), 5.95f - q * .14f, -.34f), .12f); } else { var h = Models.Part(w, Shapes.Foliage(m), Art.Leaf, V(x, 5.75f, -.32f), V(.85f, 1.5f, .75f), Quaternion.Euler(180, m * 70, 0)); h.name = "Herbes"; } }
                Food.Pot(w, V(1.95f, y, z), .62f); Food.Loaf(w, V(3.5f, y, z - .1f), -8, 1.7f); Food.Loaf(w, V(3.55f, y + .27f, z), 10, 1.6f); Food.Cheese(w, V(5.0f, y, z), 115); Models.Bush(w, k).localPosition = V(5.95f, y, z);
                Food.Pot(f, V(-5.4f * s, 0, F), .7f); Food.Tomato(f, V(-3.7f * s, 0, F)); Food.Tomato(f, V(-3.25f * s, 0, F - .3f), .2f); Food.Dish(f, V(4.1f * s, 0, F), .8f); Food.Cheese(f, V(4.1f * s, .11f, F), 25); Food.Loaf(f, V(5.8f * s, 0, F + .1f), 20 * s, 1.7f); if (k > 0) { Food.Tomato(f, V(1.7f, 0, F - .2f), .22f); Food.Tomato(f, V(2.2f, 0, F - .1f)); }
            }
            else if (i == 2)
            {
                string[] flag = { "F2A0B5", "FFF4E4", "94C8E6", "F6DA78", "A6D6A8" }; Vector3 G(float u) => V(Mathf.Lerp(-6.4f, -.9f, u), 6.62f - .55f * 4 * u * (1 - u), -.12f);
                for (int m = 0; m < 9; m++) { Vector3 a = G(m / 9f), b = G((m + 1) / 9f), c = (a + b) / 2; var mb = new MeshBuilder(); foreach (int d in new[] { -1, 1 }) mb.Triangle(V(-.26f, 0, d * .008f), V(.26f, 0, d * .008f), V(0, -.62f, d * .008f), V(0, 0, d), Vector2.zero, Vector2.right, Vector2.up); var q = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg); Models.Part(w, mb.Build(), Food.Mat(flag[(m + k) % 5], .15f), c, Vector3.one, q).name = "Fanion"; Models.Part(w, Shapes.Cylinder(.014f, .014f, (b - a).magnitude, 8), Food.Mat("B5524A", .2f), a, Vector3.one, q * Quaternion.Euler(0, 0, -90)); }
                Food.Cake(w, V(2.0f, y, z), .62f); Food.Cupcake(w, V(3.0f, y, z), "F7B3C8"); Food.Cupcake(w, V(3.6f, y, z), "A8DCC8"); for (int m = 0; m < 5; m++) Food.Macaron(w, V(4.4f, y + m * .17f, z), m); Food.Jam(w, V(5.2f, y, z), "F2C230", "E07A94"); Food.Mug(w, V(5.95f, y, z), "F6E3E8", false);
                Food.Cake(f, V(-5.4f * s, 0, F), .62f); Food.Cupcake(f, V(-3.8f * s, 0, F - .2f), "F7B3C8"); Food.Cupcake(f, V(-3.25f * s, 0, F), "A8DCC8"); Food.Donut(f, V(3.9f * s, 0, F - .1f), "F07FA4", 1); Food.Donut(f, V(4.7f * s, 0, F + .15f), "5A2C16", 2); Food.Donut(f, V(5.5f * s, 0, F - .1f), "FFF0DC", 3); Food.Glass(f, V(6.3f * s, 0, F + .3f), "F4C8C0"); if (k > 0) { Food.Macaron(f, V(1.7f, 0, F - .2f), 3); Food.Macaron(f, V(2.3f, 0, F - .1f), 1); }
            }
            else
            {
                Rail(); for (int m = 0; m < 4; m++) { float x = -5.6f + m * 1.35f; var l = Models.Node("Lanterne", w, V(x, 5.5f, -.35f)); Models.Part(l, Shapes.Cylinder(.012f, .012f, .85f, 8), Art.Iron, V(0, .1f, 0), Vector3.one); Models.Part(l, Shapes.Lathe(6, 0, .1f, .2f, 0, .22f, -.03f, 0, -.03f), Art.Iron, default, Vector3.one); Models.Part(l, Shapes.Lathe(6, 0, -.62f, .2f, -.62f, .2f, -.57f, 0, -.57f), Art.Iron, default, Vector3.one); for (int q = 0; q < 6; q++) Models.Part(l, Shapes.Cylinder(.014f, .014f, .58f, 6), Art.Iron, Quaternion.Euler(0, q * 60, 0) * V(0, -.6f, .185f), Vector3.one); Food.Candle(l, V(0, -.58f, 0), .12f); }
                for (int m = 0; m < 3; m++) Models.Part(w, Shapes.Lathe(40, 0, 0, .17f, 0, .19f, .03f, .19f, .7f, .15f, .84f, .068f, .98f, .06f, 1.22f, .076f, 1.24f, .076f, 1.3f, 0, 1.3f), Food.Mat(m == 1 ? "3A0A14" : "14301C", .95f), V(1.6f + m * .5f, y, z), Vector3.one).name = "Bouteille"; Food.Wine(w, V(3.35f, y, z)); Food.Wine(w, V(3.85f, y, z)); Food.Candle(w, V(4.6f, y, z), .55f); Food.Candle(w, V(5.1f, y, z), .8f, "8E1A22"); Food.Candle(w, V(5.6f, y, z), .4f);
                Food.Dish(f, V(-4.7f * s, 0, F), 1.05f); Food.Roast(f, V(-4.7f * s, .11f, F), 25); Food.Candle(f, V(-6.2f * s, 0, F + .3f), .5f); Food.Candle(f, V(5.6f * s, 0, F + .2f), .55f, "8E1A22"); Food.Candle(f, V(6.2f * s, 0, F - .1f), .5f); Food.Wine(f, V(-3.3f * s, 0, F)); Food.Wine(f, V(3.4f * s, 0, F)); Food.Dish(f, V(4.4f * s, 0, F), .7f);
            }
            Kitchen.Tag(o, Kitchen.WallLayer); Kitchen.Tag(f, Kitchen.OffLayer); life?.Add(w); life?.Add(f); return f;
        }
    }
}
