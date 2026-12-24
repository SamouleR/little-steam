using UnityEngine;

namespace PetiteVapeur
{
    /// Un plateau tournant et les ustensiles posés dessus.
    /// Une pièce à 4 nombres est une boîte ronde (x, z, rayon, hauteur) ; à 6 nombres, une cuillère en bois (d'un point x, y, z à un autre).
    /// alt : second cran où l'ombre construit un autre chemin, vers un sucre (0 : aucun).
    /// Ce que fait un plateau : il tourne, son pain gonfle, ou son sucre fond.
    /// Toast : un grille-pain, dont l'ombre soulève Anis. Bowl : une pile de bols, dont l'ombre est une marche plus ou moins haute.
    public enum Make { Turn, Bread, Sugar, Toast, Bowl, Scale, Tap, Syrup, Spin, Wax, Mirror, Still }
    /// Scale : balance, un pain leste un plateau et l'autre monte. Tap : la même, lestée par l'eau d'un robinet. Syrup : la couleur de la lumière choisit le chemin.
    /// Spin : présentoir qui tourne seul, à coller au caramel. Wax : la cire garde l'ombre du plateau d'avant. Mirror : l'argent poli retourne l'ombre. Still : objet fixe.
    public class Stand
    {
        public float x, z; public int alt; public Make make; public Stand Or(int notch) { alt = notch; return this; }
        public Stand Bread(int notch = 0) { make = Make.Bread; alt = notch; return this; } public Stand Sugar(int notch = 0) { make = Make.Sugar; alt = notch; return this; }
        /// Tailles, cran par cran ; la bonne est au cran 0. Un pain trop gonflé éclate et redevient petit ; un sucre trop fondu est remplacé par un bloc neuf.
        static readonly float[] Rise = { 1, 1.2f, .45f, .62f, .8f }, Fuse = { 1, .72f, 1.6f, 1.4f, 1.2f }; public const int Sizes = 5;
        /// Plateforme qui bouge avec l'objet. low, high : hauteurs du pain sur le mur, baissé et sauté ; wait : secondes avant qu'il saute ; right : bon nombre de bols.
        public bool Slides => make is Make.Toast or Make.Bowl or Make.Scale or Make.Tap; public bool Swells => make is Make.Bread or Make.Sugar; public bool Weighs => make is Make.Scale or Make.Tap;
        /// Il avance tout seul jusqu'à ce qu'on l'arrête. Wheels : ses crans sont des angles.
        public bool Runs => make is Make.Tap or Make.Spin; public bool Wheels => make is Make.Turn or Make.Spin or Make.Syrup or Make.Mirror;
        /// Où l'on souffle, si ce n'est pas sur l'objet lui-même. sets : les pièces qui font l'ombre, cran par cran. twin : cran du plateau dont la cire garde l'ombre.
        public bool apart; public float px, pz; public Stand At(float x, float z) { apart = true; px = x; pz = z; return this; } public float[][][] sets; public int twin;
        public float[][] Shape(int n) => sets == null ? parts : n < sets.Length ? sets[n] : new float[0][]; public float[][][] Shapes => sets ?? new[] { parts };
        public int Facing(int n) => make is Make.Turn or Make.Spin ? n : make == Make.Wax && n == 0 ? twin : 0;
        public Stand Syrup(params float[][] blue) { make = Make.Syrup; sets = new[] { parts, blue }; return this; } public Stand Spin() { make = Make.Spin; return this; } public Stand Still() { make = Make.Still; return this; } public Stand Wax(int twin) { make = Make.Wax; this.twin = twin; alt = 2; return this; }
        public Stand Mirror() { make = Make.Mirror; var o = new float[parts.Length][]; for (int i = 0; i < o.Length; i++) { o[i] = (float[])parts[i].Clone(); o[i][0] *= -1; if (o[i].Length == 6) o[i][3] *= -1; } sets = new[] { o, parts }; return this; }
        /// Balance : right, le bon poids ; low, high : hauteurs des deux plateaux sur le mur quand il est juste. Plus c'est lourd à droite, plus la gauche monte.
        public Stand Weigh(int right, float low, float high, bool tap = false) { make = tap ? Make.Tap : Make.Scale; this.right = right; this.low = low; this.high = high; return this; }
        public const float Arm = .7f; public int Pads => Weighs ? 2 : 1; float Off(int j) => !Weighs ? 0 : j == 0 ? -Arm : Arm; public float Left(int j) => (x + Off(j) - Half) * Grown; public float Right(int j) => (x + Off(j) + Half) * Grown;
        /// Épaisseur de ce qui est posé sur le plateau de droite.
        public static float Load(float w) => .16f + .05f * w; public float PadY(int j, float w) => j == 0 ? low + .6f * (w - right) : Mathf.Max(high - .6f * (w - right), .62f + (Load(w) - .52f) * Grown); public float low, high, wait; public int right;
        public Stand Toast(float low, float high, float wait) { make = Make.Toast; this.low = low; this.high = high; this.wait = wait; return this; } public Stand Bowl(int right) { make = Make.Bowl; this.right = right; return this; }
        public const int Bowls = 5; public int Pile(int notch) => (notch + right) % Bowls; /// Hauteur, sur le mur, de l'ombre de n bols.
        public static float Step(int n) => n <= 0 ? -.05f : .36f + .37f * (n - 1);
        float Grown => 9 / (9 + z); float Half => make == Make.Toast ? .35f : .45f; public float From => (x - Half) * Grown; public float To => (x + Half) * Grown;
        /// Hauteur de l'objet sur la table pour que son ombre arrive à y sur le mur.
        public float Tall(float y) => .62f + (y - .62f) / Grown;
        public int Count => make switch { Make.Turn or Make.Spin => 8, Make.Toast or Make.Still => 1, Make.Syrup or Make.Wax => 3, Make.Mirror => 2, _ => Sizes }; public float Size(int n) => !Swells ? 1 : (make == Make.Bread ? Rise : Fuse)[(n % Sizes + Sizes) % Sizes];
        /// Le sucre ne perd que de la hauteur ; le pain grossit de partout.
        public Vector3 Scale(float size) => !Swells ? Vector3.one : make == Make.Bread ? Vector3.one * size : new Vector3(1, size, 1);
        public float[][] parts; public Stand(float x, float z, params float[][] parts) { this.x = x; this.z = z; this.parts = parts; }
    }

