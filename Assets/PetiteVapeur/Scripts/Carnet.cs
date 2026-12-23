using UnityEngine;

namespace PetiteVapeur
{
    /// Le décor des menus : le carnet de recettes posé sur la table, Anis à côté et une tasse qui fume.
    /// Mode libre : toutes les recettes sont ouvertes, on feuillette et on cuisine dans l'ordre que l'on veut.
    public class Carnet
    {
        public bool Reading, Joy; public Book Book { get; }
        /// Choix d'une recette dans le menu : le livre fermé change de couverture avec un petit bond.
        public void Choose(int i, bool hop) { Selected = i; Book.Set(i, false); if (hop) Book.Hop(); }
        readonly Transform logo, cup, sugars, fruit, spoon, bushA, bushB; float shift;
        public Transform Root { get; private set; }
        public int Selected { get; private set; }
        /// Place d'Anis : à côté du livre fermé, puis derrière le livre ouvert.
        public Vector3 Ship => Vector3.Lerp(new(2.3f, 0, -4.9f), new(-2.7f, 0, -2.75f), shift);
        public Vector3 Focus => Reading ? new(.05f, .35f, -5.3f) : new(.55f, 1.72f, -3.9f);
        float puffT, pageT;
        /// Couverture imprimée : le titre, dessiné par l'interface.
        public void Cover(Texture t) { var m = new Material(Art.Cloth) { color = Color.white }; m.SetTexture("_BaseMap", t); m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); var b = new MeshBuilder(); b.Face(Vector3.zero, Vector3.back, Vector3.up, 2.66f, 3.46f); var c = Models.Part(Book.front, b.Build(), m, new Vector3(0, 1.75f, -.268f), Vector3.one); c.name = "Couverture"; Kitchen.Tag(c, Kitchen.WallLayer); }

        public Carnet(Transform parent)
        {
            Root = Models.Node("Carnet", parent); Book = new Book(Root); var b = Book.front; const float w = Book.W, h = Book.H, d = Book.D;
            void B(Material m, float x, float y, float z, float sx, float sy, float sz, float r = .02f) => Kitchen.Block(b, m, new Vector3(x, y, z), new Vector3(sx, sy, sz), r);
            float f = -d / 2 - .04f; foreach (float o in new[] { .16f, .22f }) { float t = o < .2f ? .022f : .01f; B(Art.Gold, 0, o, f, w - o * 2, t, .014f, .004f); B(Art.Gold, 0, h - o, f, w - o * 2, t, .014f, .004f); B(Art.Gold, -w / 2 + o, h / 2, f, t, h - o * 2, .014f, .004f); B(Art.Gold, w / 2 - o, h / 2, f, t, h - o * 2, .014f, .004f); }
            Kitchen.Tag(Book.root, Kitchen.WallLayer); var still = Models.Node("Ingrédients", Root); var one = Vector3.one;
            // nappe à carreaux sous le livre
            var cloth = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat }; cloth.SetPixels(new[] { Palette.Hex("F0E4CC"), Palette.Hex("D9907C"), Palette.Hex("D9907C"), Palette.Hex("B9483A") }); cloth.Apply(); var linen = new Material(Art.Paper) { color = Color.white }; linen.SetTexture("_BaseMap", cloth); linen.SetTextureScale("_BaseMap", new Vector2(14, 9)); var m0 = new MeshBuilder(); m0.Face(Vector3.zero, Vector3.up, Vector3.forward, 9.8f, 6.3f); Models.Part(still, m0.Build(), linen, new Vector3(.2f, .012f, -5.3f), one).name = "Nappe";
            cup = Models.Cup(still, out var tea); tea.localPosition = Vector3.up * .42f; tea.localScale = one; sugars = Models.Node("Sucres", still);
            for (int i = 0; i < 4; i++) { var s = Models.Sugar(sugars); s.localPosition = new Vector3(i % 3 * .4f, i == 3 ? .465f : .155f, i % 2 * .22f - (i == 3 ? .1f : 0)); s.localRotation = Quaternion.Euler(0, i * 37, 0); }
            fruit = Models.Node("Citrons", still); for (int i = 0; i < 2; i++) Models.Part(fruit, Shapes.Ball, Art.Lemon, new Vector3(i * .5f, .24f, -i * .3f), new Vector3(.3f, .24f, .24f), Quaternion.Euler(0, 30 + i * 80, 0)); bushA = Models.Bush(still, 1); bushB = Models.Bush(still, 2);
            spoon = Models.Node("Cuillère", still); Models.Part(spoon, Shapes.Tube(.06f, .05f, new Vector3(-1.1f, .05f, 0), new Vector3(0, .055f, 0), new Vector3(1.1f, .06f, 0)), Art.Wood, default, one); Models.Part(spoon, Shapes.Ball, Art.Wood, new Vector3(1.3f, .07f, 0), new Vector3(.3f, .06f, .19f)); logo = Logo.Build(still, false); logo.localScale = one * .31f; Kitchen.Tag(still, Kitchen.WallLayer); Place();
        }
        /// Les ingrédients font de la place quand le livre se couche.
        void Place()
        {
            shift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Book.Open / .6f)); void At(Transform t, Vector3 a, Vector3 b, float yaw = 0) { t.localPosition = Vector3.Lerp(a, b, shift); t.localRotation = Quaternion.Euler(0, yaw, 0); }
            At(logo, new(1.95f, .31f, -2.7f), new(2.6f, .31f, -1.6f)); At(cup, new(-1.75f, 0, -3.2f), new(2.55f, 0, -2.75f)); At(sugars, new(1.05f, 0, -6f), new(3.75f, 0, -4.3f)); At(fruit, new(5.2f, 0, -3.7f), new(3.65f, 0, -3.1f)); At(bushA, new(5.7f, 0, -2.6f), new(4.9f, 0, -2.4f), 77); At(bushB, new(-3.6f, 0, -2.4f), new(-4.5f, 0, -2.5f), 154); At(spoon, new(.35f, 0, -6.1f), new(-.2f, 0, -7.75f), Mathf.Lerp(12, 3, shift));
        }
        public void Show(int at, bool open = false) { Root.gameObject.SetActive(true); Selected = at; Reading = open; Book.Set(at, open); Place(); }
        public void Hide() => Root.gameObject.SetActive(false);
        public bool Go(int d) { int n = Selected + d; if (n < 0 || n >= Levels.All.Length) return false; Selected = n; Book.Go(n); return true; }
        public void Step(float dt, Models.Teapot pot, System.Action<Vector3, Vector3> puff)
        {
            Book.Step(dt, Reading); Place(); pot.root.SetPositionAndRotation(Ship + (Joy ? Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 5.2f)) * .32f : Vector3.zero), Quaternion.Euler(0, Mathf.Lerp(205, 158, shift) + Mathf.Sin(Time.time * .5f) * 5, 0)); pot.root.localScale = Vector3.one * Mathf.Lerp(1.9f, 1.25f, shift); pot.body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 1.3f) * 1.4f);
            if ((puffT -= dt) < 0 && dt > 0) { puffT = .075f; puff(cup.position + Vector3.up * .5f, new Vector3(.04f, .95f, 0)); }
            if (Book.Open >= 1 && !Book.Turning && (pageT -= dt) < 0 && dt > 0) { pageT = .2f; puff(Book.Spot(.5f, .42f), new Vector3(.05f, .5f, .5f)); } // la photo de la recette fume pour de vrai
        }
    }
}
