using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PetiteVapeur
{
    /// La cuisine : un grand mur carrelé, trois tables à la suite, la vaisselle, et la lampe qui projette les ombres.
    /// Unité : 20 cm environ. Le dessus des tables est à y = 0, le mur à z = 0.
    public class Kitchen : MonoBehaviour
    {
        // La lampe éclaire chaque groupe avec sa propre force : sinon ce qui est près d'elle serait brûlé.
        public const uint WallLayer = 1, NearLayer = 2, HeroLayer = 4, OffLayer = 8;
        Light wall, near, hero, room; Transform lamp; float glow = 1, mood; int table = -1; public bool Stage; readonly Transform[] front = new Transform[3], prep = new Transform[3], hung = new Transform[3];
        readonly Transform[] sets = new Transform[4]; readonly Transform[][] fronts = new Transform[4][]; readonly Lively[][] life = new Lively[4][]; int dressed = -1; Theme theme; Color tiles, plaster, dusk; bool first = true;
        /// Change le décor pour le repas i : murs, lumière, nappe et objets. -1 : la cuisine du menu.
        public void Dress(int i)
        {
            if (first) { first = false; tiles = Art.Tiles.color; plaster = Art.Plaster.color; dusk = Art.Dusk.GetColor("_EmissionColor"); }
            theme = i < 0 ? null : Theme.All[i % Theme.All.Length]; for (int s = 0; s < sets.Length; s++) if (sets[s]) sets[s].gameObject.SetActive(s == i);
            if (i >= 0 && !sets[i]) { sets[i] = Models.Node("Décor : " + theme.name, transform); fronts[i] = new Transform[3]; life[i] = new Lively[3]; for (int k = 0; k < 3; k++) fronts[i][k] = Theme.Dress(sets[i], i, k, life[i][k] = new Lively()); }
            dressed = i;
            for (int k = 0; k < 3; k++) { hung[k].gameObject.SetActive(i < 0); prep[k].gameObject.SetActive(i < 0); front[k] = i < 0 ? prep[k] : fronts[i][k]; }
            Art.Tiles.color = i < 0 ? tiles : Palette.Hex(theme.tile); Art.Plaster.color = i < 0 ? plaster : Palette.Hex(theme.plaster); Art.Dusk.SetColor("_EmissionColor", i < 0 ? dusk : theme.window);
            if (copper) { copper.gameObject.SetActive(i != 3); taper.gameObject.SetActive(i == 3); } /* au dîner, la lumière est une bougie que l'on pousse */ glowing = i < 0 ? Palette.Hex("FFD9A6") : Palette.Hex(theme.lamp); wall.color = near.color = hero.color = glowing;
        }
        /// Le décor entre en scène ; now : tout de suite en place.
        public void Appear(bool now) { if (dressed < 0) return; for (int k = 0; k < 3; k++) if (now) life[dressed][k].Settle(); else life[dressed][k].Appear(.15f + k * .5f); }
        /// Les objets de la table k fêtent une réussite, en partant du point x (repère de la table).
        public void Cheer(int k, float x, float force = 1) { if (dressed >= 0 && k < 3) life[dressed][k].Cheer(x, force); }
        public void Live(float dt) { if (dressed >= 0) foreach (var l in life[dressed]) l.Tick(dt); }
        void OnDestroy() { if (first) return; Art.Tiles.color = tiles; Art.Plaster.color = plaster; Art.Dusk.SetColor("_EmissionColor", dusk); }
        /// Où la lampe se trouve sur son rail, table par table ; vide : au centre.
        public System.Func<int, float> Slide; public System.Func<int, Color?> Tint; Transform copper, taper; Color glowing = Color.white;
        public Transform Front(int k) => front[k];
        /// Débarrasse le devant d'une table quand la lampe doit y glisser.
        public void Clear(int k, bool on) { foreach (Transform t in front[k]) t.gameObject.SetActive(!on || Mathf.Abs(t.localPosition.x) > 3); }

        public static Kitchen Create(Transform parent, Light room)
        {
            var k = Models.Node("Cuisine", parent).gameObject.AddComponent<Kitchen>(); k.room = room; Layers(room, WallLayer | NearLayer | HeroLayer | OffLayer); k.Walls(); for (int i = 0; i < 3; i++) k.Table(i * PetiteVapeur.Stage.Pitch, i); k.Furnish(); k.LampSet(); return k;
        }
        public static void Layers(Light l, uint mask) => l.GetUniversalAdditionalLightData().renderingLayers = mask;
        public static void Tag(Transform t, uint layer) { foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.renderingLayerMask = layer; }
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        /// Petite lumière d'un défi : un faisceau, ou une flamme si angle vaut 0.
        public static Light Beam(Transform p, Vector3 from, Vector3 to, string color, float angle)
        {
            var l = Models.Node("Lueur", p, from).gameObject.AddComponent<Light>(); l.type = angle > 0 ? LightType.Spot : LightType.Point; if (angle > 0) { l.spotAngle = angle; l.innerSpotAngle = angle * .8f; } l.range = angle > 0 ? 12 : 6; l.color = Palette.Hex(color); l.shadows = LightShadows.None; l.transform.localRotation = Quaternion.LookRotation(to - from); Layers(l, WallLayer | NearLayer); return l;
        }

        /// Bloc aux arêtes adoucies ; la texture suit l'échelle réelle, décalée au hasard pour que deux planches diffèrent.
        public static Transform Block(Transform p, Material m, Vector3 c, Vector3 s, float bevel = .03f, int seed = 0)
        {
            var o = seed == 0 ? Vector3.zero : V(seed * 1.37f % 2, seed * .61f % 2, seed * .83f % 2); var b = new MeshBuilder(); b.Block(o, s, Mathf.Min(bevel, Mathf.Min(s.x, Mathf.Min(s.y, s.z)) * .45f), 0, true); return Models.Part(p, b.Build(), m, c - o, Vector3.one);
        }
        public static Transform Shelf(Transform root, float a, float b, float y)
        {
            var n = Models.Node("Étagère", root, V((a + b) / 2, y, 0)); Block(n, Art.Wood, V(0, -.07f, -.475f), V(b - a, .14f, .95f), .03f, Mathf.RoundToInt(Mathf.Abs(a * 13 + y * 7)) + 1);
            int c = Mathf.Max(2, Mathf.CeilToInt((b - a) / 2.4f)); for (int i = 0; i < c; i++) { float x = Mathf.Lerp(a - b, b - a, (i + .5f) / c) / 2; Models.Part(n, Shapes.Tube(.028f, .028f, V(0, -.55f, -.03f), V(0, -.46f, -.22f), V(0, -.24f, -.42f), V(0, -.14f, -.8f)), Art.Brass, V(x, 0, 0), Vector3.one); Block(n, Art.Brass, V(x, -.36f, -.02f), V(.07f, .46f, .04f), .012f); } return n;
        }

        /// De part et d'autre des plans de travail : cuisinière et frigo à gauche, évier et vaisselier à droite.
        void Furnish()
        {
            var f = Models.Node("Mobilier", transform); Furniture.Range(f, -11); Furniture.Fridge(f, -16.8f); float end = PetiteVapeur.Stage.Pitch * 2 + 7.4f; Furniture.Sink(f, end + 3.9f); Furniture.Dresser(f, end + 11.2f); Furniture.Floor(f, -26, PetiteVapeur.Stage.Pitch * 2 + 26); Tag(f, WallLayer);
        }
        void Walls()
        {
            float x0 = -26, x1 = PetiteVapeur.Stage.Pitch * 2 + 26, w = x1 - x0, c = (x0 + x1) / 2; var t = transform;
            Block(t, Art.Tiles, V(c, 1.2f, .15f), V(w, 11.4f, .3f), .01f); Block(t, Art.Plaster, V(c, 13.9f, .2f), V(w, 12.4f, .4f), .01f);
            var f = new MeshBuilder(); int n = Mathf.RoundToInt(w); for (int i = 0; i < n; i++) f.Patch(V(x0 + i + .5f, 7.4f, .13f), V(1, 1, .3f), Vector3.back, Vector3.up, .02f, i % 2 == 0 ? 12 : 2); Models.Part(t, f.Build(), Art.Faience, default, Vector3.one).name = "Frise";
            Block(t, Art.Wood, V(c, 7.98f, -.08f), V(w, .13f, .22f), .03f, 5); Block(t, Art.Wood, V(c, 6.83f, -.05f), V(w, .1f, .16f), .03f, 9);
            Block(t, Art.Floor, V(c, -4.6f, -13), V(w, .2f, 27), .01f); Block(t, Art.Plaster, V(x0 - .2f, 8, -13), V(.4f, 26, 27), .01f); Block(t, Art.Plaster, V(x1 + .2f, 8, -13), V(.4f, 26, 27), .01f);
            for (int i = 0; i < 4; i++) Window(t, V(-15.6f + i * PetiteVapeur.Stage.Pitch * 1.5f + (i == 0 ? 0 : -.2f), 11.6f, -.02f)); Tag(t, WallLayer);
        }
        /// Fenêtre du soir, au-dessus de la frise.
        static void Window(Transform p, Vector3 at)
        {
            var w = Models.Node("Fenêtre", p, at); Block(w, Art.Dusk, V(0, 0, 0), V(4.6f, 5.2f, .1f), .01f); foreach (float x in new[] { -2.35f, 0, 2.35f }) Block(w, Art.Wood, V(x, 0, -.1f), V(x == 0 ? .16f : .26f, 5.5f, .22f), .03f, 3); foreach (float y in new[] { -2.7f, .5f, 2.7f }) Block(w, Art.Wood, V(0, y, -.1f), V(4.9f, y == .5f ? .13f : .26f, .24f), .03f, 4); Block(w, Art.Wood, V(0, -2.86f, -.3f), V(5.3f, .12f, .6f), .03f, 6);
        }
        static Transform Pan(Transform p, Vector3 at, float r, Material m)
        {
            var a = Models.Node("Casserole", p, at); var one = Vector3.one; Models.Part(a, Shapes.Tube(.035f, .03f, V(0, 0, -.06f), V(0, -.4f, -.09f), V(0, -.95f, -.1f)), Art.Brass, default, one); Models.Part(a, Shapes.Ring(.06f, .015f, 360, 20), Art.Brass, V(0, .05f, -.06f), one, Quaternion.Euler(90, 0, 0));
            Models.Part(a, Shapes.Lathe(56, 0, 0, r * .86f, 0, r * .95f, .05f, r, .14f, r * 1.02f, .3f, r * .98f, .3f, r * .95f, .15f, r * .84f, .05f, 0, .045f), m, V(0, -.95f - r, -.36f), one, Quaternion.Euler(90, 0, 0)); return a;
        }
        static Transform Jar(Transform p, Vector3 at, float r, float h, Material m)
        {
            var j = Models.Node("Pot", p, at); Models.Part(j, Shapes.Lathe(48, 0, 0, r * .8f, 0, r * .9f, .03f, r, h * .25f, r, h * .65f, r * .72f, h * .88f, r * .74f, h * .93f, 0, h * .93f), m, default, Vector3.one); Models.Part(j, Shapes.Lathe(40, 0, h * .93f, r * .8f, h * .93f, r * .8f, h, r * .2f, h * 1.02f, r * .16f, h * 1.1f, 0, h * 1.12f), Art.Wood, default, Vector3.one); return j;
        }
        static void Plates(Transform p, Vector3 at, int n) { var a = Models.Node("Assiettes", p, at); for (int i = 0; i < n; i++) { Models.Part(a, Shapes.Lathe(56, 0, 0, .35f, 0, .4f, .02f, .62f, .1f, .63f, .115f, .6f, .115f, .38f, .045f, 0, .04f), Art.Porcelain, V(i % 2 * .015f, i * .05f, 0), Vector3.one); Models.Part(a, Shapes.Ring(.61f, .008f, 360, 56), Art.Ink, V(i % 2 * .015f, i * .05f + .112f, 0), Vector3.one); } }
        static void Bottle(Transform p, Vector3 at, Material m, float k) { var b = Models.Node("Bouteille", p, at); Models.Part(b, Shapes.Lathe(40, 0, 0, .19f, 0, .21f, .03f, .21f, .75f, .17f, .9f, .075f, 1.05f, .065f, 1.35f, .085f, 1.36f, .085f, 1.42f, 0, 1.42f), m, default, Vector3.one * k); Models.Part(b, Shapes.Cylinder(.055f, .06f, .1f), Art.Bread, V(0, 1.41f * k, 0), Vector3.one * k); }

        void Table(float ox, int k)
        {
            var t = Models.Node("Table", transform, V(ox, 0, 0)); for (int i = 0; i < 9; i++) Block(t, Art.Wood, V(0, -.16f, -.58f - i * 1.16f), V(14.6f, .32f, 1.15f), .025f, 11 + i * 3 + k * 5);
            Furniture.Counter(t, k); Tag(t, WallLayer);
            // accrochés haut sur le mur, hors du passage
            var h = Models.Node("Au mur", transform, V(ox, 0, 0)); Models.Part(h, Shapes.Cylinder(.035f, .035f, 5.6f), Art.Brass, V(-6.2f, 6.45f, -.25f), Vector3.one, Quaternion.Euler(0, 0, -90)); float[] r = { .5f, .38f, .56f, .42f, .33f }; for (int i = 0; i < 5; i++) Pan(h, V(-5.8f + i * 1.2f, 6.42f, -.2f), r[(i + k * 2) % 5], i % 3 == 2 ? Art.Iron : Art.Copper);
            Shelf(h, .8f, 6.6f, 5.15f); Jar(h, V(1.4f, 5.15f, -.5f), .32f, .85f, Art.Tin); Jar(h, V(2.15f, 5.15f, -.5f), .26f, .68f, Art.TinBlue); Jar(h, V(2.8f, 5.15f, -.5f), .3f, 1, Art.Porcelain); Plates(h, V(4, 5.15f, -.48f), 5 + k); Bottle(h, V(5, 5.15f, -.45f), Art.Glass, .9f); Bottle(h, V(5.5f, 5.15f, -.6f), Art.Glass, .72f); Models.Bush(h, k).localPosition = V(6.15f, 5.15f, -.5f); Furniture.Hang(h, k); Tag(h, WallLayer); hung[k] = h;
            // premier plan, de part et d'autre de la lampe
            var g = Models.Node("Premier plan", transform, V(ox, 0, 0)); float s = k == 1 ? -1 : 1; Block(g, Art.Wood, V(-5.3f * s, .05f, -9.25f), V(2.2f, .1f, 1.3f), .04f, 23).localRotation = Quaternion.identity;
            Models.Part(g, Shapes.Nugget, Art.Bread, V(-5.5f * s, .36f, -9.25f), V(.62f, .33f, .36f)); for (int i = 0; i < 3; i++) Models.Part(g, Shapes.Ball, Art.Lemon, V((4.2f + i * .42f) * s, .17f, -9.3f + i % 2 * .35f), V(.21f, .17f, .17f), Quaternion.Euler(0, i * 50, 0));
            Jar(g, V(6.2f * s, 0, -8.9f), .33f, .8f, Art.TinBlue); Models.Bush(g, k + 1).localPosition = V(5.7f * s, 0, -9.5f); Plates(g, V(-3.4f * s, 0, -9.4f), 3); Furniture.Prep(g, k); Tag(g, OffLayer); front[k] = prep[k] = g;
        }

        void LampSet()
        {
            lamp = Models.Node("Lampe", transform, PetiteVapeur.Stage.Lamp); var one = Vector3.one; var m = Models.Node("Réflecteur", lamp);
            Models.Part(m, Shapes.Lathe(56, 0, -.3f, .12f, -.28f, .3f, -.17f, .4f, .02f, .43f, .08f, .4f, .06f, .29f, -.13f, .1f, -.22f, 0, -.23f), Art.Copper, default, one, Quaternion.Euler(90, 0, 0)); Models.Part(m, Shapes.Ball, Art.Flame, V(0, 0, -.02f), one * .1f); Models.Part(m, Shapes.Ring(.42f, .02f, 360, 48), Art.Brass, V(0, 0, .07f), one, Quaternion.Euler(90, 0, 0));
            Models.Part(m, Shapes.Lathe(48, 0, -.62f, .34f, -.62f, .34f, -.58f, .1f, -.53f, .045f, -.48f, .045f, -.36f, 0, -.36f), Art.Brass, V(0, 0, -.2f), one); copper = m; taper = Models.Node("Bougie", lamp, V(0, -.62f, 0)); Food.Candle(taper, default, .34f); taper.gameObject.SetActive(false); Tag(taper, OffLayer); foreach (var r in taper.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; Tag(m, OffLayer); foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            Light Spot(string n, uint mask, bool shadow) { var l = Models.Node(n, lamp).gameObject.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 86; l.innerSpotAngle = 72; l.range = 40; l.color = Palette.Hex("FFD9A6"); l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowNearPlane = .4f; var d = l.GetUniversalAdditionalLightData(); d.usePipelineSettings = false; l.shadowBias = .12f; l.shadowNormalBias = .1f; d.softShadowQuality = SoftShadowQuality.Medium; d.customShadowLayers = true; d.shadowRenderingLayers = WallLayer | NearLayer | HeroLayer; // tout projette une ombre, quel que soit son groupe
                Layers(l, mask); return l; }
            wall = Spot("Lumière du mur", WallLayer, true); near = Spot("Lumière de la table", NearLayer, true); hero = Spot("Lumière d'Anis", HeroLayer, false); hero.type = LightType.Point; wall.cookie = Shade();
        }
        /// Le réflecteur coupe la lumière vers le bas : la table reste douce au pied de la lampe.
        static Texture2D Shade()
        {
            const int S = 256; var t = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Réflecteur" }; float half = Mathf.Tan(43 * Mathf.Deg2Rad); var c = new Color[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float down = (.5f - (y + .5f) / S) * 2 * half, d = down > .001f ? .62f / down : 99, k = Mathf.Min(1, Mathf.Pow(d / 5, 3)); c[y * S + x] = new Color(k, k, k, k); } t.SetPixels(c); t.Apply(); return t;
        }

        /// Allume la lampe de la table où se trouve Anis ; en dehors d'un niveau, la pièce est éclairée.
        public void Follow(int k, Vector3 anis, float dt)
        {
            if (table != k) { if (table < 0 || dt == 0) { table = k; glow = 1; } else if ((glow -= dt * 4) <= 0) table = k; } else glow = Mathf.MoveTowards(glow, 1, dt * 2.2f);
            lamp.localPosition = PetiteVapeur.Stage.Lamp + Vector3.right * (Mathf.Max(0, table) * PetiteVapeur.Stage.Pitch + (Slide?.Invoke(Mathf.Max(0, table)) ?? 0)); mood = dt == 0 ? Stage ? 1 : 0 : Mathf.MoveTowards(mood, Stage ? 1 : 0, dt * 2); float g = Mathf.Clamp01(glow) * mood * (1 + .012f * Mathf.Sin(Time.time * 9) * Mathf.Sin(Time.time * 5.3f)); lamp.gameObject.SetActive(Stage);
            { var c = Tint?.Invoke(Mathf.Max(0, table)); float e = dt == 0 ? 1 : 1 - Mathf.Exp(-dt * 6); wall.color = Color.Lerp(wall.color, c is { } v ? Color.Lerp(glowing, v, .62f) : glowing, e); near.color = Color.Lerp(near.color, c is { } u ? Color.Lerp(glowing, u, .3f) : glowing, e); }
            wall.intensity = 105 * g; near.intensity = 30 * g; hero.intensity = 1.35f * g * Mathf.Max(1, (anis + Vector3.up * .3f - lamp.position).sqrMagnitude); room.intensity = Mathf.Lerp(1.5f, theme?.room ?? .75f, mood); room.color = Color.Lerp(Palette.Hex("FFE3C0"), Palette.Hex(theme?.day ?? "C6CDE2"), mood);
            RenderSettings.ambientIntensity = 1; RenderSettings.ambientSkyColor = Color.Lerp(Palette.Hex("8C8680"), Palette.Hex(theme?.sky ?? "6A7080"), mood); RenderSettings.ambientEquatorColor = Color.Lerp(Palette.Hex("8A7F74"), Palette.Hex(theme?.side ?? "686468"), mood); RenderSettings.ambientGroundColor = Color.Lerp(Palette.Hex("6E5C4A"), Palette.Hex(theme?.ground ?? "5C4E42"), mood);
        }
    }
}
