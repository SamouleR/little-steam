using UnityEngine;

namespace PetiteVapeur
{
    /// Couleurs de l'interface : porcelaine, bleu de cobalt et laiton, comme la vaisselle.
    public static class Palette
    {
        public static readonly Color Ivory = Hex("F4EEDF"), Porcelain = Hex("F1EBDD"), Cobalt = Hex("16244A"), Enamel = new(.055f, .095f, .2f, .965f), EnamelHi = new(.11f, .18f, .36f, .98f), Gold = Hex("C9A25A"), GoldHi = Hex("E6C687"), Bronze = Hex("7A5518"), Ink = Hex("1B1509"), Red = Hex("B3261E"), Pale = new(.96f, .93f, .87f, .38f);
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    }

    /// Accès aux matières fabriquées par TextureForge (dossier Resources/Matieres).
    public static class Art
    {
        public static Material Faience, Stone, Limestone, Masonry, Brass, Porcelain, Clay, Sugar, Chitin, Leaf, Smoke, Spark, Ghost, Shade, Wood, Tiles, Plaster, Floor, Cloth, Paper, PaperEdge;
        public static Material Gold, Ink, Tea, Soil, Copper, Shell, Sting, Wing, Iron, Tin, TinBlue, Glass, Nugget, Strap, Bread, Lemon, Dusk, Flame, Enamel, HEnamel, HBrass, HDark;

        public static void Init()
        {
            if (Faience) return; Material M(string n) => Resources.Load<Material>("Matieres/" + n);
            Faience = M("Faience"); Stone = M("Calcaire"); Masonry = M("Maconnerie"); Brass = M("Laiton"); Porcelain = M("Porcelaine"); Clay = M("Argile"); Sugar = new Material(M("Sucre")) { color = new Color(1.12f, 1.1f, 1.06f), mainTextureScale = Vector2.one * 2.6f }; Sugar.SetFloat("_BumpScale", .32f); Chitin = new Material(M("Chitine")); Chitin.SetFloat("_BumpScale", .28f); Leaf = M("Feuille"); Smoke = M("Fumee");
            Shade = Resources.Load<Material>("PVShade"); Wood = M("Bois"); Tiles = new Material(M("Carreaux")); Tiles.SetFloat("_Smoothness", .6f); Plaster = new Material(M("Enduit")); Limestone = M("Pierre"); Spark = Resources.Load<Material>("PVSteam"); Ghost = Resources.Load<Material>("PVGhost"); var lit = Resources.Load<Material>("PVLit");
            Material Flat(Color c, float metal, float smooth, bool twoSided = false) { var m = new Material(lit) { color = c }; m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); if (twoSided) m.SetFloat("_Cull", 0); return m; }
            Shell = Flat(Palette.Hex("1F4A38"), .55f, .82f); Sting = Flat(Palette.Hex("E3A010"), 0, .7f); Wing = Flat(Palette.Hex("D8CDB4"), .1f, .9f); Strap = Flat(Palette.Hex("C8421F"), 0, .4f);
            Gold = new Material(Brass) { color = new Color(1.12f, 1.02f, .78f) }; Ink = Flat(Palette.Hex("1C2A5A"), 0, .85f); Tea = Flat(Palette.Hex("6B2C0C"), 0, .97f); Soil = Flat(Palette.Hex("2A2018"), 0, .1f);
            Copper = new Material(Brass) { color = new Color(1.12f, .66f, .5f) }; Iron = Flat(Palette.Hex("24252A"), .6f, .45f); Tin = new Material(Porcelain) { color = Palette.Hex("E9D9B4") }; TinBlue = new Material(Porcelain) { color = Palette.Hex("4B6E96") };
            Glass = Flat(Palette.Hex("16301C"), 0, .95f); Bread = new Material(Clay) { color = new Color(1.15f, 1, .78f) }; Lemon = Flat(Palette.Hex("E8B81E"), 0, .55f); Floor = new Material(Tiles) { color = Palette.Hex("8E5A40") }; Floor.SetTextureScale("_BaseMap", Vector2.one * .25f);
            Cloth = new Material(Plaster) { color = Palette.Hex("2F5D73") }; Paper = Flat(Palette.Hex("EFE4CC"), 0, .1f); PaperEdge = Flat(Palette.Hex("CDBE9E"), 0, .1f);
            Material Glow(Color c) { var m = Flat(Color.black, 0, .3f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c); return m; } Dusk = Glow(new Color(.16f, .24f, .42f)); Nugget = Flat(Palette.Hex("D98A12"), .35f, .65f); Nugget.EnableKeyword("_EMISSION"); Nugget.SetColor("_EmissionColor", new Color(.2f, .085f, .005f)); Flame = Glow(new Color(9, 5.5f, 2.4f));
            Enamel = M("Email"); HEnamel = Hero(Enamel); HBrass = Hero(Brass); HDark = Hero(Flat(Palette.Hex("15100C"), 0, .3f));
        }
        static Material Hero(Material m) => new(m) { renderQueue = 2200 }; // dessinée après la silhouette (2100)
    }
}
