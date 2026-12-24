using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    public enum Trick { Jelly, Mill, Mist, Ladle, Ice, Skimmer, Music, Lamps }

    /// Une marche ou une étagère qui peut apparaître, disparaître ou bouger. x : repère de la table.
    public class Ledge
    {
        public float a, b, y; public bool on, always; public int side; public float grow, wait; public Transform node; public Vector3 home;
        public bool Solid => on && (always || grow > .22f);
    }

    /// Défi bonus d'une table : une mécanique à part, jamais obligatoire, qui mène à une cloche dorée.
    public class Gadget
    {
        public readonly Trick kind; public readonly int table, theme; public readonly List<Ledge> ledges = new(); public Vector3 at, prize; public bool won; public int notch, count = 1; public float clock;
        Transform root, moving, bell; readonly List<Transform> glow = new(); float turn, time, squash, squashV; Light lampA, lampB; Ledge mover; public float Carry { get; private set; }
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        float Ox => table * Stage.Pitch;

        /// La cloche dorée, récompense de chaque défi.
        public static Transform Bell(Transform root, Vector3 at) { var one = Vector3.one; var bell = Models.Node("Cloche dorée", root, at); Models.Part(bell, Shapes.Lathe(40, 0, 0, .3f, 0, .31f, .025f, .27f, .03f, .255f, .12f, .19f, .23f, .08f, .285f, 0, .29f), Art.Gold, default, one); Models.Part(bell, Shapes.Ball, Art.Gold, V(0, .33f, 0), one * .05f); return bell; }
        /// Nombre de cloches dorées d'une recette.
        public static int Bells(int level) { int n = 0; for (int k = 0; k < Levels.All[level].tables.Length; k++) foreach (var _ in For(level, k)) n++; return n; }

        // ---------- où sont les défis ----------
        public static IEnumerable<Gadget> For(int level, int k)
        {
            Gadget G(Trick t, float x, float z, int notch = 0, int count = 1) => new(t, level, k, V(x + k * Stage.Pitch, 0, z)) { notch = notch, count = count };
            switch (level * 10 + k)
            {
                case 0: { var g = G(Trick.Jelly, 2.2f, -1.12f); g.Board(4.1f, 5.7f, 1.3f); g.Prize(5.1f, 1.3f); yield return g; break; }
                case 1: { var g = G(Trick.Mill, -4.9f, -3.5f, 0, 5); g.Stairs(-6.4f, .3f, 4, .28f, 1); g.Board(-4.3f, -3f, 1.45f); g.Prize(-3.5f, 1.45f); yield return g; break; }
                case 10: { var g = G(Trick.Mist, 3.8f, -.4f); g.Stairs(1.9f, .3f, 3, .3f, 0); g.Board(3.45f, 4.25f, 1); g.Add(4.25f, 5.65f, 1, 1); g.Board(5.65f, 6.75f, 1); g.Prize(6.3f, 1); yield return g; break; }
                case 11: { var g = G(Trick.Ladle, 4.6f, -.5f); g.Stairs(1.35f, .3f, 3, .3f, 0); g.Board(2.9f, 3.55f, 1); g.mover = g.Add(4.2f, 5, 1, 0); g.Board(5.75f, 6.8f, 1); g.Prize(6.35f, 1); yield return g; break; }
                case 21: { var g = G(Trick.Ice, 6f, -2.3f, 0, 4); g.Stairs(2.6f, .3f, 2, .3f, 0); g.mover = g.Add(3.65f, 4.75f, 1.9f, 0); g.Board(4.8f, 6.1f, 1.2f); g.Prize(5.6f, 1.2f); yield return g; break; }
                case 22: { var g = G(Trick.Skimmer, 4.9f, -6.1f); g.Prize(4.9f, 0, -6.1f); yield return g; break; }
                case 30: { var g = G(Trick.Music, 2.75f, -6.5f); g.Stairs(1.4f, .3f, 5, .27f, 1); g.Board(3.95f, 5.2f, 1.65f); g.Prize(4.7f, 1.65f); yield return g; break; }
                case 31: { var g = G(Trick.Lamps, 4.7f, -3.8f, 0, 2); g.Stairs(2.7f, .3f, 3, .3f, 1); g.Board(4.25f, 5, 1); g.Stairs(5.05f, 1.28f, 2, .27f, 2); g.Board(6.05f, 6.9f, 1.82f); g.Prize(6.5f, 1.82f); yield return g; break; }
            }
        }
        Gadget(Trick t, int level, int k, Vector3 p) { kind = t; theme = level; table = k; at = p; }
        /// side 0 : toujours là ; 1 ou 2 : selon l'état du mécanisme.
        Ledge Add(float a, float b, float y, int side) { var l = new Ledge { a = a, b = b, y = y, side = side, on = side == 0, always = side == 0 && kind != Trick.Ice, grow = side == 0 ? 9 : 0 }; ledges.Add(l); return l; }
        void Board(float a, float b, float y) => shelves.Add(Add(a, b, y, 0));
        readonly List<Ledge> shelves = new();
        void Stairs(float x, float y, int n, float up, int side) { for (int i = 0; i < n; i++) { var l = Add(x + i * .52f, x + (i + 1) * .52f, y + i * up, side); l.wait = kind == Trick.Mill ? 0 : i * .11f; if (kind == Trick.Mill) l.side = i + 1; } }
        void Prize(float x, float y, float z = Stage.Lane) => prize = V(x + Ox, y, z);

        // ---------- état ----------
        bool Lit(int side) => side == 0 || kind switch { Trick.Mill => notch >= side, Trick.Mist or Trick.Music => clock > 0, Trick.Lamps => notch == side - 1, _ => true };
        float Goal => kind == Trick.Mill ? notch : kind == Trick.Lamps ? notch : 0;
        public bool Busy => Mathf.Abs(turn - Goal) > .02f;
        static readonly float[] Heights = { 1.9f, 1.42f, .93f, .42f };
        /// Ce que fera un souffle (ou un jet) ici ; vide : rien.
        public string Tip(Vector3 feet) => kind switch
        {
            Trick.Mill when Near(feet) => "Souffler pour moudre le café : une marche de plus à chaque tour", Trick.Music when Near(feet) => "Souffler pour remonter la boîte à musique, puis faire vite", Trick.Lamps when Near(feet) => "Souffler pour changer de lampe",
            Trick.Mist when Near(feet) => "Souffler un nuage pour traverser", _ => ""
        };
        public bool Near(Vector3 feet) => kind switch
        {
            Trick.Mill or Trick.Music => feet.y < .05f && Stage.Flat(at, feet) < 1.9f, Trick.Lamps => feet.y < .05f ? Stage.Flat(at, feet) < 1.9f : On(feet, 4.0f, 5.1f, 1), Trick.Mist => On(feet, 3.4f, 4.3f, 1) || On(feet, 5.6f, 6.8f, 1), _ => false
        };
        bool On(Vector3 f, float a, float b, float y) => f.x - Ox > a && f.x - Ox < b && Mathf.Abs(f.y - y) < .15f;
        public bool Press() { squashV += 3; if (kind == Trick.Mist) { clock = 6.5f; return true; } if (kind == Trick.Mill) { if (notch >= count - 1) return false; notch++; return true; } if (kind == Trick.Music) { clock = 10; return true; } if (kind == Trick.Lamps) { notch = 1 - notch; return true; } return false; }
        /// Le jet brûlant fait fondre la glace d'un cran ; fondue, elle regèle.
        public bool Melt(Vector3 feet, Vector3 way) { if (kind != Trick.Ice || feet.y > .4f) return false; var d = at - feet; d.y = 0; if (d.magnitude > 3.3f || Vector3.Angle(way, d) > 32) return false; notch = (notch + 1) % count; squashV -= 2; return true; }
        /// La gelée renvoie Anis vers l'étagère.
        public bool Bounces(Vector3 feet, out Vector3 to) { to = prize + V(-.55f, 0, 0); if (kind != Trick.Jelly || feet.y > .05f || Stage.Flat(at, feet) > .52f) return false; squashV -= 7; return true; }
        /// À l'ombre de l'écumoire, les insectes ne voient plus Anis ; dans un rond de lumière, si.
        public bool Hides(Vector3 feet) { if (kind != Trick.Skimmer || feet.y > .3f || Stage.Flat(at, feet) > 1.4f) return false; foreach (var h in Holes) if (Stage.Flat(at + h, feet) < .19f) return false; return true; }
        static IEnumerable<Vector3> Holes { get { for (int i = 0; i < 6; i++) yield return Quaternion.Euler(0, i * 60, 0) * V(0, 0, .62f); for (int i = 0; i < 10; i++) yield return Quaternion.Euler(0, i * 36 + 18, 0) * V(0, 0, 1.08f); } }

        /// Avance le défi ; vrai si les marches ont changé.
        public bool Tick(float dt, System.Action<Vector3, int> appears)
        {
            time += dt; bool change = false; if (clock > 0) clock -= dt; turn = Mathf.MoveTowards(turn, Goal, dt * (kind == Trick.Lamps ? 5 : 2.4f)); Carry = 0;
            squashV += (-squash * 260 - squashV * 9) * dt; squash += squashV * dt; int n = 0;
            foreach (var l in ledges)
            {
                bool was = l.Solid; if (l.side > 0)
                {
                    bool lit = Lit(l.side) && (kind is not (Trick.Mist or Trick.Music) || clock > 0); l.on = lit; float before = l.grow; l.grow = lit ? Mathf.Min(l.wait + .5f, l.grow + dt) : Mathf.Max(0, Mathf.Min(l.grow, .4f) - dt * 1.5f); float u = Mathf.Clamp01((l.grow - (lit ? l.wait : 0)) / .36f), e = u - 1; e = 1 + 2.4f * e * e * e + 1.4f * e * e;
                    if (l.node) { l.node.gameObject.SetActive(u > 0); float puff = Mathf.Sin(u * Mathf.PI) * .5f; l.node.localPosition = V(l.home.x, l.home.y, kind == Trick.Mist ? 0 : Mathf.LerpUnclamped(.84f, 0, e)); l.node.localScale = kind == Trick.Mist ? Vector3.one * Mathf.Max(.001f, u * (clock < 1.5f ? .82f + .18f * Mathf.Sin(time * 18) : 1)) : V(1 - puff * .3f, 1 + puff, 1 + puff * .3f); }
                    if (lit && before <= l.wait && l.grow > l.wait) appears?.Invoke(V((l.a + l.b) / 2 + Ox, l.y, -.4f), n);
                }
                n++; change |= was != l.Solid;
            }
            if (kind == Trick.Ladle && mover != null) { float x = 4.65f + .7f * Mathf.Sin(time * .95f), old = (mover.a + mover.b) / 2; mover.a = x - .42f; mover.b = x + .42f; Carry = x - old; change = true; if (moving) { float a = Mathf.Asin(Mathf.Clamp((x - 4.65f) / 3.1f, -1, 1)); moving.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg); } }
            if (kind == Trick.Ice && mover != null) { float y = Mathf.MoveTowards(mover.y, Heights[notch], dt * (notch == 0 ? 2.6f : .95f)); if (y != mover.y) { mover.y = y; change = true; } if (mover.node) mover.node.localPosition = V(mover.home.x, y, 0); if (moving) moving.localScale = V(1 + (1.9f - y) * .16f, Mathf.Max(.12f, y / 1.9f), 1 + (1.9f - y) * .16f); }
            Dress(dt); return change;
        }
        void Dress(float dt)
        {
            if (!root) return; if (bell) { bell.gameObject.SetActive(!won); bell.localPosition = prize + Vector3.up * (.12f + Mathf.Sin(time * 2) * .035f); bell.localRotation = Quaternion.Euler(0, time * 50, 6); }
            if (kind == Trick.Jelly && moving) { float s = Mathf.Clamp(squash, -.35f, .35f) + Mathf.Sin(time * 3) * .012f; moving.localScale = V(1 - s * .6f, 1 + s, 1 - s * .6f); }
            if (kind == Trick.Mill && moving) moving.localRotation = Quaternion.Euler(0, 18 + turn * 360, 0);
            if (kind == Trick.Music && moving) moving.localRotation = Quaternion.Euler(0, clock > 0 ? time * 130 : 0, 0);
            if (kind == Trick.Lamps && moving) moving.localRotation = Quaternion.Euler(0, 0, 28 - turn * 56);
            if (lampA) lampA.intensity = kind switch {  Trick.Lamps => 46 * Mathf.Clamp01(1 - turn), _ => 0 }; if (lampB) lampB.intensity = 60 * Mathf.Clamp01(turn);
        }

        // ---------- modèles ----------
        public void Build(Transform parent)
        {
            root = Models.Node("Défi", parent); var one = Vector3.one; var g = Models.Node("Mécanisme", root, at);
            foreach (var l in ledges)
            {
                if (shelves.Contains(l)) { Kitchen.Tag(Kitchen.Shelf(root, l.a + Ox, l.b + Ox, l.y), Kitchen.WallLayer); continue; }
                l.home = V((l.a + l.b) / 2 + Ox, l.y, 0); l.node = Models.Node("Marche", root, l.home); float w = l.b - l.a;
                if (kind == Trick.Mist) for (int i = 0; i < 16; i++) { float q = (i + .5f) / 16; Models.Part(l.node, Shapes.Ball, Food.Mat("FFFDF8", 0), V((q - .5f) * w, -.16f - i % 3 * .05f, -.22f - i % 4 * .12f), V(.2f + i % 3 * .04f, .15f, .2f)); }
                else if (kind == Trick.Ladle && l == mover) { }
                else if (kind == Trick.Ice && l == mover) { Kitchen.Block(l.node, Food.Mat("BFE8FA", .96f), V(0, -.2f, -.36f), V(w - .04f, .4f, .74f), .07f); for (int i = 0; i < 4; i++) Models.Part(l.node, Shapes.Lathe(12, 0, -.5f, .02f, -.42f, .055f, 0, 0, 0), Food.Mat("D6F2FC", .96f), V((i - 1.5f) * .25f, -.38f, -.66f + i % 2 * .2f), V(1, .5f + i % 2 * .4f, 1)); }
                else Food.Step(l.node, theme, kind != Trick.Lamps, w - .03f, ledges.IndexOf(l) + 3);
                if (l.side > 0) l.node.gameObject.SetActive(false); Kitchen.Tag(l.node, Kitchen.WallLayer);
            }
            switch (kind)
            {
                case Trick.Jelly:
                    Models.Part(g, Shapes.Lathe(48, 0, 0, .5f, 0, .72f, .05f, .7f, .06f, 0, .045f), Art.Porcelain, default, one); moving = Models.Node("Gelée", g, V(0, .05f, 0)); var jelly = Food.Mat("D3122A", .97f); Models.Part(moving, Shapes.Lathe(12, 0, 0, .56f, 0, .58f, .06f, .5f, .28f, .47f, .3f, .4f, .33f, .34f, .52f, .3f, .55f, .1f, .5f, 0, .49f), jelly, default, one); for (int i = 0; i < 12; i++) Models.Part(moving, Shapes.Ball, jelly, Quaternion.Euler(0, i * 30, 0) * V(0, .15f, .5f), V(.1f, .15f, .09f)); break;
                case Trick.Mill:
                    Kitchen.Block(g, Art.Wood, V(0, .05f, 0), V(.92f, .1f, .92f), .03f, 3); Kitchen.Block(g, Art.Wood, V(0, .38f, 0), V(.74f, .58f, .74f), .04f, 6); Kitchen.Block(g, Art.Porcelain, V(0, .3f, -.38f), V(.5f, .28f, .04f), .015f); Models.Part(g, Shapes.Ball, Art.Brass, V(0, .3f, -.42f), one * .045f); Models.Part(g, Shapes.Lathe(44, 0, .66f, .2f, .66f, .36f, .9f, .37f, .93f, .33f, .92f, .17f, .7f, 0, .7f), Art.Brass, default, one); for (int i = 0; i < 14; i++) Models.Part(g, Shapes.Ball, Food.Mat("3B2014", .5f), Quaternion.Euler(0, i * 67, 0) * V(.05f + i % 5 * .055f, .84f + i % 3 * .02f, 0), V(.05f, .035f, .035f), Quaternion.Euler(0, i * 40, 0));
                    moving = Models.Node("Manivelle", g, V(0, .9f, 0)); Models.Part(moving, Shapes.Cylinder(.025f, .025f, .2f, 12), Art.Brass, default, one); Models.Part(moving, Shapes.Tube(.025f, .025f, V(0, .19f, 0), V(.25f, .2f, 0), V(.5f, .17f, 0)), Art.Brass, default, one); Models.Part(moving, Shapes.Ball, Art.Enamel, V(.5f, .26f, 0), V(.07f, .1f, .07f)); break;
                case Trick.Mist: break;
                case Trick.Ladle:
                    foreach (float x in new[] { 3.25f, 6.05f }) { Models.Part(root, Shapes.Cylinder(.04f, .04f, .5f), Art.Brass, V(x + Ox, 2.52f, -.02f), one, Quaternion.Euler(-90, 0, 0)); }
                    moving = Models.Node("Louche", root, V(4.65f + Ox, 4.1f, -.36f)); var steel = Food.Mat("C6CBD2", .9f, 1); Models.Part(moving, Shapes.Cylinder(.035f, .03f, 2.85f, 16), steel, V(0, -2.85f, .3f), one); Models.Part(moving, Shapes.Lathe(48, 0, -.32f, .2f, -.29f, .36f, -.16f, .43f, 0, .4f, 0, .33f, -.02f, 0, -.02f), steel, V(0, -3.1f, 0), one); Models.Part(moving, Shapes.Ring(.42f, .025f, 360, 40), Art.Brass, V(0, -3.1f, 0), one); Models.Part(moving, Shapes.Cylinder(.39f, .39f, .015f, 40), Food.Mat("B8391C", .8f), V(0, -3.115f, 0), one); break;
                case Trick.Ice:
                    Models.Part(g, Shapes.Lathe(48, 0, 0, .7f, 0, .85f, .07f, .82f, .08f, 0, .05f), Art.Porcelain, default, one); moving = Models.Node("Glaçons", g, V(0, .06f, 0)); for (int i = 0; i < 4; i++) Kitchen.Block(moving, Food.Mat(i % 2 == 0 ? "BFE8FA" : "D6F2FC", .96f), V(i % 2 * .05f, .19f + i * .36f, 0), V(.62f - i * .05f, .35f, .62f - i * .05f), .06f).localRotation = Quaternion.Euler(0, i * 17, 0); break;
                case Trick.Skimmer:
                    Models.Part(g, Shapes.Cylinder(1.42f, 1.42f, .004f, 64), Food.Mat("3A1822", .05f), V(0, .011f, 0), one); foreach (var h in Holes) Models.Part(g, Shapes.Cylinder(.17f, .17f, .003f, 24), Food.Mat("FFD9A0", .1f), h + V(0, .0155f, 0), one);
                    Models.Part(g, Shapes.Cylinder(.05f, .05f, 2.3f, 16), Art.Brass, V(1.75f, 0, .5f), one); Models.Part(g, Shapes.Lathe(32, 0, 0, .3f, 0, .3f, .05f, 0, .07f), Art.Brass, V(1.75f, 0, .5f), one); var top = Models.Node("Écumoire", g, V(0, 2.2f, 0)); top.localRotation = Quaternion.Euler(-10, 0, 0); Models.Part(top, Shapes.Lathe(56, 0, -.09f, .5f, -.06f, .8f, .03f, .78f, .04f, .5f, -.04f, 0, -.07f), Food.Mat("C6CBD2", .9f, 1), default, one); foreach (var h in Holes) Models.Part(top, Shapes.Cylinder(.075f, .075f, .012f, 16), Art.Ink, h * .56f + V(0, h.magnitude > .8f ? -.012f : -.055f, 0), one); Models.Part(top, Shapes.Cylinder(.04f, .03f, 1.15f, 12), Food.Mat("C6CBD2", .9f, 1), V(.72f, .02f, .1f), one, Quaternion.Euler(0, 0, -83)); break;
                case Trick.Music:
                    Kitchen.Block(g, Food.Mat("6E1620", .7f), V(0, .17f, 0), V(1.05f, .34f, .8f), .05f, 2); Kitchen.Block(g, Art.Gold, V(0, .33f, 0), V(1.09f, .035f, .84f), .012f); foreach (float x in new[] { -.38f, .38f }) Models.Part(g, Shapes.Ball, Art.Gold, V(x, .17f, -.41f), one * .04f); Models.Part(g, Shapes.Tube(.022f, .022f, V(.52f, .18f, 0), V(.66f, .18f, 0), V(.66f, .3f, 0)), Art.Brass, default, one); Models.Part(g, Shapes.Ball, Art.Porcelain, V(.66f, .34f, 0), one * .05f);
                    moving = Models.Node("Carrousel", g, V(0, .35f, 0)); Models.Part(moving, Shapes.Cylinder(.33f, .33f, .03f, 40), Art.Porcelain, default, one); Models.Part(moving, Shapes.Cylinder(.018f, .018f, .5f, 12), Art.Gold, default, one); Models.Part(moving, Shapes.Lathe(12, .38f, .48f, .39f, .5f, .2f, .6f, 0, .7f), Food.Mat("C8322A", .6f, 0, true), default, one); Models.Part(moving, Shapes.Ball, Art.Gold, V(0, .71f, 0), one * .035f); for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90, 0) * V(.24f, 0, 0); Models.Part(moving, Shapes.Cylinder(.008f, .008f, .48f, 8), Art.Brass, q, one); Models.Part(moving, Shapes.Lathe(20, 0, 0, .06f, 0, .035f, .07f, .045f, .11f, .02f, .15f, .03f, .19f, 0, .22f), i % 2 == 0 ? Art.Enamel : Art.Gold, q + V(0, .12f, 0), one); } break;
                case Trick.Lamps:
                    Kitchen.Block(g, Art.Wood, V(0, .09f, 0), V(1.1f, .18f, .7f), .04f, 9); Models.Part(g, Shapes.Ball, Food.Mat("FF9A2E", .8f), V(-.38f, .2f, -.12f), one * .09f); Models.Part(g, Shapes.Ball, Food.Mat("3E86F0", .8f), V(.38f, .2f, -.12f), one * .09f); moving = Models.Node("Levier", g, V(0, .16f, 0)); Models.Part(moving, Shapes.Cylinder(.045f, .035f, .6f), Art.Brass, default, one); Models.Part(moving, Shapes.Ball, Art.Enamel, V(0, .64f, 0), one * .13f);
                    foreach (int s in new[] { -1, 1 }) { var l = Models.Node("Petite lampe", g, V(s * 1.25f, 0, -.3f)); Models.Part(l, Shapes.Lathe(36, 0, 0, .26f, 0, .27f, .04f, .06f, .09f, .045f, .42f, 0, .42f), Art.Brass, default, one); Models.Part(l, Shapes.Lathe(40, 0, -.2f, .16f, -.16f, .3f, .04f, .27f, .05f, .12f, -.1f, 0, -.1f), s < 0 ? Art.Copper : Food.Mat("2456B0", .9f), V(0, .62f, 0), one, Quaternion.Euler(75, 0, 0)); }
                    var stick = Models.Node("Ce qui fait l'ombre", g, V(.1f, 0, 1.55f)); Food.Stick(stick, theme, V(-.7f, .5f, 0), V(.7f, 1.0f, 0)); foreach (float x in new[] { -.42f, .42f }) Models.Part(stick, Shapes.Cylinder(.02f, .02f, .73f + x * .36f, 10), Art.Brass, V(x, 0, 0), one); lampA = Kitchen.Beam(root, at + V(-1.25f, .7f, 0), V(3.5f + Ox, .8f, 0), "FF9430", 58); lampB = Kitchen.Beam(root, at + V(1.25f, .7f, 0), V(5.8f + Ox, 1.5f, 0), "4C8CFF", 58); break;
            }
            Kitchen.Tag(g, Kitchen.NearLayer); if (moving && moving.parent == root) Kitchen.Tag(moving, Kitchen.WallLayer);
            bell = Bell(root, prize); Kitchen.Tag(bell, prize.z < -1 ? Kitchen.NearLayer : Kitchen.WallLayer);
            for (int i = 0; i < 60; i++) Tick(1 / 60f, null);
        }
    }
}
