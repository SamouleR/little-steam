using UnityEngine;

namespace PetiteVapeur
{
    /// Un plateau tournant et les ustensiles posés dessus.
    /// Une pièce à 4 nombres est une boîte ronde (x, z, rayon, hauteur) ; à 6 nombres, une cuillère en bois (d'un point x, y, z à un autre).
    /// alt : second cran où l'ombre construit un autre chemin, vers un sucre (0 : aucun).
    /// Ce que fait un plateau : il tourne, son pain gonfle, ou son sucre fond.
    public enum Make { Turn, Bread, Sugar }
    public class Stand
    {
        public float x, z; public int alt; public Make make; public Stand Or(int notch) { alt = notch; return this; }
        public Stand Bread(int notch = 0) { make = Make.Bread; alt = notch; return this; } public Stand Sugar(int notch = 0) { make = Make.Sugar; alt = notch; return this; }
        /// Tailles, cran par cran ; la bonne est au cran 0. Un pain trop gonflé éclate et redevient petit ; un sucre trop fondu est remplacé par un bloc neuf.
        static readonly float[] Rise = { 1, 1.2f, .45f, .62f, .8f }, Fuse = { 1, .72f, 1.6f, 1.4f, 1.2f }; public const int Sizes = 5;
        public int Count => make == Make.Turn ? 8 : Sizes; public float Size(int n) => make == Make.Turn ? 1 : (make == Make.Bread ? Rise : Fuse)[(n % Sizes + Sizes) % Sizes];
        /// Le sucre ne perd que de la hauteur ; le pain grossit de partout.
        public Vector3 Scale(float size) => make == Make.Turn ? Vector3.one : make == Make.Bread ? Vector3.one * size : new Vector3(1, size, 1);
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
        public int Count(int tool) => tool < stands.Length ? stands[tool].Count : lamp != null && tool == stands.Length ? 3 : lift.Length;
        /// Pont de caramel au lieu d'une étagère à manivelle : lift = { hauteur, -1 }.
        public bool caramel;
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
            foreach (var l in all) foreach (var t in l.tables) if (t.lamp != null) foreach (var s in t.stands) { float x = t.lamp[0]; foreach (var p in s.parts) { if (p.Length == 4) p[0] -= x * p[1] / 9; else { p[0] -= x * p[2] / 9; p[3] -= x * p[5] / 9; } } s.x -= x * s.z / 9; } return all;
        }
        public static readonly Level[] All = Fit(new[]
        {
            new Level { name = "Le petit-déjeuner", tip = "Suis la flèche blanche. Tourne le plateau : son ombre devient un chemin.",
                sugar = new[] { new Vector4(-4.16f, 1.52f, -.32f, 0), new Vector4(-1.48f, 1.46f, -.32f, 1), new Vector4(5.9f, 0f, -6.8f, 1) },
                tables = new[] {
                new Table { start = new[] { 2 },
                    shelves = new[] { P(.36f, 7f, 2.3f), P(-4.98f, -3.33f, 1.52f) },
                    stands = new[] {
                        new Stand(-.6f, -4.5f, P(-1f, .41f, .06f, 1f, 1.46f, .03f)).Or(4) } },
                new Table { start = new[] { 6 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f) }, timed = 0, time = 20,
                    shelves = new[] { P(2.54f, 7f, 1.6f), P(-2.25f, -.7f, 1.46f) },
                    stands = new[] {
                        new Stand(.34f, -4.5f, P(-.69f, .26f, .28f, .47f), P(-.23f, .21f, .25f, .64f), P(.23f, .04f, .27f, .81f), P(.69f, -.15f, .29f, .98f)).Or(4) } } } },
            new Level { name = "Le grand déjeuner", tip = "Garde V devant un pain : il gonfle, et son ombre grandit avec lui.",
                sugar = new[] { new Vector4(-2.7f, 1.82f, -.32f, 0), new Vector4(-2.4f, 1.82f, -.32f, 1), new Vector4(-2.6f, 1.82f, -.32f, 2) },
                tables = new[] {
                new Table { start = new[] { 3, 2 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f), M(5.5f, -7, -1, -7) },
                    shelves = new[] { P(4.18f, 7f, 2.8f), P(-2.15f, .46f, 1.55f), P(-3.1f, -2.4f, 1.82f) },
                    stands = new[] {
                        new Stand(-2.03f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Bread(),
                        new Stand(1.16f, -4.5f, P(-.69f, 0, .26f, 1.24f), P(-.23f, 0, .26f, 1.4f), P(.23f, 0, .26f, 1.55f), P(.69f, 0, .26f, 1.69f)).Bread() } },
                new Table { start = new[] { 4, 3 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f) }, timed = 1, time = 20,
                    shelves = new[] { P(2.32f, 7f, 2.7f), P(-1.65f, -.21f, 1.4f), P(-2.7f, -2f, 1.82f) },
                    stands = new[] {
                        new Stand(-1.8f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Bread(),
                        new Stand(.4f, -4.5f, P(-.69f, 0, .26f, 1.16f), P(-.23f, 0, .26f, 1.32f), P(.23f, 0, .26f, 1.48f), P(.69f, 0, .26f, 1.64f)).Bread() } },
                new Table { start = new[] { 2, 3 }, foes = new[] { W(-3, -3, 3.5f, -3) }, link = new[] { G(1, -1), G(0, 1) },
                    shelves = new[] { P(2.26f, 7f, 3.1f), P(-3f, -2.2f, 1.82f) },
                    stands = new[] {
                        new Stand(-1.84f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Bread(),
                        new Stand(.24f, -4.5f, P(-.92f, 0, .26f, 1.12f), P(-.46f, 0, .26f, 1.28f), P(0, 0, .26f, 1.44f), P(.46f, 0, .26f, 1.6f), P(.92f, 0, .26f, 1.76f)).Bread() } } } },
            new Level { name = "L'heure du goûter", tip = "Un jet brûlant (X) fait fondre le sucre. Juste assez, pas trop !",
                sugar = new[] { new Vector4(-2.6f, 1.82f, -.32f, 0), new Vector4(-3.2f, 1.82f, -.32f, 1), new Vector4(-3.1f, 1.82f, -.32f, 2) },
                tables = new[] {
                new Table { start = new[] { 3, 4 }, foes = new[] { B(-3.4f, -2.4f, 4.6f, -2.4f), M(5.5f, -7, -1, -7) },
                    shelves = new[] { P(2.22f, 7f, 3.1f), P(-3f, -2.2f, 1.82f) },
                    stands = new[] {
                        new Stand(-1.9f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Sugar(),
                        new Stand(.25f, -4.5f, P(-.92f, 0, .26f, 1.12f), P(-.46f, 0, .26f, 1.28f), P(0, 0, .26f, 1.44f), P(.46f, 0, .26f, 1.6f), P(.92f, 0, .26f, 1.76f)).Sugar() } },
                new Table { start = new[] { 3, 2, 1 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f), W(-3, -3, 3.5f, -3) }, crank = 1, lift = P(1.55f, -1), caramel = true,
                    shelves = new[] { P(3.5f, 7f, 2.8f), P(-2.75f, -.1f, 1.55f), P(-3.6f, -2.8f, 1.82f) },
                    stands = new[] {
                        new Stand(-2.25f, -4.5f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Sugar(),
                        new Stand(.85f, -4.5f, P(-.69f, 0, .26f, 1.24f), P(-.23f, 0, .26f, 1.42f), P(.23f, 0, .26f, 1.6f), P(.69f, 0, .26f, 1.69f)).Sugar() } },
                new Table { start = new[] { 2, 2, 3 }, foes = new[] { A(-4.5f, -7, 5.5f, -7), B(-3.4f, -2.4f, 4.6f, -2.4f) }, link = new[] { G(1, 1, 0), G(0, 1, 1), G(0, 0, 1) },
                    shelves = new[] { P(5.41f, 7f, 3.2f), P(-2.7f, -1.46f, 1.35f), P(1.89f, 2.7f, 2.35f), P(-3.5f, -2.8f, 1.82f) },
                    stands = new[] {
                        new Stand(-2.18f, -4.6f, P(-.69f, 0, .26f, .47f), P(-.23f, 0, .26f, .64f), P(.23f, 0, .26f, .81f), P(.69f, 0, .26f, .98f)).Sugar(),
                        new Stand(.07f, -4.5f, P(-.69f, 0, .26f, 1.12f), P(-.23f, 0, .26f, 1.24f), P(.23f, 0, .26f, 1.36f), P(.69f, 0, .26f, 1.48f)).Sugar(),
                        new Stand(2.2f, -4.6f, P(-.69f, 0, .26f, 1.5f), P(-.23f, 0, .26f, 1.62f), P(.23f, 0, .26f, 1.76f), P(.69f, 0, .26f, 1.75f)).Sugar() } } } },
            new Level { name = "Le dîner aux lampes", tip = "Lampe, courroies, manivelle, minuteur : à toi de tout accorder.",
                sugar = new[] { new Vector4(-5.2f, 1.29f, -.32f, 0), new Vector4(-5.95f, 1.13f, -.32f, 1), new Vector4(-6.2f, 2.16f, -.32f, 2) },
                tables = new[] {
                new Table { start = new[] { 6, 4, 2 }, foes = new[] { A(-3.6f, -2.6f, 5, -2.6f), W(-3, -3, 3.5f, -3), M(5.5f, -7, 0, -7) }, crank = 2, lift = P(1.6f, 2.4f, .8f), link = new[] { G(1, 0, 0), G(0, 1, 0), G(0, 1, 1) }, timed = 0, time = 22,
                    shelves = new[] { P(2.03f, 7f, 2.7f), P(-5.76f, -4.64f, 1.29f), P(-1.59f, .08f, 1.6f) },
                    stands = new[] {
                        new Stand(-1.76f, -4.5f, P(-.69f, -.01f, .25f, .47f), P(-.23f, -.01f, .28f, .64f), P(.23f, .02f, .27f, .81f), P(.69f, .2f, .26f, .98f)).Or(3),
                        new Stand(.34f, -4.5f, P(-.3f, 1.236f, .152f, .95f, 1.71f, .06f)) } },
                new Table { start = new[] { 3, 5, 7, 2 }, foes = new[] { B(-3.4f, -2.4f, 4.6f, -2.4f), A(4.5f, -7, -4.5f, -7) }, lamp = P(-1.3f, 1.3f, 0), link = new[] { G(1, -1, 0, 0), G(0, 1, 1, 0), G(0, 0, 1, 0), G(0, 0, 0, 1) },
                    shelves = new[] { P(5.48f, 7f, 3.2f), P(-2.46f, -1.57f, 1.35f), P(1.61f, 2.56f, 2.35f), P(-6.6f, -5.26f, 1.13f) },
                    stands = new[] {
                        new Stand(-2.18f, -4.6f, P(-.69f, -.19f, .27f, .47f), P(-.23f, 0f, .27f, .64f), P(.23f, .05f, .29f, .81f), P(.69f, .21f, .25f, .98f)).Or(5),
                        new Stand(-.01f, -4.4f, P(-.9f, .94f, -.18f, .9f, 1.56f, .07f)),
                        new Stand(2.17f, -4.6f, P(-.69f, -.22f, .27f, 1.46f), P(-.23f, -.24f, .28f, 1.61f), P(.23f, -.24f, .26f, 1.76f), P(.69f, .37f, .29f, 1.91f)) } },
                new Table { start = new[] { 4, 3, 2, 1, 2 }, foes = new[] { A(-4.5f, -7, 5.5f, -7), A(5, -2.6f, -3.6f, -2.6f), W(-3, -3, 3.5f, -3) }, lamp = P(-1.2f, 1.2f, 0), crank = 1, lift = P(1.8f, 2.6f, .9f), link = new[] { G(1, 1, 0, 0, 0), G(0, 1, -1, 0, 0), G(0, 0, 1, 0, 0), G(0, 0, 0, 1, 0), G(1, 0, 0, 0, 1) },
                    shelves = new[] { P(6.16f, 7f, 3.3f), P(-2.57f, -.5f, 1.8f), P(2.17f, 3.28f, 2.55f), P(-6.6f, -5.8f, 2.16f) },
                    stands = new[] {
                        new Stand(-2.3f, -4.5f, P(-1f, .34f, .2f, 1f, 1.13f, .14f)).Or(5),
                        new Stand(.15f, -4.4f, P(-.23f, -.06f, .25f, 1.31f), P(.23f, -.13f, .26f, 1.46f), P(.69f, -.26f, .28f, 1.61f)),
                        new Stand(2.31f, -4.5f, P(-.95f, 1.06f, .17f, .95f, .34f, -.17f), P(-.95f, 1.56f, -.07f, .95f, 1.98f, .11f)) } } } }
        });
    }
}