    /// Une table = une illusion. shelves : étagères du mur (de x à x, hauteur) ; la première est la sortie, ou celle de la tasse.
    /// Les mécanismes sont numérotés ainsi : les plateaux, puis la lampe si elle glisse, puis la manivelle s'il y en a une.
    /// start : cran de départ de chaque mécanisme ; tous les mécanismes au cran 0 donnent la solution.
    public class Table
    {
        public Stand[] stands; public float[][] shelves; public int[] start; public (Bug kind, Vector3 a, Vector3 b)[] foes = new (Bug, Vector3, Vector3)[0]; // insectes : leur ronde va de a à b
        public float[] lamp;       // positions de la lampe sur son rail ; la première est la bonne
        public int crank; public float[] lift; // étagère déplacée par la manivelle (numéro dans shelves), et ses hauteurs ; la première est la bonne
        public int[][] link;       // courroies : link[a][b] = crans donnés à b quand on souffle sur a
        public int timed = -1; public float time = 15; // plateau à minuteur : il revient à son départ au bout de time secondes
        public int Tools => stands.Length + (lamp != null ? 1 : 0) + (lift != null ? 1 : 0);
        public int Count(int tool) => tool < stands.Length ? stands[tool].Count : lamp != null && tool == stands.Length ? lamp.Length : lift.Length;
        /// Pont de caramel au lieu d'une étagère à manivelle : lift = { hauteur, -1 }.
        public bool caramel;
        /// Numéro de la cire (Make.Wax), juste après son plateau : 0, elle garde le second chemin ; 2, le premier ; 1, rien encore.
        public int wax = -1;
        /// Tout est réglé. Avec la cire, chacune des deux moitiés peut être figée, l'autre étant faite par le plateau.
        public bool Done(int[] s) { for (int i = 0; i < Tools; i++) if (s[i] != 0 && (wax < 0 || i != wax && i != wax - 1)) return false; return wax < 0 || s[wax] == 0 && s[wax - 1] == 0 || s[wax] == 2 && s[wax - 1] == stands[wax].twin; }
        /// L'état après un souffle sur le mécanisme i ; null si rien ne bouge. Un bol saute sur la pile suivante, la dernière revient à la première.
        public int[] After(int[] s, int i)
        {
            var u = (int[])s.Clone(); if (i < stands.Length && stands[i].Slides && !stands[i].Weighs)
            {
                if (stands[i].make == Make.Toast || stands[i].Pile(s[i]) == 0) return null; int j = i; do j = (j + 1) % stands.Length; while (stands[j].make != Make.Bowl); if (j == i || stands[j].Pile(s[j]) == Stand.Bowls - 1) return null; u[i] = (u[i] + Stand.Bowls - 1) % Stand.Bowls; u[j] = (u[j] + 1) % Stand.Bowls; return u;
            }
            if (i < stands.Length && stands[i].make == Make.Still) return null;
            if (i == wax && wax >= 0) { int to = s[i - 1] == 0 ? 2 : s[i - 1] == stands[i].twin ? 0 : 1; if (to == 1 || to == s[i] || lamp != null && s[stands.Length] != 0) return null; u[i] = to; return u; }
            for (int j = 0; j < Tools; j++) { int c = Count(j); u[j] = ((s[j] + Give(i, j)) % c + c) % c; } return u;
        }
        public int Give(int a, int b) => link != null ? link[a][b] : a == b ? 1 : 0;
        public float LampHome => lamp != null ? lamp[0] : 0;
    }

