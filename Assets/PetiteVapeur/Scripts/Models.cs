using UnityEngine;

namespace PetiteVapeur
{
    /// Personnages et objets, modélisés par le code avec des proportions et des matières réalistes.
    public static class Models
    {
        public static Transform Node(string name, Transform parent, Vector3 pos = default) { var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos; return g; }
        public static Transform Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Quaternion? rot = null)
        {
            var g = Node(mesh.name == "" ? "Forme" : mesh.name, parent, pos); g.localScale = scale; g.localRotation = rot ?? Quaternion.identity; g.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterials = mat.renderQueue == 2200 ? new[] { mat, Art.Ghost } : new[] { mat }; return g;
        }
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Transform Ball(Transform p, Material m, float x, float y, float z, float sx, float sy, float sz) => Part(p, Shapes.Ball, m, V(x, y, z), V(sx, sy, sz));

        public class Teapot { public Transform root, body, lid, spout, handle; public Transform[] legs = new Transform[4], knees = new Transform[4]; }
        /// Anis : bouilloire-théière en tôle émaillée, garnitures et pieds de laiton.
        public static Teapot Anis(Transform parent)
        {
            var t = new Teapot { root = Node("Anis", parent) }; var b = t.body = Node("Corps", t.root); var one = Vector3.one;
            Part(b, Shapes.Lathe(56, 0, 0, .17f, 0, .19f, .012f, .245f, .045f, .297f, .105f, .32f, .175f, .315f, .25f, .283f, .325f, .232f, .385f, .195f, .41f, .185f, .435f), Art.HEnamel, V(0, .16f, 0), one);
            Part(b, Shapes.Ring(.187f, .013f, 360, 56), Art.HBrass, V(0, .597f, 0), one); Part(b, Shapes.Ring(.192f, .014f, 360, 56), Art.HBrass, V(0, .168f, 0), one);
            t.lid = Node("Couvercle", b, V(0, .6f, 0));
            Part(t.lid, Shapes.Lathe(48, .178f, 0, .182f, .008f, .17f, .02f, .13f, .046f, .075f, .064f, .03f, .07f, 0, .071f), Art.HEnamel, default, one);
            Part(t.lid, Shapes.Lathe(28, .032f, .062f, .02f, .078f, .018f, .092f, .034f, .108f, .042f, .127f, .034f, .146f, .014f, .156f, 0, .157f), Art.HBrass, default, one);
            var pivot = V(0, .29f, .24f); t.spout = Node("Bec", b, pivot); var s = Node("Tôle", t.spout, -pivot); pivot = V(0, .4f, -.25f); t.handle = Node("Anse", b, pivot); var h = Node("Laiton", t.handle, -pivot);
            Part(s, Shapes.Tube(.082f, .036f, V(0, .29f, .24f), V(0, .285f, .36f), V(0, .37f, .445f), V(0, .5f, .49f), V(0, .565f, .555f)), Art.HEnamel, default, one);
            Part(s, Shapes.Ring(.036f, .009f), Art.HBrass, V(0, .565f, .555f), one, Quaternion.Euler(44, 0, 0)); Part(b, Shapes.Ring(.079f, .012f), Art.HBrass, V(0, .29f, .283f), one, Quaternion.Euler(88, 0, 0)); Part(s, Shapes.Cylinder(.033f, .033f, .004f), Art.HDark, V(0, .558f, .549f), one, Quaternion.Euler(44, 0, 0));
            Part(h, Shapes.Tube(.02f, .017f, V(0, .515f, -.235f), V(0, .575f, -.36f), V(0, .53f, -.475f), V(0, .39f, -.475f), V(0, .29f, -.385f), V(0, .275f, -.31f)), Art.HBrass, default, one);
            Ball(b, Art.HBrass, 0, .515f, -.24f, .04f, .04f, .025f); Ball(b, Art.HBrass, 0, .277f, -.315f, .036f, .036f, .022f);
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? 1 : -1, sz = i < 2 ? 1 : -1; var l = t.legs[i] = Node("Pied", t.root, V(sx * .135f, .2f, sz * .125f)); l.localRotation = Quaternion.LookRotation(V(sx, 0, sz)); var k = Node("Galbe", l);
                var bend = V(0, -.085f, .051f); Part(k, Shapes.Tube(.034f, .022f, V(0, .03f, -.03f), V(0, -.03f, .045f), bend), Art.HBrass, default, one); Ball(k, Art.HBrass, 0, bend.y, bend.z, .0235f, .0235f, .0235f); // cuisse, puis genou
                var j = t.knees[i] = Node("Genou", k, bend); Part(j, Shapes.Tube(.022f, .013f, default, V(0, -.08f, -.016f), V(0, -.098f, .009f)), Art.HBrass, default, one); Ball(j, Art.HBrass, 0, -.095f, .007f, .024f, .02f, .03f);
                t.legs[i] = k; k.SetParent(t.root, true);
            }
            return t;
        }

        /// Fourmi charpentière, pattes articulées (animées par Game).
        public static Transform Ant(Transform parent, out Transform[] legs)
        {
            var a = Node("Fourmi", parent); var m = Art.Chitin; var one = Vector3.one; legs = new Transform[6];
            Part(a, Shapes.Lathe(28, 0, -.26f, .045f, -.245f, .1f, -.19f, .13f, -.1f, .125f, -.01f, .085f, .07f, .035f, .11f, 0, .12f), m, V(0, .235f, -.25f), V(1, 1, .88f), Quaternion.Euler(82, 0, 0));
            Ball(a, m, 0, .225f, -.115f, .028f, .05f, .024f); Ball(a, m, 0, .215f, -.035f, .058f, .055f, .085f); Ball(a, m, 0, .245f, .06f, .07f, .068f, .085f); Ball(a, m, 0, .235f, .14f, .034f, .034f, .04f);
            Ball(a, m, 0, .245f, .235f, .098f, .078f, .1f);
            foreach (int s in new[] { 1, -1 })
            {
                Ball(a, Art.Ink, s * .082f, .27f, .245f, .02f, .026f, .026f); Part(a, Shapes.Tube(.016f, .005f, V(0, .215f, .31f), V(0, .205f, .37f), V(0, .2f, .4f)), m, V(s * .035f, 0, 0), one, Quaternion.Euler(0, -s * 7, 0));
                Part(a, Shapes.Tube(.0085f, .0075f, V(0, .29f, .3f), V(0, .37f, .39f), V(0, .345f, .5f), V(0, .3f, .56f)), m, V(s * .03f, 0, 0), one, Quaternion.Euler(0, s * 26, 0));
            }
            for (int i = 0; i < 6; i++)
            {
                int s = i < 3 ? 1 : -1, k = i % 3; var l = legs[i] = Node("Patte", a, V(s * .04f, .21f, .09f - k * .085f)); l.localRotation = Quaternion.Euler(0, s * (90 + (k - 1) * 34), 0);
                Part(l, Shapes.Tube(.017f, .012f, V(0, 0, 0), V(0, .09f, .11f), V(0, .1f, .16f)), m, default, one); Part(l, Shapes.Tube(.011f, .006f, V(0, .1f, .16f), V(0, -.06f, .235f), V(0, -.2f, .29f), V(0, -.207f, .34f)), m, default, one);
            }
            return a;
        }

        /// Six pattes articulées, trois de chaque côté.
        static Transform[] Legs(Transform a, Material m, float wide, float y, float z, float gap, float size)
        {
            var legs = new Transform[6]; for (int i = 0; i < 6; i++)
            {
                int s = i < 3 ? 1 : -1, k = i % 3; var l = legs[i] = Node("Patte", a, V(s * wide, y, z - k * gap)); l.localRotation = Quaternion.Euler(0, s * (90 + (k - 1) * 34), 0); l.localScale = Vector3.one * size;
                Part(l, Shapes.Tube(.022f, .016f, V(0, 0, 0), V(0, .09f, .11f), V(0, .1f, .16f)), m, default, Vector3.one); Part(l, Shapes.Tube(.015f, .007f, V(0, .1f, .16f), V(0, -.06f, .235f), V(0, -.2f, .29f), V(0, -.207f, .34f)), m, default, Vector3.one);
            }
            return legs;
        }
        /// Scarabée rhinocéros : élytres vernis, grande corne.
        public static Transform Beetle(Transform parent, out Transform[] legs)
        {
            var a = Node("Scarabée", parent); var one = Vector3.one; Ball(a, Art.Chitin, 0, .25f, -.12f, .235f, .13f, .34f);
            foreach (int s in new[] { 1, -1 }) { Part(a, Shapes.Ball, Art.Shell, V(s * .105f, .29f, -.15f), V(.145f, .175f, .335f), Quaternion.Euler(0, s * 4, s * -9)); Ball(a, Art.Ink, s * .095f, .27f, .37f, .024f, .028f, .026f); }
            Ball(a, Art.Shell, 0, .29f, .16f, .215f, .16f, .155f); Ball(a, Art.Chitin, 0, .25f, .32f, .12f, .09f, .11f); Part(a, Shapes.Ring(.2f, .008f, 360, 40), Art.Brass, V(0, .29f, .1f), V(1, 1, .78f), Quaternion.Euler(90, 0, 0));
            Part(a, Shapes.Tube(.042f, .012f, V(0, .27f, .38f), V(0, .33f, .52f), V(0, .47f, .6f), V(0, .62f, .58f)), Art.Chitin, default, one); Part(a, Shapes.Tube(.034f, .012f, V(0, .4f, .16f), V(0, .5f, .26f), V(0, .53f, .37f)), Art.Shell, default, one);
            legs = Legs(a, Art.Chitin, .12f, .24f, .16f, .15f, 1.12f); return a;
        }
        /// Souris voleuse : elle file vers Anis pour lui chiper des éclats d'or.
        public static Transform Mouse(Transform parent, out Transform[] legs)
        {
            var a = Node("Souris", parent); var one = Vector3.one; var fur = Food.Mat("8C8894", .18f); var pink = Food.Mat("F0A0A8", .4f); Ball(a, fur, 0, .24f, -.12f, .23f, .22f, .31f); Ball(a, Food.Mat("C9C4CC", .15f), 0, .18f, -.08f, .19f, .16f, .26f); Ball(a, fur, 0, .29f, .2f, .155f, .15f, .18f); Part(a, Shapes.Lathe(24, 0, 0, .1f, .02f, .075f, .09f, .02f, .16f, 0, .165f), fur, V(0, .265f, .31f), one, Quaternion.Euler(90, 0, 0)); Ball(a, pink, 0, .27f, .475f, .032f, .026f, .026f);
            foreach (int s in new[] { 1, -1 })
            {
                Part(a, Shapes.Ball, fur, V(s * .13f, .45f, .12f), V(.125f, .125f, .03f), Quaternion.Euler(-8, s * 22, s * -12)); Part(a, Shapes.Ball, pink, V(s * .133f, .45f, .143f), V(.09f, .09f, .018f), Quaternion.Euler(-8, s * 22, s * -12)); Ball(a, Art.Ink, s * .085f, .335f, .325f, .026f, .032f, .024f); Ball(a, Art.Porcelain, s * .09f, .345f, .346f, .008f, .008f, .006f);
                for (int k = 0; k < 3; k++) Part(a, Shapes.Tube(.004f, .002f, V(0, 0, 0), V(0, .015f, .1f), V(0, -.005f, .19f)), Food.Mat("E8E4E8", .3f), V(s * .05f, .255f, .42f), one, Quaternion.Euler(k * 12 - 12, s * (62 + k * 9), 0));
            }
            // foulard rouge : c'est une voleuse
            Part(a, Shapes.Ring(.135f, .035f, 360, 32), Food.Mat("B3261E", .3f), V(0, .25f, .1f), one, Quaternion.Euler(74, 0, 0)); Part(a, Shapes.Tube(.02f, .007f, V(0, 0, 0), V(0, .03f, -.2f), V(0, .2f, -.36f), V(0, .28f, -.3f), V(0, .36f, -.42f)), pink, V(0, .16f, -.4f), one);
            legs = new Transform[4]; for (int i = 0; i < 4; i++) { int s = i % 2 == 0 ? 1 : -1; var l = legs[i] = Node("Patte", a, V(s * .13f, .13f, i < 2 ? .1f : -.24f)); Ball(l, fur, 0, -.03f, 0, .05f, .08f, .06f); Ball(l, pink, 0, -.112f, .035f, .042f, .02f, .065f); } return a;
        }
        /// Guêpe : taille fine, abdomen rayé, quatre ailes.
        public static Transform Wasp(Transform parent, out Transform[] legs, out Transform[] wings)
        {
            var a = Node("Guêpe", parent); var one = Vector3.one; Ball(a, Art.Chitin, 0, 0, .06f, .095f, .095f, .12f); Ball(a, Art.Sting, 0, .055f, .06f, .062f, .048f, .085f); Ball(a, Art.Sting, 0, .0f, .225f, .09f, .085f, .07f); Ball(a, Art.Chitin, 0, 0, -.07f, .022f, .022f, .05f);
            var tail = Node("Abdomen", a, V(0, -.01f, -.1f)); tail.localRotation = Quaternion.Euler(-22, 0, 0); Ball(tail, Art.Sting, 0, 0, -.17f, .105f, .1f, .19f);
            for (int i = 0; i < 4; i++) { float z = -.07f - i * .068f, u = (z + .17f) / .19f, r = Mathf.Sqrt(Mathf.Max(.05f, 1 - u * u)); Part(tail, Shapes.Ring(.1f * r, .017f, 360, 32), Art.Chitin, V(0, 0, z), V(1.03f, 1, .98f), Quaternion.Euler(90, 0, 0)); }
            Part(tail, Shapes.Tube(.016f, .002f, V(0, 0, -.35f), V(0, -.01f, -.41f), V(0, -.035f, -.46f)), Art.Chitin, default, one);
            foreach (int s in new[] { 1, -1 }) { Ball(a, Art.Ink, s * .068f, .018f, .245f, .034f, .046f, .036f); Part(a, Shapes.Tube(.009f, .007f, V(s * .025f, .06f, .27f), V(s * .06f, .13f, .33f), V(s * .09f, .11f, .42f)), Art.Chitin, default, one); }
            wings = new Transform[4]; for (int i = 0; i < 4; i++) { int s = i < 2 ? 1 : -1; var w = wings[i] = Node("Aile", a, V(s * .05f, .08f, .07f - i % 2 * .05f)); float l = i % 2 == 0 ? .19f : .13f; Ball(w, Art.Wing, s * l, 0, -.03f, l, .004f, i % 2 == 0 ? .06f : .045f); }
            legs = Legs(a, Art.Chitin, .04f, -.05f, .1f, .05f, .55f); foreach (var l in legs) l.localRotation *= Quaternion.Euler(38, 0, 0); return a;
        }

        public static Transform Vent(Transform parent, out Transform fan)
        {
            var v = Node("Grille à vapeur", parent); var one = Vector3.one;
            Part(v, Shapes.Lathe(48, .3f, .004f, .3f, .028f, .325f, .036f, .375f, .03f, .39f, .004f), Art.Brass, default, one); Part(v, Shapes.Cylinder(.31f, .31f, .006f), Art.Soil, default, one);
            for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0, i * 45 + 22.5f, 0); Ball(v, Art.Brass, (q * V(0, 0, .355f)).x, .033f, (q * V(0, 0, .355f)).z, .014f, .008f, .014f); }
            fan = Node("Hélice", v, V(0, .024f, 0)); for (int i = 0; i < 7; i++) { var q = Quaternion.Euler(0, i * 51.43f, 0); Part(fan, Shapes.Rounded, Art.Brass, q * V(0, 0, .165f), V(.07f, .008f, .25f), q * Quaternion.Euler(0, 0, 24)); }
            Ball(fan, Art.Brass, 0, .005f, 0, .055f, .022f, .055f); return v;
        }

        public static Transform Cup(Transform parent, out Transform tea)
        {
            var c = Node("Tasse", parent); var one = Vector3.one;
            Part(c, Shapes.Lathe(64, 0, .012f, .2f, .012f, .22f, 0, .25f, .004f, .4f, .05f, .5f, .085f, .505f, .092f, .495f, .095f, .39f, .066f, .24f, .03f, 0, .028f), Art.Porcelain, default, one); Part(c, Shapes.Ring(.5f, .0065f, 360, 64), Art.Gold, V(0, .091f, 0), one);
            Part(c, Shapes.Lathe(64, 0, .05f, .15f, .035f, .155f, .055f, .17f, .075f, .25f, .13f, .315f, .24f, .345f, .36f, .37f, .475f, .372f, .482f, .364f, .48f, .335f, .36f, .3f, .24f, .235f, .145f, .12f, .1f, 0, .095f), Art.Porcelain, default, one);
            Part(c, Shapes.Ring(.368f, .007f, 360, 64), Art.Gold, V(0, .48f, 0), one); Part(c, Shapes.Ring(.347f, .004f, 360, 64), Art.Ink, V(0, .37f, 0), one);
            Part(c, Shapes.Tube(.021f, .017f, V(0, .42f, .345f), V(0, .455f, .43f), V(0, .4f, .505f), V(0, .28f, .47f), V(0, .21f, .4f), V(0, .2f, .29f)), Art.Porcelain, default, one, Quaternion.Euler(0, 100, 0));
            tea = Part(c, Shapes.Cylinder(.338f, .338f, .006f, 48), Art.Tea, V(0, .2f, 0), V(.8f, 1, .8f)); return c;
        }

        public static Transform Bush(Transform parent, int k)
        {
            var b = Node("Buis", parent); b.localRotation = Quaternion.Euler(0, k * 77, 0); var one = Vector3.one;
            Part(b, Shapes.Lathe(40, 0, 0, .165f, 0, .17f, .01f, .215f, .2f, .22f, .205f, .245f, .21f, .25f, .225f, .25f, .262f, .243f, .27f, .222f, .27f, .217f, .235f), Art.Clay, default, one); Part(b, Shapes.Cylinder(.218f, .218f, .01f), Art.Soil, V(0, .232f, 0), one);
            Part(b, Shapes.Tube(.02f, .013f, V(0, .23f, 0), V(0, .32f, .015f), V(0, .43f, 0)), Art.Clay, default, one); Part(b, Shapes.Foliage(k), Art.Leaf, V(0, .5f, 0), one); return b;
        }

        public static Transform Sugar(Transform parent) { var s = Node("Sucre", parent); Part(s, Shapes.Rounded, Art.Sugar, default, Vector3.one * .31f); return s; }
    }
}
