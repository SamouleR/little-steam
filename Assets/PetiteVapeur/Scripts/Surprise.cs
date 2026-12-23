using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    /// Une surprise cachée par recette, au bord de la table : souffler deux fois à côté du bon objet la réveille.
    /// Rien ne l'annonce, sauf l'objet qui frémit quand Anis approche. Elle ne change rien aux énigmes.
    public class Surprise
    {
        /// Table, objet du premier plan, et phrase affichée quand on la trouve.
        static readonly (int table, string thing, string text)[] All = { (0, "Œuf à la coque", "L'œuf a éclos !"), (2, "Cocotte", "Du pop-corn pour tout le monde !"), (0, "Gâteau", "Bougies soufflées : fais un vœu !"), (2, "Rôti", "Le poulet avait envie de danser !") };
        public static int Count => All.Length;
        public int Id { get; private set; } public bool Done { get; private set; } public Vector3 At => thing.position; public string Text => All[Id].text;
        readonly Transform thing, body, extra; Transform lid, chick; readonly List<Transform> flames = new(), corn = new(); readonly List<Vector3> speed = new(); readonly Sfx sfx; float time, shake, age, beat; int puffs, step;
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        /// Rend null si l'objet n'est pas sur la table.
        public static Surprise Create(int recipe, System.Func<int, Transform> front, Sfx sfx) { var (k, name, _) = All[recipe]; foreach (Transform t in front(k)) if (t.name == name) return new Surprise(recipe, t, sfx); return null; }
        Surprise(int id, Transform t, Sfx s)
        {
            Id = id; thing = t; sfx = s; body = t.Find("Corps");
            if (!body) { var parts = new List<Transform>(); foreach (Transform c in t) if (id != 3 || c.localPosition.y > .2f) parts.Add(c); body = Models.Node("Corps", t); foreach (var c in parts) c.SetParent(body, false); } // la salade reste dans le plat
            extra = Models.Node("Surprise", t); lid = body.Find("Couvercle");
            if (id == 0) Hatch();
            if (id == 1) for (int i = 0; i < 34; i++) { var c = Models.Part(extra, Shapes.Nugget, Food.Mat(i % 3 == 0 ? "F6D88A" : "FFF6E0", .25f), default, V(.12f, .1f, .11f)); c.gameObject.SetActive(false); corn.Add(c); speed.Add(default); }
            if (id == 2) for (int i = 0; i < 3; i++) { var at = V((i - 1) * .24f, .94f, i == 1 ? -.1f : .08f); Models.Part(extra, Shapes.Cylinder(.035f, .035f, .34f, 16), Food.Mat(new[] { "94C8E6", "F6DA78", "A6D6A8" }[i], .5f), at, Vector3.one); var f = Models.Node("Bougie allumée", extra); Food.Flame(f, at + V(0, .34f, 0), 1.7f); flames.Add(f); }
            Kitchen.Tag(extra, Kitchen.OffLayer);
        }
        void Hatch()
        {
            var egg = Food.Mat("E2B58C", .4f); var down = Food.Mat("F7CF3C", .12f); var one = Vector3.one; Models.Part(extra, Shapes.Lathe(28, 0, .21f, .1f, .245f, .15f, .33f, .165f, .42f, .15f, .42f, .13f, .33f, 0, .27f), egg, default, one).name = "Coquille";
            chick = Models.Node("Poussin", extra); void B(Material m, float x, float y, float z, float a, float b, float c) => Models.Part(chick, Shapes.Ball, m, V(x, y, z), V(a, b, c));
            B(down, 0, .1f, 0, .14f, .14f, .15f); B(down, 0, .28f, .03f, .115f, .11f, .11f); Models.Part(chick, Shapes.Cylinder(.035f, .003f, .075f, 12), Food.Mat("E8801C", .5f), V(0, .265f, .125f), one, Quaternion.Euler(90, 0, 0));
            foreach (int s in new[] { 1, -1 }) { B(Art.Ink, s * .055f, .305f, .118f, .017f, .02f, .014f); Models.Part(chick, Shapes.Ball, down, V(s * .14f, .12f, -.01f), V(.035f, .08f, .1f), Quaternion.Euler(0, 0, s * 18)).name = "Aile"; }
            Models.Part(chick, Shapes.Lathe(28, .115f, 0, .1f, .06f, .055f, .105f, 0, .12f), egg, V(0, .335f, .01f), one, Quaternion.Euler(-10, 0, 9)).name = "Chapeau"; extra.gameObject.SetActive(false);
        }
        /// Tout redevient comme avant, pour la prochaine partie.
        public void Reset()
        {
            if (!thing) return; extra.gameObject.SetActive(false); extra.name = "Ancienne"; Object.Destroy(extra.gameObject); Pose(default, Quaternion.identity); if (Id == 0) body.GetChild(1).gameObject.SetActive(true); if (lid) { lid.localPosition = default; lid.localRotation = Quaternion.identity; }
        }
        void Pose(Vector3 p, Quaternion q) { body.localPosition = p; body.localRotation = q; }

        /// Anis souffle ; vrai si la surprise vient de se réveiller.
        public bool Blow(Vector3 feet)
        {
            if (Done || feet.y > .1f || Stage.Flat(At, feet) > 2) return false; puffs++; shake = 1;
            if (Id == 2) { flames[puffs - 1].gameObject.SetActive(false); if (puffs == 2) flames[2].gameObject.SetActive(false); }
            if (puffs < 2) { sfx.Note(620, 0, .08f, .3f, Wave.Triangle); sfx.Note(830, .1f, .1f, .3f, Wave.Triangle); return false; }
            Done = true; age = beat = 0; step = 0; if (Id == 0) { body.GetChild(1).gameObject.SetActive(false); extra.gameObject.SetActive(true); } return true;
        }
        public void Step(float dt, Vector3 feet)
        {
            time += dt; shake = Mathf.MoveTowards(shake, 0, dt * 1.6f);
            if (!Done)
            {
                float call = Stage.Flat(At, feet) < 3 ? Mathf.Max(0, Mathf.Sin(time * 2.4f) - .8f) * 2.5f : 0, k = Mathf.Max(shake, call); Pose(V(0, k * .03f * Mathf.Abs(Mathf.Sin(time * 26)), 0), Quaternion.Euler(0, 0, Mathf.Sin(time * 38) * 5 * k)); return;
            }
            age += dt; if (Id == 0) Chick(feet); else if (Id == 1) Corn(dt); else if (Id == 2) { float j = Mathf.Max(0, 1 - age / 2.2f); Pose(V(0, Mathf.Abs(Mathf.Sin(age * 8)) * .22f * j, 0), Quaternion.Euler(0, Mathf.SmoothStep(0, 360, age / 2.2f), 0)); extra.localPosition = body.localPosition; extra.localRotation = body.localRotation; } else Dance(dt);
        }
        /// Il sort la tête, suit Anis des yeux et sautille en piaillant.
        void Chick(Vector3 feet)
        {
            Pose(default, Quaternion.identity); float up = Mathf.Clamp01(age / .5f), pop = 1 - Mathf.Exp(-6 * up) * Mathf.Cos(up * 10), hop = Mathf.Abs(Mathf.Sin(age * 6)) * (Mathf.Repeat(age, 3) < 1.05f ? .09f : 0); chick.localPosition = V(0, .3f + .06f * pop + hop, 0); chick.localScale = Vector3.one * Mathf.Max(.01f, 1.25f * pop);
            var d = feet - At; d.y = 0; if (d.sqrMagnitude > .01f) chick.rotation = Quaternion.Slerp(chick.rotation, Quaternion.LookRotation(d), .08f); if (Mathf.Floor(age / 3) >= step) { step++; if (Stage.Flat(At, feet) < 6) for (int i = 0; i < 3; i++) { sfx.Note(2350, i * .17f, .07f, .16f); sfx.Note(2800, i * .17f + .05f, .06f, .14f); } }
        }
        /// Le couvercle saute, et les grains éclatent en gerbe avant de retomber sur la table.
        void Corn(float dt)
        {
            float j = Mathf.Clamp01(1 - (age - 2.4f) / .5f); Pose(default, Quaternion.Euler(0, 0, Mathf.Sin(age * 40) * 2.5f * j)); if (lid) { lid.localPosition = V(0, Mathf.Abs(Mathf.Sin(age * 11)) * .5f * j, 0); lid.localRotation = Quaternion.Euler(Mathf.Sin(age * 9) * 22 * j, 0, Mathf.Sin(age * 13) * 20 * j); }
            while (step < corn.Count && age > .1f + step * .065f) { var c = corn[step]; c.gameObject.SetActive(true); c.localPosition = V(0, .72f, 0); float a = step * 2.4f; speed[step] = V(Mathf.Cos(a) * (.9f + step % 4 * .35f), 4.2f + step % 3 * .7f, Mathf.Sin(a) * (.6f + step % 3 * .25f)); if (step % 2 == 0) sfx.Note(500 + step % 5 * 90, 0, .05f, .2f, Wave.Triangle); step++; }
            for (int i = 0; i < step; i++) { var v = speed[i]; if (v == default) continue; v.y -= 11 * dt; var p = corn[i].localPosition + v * dt; if (p.y < .09f && v.y < 0) { p.y = .09f; v = v.y < -1.5f ? V(v.x * .5f, -v.y * .35f, v.z * .5f) : default; } speed[i] = v; corn[i].localPosition = p; if (v != default) corn[i].Rotate(300 * dt, 420 * dt, 0); }
        }
        /// Debout sur ses pilons, il se dandine en mesure, puis se recouche.
        const float Party = 9; static readonly int[] Tune = { 262, 330, 392, 330, 349, 440, 392, 330, 294, 349, 392, 349, 330, 392, 523, 523 };
        void Dance(float dt)
        {
            float up = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .5f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((Party - age) / .6f)), b = age * Mathf.PI / .28f; var stand = Quaternion.Euler(0, 0, -86 * up); var sway = Quaternion.Euler(0, (68 + Mathf.Sin(b * .25f) * 38) * up, 0) /* face à la caméra, les deux pattes bien visibles */ * Quaternion.Euler(Mathf.Sin(b * .5f) * 13 * up, 0, 0); var q = sway * stand; var mid = V(0, .4f, 0);
            Pose(V(0, Mathf.Lerp(.4f, 1.05f, up) + Mathf.Abs(Mathf.Sin(b * .5f)) * .12f * up, 0) - q * mid, q); if (age > Party - .8f || (beat -= dt) > 0) return; beat += .28f; int n = Tune[step++ % Tune.Length]; sfx.Note(n, 0, .22f, .26f, Wave.Triangle); if (step % 2 == 1) sfx.Note(n / 2, 0, .16f, .2f);
        }
        /// La récompense quand les quatre sont trouvées : une petite couronne posée sur le couvercle.
        public static Transform Crown(Models.Teapot pot)
        {
            var c = Models.Node("Couronne", pot.lid, V(0, .035f, 0)); Models.Part(c, Shapes.Lathe(40, .1f, 0, .12f, 0, .128f, .06f, .108f, .06f, .1f, 0), Art.HBrass, default, Vector3.one); Models.Part(c, Shapes.Ring(.124f, .009f, 360, 40), Art.HBrass, V(0, .01f, 0), Vector3.one);
            for (int i = 0; i < 7; i++) { var q = Quaternion.Euler(0, i * 51.43f, 0); Models.Part(c, Shapes.Cylinder(.058f, .006f, .13f, 12), Art.HBrass, q * V(0, .045f, .116f), V(1, 1, .3f), q * Quaternion.Euler(12, 0, 0)); Models.Part(c, Shapes.Ball, Art.HEnamel, q * V(0, .178f, .145f), Vector3.one * .023f); }
            Kitchen.Tag(c, Kitchen.HeroLayer); return c;
        }
    }
}