    public class Level
    {
        public string name, tip; public Table[] tables; public Vector4[] sugar; // sucre : x, y, z, numéro de table
        Vector3[] gold; public Vector3[] flakes => gold ??= Stage.Trail(this); // les éclats d'or suivent le chemin d'ombre
    }

    public static class Levels
    {
        static float[] P(params float[] v) => v;
        static int[] G(params int[] v) => v;
        static (Bug, Vector3, Vector3) A(float x, float z, float u, float w) => (Bug.Ant, new(x, 0, z), new(u, 0, w));
        static (Bug, Vector3, Vector3) B(float x, float z, float u, float w) => (Bug.Beetle, new(x, 0, z), new(u, 0, w));
        static (Bug, Vector3, Vector3) M(float x, float z, float u, float w) => (Bug.Mouse, new(x, 0, z), new(u, 0, w));
        static (Bug, Vector3, Vector3) W(float x, float z, float u, float w) => (Bug.Wasp, new(x, 0, z), new(u, 0, w));
        /// Les ustensiles sont décrits pour une lampe au centre ; si la bonne place de la lampe est ailleurs, on les décale pour garder la même ombre.
        static Level[] Fit(Level[] all)
        {
            foreach (var l in all) foreach (var t in l.tables) if (t.lamp != null) foreach (var s in t.stands) { float x = t.lamp[0]; foreach (var set in s.Shapes) foreach (var p in set) { if (p.Length == 4) p[0] -= x * p[1] / 9; else { p[0] -= x * p[2] / 9; p[3] -= x * p[5] / 9; } } s.x -= x * s.z / 9; } return all;
        }
        public static readonly Level[] All = Fit(new[]
        {
            new Level { name = "Le petit-déjeuner", tip = "Suis la flèche blanche. Tourne le plateau : son ombre devient un chemin.",
                sugar = new[] { new Vector4(-4.16f, 1.52f, -.32f, 0), new Vector4(-2f, 1.55f, -.32f, 1), new Vector4(5.9f, 0f, -6.8f, 2) },
                tables = new[] {
                new Table { start = new[] { 2 },
                    shelves = new[] { P(.36f, 7f, 2.3f), P(-4.98f, -3.33f, 1.52f) },
                    stands = new[] {
                        new Stand(-.6f, -4.5f, P(-1f, .41f, .06f, 1f, 1.46f, .03f)).Or(4) } },
                new Table { start = new[] { 0, 0 },
                    shelves = new[] { P(2.9f, 7f, 2.7f), P(-.2f, 1.5f, 1.55f), P(-2.4f, -1.6f, 1.55f) },
                    stands = new[] { new Stand(-.45f, -4.5f).Toast(.36f, 1.55f, 7), new Stand(1.1f, -4.5f).Toast(1.55f, 2.7f, 11.5f) } },
                new Table { start = new[] { 2, 0, 3, 0 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f) },
                    shelves = new[] { P(2.8f, 7f, 2.6f), P(.4f, 1.4f, 1.47f) },
                    stands = new[] { new Stand(-2.05f, -4.5f).Bowl(1), new Stand(-1.15f, -4.5f).Bowl(2), new Stand(-.25f, -4.5f).Bowl(3), new Stand(1.05f, -4.5f).Toast(1.47f, 2.6f, 11) } } } },
            new Level { name = "Le grand déjeuner", tip = "Garde V devant un four : il chauffe, le pain gonfle, et son ombre aussi.",
                sugar = new[] { new Vector4(-3.2f, 2.02f, -.32f, 0), new Vector4(-2.7f, 1.88f, -.32f, 1), new Vector4(3.6f, 2.2f, -.32f, 2) },
                tables = new[] {
                new Table { start = new[] { 3, 2 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f), M(5.5f, -7, -1, -7) },
                    shelves = new[] { P(4.18f, 7f, 2.8f), P(-2.15f, .46f, 1.55f), P(-3.55f, -2.8f, 2.02f) },
                    stands = new[] {
                        new Stand(-2.03f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Bread(),
                        new Stand(1.16f, -4.5f, P(-.69f, 0, .26f, 1.24f), P(-.23f, 0, .26f, 1.4f), P(.23f, 0, .26f, 1.55f), P(.69f, 0, .26f, 1.69f)).Bread() } },
                new Table { start = new[] { 4, 3 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f) },
                    shelves = new[] { P(4.4f, 7f, 2.35f), P(-1.65f, -.2f, 1.4f), P(1.6f, 2.6f, 1.85f), P(-3.05f, -2.3f, 1.88f) },
                    stands = new[] {
                        new Stand(-1.8f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Bread(),
                        new Stand(1.05f, -4.5f).Weigh(2, 1.6f, 2.1f) } },
                new Table { start = new[] { 2, 2 }, foes = new[] { W(-3, -3, 3.5f, -3) },
                    shelves = new[] { P(4.6f, 7f, 2.05f), P(-3.4f, -2.4f, .63f), P(-.6f, 0f, 1.1f), P(1.8f, 2.8f, 1.55f), P(3.2f, 4f, 2.2f) },
                    stands = new[] { new Stand(-1.45f, -4.5f).Weigh(1, .38f, .88f), new Stand(1.15f, -4.5f).Weigh(3, 1.3f, 1.8f, true) } } } },
            new Level { name = "L'heure du goûter", tip = "Un jet brûlant (X) fait fondre le sucre. Juste assez, pas trop !",
                sugar = new[] { new Vector4(-2.9f, 2.1f, -.32f, 0), new Vector4(.85f, 1.72f, -.32f, 1), new Vector4(-2.62f, 2.03f, -.32f, 2) },
                tables = new[] {
                new Table { start = new[] { 3, 4 }, foes = new[] { B(-3.4f, -2.4f, 4.6f, -2.4f), M(5.5f, -7, -1, -7) },
                    shelves = new[] { P(2.22f, 7f, 3.1f), P(-3.3f, -2.5f, 2.1f) },
                    stands = new[] {
                        new Stand(-1.9f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Sugar(),
                        new Stand(.25f, -4.5f, P(-.92f, 0, .26f, 1.12f), P(-.46f, 0, .26f, 1.28f), P(0, 0, .26f, 1.44f), P(.46f, 0, .26f, 1.6f), P(.92f, 0, .26f, 1.76f)).Sugar() } },
                new Table { start = new[] { 3, 2 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f), W(-3, -3, 3.5f, -3) },
                    shelves = new[] { P(2.22f, 7f, 3.1f), P(.45f, 1.2f, 1.72f) },
                    stands = new[] {
                        new Stand(-1.9f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Sugar(),
                        new Stand(.25f, -4.5f, P(-.92f, 0, .26f, 1.12f), P(-.46f, 0, .26f, 1.28f), P(0, 0, .26f, 1.44f), P(.46f, 0, .26f, 1.6f), P(.92f, 0, .26f, 1.76f)).Syrup(P(-.98f, -.6f, .2f, 1.03f), P(-.6f, -.6f, .2f, 1.05f), P(-.22f, -.6f, .2f, 1.07f)).Or(1).At(.4f, -7.2f) } },
                new Table { start = new[] { 6, 1 }, foes = new[] { A(-4.5f, -2.4f, 5.5f, -2.4f), B(-3.4f, -2.7f, 4.6f, -2.7f) },
                    shelves = new[] { P(4.18f, 7f, 2.8f), P(-1.59f, .46f, 1.57f), P(-3f, -2.24f, 2.03f) },
                    stands = new[] {
                        new Stand(-1.76f, -4.5f, P(-.69f, -.01f, .25f, .47f), P(-.23f, -.01f, .28f, .64f), P(.23f, .02f, .27f, .81f), P(.69f, .2f, .26f, .98f)).Spin(),
                        new Stand(1.16f, -4.5f, P(-.69f, 0, .26f, 1.24f), P(-.23f, 0, .26f, 1.4f), P(.23f, 0, .26f, 1.55f), P(.69f, 0, .26f, 1.69f)).Syrup(P(-.4f, -.6f, .22f, .5f), P(.1f, -.6f, .22f, .72f), P(.6f, -.6f, .22f, .5f)).At(.4f, -7.2f) } } } },
            new Level { name = "Le dîner aux lampes", tip = "V pousse la bougie : quand la lumière bouge, l'ombre bouge aussi.",
                sugar = new[] { new Vector4(-2.62f, 2.06f, -.32f, 0), new Vector4(0, 2.35f, -.32f, 1), new Vector4(1.7f, 3.35f, -.32f, 2) },
                tables = new[] {
                new Table { start = new[] { 0, 5, 3 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f), W(-3, -3, 3.5f, -3), M(5.5f, -7, 0, -7) }, lamp = P(1.2f, 2.4f, -2.4f, -1.2f, 0),
                    shelves = new[] { P(2.03f, 7f, 2.7f), P(-1.59f, .08f, 1.6f), P(-3f, -2.24f, 2.06f) },
                    stands = new[] {
                        new Stand(-1.76f, -4.5f, P(-.69f, -.01f, .25f, .47f), P(-.23f, -.01f, .28f, .64f), P(.23f, .02f, .27f, .81f), P(.69f, .2f, .26f, .98f)).Still(),
                        new Stand(.34f, -4.5f, P(-.3f, 1.236f, .152f, .95f, 1.71f, .06f)) } },
                new Table { start = new[] { 5, 1, 2 }, foes = new[] { B(-3.4f, -2.4f, 4.6f, -2.4f) }, lamp = P(0, 1.2f, 2.4f, -2.4f, -1.2f), wax = 1,
                    shelves = new[] { P(1.95f, 7f, 2.75f), P(-.5f, .55f, 2.35f) },
                    stands = new[] { new Stand(0, -4.5f, P(0, .36f, 1f, 0, .95f, 0), P(0, .95f, 0, 1f, 1.6f, 0)).Or(2), new Stand(0, -4.5f, P(0, .36f, 1f, 0, .95f, 0), P(0, .95f, 0, 1f, 1.6f, 0)).Wax(2) } },
                new Table { start = new[] { 5, 1, 1, 2 }, foes = new[] { A(5, -2.6f, -3.6f, -2.6f), W(-3, -3, 3.5f, -3) }, lamp = P(0, 1.2f, 2.4f, -1.2f), wax = 1,
                    shelves = new[] { P(3.1f, 7f, 3.05f), P(-1.65f, .15f, 1.5f), P(1.3f, 2.2f, 3.35f) },
                    stands = new[] { new Stand(-1.8f, -4.5f, P(-.371f, .36f, .928f, 0, .66f, 0), P(0, .66f, 0, .928f, .98f, .371f)).Or(2), new Stand(-1.8f, -4.5f, P(-.371f, .36f, .928f, 0, .66f, 0), P(0, .66f, 0, .928f, .98f, .371f)).Wax(2),
                        new Stand(.85f, -4.5f, P(-.75f, 1.8f, 0, .75f, 1.1f, 0)).Mirror().At(3.3f, -4.5f) } } } }
        });
    }
}
