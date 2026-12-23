using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace PetiteVapeur
{
    /// Fabrique les textures réalistes (couleur, relief, brillance) et les matières qui les utilisent.
    /// Menu "Petite Vapeur > Refaire les textures". Les matières sont ensuite modifiables à la main dans Resources/Matieres.
    public static class TextureForge
    {
        const string Tex = "Assets/PetiteVapeur/Textures/", Mats = "Assets/PetiteVapeur/Resources/Matieres/";
        struct Px { public Vector3 c; public float h, metal, smooth, ao; }
        delegate Px Surface(float u, float v, int tile); // u, v : 0..1, v vers le haut

        [MenuItem("Petite Vapeur/Refaire les textures")]
        public static void Run()
        {
            Directory.CreateDirectory(Tex); Directory.CreateDirectory(Mats);
            bool all = Environment.CommandLine.Contains("-textures") || !Application.isBatchMode; void Make(string n, int size, int grid, float bump, Surface f) { if (all || !File.Exists(Tex + n + "_Masque.png")) Write(n, size, grid, bump, f); }
            Make("Bois", 1024, 1, 1.3f, Wood); Make("Carreaux", 1024, 1, 5f, Tiles); Make("Enduit", 512, 1, 3f, Plaster);
            Make("Faience", 2048, 4, 5f, Faience); Make("Calcaire", 2048, 4, 6.5f, Limestone); Make("Maconnerie", 1024, 1, 14f, Masonry);
            Make("Pierre", 512, 1, 4f, Ashlar); Make("Laiton", 512, 1, 1.6f, Brass); Make("Email", 1024, 1, 1.4f, Enamel); Make("Argile", 512, 1, 3f, Clay); Make("Sucre", 512, 1, 7f, SugarGrain); Make("Porcelaine", 512, 1, .8f, Porcelain); Make("Chitine", 512, 1, 2.5f, Chitin); Make("Feuille", 512, 4, 2f, Leaf);
            AssetDatabase.Refresh();
            foreach (var n in new[] { "Faience", "Calcaire", "Maconnerie", "Pierre", "Laiton", "Email", "Argile", "Sucre", "Porcelaine", "Chitine", "Feuille", "Bois", "Carreaux", "Enduit" }) Material(n);
            Material("Feuille").SetFloat("_Cull", 0); Material("Feuille").doubleSidedGI = true;
            if (all || !File.Exists(Tex + "Fumee.png")) Smoke(); AssetDatabase.SaveAssets();
        }

        // ---------- bruits (périodiques, sans raccord) ----------
        static float Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; return (h & 0xffffff) / 16777215f; } }
        static int Mod(int a, int p) => (a % p + p) % p;
        static float Noise(float x, float y, int p, int s)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float a = x - i, b = y - j; a = a * a * a * (a * (a * 6 - 15) + 10); b = b * b * b * (b * (b * 6 - 15) + 10);
            int i1 = Mod(i + 1, p), j1 = Mod(j + 1, p); i = Mod(i, p); j = Mod(j, p);
            return Mathf.Lerp(Mathf.Lerp(Hash(i, j, s), Hash(i1, j, s), a), Mathf.Lerp(Hash(i, j1, s), Hash(i1, j1, s), a), b);
        }
        static float Fbm(float u, float v, int f, int oct, int s) { float t = 0, a = .5f, n = 0; for (int i = 0; i < oct; i++) { t += a * Noise(u * f, v * f, f, s + i); n += a; a *= .5f; f *= 2; } return t / n; }
        /// Voronoï : distance à la frontière la plus proche, et identifiant de cellule.
        static float Cells(float u, float v, int f, int s, out float id, out float center)
        {
            float x = u * f, y = v * f; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float a = 9, b = 9; id = 0;
            for (int m = -1; m < 2; m++) for (int n = -1; n < 2; n++)
            { int ci = Mod(i + m, f), cj = Mod(j + n, f); float dx = i + m + Hash(ci, cj, s) - x, dy = j + n + Hash(ci, cj, s + 7) - y, d = Mathf.Sqrt(dx * dx + dy * dy); if (d < a) { b = a; a = d; id = Hash(ci, cj, s + 13); } else if (d < b) b = d; }
            center = a; return b - a;
        }
        static float Sm(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static Vector3 C(float r, float g, float b) => new(r, g, b);
        static Vector3 Mix(Vector3 a, Vector3 b, float t) => Vector3.Lerp(a, b, t);
        static float Edge(float u, float v) => Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));

        // ---------- matières (couleurs en sRGB) ----------
        // Faïence stannifère : émail blanc bleuté, pigment irrégulier, craquelures, éclats laissant voir la terre cuite.
        static Px Faience(float u, float v, int t)
        {
            int s = 100 + t * 31; float n = Fbm(u, v, 4, 5, s), fine = Fbm(u, v, 40, 3, s + 5), e = Edge(u, v);
            var p = new Vector2(u * 256 + (Fbm(u, v, 9, 3, s + 9) - .5f) * 7, (1 - v) * 256 + (Fbm(u, v, 9, 3, s + 17) - .5f) * 7);
            int m = t / 4; float ink = m == 0 ? Motifs.Scallops(p) : m == 1 ? Motifs.Vine(p) : m == 2 ? Motifs.Waves(p) : Motifs.Bouquet(p);
            float wash = Fbm(u, v, 14, 4, s + 23); ink *= Mathf.Clamp01(.45f + wash * 1.0f);
            var c = Mix(C(.80f, .80f, .755f), C(.90f, .895f, .86f), n); c = Mix(c, Mix(C(.17f, .27f, .52f), C(.05f, .09f, .27f), Sm(.35f, .7f, wash)), ink);
            float crack = (1 - Sm(.0f, .045f, Cells(u, v, 13, s + 40, out _, out _))) * Sm(.42f, .6f, Fbm(u, v, 3, 3, s + 50)); c = Mix(c, C(.36f, .28f, .2f), crack * .55f);
            float grime = (1 - Sm(0, .09f, e + (n - .5f) * .06f)); c = Mix(c, Vector3.Scale(c, C(.62f, .55f, .45f)), grime * .8f);
            float chip = Sm(0, .008f, (Fbm(u, v, 6, 5, s + 60) - .6f) * .42f - e); c = Mix(c, Mix(C(.42f, .23f, .14f), C(.62f, .4f, .27f), fine), chip);
            return new Px { c = c, h = n * .05f + ink * .006f - crack * .035f - chip * (.16f + fine * .08f), smooth = Mathf.Lerp(.93f - crack * .3f - grime * .3f - fine * .06f, .14f, chip), ao = 1 - chip * .35f - crack * .2f };
        }
        // Dalle calcaire : strates, trous, fissures, mousse et lichen dans les joints ; certaines sont gravées.
        static Px Limestone(float u, float v, int t)
        {
            int s = 900 + t * 37; float n = Fbm(u, v, 3, 6, s), mid = Fbm(u, v, 11, 5, s + 3), fine = Fbm(u, v, 60, 3, s + 6), e = Edge(u, v);
            float pit = Sm(.63f, .74f, Fbm(u, v, 24, 3, s + 9)), ridge = Mathf.Abs(Fbm(u + mid * .04f, v, 3, 5, s + 14) - .5f), crack = t % 3 == 0 ? 1 - Sm(.002f, .011f, ridge) : 0;
            var p = new Vector2(u * 256, (1 - v) * 256); float carve = t % 4 == 1 ? Motifs.Slab(p) * Sm(.3f, .5f, mid) : 0;
            var c = Mix(C(.60f, .57f, .51f), C(.76f, .73f, .665f), n * .7f + mid * .3f); c = Mix(c, C(.60f, .49f, .36f), Sm(.52f, .72f, Fbm(u, v, 4, 4, s + 21)) * .22f);
            c *= .92f + fine * .15f; c = Mix(c, C(.30f, .27f, .22f), Mathf.Max(pit * .38f, Mathf.Max(crack * .85f, carve * .5f)));
            float worn = Sm(.05f, 0, Mathf.Abs(e - .045f)) * .16f; c += Vector3.one * worn * .5f;
            float lichen = Sm(.64f, .7f, Fbm(u, v, 7, 5, s + 27)); c = Mix(c, C(.60f, .61f, .47f), lichen * .25f);
            float moss = Sm(.0f, .05f, (Fbm(u, v, 7, 5, s + 30) - .4f) * .3f - e); c = Mix(c, Mix(C(.10f, .13f, .035f), C(.29f, .33f, .10f), fine), moss);
            float wet = Sm(.58f, .68f, Fbm(u, v, 2, 4, s + 44)); c *= 1 - wet * .16f;
            return new Px { c = c, h = n * .16f + mid * .1f + fine * .035f - pit * .08f - crack * .16f - carve * .1f + moss * (.04f + fine * .12f), smooth = Mathf.Lerp(.2f + wet * .38f - fine * .08f, .06f, moss), ao = 1 - pit * .4f - crack * .5f - carve * .3f };
        }
        // Mur de moellons moussu, lavé par la brume.
        static Px Masonry(float u, float v, int t)
        {
            const int rows = 6; float y = v * rows; int r = Mathf.FloorToInt(y); float fy = y - r, off = Hash(r, 0, 5) * .5f, x = Mathf.Repeat(u * 3 + off, 3); int k = Mathf.FloorToInt(x); float fx = x - k;
            float n = Fbm(u, v, 8, 5, 40), fine = Fbm(u, v, 64, 3, 45), w = (Fbm(u, v, 12, 3, 50) - .5f) * .12f, id = Hash(k, r, 9);
            float e = Mathf.Min(Mathf.Min(fx, 1 - fx) * 2f, Mathf.Min(fy, 1 - fy)) + w, joint = 1 - Sm(.05f, .15f, e);
            var c = Mix(C(.43f, .40f, .35f), C(.68f, .63f, .54f), id * .6f + n * .4f) * (.78f + fine * .42f); c = Mix(c, C(.25f, .22f, .185f), joint * .85f);
            float moss = Sm(.5f, .62f, Fbm(u, v, 6, 5, 60) + joint * .1f); c = Mix(c, Mix(C(.10f, .13f, .04f), C(.27f, .30f, .10f), fine), moss * .85f);
            float algae = Sm(.55f, .75f, Fbm(u, v, 3, 4, 66)); c = Mix(c, C(.16f, .16f, .12f), algae * .45f);
            return new Px { c = c, h = Sm(.02f, .28f, e) * .3f + n * .13f + fine * .05f + id * .05f, smooth = Mathf.Lerp(.16f, .72f, algae) * (1 - moss * .4f), ao = 1 - joint * .6f };
        }
        // Pierre taillée unie, pour les ruines lointaines et les colonnes.
        static Px Ashlar(float u, float v, int t)
        {
            float n = Fbm(u, v, 3, 6, 300), fine = Fbm(u, v, 48, 3, 305), streak = Sm(.5f, .75f, Fbm(u * 3, v, 6, 4, 309)), pit = Sm(.62f, .72f, Fbm(u, v, 20, 3, 313));
            var c = Mix(C(.62f, .585f, .52f), C(.80f, .765f, .69f), n) * (.9f + fine * .2f); c = Mix(c, C(.42f, .41f, .34f), streak * .3f + pit * .3f); return new Px { c = c, h = n * .1f + fine * .05f - pit * .07f, smooth = .18f, ao = 1 - pit * .3f };
        }
        static Px Brass(float u, float v, int t)
        {
            float n = Fbm(u, v, 4, 5, 70), scr = Sm(.7f, .82f, Noise(u * 4, v * 256, 256, 77)) * Sm(.4f, .6f, Fbm(u, v, 5, 3, 79)), tar = Sm(.46f, .68f, n), spot = Sm(.68f, .75f, Fbm(u, v, 14, 4, 84));
            var c = Mix(C(.88f, .70f, .38f), C(.56f, .38f, .17f), tar); c = Mix(c, C(.23f, .29f, .21f), spot * .7f);
            return new Px { c = c, h = n * .06f - scr * .05f - spot * .05f, metal = 1 - spot * .55f, smooth = .84f - tar * .25f - scr * .14f - spot * .35f, ao = 1 - spot * .2f };
        }
        static Px Enamel(float u, float v, int t)
        {
            float n = Fbm(u, v, 6, 5, 90), fine = Fbm(u, v, 90, 2, 94); Cells(u, v, 9, 97, out float id, out float d); float r = id > .9f ? (id - .9f) * 1.5f + (n - .5f) * .12f : -1, chip = Sm(.02f, -.01f, d - r), rim = Sm(.05f, .0f, Mathf.Abs(d - r - .03f)) * (r > 0 ? 1 : 0);
            var c = Mix(C(.50f, .035f, .03f), C(.63f, .06f, .045f), n) * (.95f + fine * .1f); c = Mix(c, C(.75f, .68f, .6f), rim * .5f); c = Mix(c, Mix(C(.05f, .045f, .045f), C(.22f, .1f, .05f), fine), chip);
            return new Px { c = c, h = n * .05f + fine * .012f - chip * .12f, smooth = Mathf.Lerp(.95f - fine * .05f, .3f, chip), ao = 1 };
        }
        static Px Clay(float u, float v, int t)
        {
            float n = Fbm(u, v, 5, 6, 110), fine = Fbm(u, v, 50, 3, 115), salt = Sm(.55f, .7f, Fbm(u, v, 4, 5, 119)), ring = Noise(1, v * 48, 48, 121);
            return new Px { c = Mix(Mix(C(.47f, .25f, .155f), C(.65f, .38f, .25f), n), C(.74f, .67f, .58f), salt * .5f) * (.85f + fine * .28f), h = fine * .07f + ring * .05f + n * .04f, smooth = .17f, ao = 1 };
        }
        static Px SugarGrain(float u, float v, int t)
        {
            float d = Cells(u, v, 44, 130, out float id, out float c0); float n = Fbm(u, v, 6, 4, 135);
            return new Px { c = Mix(C(.80f, .785f, .75f), C(.95f, .945f, .93f), id * .6f + n * .4f), h = id * .16f + Mathf.Clamp01(d * 2) * .12f, smooth = .35f + id * .5f, ao = .75f + Mathf.Clamp01(d * 3) * .25f };
        }
        static Px Porcelain(float u, float v, int t) { float n = Fbm(u, v, 5, 5, 140), sp = Sm(.76f, .8f, Fbm(u, v, 60, 2, 144)); return new Px { c = Mix(C(.88f, .87f, .83f), C(.95f, .945f, .92f), n) * (1 - sp * .15f), h = n * .05f, smooth = .94f, ao = 1 }; }
        static Px Chitin(float u, float v, int t) { float n = Fbm(u, v, 5, 4, 150), f = Fbm(u, v, 70, 2, 154), pit = Sm(.6f, .7f, Fbm(u, v, 34, 2, 157)); return new Px { c = Mix(C(.045f, .025f, .02f), C(.17f, .07f, .04f), n), h = f * .04f - pit * .05f, smooth = .74f - pit * .25f, ao = 1 }; }
        static Px Leaf(float u, float v, int t)
        {
            float x = Mathf.Abs(u - .5f) * 2, vein = Sm(.05f, .0f, x), side = Sm(.12f, 0, Mathf.Abs(Mathf.Repeat(v * 7 - x * 2.2f, 1) - .5f)), n = Fbm(u, v, 6, 4, 160 + t), k = Hash(t, 3, 8);
            var c = Mix(Mix(C(.10f, .17f, .045f), C(.24f, .33f, .09f), k), C(.36f, .39f, .12f), n * .4f); c = Mix(c, C(.43f, .47f, .22f), vein * .6f + side * .15f); if (t == 7) c = Mix(c, C(.45f, .3f, .1f), .6f);
            return new Px { c = c, h = -vein * .1f - side * .04f + n * .04f, smooth = .3f, ao = 1 };
        }

        static float Noise2(float x, float y, int px, int py, int s)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float a = x - i, b = y - j; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b); int i0 = Mod(i, px), i1 = Mod(i + 1, px), j0 = Mod(j, py), j1 = Mod(j + 1, py);
            return Mathf.Lerp(Mathf.Lerp(Hash(i0, j0, s), Hash(i1, j0, s), a), Mathf.Lerp(Hash(i0, j1, s), Hash(i1, j1, s), a), b);
        }
        // Chêne ciré : veines longues, pores fins, quelques taches et rayures de cuisine.
        static Px Wood(float u, float v, int t)
        {
            float bend = (Fbm(u, v, 2, 3, 400) - .5f) * .16f, w = v + bend, ring = Mathf.Sin((w * 11 + Noise2(u * 2, v * 9, 2, 9, 405) * .9f) * Mathf.PI * 2) * .5f + .5f, grain = Noise2(u * 5, v * 72, 5, 72, 410), pore = Sm(.7f, .85f, Noise2(u * 14, v * 260, 14, 260, 415)), n = Fbm(u, v, 3, 5, 420), stain = Sm(.62f, .72f, Fbm(u, v, 4, 4, 425));
            var c = Mix(C(.45f, .30f, .185f), C(.66f, .485f, .32f), ring * .45f + grain * .3f + n * .25f); c = Mix(c, C(.27f, .165f, .095f), pore * .3f); c *= 1 - stain * .18f; return new Px { c = c, h = grain * .03f + ring * .02f - pore * .05f, smooth = .42f - pore * .25f - grain * .08f + stain * .1f, ao = 1 - pore * .25f };
        }
        // Carreaux blancs émaillés, 4 x 4, joints clairs : un fond calme où les ombres se lisent bien.
        static Px Tiles(float u, float v, int t)
        {
            float x = u * 4, y = v * 4; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float e = Edge(x - i, y - j), id = Hash(i, j, 440), n = Fbm(u, v, 5, 4, 445), fine = Fbm(u, v, 60, 2, 450), joint = 1 - Sm(.018f, .034f, e), pillow = Sm(.02f, .16f, e);
            var c = Mix(C(.83f, .81f, .75f), C(.90f, .885f, .84f), id * .6f + n * .4f); c = Mix(c, C(.64f, .60f, .53f) * (.9f + fine * .2f), joint); return new Px { c = c, h = pillow * .07f + n * .02f - joint * .05f, smooth = Mathf.Lerp(.72f + id * .08f, .12f, joint), ao = 1 - joint * .35f };
        }
        static Px Plaster(float u, float v, int t) { float n = Fbm(u, v, 3, 6, 460), f = Fbm(u, v, 40, 3, 465); return new Px { c = Mix(C(.74f, .66f, .54f), C(.84f, .77f, .66f), n) * (.95f + f * .1f), h = n * .08f + f * .03f, smooth = .12f, ao = 1 }; }

        // ---------- écriture ----------
        static void Write(string name, int size, int grid, float bump, Surface f)
        {
            int cell = size / grid; var px = new Px[size * size];
            Parallel.For(0, size, y => { for (int x = 0; x < size; x++) px[y * size + x] = f((x % cell + .5f) / cell, (y % cell + .5f) / cell, y / cell * grid + x / cell); });
            var col = new Color[px.Length]; var nor = new Color[px.Length]; var msk = new Color[px.Length]; float k = bump * cell / 64f;
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    int bx = x / cell * cell, by = y / cell * cell, i = y * size + x; var p = px[i]; // voisins pris dans la même case
                    float H(int dx, int dy) => px[(by + Mod(y - by + dy, cell)) * size + bx + Mod(x - bx + dx, cell)].h;
                    var n = new Vector3((H(-1, 0) - H(1, 0)) * k, (H(0, -1) - H(0, 1)) * k, 1).normalized * .5f + Vector3.one * .5f;
                    col[i] = new Color(p.c.x, p.c.y, p.c.z); nor[i] = new Color(n.x, n.y, n.z); msk[i] = new Color(p.metal, p.ao, 0, p.smooth);
                }
            });
            Save(name + "_Couleur", size, col, true, false); Save(name + "_Relief", size, nor, false, true); Save(name + "_Masque", size, msk, false, false);
        }
        static void Save(string n, int size, Color[] px, bool srgb, bool normal, bool alpha = false)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false, true); t.SetPixels(px); t.Apply(); File.WriteAllBytes(Tex + n + ".png", t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(Tex + n + ".png"); var im = (TextureImporter)AssetImporter.GetAtPath(Tex + n + ".png");
            im.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; im.sRGBTexture = srgb; im.alphaIsTransparency = alpha; im.anisoLevel = 8; im.maxTextureSize = 2048; im.textureCompression = TextureImporterCompression.CompressedHQ; im.wrapMode = alpha ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; im.SaveAndReimport();
        }
        static Texture2D Load(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n + ".png");
        static Material Material(string n)
        {
            var path = Mats + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", Color.white); m.SetTexture("_BaseMap", Load(n + "_Couleur")); m.SetTexture("_BumpMap", Load(n + "_Relief")); m.SetTexture("_MetallicGlossMap", Load(n + "_Masque")); m.SetTexture("_OcclusionMap", Load(n + "_Masque"));
            m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_Smoothness", 1); m.SetFloat("_OcclusionStrength", 1); m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }
        static void Smoke()
        {
            const int N = 256; var c = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = x / (float)N, v = y / (float)N, r = new Vector2(u - .5f, v - .5f).magnitude * 2, n = Fbm(u, v, 4, 6, 170); c[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(Sm(1, .1f, r + (n - .5f) * .9f) * n * 1.15f) * Sm(1, .8f, r)); }
            Save("Fumee", N, c, true, false, true); var path = Mats + "Fumee.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", Load("Fumee")); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", 10); m.SetFloat("_ZWrite", 0); m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; EditorUtility.SetDirty(m);
        }
    }

    /// Motifs originaux peints sur la faïence (coordonnées 0..256, y vers le bas). Renvoient la quantité de pigment.
    static class Motifs
    {
        static float Fill(float d) => Mathf.Clamp01(.5f - d / 2.4f);
        static float Line(float d, float w) => Fill(Mathf.Abs(d) - w / 2);
        static float Oval(Vector2 p, Vector2 c, float rx, float ry, float a) { p -= c; float s = Mathf.Sin(a), k = Mathf.Cos(a); var q = new Vector2((p.x * k + p.y * s) / rx, (-p.x * s + p.y * k) / ry); return Fill((q.magnitude - 1) * Mathf.Min(rx, ry)); }
        static float Flower(Vector2 p, float x, float y, float r)
        {
            var c = new Vector2(x, y); float d = (p - c).magnitude; if (d > r * 1.2f) return 0; float v = 0;
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; v = Mathf.Max(v, Oval(p, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * .62f, r * .42f, r * .25f, a) * (.5f + .5f * d / r)); }
            return Mathf.Max(Mathf.Min(v, 1 - Fill(d - r * .22f)), Fill(d - r * .1f));
        }
        static float Frame(Vector2 p) { float q = Mathf.Max(Mathf.Abs(p.x - 128), Mathf.Abs(p.y - 128)); return Mathf.Max(Line(q - 116, 3.5f), .6f * Line(q - 108, 1.6f)); }
        public static float Scallops(Vector2 p)
        {
            var c = new Vector2(Mathf.Floor(p.x / 64) * 64 + 32, 24); float d = (p - c).magnitude, v = Fill(p.y - 22) * .9f;
            if (p.y > 20) v = Mathf.Max(Mathf.Min(Mathf.Max(v, Fill(d - 26) * .8f), 1 - Fill(d - 11)), Line(d - 33.5f, 2.6f)); return Mathf.Max(v, Mathf.Max(Flower(p, 128, 158, 50), .7f * Line(p.y - 240, 3)));
        }
        public static float Vine(Vector2 p)
        {
            float v = Flower(p, 128, 48, 32), m = 99; var q = p; q.x = Mathf.Abs(q.x - 128);
            Vector2 B(float t, Vector2 a, Vector2 b, Vector2 c, Vector2 d) { float u = 1 - t; return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d; }
            for (int i = 0; i <= 40; i++) { m = Mathf.Min(m, (q - B(i / 40f, new(0, 250), new(0, 170), new(100, 180), new(88, 100))).magnitude); m = Mathf.Min(m, (q - B(i / 40f, new(88, 100), new(80, 50), new(26, 70), new(44, 112))).magnitude); }
            v = Mathf.Max(v, Fill(m - 2.4f)); return Mathf.Max(Mathf.Max(v, Oval(q, new(82, 190), 18, 7, .6f) * .75f), Mathf.Max(Oval(q, new(106, 138), 17, 7, 1.2f), Oval(q, new(62, 66), 15, 6, -.4f)) * .75f);
        }
        public static float Waves(Vector2 p)
        {
            for (int r = 5; r >= 0; r--) { float cy = r * 48 + 40, off = r % 2 * 32; if (p.y > cy) continue; float cx = Mathf.Round((p.x - off) / 64) * 64 + off, d = (p - new Vector2(cx, cy)).magnitude; if (d < 33) return Mathf.Max(Line(d - 30, 3.4f), .55f * Mathf.Max(Line(d - 19, 2.4f), Line(d - 9, 2.4f))); }
            return 0;
        }
        public static float Bouquet(Vector2 p) => Mathf.Max(Mathf.Max(Frame(p), Flower(p, 128, 128, 46)), Mathf.Max(Mathf.Max(Flower(p, 42, 42, 17), Flower(p, 214, 42, 17)), Mathf.Max(Flower(p, 42, 214, 17), Flower(p, 214, 214, 17))));
        public static float Slab(Vector2 p) => Mathf.Max(Line((p - new Vector2(128, 128)).magnitude - 84, 5), Flower(p, 128, 128, 66));
    }
}
