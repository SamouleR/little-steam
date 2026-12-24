using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PetiteVapeur.Tests
{
    public class GameTests
    {
        const float Dt = 1 / 60f; Game g;
        /// Les essais tournent en silence : rien ne sort des haut-parleurs.
        [OneTimeSetUp] public void Mute() => AudioListener.volume = 0;
        [OneTimeTearDown] public void Unmute() => AudioListener.volume = 1;
        static readonly int[] Ids = { 0, 1, 2, 3 };

        /// Rien ne mène à la sortie tant que tout n'est pas réglé ; chaque départ a une solution, et chaque sucre un chemin.
        [Test] public void ChaqueEnigmeAUneSolutionEtSesSucres([ValueSource(nameof(Ids))] int i)
        {
            var L = Levels.All[i]; Assert.GreaterOrEqual(L.tables.Length, 2, "plusieurs énigmes par niveau"); Assert.AreEqual(3, L.sugar.Length); Assert.Greater(L.flakes.Length, 4); var log = "";
            for (int k = 0; k < L.tables.Length; k++)
            {
                var t = L.tables[k]; string at = $"{L.name}, table {k + 1}"; var e = Stage.Exit(t); Assert.AreEqual(t.Tools, t.start.Length, at); Assert.IsNotNull(Stage.Route(L, k, Stage.Solved(L, k), e.x, e.y), at + " : la solution prévue ne marche pas"); if (t.lift != null) Assert.AreEqual(t.shelves[t.crank][2], t.lift[0], .001f, at);
                int n = t.stands.Length, full = (1 << n) - 1; for (int m = 0; m <= full; m++) for (int a = 0; a <= full; a++) { if ((a & m) != 0 || Enumerable.Range(0, n).Any(q => (a >> q & 1) == 1 && t.stands[q].alt == 0)) continue; if (t.wax >= 0 && a == (3 << t.wax - 1) && m == (full & ~a)) continue; /* cire et plateau échangés : c'est aussi la solution */ foreach (float h in t.lift ?? new[] { 0f }) if (m != full || t.lift != null && h != t.lift[0]) Assert.IsNull(Stage.Route(L, k, Stage.Spans(L, k, m, h, a), e.x, e.y, true), $"{at} : on passe sans tout régler (plateaux {m}, seconds chemins {a}, étagère {h})"); }
                var plan = Stage.Plan(t, t.start); Assert.IsNotNull(plan, at + " : départ sans solution"); log += $" {plan.Sum()}"; for (int j = 0; j < t.Tools; j++) { var s = (int[])t.start.Clone(); for (int q = 0; q < 3; q++) s = t.After(s, j) ?? s; Assert.IsNotNull(Stage.Plan(t, s), at + " : on peut se bloquer"); }
                foreach (var s in L.sugar) if ((int)s.w == k && s.y > 0) { int w = Stage.Secret(L, k, s.x, s.y); Assert.AreNotEqual(-2, w, $"{at} : sucre inaccessible"); var ps = Stage.Plan(t, t.start, w); Assert.IsNotNull(ps, $"{at} : le cran du sucre est hors d'atteinte"); log += $"(sucre {ps.Sum()})"; }
            }
            Debug.Log($"Souffles {L.name} :{log}");
        }

        /// Outil : pour chaque plateau et chaque cran, les étagères et les hauteurs qu'un second chemin permettrait d'atteindre.
        [Test, Explicit] public void Detours()
        {
            foreach (var L in Levels.All) for (int k = 0; k < L.tables.Length; k++)
            {
                var t = L.tables[k]; var e = Stage.Exit(t);
                for (int s = 0; s < t.stands.Length; s++) for (int a = 1; a < 8; a++)
                {
                    int old = t.stands[s].alt; t.stands[s].alt = a; var c = Stage.Around(L, k, s); var o = new List<string>(); foreach (var h in t.shelves) { float x = Mathf.Round((h[0] + h[1]) * 10) / 20; if (Stage.Route(L, k, c, x, h[2]) != null && Stage.Route(L, k, Stage.Solved(L, k), x, h[2]) == null) o.Add($"étagère {x:0.00} {h[2]:0.00}"); }
                    float bx = 0, by = 0; for (int i = 30; i < c.Length - 30; i++) foreach (float y in c[i]) if (y > by && y < 9 && !(Mathf.Abs(y - t.shelves[0][2]) < .01f) && Stage.Route(L, k, c, (i - c.Length / 2) * Stage.Dx, y) != null) (bx, by) = ((i - c.Length / 2) * Stage.Dx, y);
                    if (o.Count > 0) Debug.Log($"Détour {L.name} {k + 1} plateau {s} cran {a} : {string.Join(", ", o)} | plus haut {bx:0.00} {by:0.00} | sortie {(Stage.Route(L, k, c, e.x, e.y) != null ? "OUVERTE" : "fermée")}"); t.stands[s].alt = old;
                }
            }
        }

        IEnumerator Boot() { Game.Instant = true; SceneManager.LoadScene("Jeu"); yield return null; yield return null; g = Object.FindAnyObjectByType<Game>(); g.Manual = true; }

        /// Un robot joue vraiment le niveau, avec la vraie marche et les vraies collisions.
        [UnityTest] public IEnumerator UnRobotTermineLeNiveau([ValueSource(nameof(Ids))] int i)
        {
            yield return Boot(); g.Play(i); g.Invincible = true; var L = Levels.All[i];
            void Go(System.Func<Vector3> dir, System.Func<bool> ok, string why) { for (int t = 0; !ok(); t++) { Assert.Less(t, 1500, $"{L.name} : {why}, bloquée en {g.Feet}"); g.AutoWalk = dir(); g.Step(Dt); if (g.Won) return; } g.AutoWalk = Vector3.zero; }
            void To(float x, float z) => Go(() => Vector3.ClampMagnitude(new Vector3(x - g.Feet.x, 0, z - g.Feet.z) * 8, 1), () => Stage.Flat(g.Feet, new Vector3(x, 0, z)) < .02f, $"vers {x}, {z}");
            for (int k = 0; k < L.tables.Length; k++)
            {
                float ox = k * Stage.Pitch; var e = Stage.Exit(L.tables[k]); var goals = L.sugar.Where(s => (int)s.w == k && s.y > 0).Select(s => (x: s.x, y: s.y, last: false)).Append((x: e.x, y: e.y, last: true)); bool front = k == 0;
                foreach (var s in L.sugar) if ((int)s.w == k && s.y == 0) { if (!front) { To(ox - 5.5f, -1.8f); To(ox - 5.5f, -6.3f); front = true; } To(ox + s.x, s.z); }
                foreach (var q in goals)
                {
                    if (!front) { float side = g.Feet.x < ox ? -5.5f : 5.5f; To(ox + side, -1.8f); To(ox + side, -6.3f); }
                    var t = L.tables[k]; var tools = g.Board.tools.Where(p => p.table == k).ToArray(); while (tools.Any(p => p.clock > 0 || p.Busy)) g.Step(Dt); /* un minuteur du sucre précédent finit d'abord */ int secret = q.last ? -1 : Stage.Secret(L, k, q.x, q.y); float start = 0;
                    var steps = Stage.Steps(t, tools.Select(p => p.notch).ToArray(), secret).Concat(tools.Where(p => p.run).Select(p => p.index)).ToList(); if (t.wax < 0) steps = steps.OrderBy(j => j).ToList(); var stopped = new HashSet<int>();
                    void Do(string why) { int w = 0; while (!g.Use() && w++ < 200) g.Step(Dt); Assert.Less(w, 200, why); do g.Step(Dt); while (tools.Any(p => p.Busy)); }
                    foreach (int j in steps)
                    {
                        if (!stopped.Add(j) && tools[j].tool == Tool.Plate && tools[j].s.Runs) continue; var tool = j == t.wax ? tools[j - 1] : tools[j]; To(tool.at.x, tool.tool == Tool.Lamp ? -7.6f : -6.3f); Assert.AreSame(tool, g.Board.Near(g.Feet), $"{L.name}, table {k + 1} : mauvais mécanisme"); if (j == t.wax) Assert.IsTrue(g.Seals(tool), $"{L.name}, table {k + 1} : la cire ne prend pas");
                        if (tool.tool == Tool.Plate && tool.s.Runs) { if (!tool.run) Do("démarrer"); for (int w = 0; tool.notch % tool.count != 0 || Mathf.Abs(tool.Make == Make.Spin ? Mathf.DeltaAngle(tool.angle, 0) / 45 : tool.angle - tool.s.right) > .3f; w++) { Assert.Less(w, 1500, "jamais au bon cran"); g.Step(Dt); } }
                        int before = tools[j].notch; Do($"{L.name}, table {k + 1} : souffle"); if (j == t.wax) Assert.AreNotEqual(before, tools[j].notch, "la cire n'a pas figé");
                    }
                    Assert.IsTrue(tools.Where(p => p.tool == Tool.Plate).All(p => p.built), $"{L.name}, table {k + 1} : le chemin ne s'est pas construit"); To(g.Feet.x, -6.3f); var lift = g.Board.Toasters(k); if (lift.Count > 0) { To(lift[0].at.x, -6.3f); while (lift.Any(p => p.clock > 0)) g.Step(Dt); while (!g.Use()) g.Step(Dt); Assert.Greater(lift[0].clock, 0, "le grille-pain ne s'allume pas"); }
                    var path = Stage.Route(L, k, Stage.Around(L, k, secret), q.x, q.y); To(ox + (path[0].x < 0 ? -5.5f : 5.5f), -6.3f); To(ox + (path[0].x < 0 ? -5.5f : 5.5f), -1.8f); To(ox + path[0].x, -1.8f); Go(() => Vector3.forward, () => g.Feet.z > Stage.Lane - .01f, "vers le mur");
                    for (int v = 0; v < path.Count; v++) { var n = path[v]; if (v > 0 && Stage.Leaps(path[v - 1], n) && !g.Won) { Assert.IsTrue(g.Jump(), $"pas de saut vers {n}"); while (g.Hop <= 0) g.Step(Dt); } if (!g.Won) Go(() => new Vector3(Mathf.Clamp((ox + n.x - g.Feet.x) * 12, -1, 1), 0, 0), () => Mathf.RoundToInt((g.Feet.x - ox) / Stage.Dx) == Mathf.RoundToInt(n.x / Stage.Dx) && Mathf.Abs(g.Feet.y - n.y) < .13f && g.Hop == 0, $"sur l'ombre vers {n}"); } front = false; if (start > 0) Debug.Log($"Minuteur {L.name}, table {k + 1} : {g.Clock - start:0.0} s sur {t.time}");
                    if (q.last) { if (k < L.tables.Length - 1) Go(() => Vector3.right, () => g.Feet.x > ox + Stage.Pitch - Stage.Edge && g.Feet.y < .01f, "vers la table suivante"); continue; }
                    float dir = path[0].x > q.x ? 1 : -1; Go(() => new Vector3(dir, 0, 0), () => g.Feet.y < .01f, "redescendre"); Go(() => Vector3.back, () => g.Feet.z < -1.8f, "s'écarter du mur");
                }
            }
            Assert.IsTrue(g.Won, "la tasse n'a pas été atteinte"); Assert.AreEqual(3, g.Sugars);
            for (int k = 0; k < 300; k++) g.Step(Dt); Assert.AreEqual(Mode.Ended, g.Mode); if (i > 0) yield break; var ui = g.GetComponent<Ui>(); Assert.AreEqual(0, ui.Count, "les boutons arrivent après le grand titre"); yield return new WaitForSecondsRealtime(.4f); yield return Shot("fin_titre"); yield return new WaitForSecondsRealtime(3); Assert.AreEqual(3, ui.Count); yield return Shot("fin");
        }

        /// Un robot qui ne sait rien : il suit la flèche, souffle là où elle le demande, saute quand elle passe au-dessus d'un vide. Il doit finir les quatre recettes.
        [UnityTest] public IEnumerator LaFlecheMeneALaTasse([ValueSource(nameof(Ids))] int i)
        {
            yield return Boot(); g.Play(i); g.Invincible = true; g.Step(Dt); int lost = 0, hops = 0, falls = 0, shot = 0, tick = 0; float top = 0; var seen = new HashSet<Guide.Aim>(); var trace = new Queue<string>(); float best = 0; int stuck = 0;
            for (; tick < 60 * 420 && !g.Won; tick++)
            {
                var a = g.Guide; trace.Enqueue($"{a.To} {a.Way.x:0.0},{a.Way.z:0.0} b{a.Edge:0.0} [{g.Feet.x - g.Board.Zone(g.Feet.x) * Stage.Pitch:0.00} {g.Feet.y:0.00}+{g.Hop:0.0} {g.Feet.z:0.00}]"); if (trace.Count > 40) trace.Dequeue(); if (g.Feet.x + g.Feet.y > best) { best = g.Feet.x + g.Feet.y; stuck = 0; } else if (++stuck > 60 * 60) break; if (a.To == Guide.Aim.None) lost++; if (g.Hop > 0 || g.Feet.y > .05f) top = Mathf.Max(top, g.Feet.y); else { if (top > .6f) falls++; top = 0; }
                bool wait = a.To == Guide.Aim.Near && (a.Tool == null || a.Tool.Busy); if (a.To == Guide.Aim.Near && !wait && a.Now) g.Use(); if (a.To == Guide.Aim.Path && a.Edge < .12f && g.Hop == 0 && g.Jump()) hops++;
                g.AutoWalk = a.To is Guide.Aim.None or Guide.Aim.Near ? g.Hop > 0 ? a.Way : Vector3.zero : a.Way; g.Step(Dt);
                if (seen.Add(a.To) && a.To != Guide.Aim.None || a.To == Guide.Aim.Path && a.Edge is < 1 and > .3f && shot++ == 0) { for (int k = 0; k < 14 && a.To != Guide.Aim.Near; k++) { g.AutoWalk = a.Way; g.Step(Dt); } if (a.To == Guide.Aim.Near) for (int k = 0; k < 14; k++) { g.AutoWalk = Vector3.zero; g.Step(Dt); } g.GetComponent<Ui>().Quiet(); g.Rig.Aim(-12, 13); yield return Shot($"fleche{i + 1}_{a.To}{shot}", 1280, 720); }
            }
            Debug.Log($"Flèche {Levels.All[i].name} : {tick / 60f:0} s, {hops} sauts, {falls} retours sur la table, {lost / 60f:0.0} s sans flèche"); Assert.IsTrue(g.Won, $"perdu : flèche {g.Guide.To} vers {g.Guide.Way}, Anis en {g.Feet}, table {g.Board.Zone(g.Feet.x) + 1} : {string.Join(" | ", trace)}"); Assert.AreEqual(0, hops, "aucun saut ne doit être nécessaire");
        }

        /// Les chemins d'ombre n'ont aucun vide : la sortie s'atteint en marchant, sans jamais sauter.
        [Test] public void LesCheminsSontSansVide()
        {
            var bad = new List<string>(); foreach (var L in Levels.All) for (int k = 0; k < L.tables.Length; k++) { var e = Stage.Exit(L.tables[k]); var path = Stage.Route(L, k, Stage.Solved(L, k), e.x, e.y, walk: true); if (path == null) { bad.Add($"{L.name} {k + 1} : sortie hors d'atteinte à pied"); continue; } for (int v = 1; v < path.Count; v++) if (Stage.Leaps(path[v - 1], path[v])) bad.Add($"{L.name} {k + 1} : vide de {path[v - 1]} à {path[v]}"); }
            Assert.IsEmpty(bad, string.Join(" | ", bad));
        }

        /// Mal réglé : l'ombre ne porte pas. Bien réglé : le chemin sort du mur. Déréglé : il rentre, et Anis retombe sans mal.
        [UnityTest] public IEnumerator LeChemin()
        {
            yield return Boot(); g.Play(0); g.Invincible = true; var p = g.Board.plates[0]; Assert.IsFalse(p.built); int planks = 0; g.Board.OnPlank += (_, _) => planks++; g.Goto(0); for (int k = 0; k < 400 && !p.built; k++) { if (g.Board.Near(new Vector3(p.at.x, 0, -6.3f)) == p && !p.Busy) g.Board.Press(p); g.Step(Dt); }
            Assert.IsTrue(p.built); for (int k = 0; k < 90; k++) g.Step(Dt); Assert.AreEqual(p.planks.Length, planks); Assert.IsTrue(p.planks.All(t => t.gameObject.activeSelf && Mathf.Abs(t.localPosition.z) < .001f), "planches mal sorties");
            var path = Stage.Route(g.Board.L, 0, Stage.Solved(g.Board.L, 0), Stage.Exit(g.Board.L.tables[0]).x, 2.3f); var mid = path.Last(v => v.y > .5f && v.y < 1.3f); g.Put(new Vector3(mid.x, mid.y, Stage.Lane)); g.Step(Dt); Assert.Greater(g.Feet.y, .4f, "le chemin ne porte pas"); int lives = g.Lives;
            g.Board.Press(p); for (int k = 0; k < 60 * 4; k++) g.Step(Dt); Assert.IsFalse(p.built, "le chemin doit rentrer"); Assert.AreEqual(0, g.Feet.y, .001f, "Anis reste en l'air"); Assert.AreEqual(lives, g.Lives); Assert.IsFalse(p.planks.Any(t => t.gameObject.activeSelf));
        }

        /// La fourmi voit, prévient, poursuit, perd la trace ; le scarabée charge et sa carapace protège ; la guêpe pique ; bouffée et jet font leur effet.
        [UnityTest] public IEnumerator LesInsectes()
        {
            yield return Boot(); void Run(float s) { for (int k = 0; k < s * 60; k++) g.Step(Dt); } bool Until(System.Func<bool> ok, float s) { for (int k = 0; k < s * 60 && !ok(); k++) g.Step(Dt); return ok(); }
            void Reset() { g.Play(0); g.Step(Dt); } Vector3 V(float x, float z) => new(x, 0, z);
            Reset(); g.Invincible = false; g.Put(V(4, -6.5f)); var ant = g.Spawn(Bug.Ant, V(1, -6.5f), V(6, -6.5f), 0); var pal = g.Spawn(Bug.Ant, V(5, -2), V(6, -2), 0); Assert.IsTrue(Until(() => ant.Mind == Mind.Alert, 1), "la fourmi ne voit pas Anis"); Assert.AreEqual('!', ant.Mark); Assert.AreEqual(Mind.Alert, pal.Mind, "l'autre fourmi n'est pas prévenue"); yield return Near("fourmi_alerte"); Assert.IsTrue(Until(() => ant.Mind == Mind.Chase, 1)); Assert.IsTrue(Until(() => g.Lives == 2, 3), "elle n'attrape pas Anis"); Assert.IsTrue(Until(() => ant.Mind == Mind.Search, .1f));
            Reset(); g.Put(V(-5, -7)); ant = g.Spawn(Bug.Ant, V(1, -6.5f), V(6, -6.5f), 0); Run(1.5f); Assert.AreEqual(Mind.Patrol, ant.Mind, "elle voit dans son dos"); 
            Reset(); g.Put(V(4, -6.5f)); ant = g.Spawn(Bug.Ant, V(1, -6.5f), V(6, -6.5f), 0); Assert.IsTrue(Until(() => ant.Mind == Mind.Chase, 2)); g.Put(V(-6, -7.5f)); Assert.IsTrue(Until(() => ant.Mind == Mind.Search, 6), "elle ne perd jamais la trace"); Assert.IsTrue(Until(() => ant.Mind == Mind.Patrol, 12), "elle ne reprend pas sa ronde");
            Reset(); g.Put(V(4, -6.5f)); ant = g.Spawn(Bug.Ant, V(2.9f, -6.5f), V(6, -6.5f), 0); g.Step(Dt); Assert.IsTrue(g.Blow()); Assert.IsTrue(ant.Down, "la bouffée ne renverse pas"); Run(.6f); Assert.IsFalse(ant.Gone); Assert.IsTrue(g.Jet()); Assert.IsFalse(g.Jet(), "jet sans attendre la pression"); for (int k = 0; k < 8; k++) { g.Step(Dt); yield return new WaitForSeconds(.016f); } yield return Near("jet"); Run(.3f); Assert.IsTrue(ant.Gone, "le jet ne chasse pas la fourmi"); Assert.AreEqual(1, g.Chased); Run(1); Assert.IsFalse(ant.t.gameObject.activeSelf); Assert.AreEqual(3, g.Lives);
            Reset(); g.Put(V(4, -6.5f)); var big = g.Spawn(Bug.Beetle, V(1, -6.5f), V(6, -6.5f), 0); g.Step(Dt); g.Jet(); Run(.5f); Assert.IsFalse(big.Gone, "la carapace ne protège pas"); Assert.IsTrue(Until(() => big.Mind == Mind.Dash, 4), "il ne charge pas"); yield return Near("scarabee"); Assert.IsTrue(Until(() => g.Lives == 2 || big.Mind == Mind.Dizzy, 2)); Run(1.4f); g.Put(big.t.position + V(1.2f, 0)); big.Stun(g.Feet, 3); Assert.IsTrue(big.Soft); g.Step(Dt); Assert.IsTrue(g.Jet()); Run(.4f); Assert.IsTrue(big.Gone, "retourné, il doit partir");
            Reset(); g.Put(V(4, -6.5f)); var fly = g.Spawn(Bug.Wasp, V(1, -6.5f), V(6, -6.5f), 0); Assert.IsTrue(Until(() => fly.Mind == Mind.Alert, 2), "la guêpe ne voit pas"); Run(.4f); yield return Near("guepe"); Assert.IsTrue(Until(() => g.Lives == 2, 2), "elle ne pique pas"); Assert.IsTrue(Until(() => fly.Mind == Mind.Patrol, 6)); g.Put(fly.t.position.x > 3 ? V(fly.t.position.x - 1.5f, -6.5f) : V(fly.t.position.x + 1.5f, -6.5f)); g.Step(Dt); g.Hero.rotation = Quaternion.LookRotation(fly.t.position - g.Feet); Assert.IsTrue(g.Jet()); Run(.4f); Assert.IsTrue(fly.Gone, "le jet ne touche pas la guêpe");
            IEnumerator Near(string n) { var ui = g.GetComponent<Ui>(); ui.Quiet(); Time.timeScale = 0; g.Rig.Aim(-14, 20, true); yield return Shot(n); Time.timeScale = 1; }
        }

        /// Les huit défis, joués avec la vraie marche : fermé tant que rien n'est fait, puis la cloche dorée est atteinte.
        /// Chaque recette cache une surprise qu'on réveille en soufflant deux fois, sans toucher aux énigmes, et qui revient à la partie suivante.
        [UnityTest] public IEnumerator LesSurprises()
        {
            yield return Boot(); int found = Prefs.Found;
            for (int i = 0; i < 4; i++) for (int again = 0; again < 2; again++)
            {
                g.Play(i); g.Invincible = true; g.Step(Dt); var s = g.Secret; string at = Levels.All[i].name; Assert.IsNotNull(s, at + " : pas de surprise"); g.Put(new Vector3(s.At.x + 1, 0, -7.4f)); g.Step(Dt);
                for (int k = 0; k < 240 && Stage.Flat(g.Feet, new Vector3(s.At.x + .75f, 0, -8)) > .05f; k++) { g.AutoWalk = Vector3.ClampMagnitude((new Vector3(s.At.x + .75f, 0, -8) - g.Feet) * 6, 1); g.Step(Dt); } g.AutoWalk = Vector3.zero; Assert.IsNull(g.Board.Near(g.Feet), at + " : un plateau est trop près");
                int[] Still() => g.Board.tools.Where(p => !p.run).Select(p => p.notch).ToArray(); /* le présentoir tourne seul */ var before = Still(); Assert.IsTrue(g.Blow()); Assert.IsFalse(s.Done, at + " : trop facile"); for (int k = 0; k < 60; k++) g.Step(Dt); if (again == 0) { g.GetComponent<Ui>().Quiet(); g.Rig.Aim(-8, 20); yield return Shot($"surprise{i + 1}_a", 1280, 720); }
                Assert.IsTrue(g.Blow()); Assert.IsTrue(s.Done, at + " : rien ne se passe"); for (int k = 0; k < 100; k++) g.Step(Dt); if (again == 0) { yield return Shot($"surprise{i + 1}_b", 1280, 720); } for (int k = 0; k < 700; k++) g.Step(Dt); CollectionAssert.AreEqual(before, Still(), at + " : l'énigme a bougé");
            }
            Assert.AreEqual(found, Prefs.Found, "les essais ne touchent pas à la partie"); g.Play(0); g.Wear(true); g.GetComponent<Ui>().Quiet(); g.Step(Dt); yield return Shot("couronne", 1280, 720); g.Wear(Prefs.Found >= Surprise.Count);
        }
        [UnityTest] public IEnumerator LesDefis()
        {
            yield return Boot(); var log = "";
            for (int i = 0; i < 4; i++) for (int n = 0; ; n++)
            {
                g.Play(i); g.Invincible = true; g.Step(Dt); if (n >= g.Board.gadgets.Count) { Assert.AreEqual(2, n, "deux défis par recette"); break; }
                var d = g.Board.gadgets[n]; float ox = d.table * Stage.Pitch; string at = $"{Levels.All[i].name}, {d.kind}"; g.Goto(d.table); g.Step(Dt);
                bool Walk(float x, float s) { float way = Mathf.Sign(x + ox - g.Feet.x); for (int k = 0; k < s * 60 && (x + ox - g.Feet.x) * way > .02f && !d.won; k++) { g.AutoWalk = Vector3.right * way; g.Step(Dt); } g.AutoWalk = Vector3.zero; return d.won || (x + ox - g.Feet.x) * way <= .03f; }
                void Rest(float s) { g.AutoWalk = Vector3.zero; for (int k = 0; k < s * 60; k++) g.Step(Dt); }
                void Blow(string why) { Assert.AreSame(d, g.Board.Trick(g.Feet), $"{at} : {why}, défi hors de portée en {g.Feet}"); int before = d.notch; for (int k = 0; k < 100 && !g.Blow(); k++) g.Step(Dt); if (d.kind is not (Trick.Mist or Trick.Music)) { Assert.AreNotEqual(before, d.notch, $"{at} : {why}, la bouffée va ailleurs"); Rest(1.2f); } }
                void To(float x, float z) { for (int k = 0; k < 600 && Stage.Flat(g.Feet, new Vector3(x + ox, 0, z)) > .05f; k++) { g.AutoWalk = Vector3.ClampMagnitude(new Vector3(x + ox - g.Feet.x, 0, z - g.Feet.z) * 8, 1); g.Step(Dt); } g.AutoWalk = Vector3.zero; }
                void Foot() { g.Put(new Vector3(ox + d.ledges[0].a - .5f, 0, Stage.Lane)); g.Step(Dt); }
                IEnumerator Photo() { g.GetComponent<Ui>().Quiet(); g.Rig.Aim(-8, 20); yield return Shot($"defi{i + 1}_{d.kind}", 960, 540); }
                int lives = g.Lives; float x1 = d.prize.x - ox;
                switch (d.kind)
                {
                    case Trick.Jelly: yield return Photo(); g.Put(new Vector3(d.at.x - 1, 0, d.at.z)); Walk(d.at.x - ox, 2); Rest(1.5f); Assert.Greater(g.Feet.y, 1, at + " : la gelée ne lance pas"); Walk(x1, 3); break;
                    case Trick.Music: Foot(); Walk(x1, 6); Assert.IsFalse(d.won, at + " : ouvert sans rien faire"); g.Put(new Vector3(d.at.x, 0, d.at.z - 1.2f)); g.Step(Dt); Blow("remonter"); Rest(1.2f); yield return Photo(); To(2.6f, -5); To(2.4f, -2); To(d.ledges[0].a - .5f, Stage.Lane); Assert.Greater(d.clock, 3, at + " : trop court"); Walk(x1, 6); break;
                    case Trick.Mill: Foot(); Walk(x1, 6); Assert.IsFalse(d.won, at + " : ouvert sans rien faire"); g.Put(new Vector3(d.at.x, 0, d.at.z - 1.2f)); g.Step(Dt); for (int j = 0; j < 4; j++) Blow("tour de moulin"); Rest(1); yield return Photo(); Foot(); Walk(x1, 6); break;
                    case Trick.Mist: Foot(); Walk(4.15f, 6); Assert.Greater(g.Feet.y, .9f, at + " : pas en haut"); Blow("au bord"); Rest(.5f); yield return Photo(); Walk(x1, 5); break;
                    case Trick.Ladle: Foot(); Walk(3.4f, 6); Assert.Greater(g.Feet.y, .9f, at + " : pas en haut"); var m = d.ledges.First(l => l.b - l.a > .8f && l.b - l.a < .85f); for (int k = 0; k < 900 && m.a > 3.56f; k++) g.Step(Dt); yield return Photo(); Walk(m.a + .4f, 1); for (int k = 0; k < 900 && m.b < 5.74f; k++) { g.AutoWalk = Vector3.right * Mathf.Clamp(((m.a + m.b) / 2 + .15f + ox - g.Feet.x) * 4, -1, 1); g.Step(Dt); } Assert.Greater(g.Feet.y, .9f, at + " : tombée de la louche"); Walk(x1, 3); break;
                    case Trick.Ice: Foot(); Walk(x1, 4); Assert.IsFalse(d.won, at + " : ouvert sans rien faire"); for (int j = 0; j < 2; j++) { g.Put(d.at + new Vector3(0, 0, -1.8f)); g.Hero.rotation = Quaternion.identity; g.Step(Dt); Assert.IsTrue(g.Jet()); Assert.AreEqual(j + 1, d.notch, at + " : le jet ne fond pas la glace"); Rest(1.8f); } yield return Photo(); Foot(); Walk(x1, 6); break;
                    case Trick.Skimmer: yield return Photo(); g.Put(d.at + new Vector3(-.35f, 0, 0)); Assert.IsTrue(d.Hides(g.Feet), at + " : l'ombre ne cache pas"); g.Put(new Vector3(d.at.x - 2, 0, d.at.z)); Walk(x1, 4); break;
                    case Trick.Lamps: Foot(); Rest(1.2f); Walk(4.6f, 6); Assert.Greater(g.Feet.y, .9f, at + " : la lampe orange ne suffit pas"); Blow("sur le palier"); yield return Photo(); Walk(x1, 5); break;
                }
                g.Step(Dt); Assert.IsTrue(d.won, $"{at} : cloche hors d'atteinte, Anis en {g.Feet - Vector3.right * ox}"); Assert.AreEqual(lives + 1, g.Lives, at); log += $" {d.kind}";
            }
            Debug.Log("Défis :" + log);
        }

        /// Le saut passe par-dessus une fourmi et la renverse ; la souris prend trois éclats, sans blesser, et on peut les reprendre.
        [UnityTest] public IEnumerator LeSautEtLaSouris()
        {
            yield return Boot(); g.Play(0); g.Step(Dt); void Run(float s) { for (int k = 0; k < s * 60; k++) g.Step(Dt); }
            Assert.IsTrue(g.Jump()); float top = 0; for (int k = 0; k < 90; k++) { g.Step(Dt); top = Mathf.Max(top, g.Hop); if (k == 18) { g.GetComponent<Ui>().Quiet(); g.Rig.Aim(-14, 14, true); yield return Shot("saut"); } } Assert.That(top, Is.InRange(.55f, .85f)); Assert.AreEqual(0, g.Hop, "elle ne retombe pas"); Assert.AreEqual(3, g.Lives);
            g.Invincible = true; g.Put(new Vector3(4, 0, -6.5f)); var ant = g.Spawn(Bug.Ant, new Vector3(4.5f, 0, -6.5f), new Vector3(4.6f, 0, -6.5f), 0); Assert.IsTrue(g.Jump()); Run(.8f); Assert.IsTrue(ant.Down, "le saut ne renverse pas la fourmi");
            g.Play(0); g.Invincible = false; g.Step(Dt); foreach (var f in g.Board.L.flakes.Take(4)) { g.Put(f); g.Step(Dt); } int had = g.Flakes; Assert.GreaterOrEqual(had, 3); Run(1); g.Put(new Vector3(4, 0, -6.5f)); g.Step(Dt); g.Spawn(Bug.Mouse, new Vector3(1.6f, 0, -6.5f), new Vector3(6, 0, -6.5f), 0); g.GetComponent<Ui>().Quiet(); Run(.4f); g.Rig.Aim(-14, 20, true); yield return Shot("souris");
            for (int k = 0; k < 400 && g.Flakes == had; k++) g.Step(Dt); Assert.AreEqual(had - 3, g.Flakes, "la souris ne vole pas"); Assert.AreEqual(3, g.Lives, "la souris blesse"); foreach (var f in g.Board.L.flakes.Take(4)) { g.Put(f); g.Step(Dt); } Assert.AreEqual(had, g.Flakes, "les éclats volés ne se reprennent pas");
        }

        /// Une image de chaque table, avant et après, et la construction en cours.
        [UnityTest] public IEnumerator Mecaniques()
        {
            yield return Boot(); var rig = Object.FindAnyObjectByType<CameraRig>(); g.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
            for (int i = 0; i < 4; i++) for (int k = 0; k < Levels.All[i].tables.Length; k++)
            {
                g.Play(i); g.Invincible = true; g.Goto(k); for (int n = 0; n < 200; n++) g.Step(Dt); rig.Aim(-8, 20); yield return Shot($"meca{i + 1}{k + 1}_avant", 960, 540); g.Board.Solve(k); int w = 0; while (!g.Board.plates.Where(p => p.table == k).All(p => p.built) && w++ < 600) g.Step(Dt); for (int n = 0; n < 34; n++) g.Step(Dt); if (k == 0) yield return Shot($"meca{i + 1}{k + 1}_pendant", 960, 540); for (int n = 0; n < 120; n++) g.Step(Dt); yield return Shot($"meca{i + 1}{k + 1}_apres", 960, 540);
            }
        }

        [UnityTest] public IEnumerator TroisChocsFontPerdrePuisOnRecommence()
        {
            yield return Boot(); g.Play(1); for (int k = 0; k < 3; k++) { g.Hurt(); for (int i = 0; i < 130; i++) g.Step(Dt); }
            Assert.AreEqual(0, g.Lives); Assert.AreEqual(Mode.Ended, g.Mode); g.Play(1); Assert.AreEqual(3, g.Lives); Assert.AreEqual(Mode.Playing, g.Mode); Assert.AreEqual(0, g.Sugars);
        }

        [UnityTest] public IEnumerator Captures()
        {
            yield return Boot(); var rig = Object.FindAnyObjectByType<CameraRig>(); var ui = g.GetComponent<Ui>(); yield return Shot("titre"); ui.Move(0, 1); ui.Move(0, 1); for (int k = 0; k < 60; k++) g.Step(Dt); yield return Shot("titre3"); while (ui.Selected != 0) ui.Move(0, 1); yield return Shot("titre_21-9", 1680, 720); yield return Shot("titre_16-10", 1152, 720);
            g.OpenMap(); for (int k = 0; k < 46; k++) g.Step(Dt); rig.Snap(); yield return Shot("livre_ouvre"); while (g.Map.Selected > 0) g.Map.Go(-1); for (int k = 0; k < 400; k++) g.Step(Dt); rig.Snap(); ui.Refresh(); yield return Shot("carte"); Save("planche", (RenderTexture)ui.SheetTexture); g.Map.Go(1); for (int k = 0; k < 17; k++) g.Step(Dt); yield return Shot("page_tourne"); for (int k = 0; k < 60; k++) g.Step(Dt); g.Map.Go(-1); for (int k = 0; k < 60; k++) g.Step(Dt); g.Map.Go(1); for (int k = 0; k < 75; k++) { g.Step(Dt); if (k % 8 == 0) yield return null; } rig.Snap(); ui.Refresh(); yield return Shot("carte2", 1680, 720); g.Map.Go(1); for (int k = 0; k < 75; k++) g.Step(Dt); g.Map.Go(1); for (int k = 0; k < 75; k++) g.Step(Dt); rig.Snap(); ui.Refresh(); yield return Shot("carte4");
            for (int i = 0; i < 4; i++) { g.Play(i); g.Step(Dt); rig.Aim(-12, 13); if (i > 0) yield return new WaitForSecondsRealtime(4.4f); yield return Shot("niveau" + (i + 1)); }
            yield return Photos();
            // la solution de la première table, puis Anis à mi-hauteur sur son ombre
            void Solve() { g.Board.Solve(); for (int k = 0; k < 300; k++) g.Step(Dt); }
            void Climb(int steps) { g.AutoWalk = new Vector3(-.35f, 0, .94f); for (int k = 0; k < 900 && g.Feet.z < Stage.Lane - .01f; k++) g.Step(Dt); g.AutoWalk = Vector3.right; for (int k = 0; k < steps; k++) g.Step(Dt); g.AutoWalk = Vector3.zero; for (int k = 0; k < 20; k++) g.Step(Dt); }
            g.Play(0); g.Invincible = true; Solve(); rig.Aim(-12, 13); yield return Shot("solution1"); Climb(70); rig.Aim(-12, 13); yield return Shot("sur_ombre"); rig.Aim(-28, 12, true); yield return Shot("sur_ombre_proche");
            g.Play(3); Solve(); rig.Aim(0, 12); yield return new WaitForSecondsRealtime(4.4f); yield return Shot("solution4");
            g.Pause(true); yield return Shot("pause", 1152, 720); ui.Move(0, 2); ui.Press(); yield return Shot("options"); ui.Back(); g.Pause(false); g.Menu(); ui.Move(0, 1); while (ui.Selected != 4) ui.Move(0, 1); ui.Press(); yield return Shot("options_titre"); ui.Back();
        }

        /// Icônes des compteurs, photographiées sur les vrais modèles (Resources/Icones). À relancer si les modèles changent.
        [UnityTest, Explicit] public IEnumerator Icones()
        {
            yield return Boot(); var set = Models.Node("Studio", null, new Vector3(0, 60, 0)); var cam = new GameObject("Photo").AddComponent<Camera>(); cam.transform.SetParent(set); cam.fieldOfView = 24; cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .1f; cam.enabled = false;
            foreach (var n in new[] { "anis", "sucre", "eclat", "cloche" })
            {
                var o = Models.Node(n, set); ParticleSystem fx = null; if (n == "anis") { var t = Models.Anis(o); t.root.localRotation = Quaternion.Euler(0, 142, 0); t.root.localPosition = new Vector3(-.12f, -.42f, 0); t.root.localScale = Vector3.one * 1.25f; t.lid.localPosition += Vector3.up * .05f; t.lid.localRotation = Quaternion.Euler(0, 0, 8); fx = g.transform.Find("Vapeur").GetComponent<ParticleSystem>(); var list = new List<ParticleSystem.Particle>(); var tip = o.InverseTransformPoint(t.body.TransformPoint(new Vector3(0, .62f, .6f))); Random.InitState(4); for (int k = 0; k < 7; k++) list.Add(new ParticleSystem.Particle { position = o.position + tip + new Vector3(.04f + Mathf.Sin(k * .9f) * .06f, k * .07f, 0), startSize = .22f + k * .05f, startLifetime = 1, remainingLifetime = .8f, startColor = new Color(1, 1, 1, .8f), rotation = k * 70, randomSeed = (uint)k }); fx.SetParticles(list.ToArray()); fx.Pause(); }
                else if (n == "cloche") { var t = Gadget.Bell(o, new Vector3(0, -.42f, 0)); t.localScale = Vector3.one * 2.1f; t.localRotation = Quaternion.Euler(0, 0, 8); } else if (n == "sucre") { var t = Models.Sugar(o); t.localRotation = Quaternion.Euler(0, 38, 0); t.localScale = Vector3.one * 2.5f; } else { var t = Models.Part(o, Shapes.Nugget, Art.Nugget, default, new Vector3(.45f, .36f, .52f)); }
                cam.transform.localPosition = Quaternion.Euler(n == "anis" ? 8 : 26, 0, 0) * Vector3.back * (n == "anis" ? 3.35f : n == "sucre" ? 3.05f : 3.7f); cam.transform.LookAt(o.position + (n == "anis" ? Vector3.up * .1f : Vector3.zero)); var rt = new RenderTexture(512, 512, 24); cam.targetTexture = rt; var shots = new Color[2][];
                for (int k = 0; k < 2; k++) { cam.backgroundColor = k == 0 ? Color.black : Color.white; cam.enabled = true; for (int w = 0; w < 5; w++) yield return null; cam.enabled = false; RenderTexture.active = rt; var t = new Texture2D(512, 512, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); t.Apply(); RenderTexture.active = null; shots[k] = t.GetPixels(); }
                // transparence déduite des deux fonds, puis liseré blanc et brun autour de la silhouette
                var c = new Color[512 * 512]; var al = new float[512 * 512]; for (int k = 0; k < c.Length; k++) { float a = al[k] = Mathf.Clamp01(1 - (shots[1][k].g - shots[0][k].g)); c[k] = a > .004f ? shots[0][k] / a : Color.clear; } float Near(int k, int r) { int x = k % 512, y = k / 512; float m = 0; for (int j = 0; j < 20; j++) { float an = j * Mathf.PI / 10; for (int q = 1; q <= 2; q++) { int u = x + (int)(Mathf.Cos(an) * r * q / 2), v = y + (int)(Mathf.Sin(an) * r * q / 2); if (u >= 0 && u < 512 && v >= 0 && v < 512) m = Mathf.Max(m, al[v * 512 + u] > .93f ? 1 : 0); } } return m; }
                if (n == "sucre") for (int k = 0; k < c.Length; k++) { float l = c[k].grayscale; c[k] = Color.Lerp(c[k], new Color(l, l, l * 1.02f), .7f) * 1.22f; c[k].a = 1; } var brown = Palette.Hex("3A241B"); var res = new Color[c.Length]; for (int k = 0; k < c.Length; k++) { float rim = Near(k, 9); var q = Color.Lerp(Color.white, Color.Lerp(brown, c[k], al[k]), rim); q.a = Mathf.Max(al[k], rim); res[k] = q; }
                var png = new Texture2D(512, 512, TextureFormat.RGBA32, false); png.SetPixels(res); png.Apply(); Directory.CreateDirectory("Assets/PetiteVapeur/Resources/Icones"); File.WriteAllBytes($"Assets/PetiteVapeur/Resources/Icones/{n}.png", png.EncodeToPNG()); Object.Destroy(o.gameObject); if (fx) { fx.Clear(); fx.Play(); }
            }
        }

        /// Pièces d'interface en volume (Resources/Relief) : lettres, porcelaine, filet doré et icônes, photographiées sur les vrais modèles.
        [UnityTest, Explicit] public IEnumerator PhotosDeRelief()
        {
            const string D = "Assets/PetiteVapeur/Resources/Relief/"; Directory.CreateDirectory(D); yield return Boot(); var set = Models.Node("Studio", null, new Vector3(0, 60, 0)); var cam = new GameObject("Photo").AddComponent<Camera>(); cam.transform.SetParent(set); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .1f; cam.enabled = false; Color[] got = null;
            Material Mat(string c, float shine) { var m = new Material(Art.Porcelain) { color = Palette.Hex(c) }; m.SetTexture("_BumpMap", null); m.SetTexture("_BaseMap", null); m.SetFloat("_Smoothness", shine); return m; } Material white = Mat("F4F4F4", .5f), red = Mat("C8281E", .75f), blue = Mat("1E63B8", .75f);
            // photo détourée, vue légèrement par-dessous pour montrer l'épaisseur ; big : deux fois plus fin, puis réduit
            IEnumerator Take(int z, float size, float pitch, float yaw)
            {
                var q = Quaternion.Euler(pitch, yaw, 0); cam.transform.SetPositionAndRotation(set.position - q * Vector3.forward * 8, q); cam.orthographicSize = size / 2; var rt = new RenderTexture(z, z, 24) { antiAliasing = 8 }; cam.targetTexture = rt; var two = new Color[2][];
                for (int k = 0; k < 2; k++) { cam.backgroundColor = k == 0 ? Color.black : Color.white; cam.enabled = true; for (int w = 0; w < 3; w++) yield return null; cam.enabled = false; RenderTexture.active = rt; var t = new Texture2D(z, z, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, z, z), 0, 0); RenderTexture.active = null; two[k] = t.GetPixels(); Object.Destroy(t); }
                cam.targetTexture = null; rt.Release(); got = new Color[z * z]; for (int k = 0; k < got.Length; k++) { float al = Mathf.Clamp01(1 - (two[1][k].g - two[0][k].g)); if (al > .985f) al = 1; var e = al > .02f ? two[0][k] / al : Color.gray; e.a = al > .02f ? al : 0; got[k] = e; }
            }
            // en gris clair, pour que la teinte donnée par l'interface soit exacte sur les faces
            void Plain(Color[] c) { var l = c.Where(p => p.a > .9f).Select(p => p.grayscale).OrderBy(p => p).ToArray(); if (l.Length == 0) return; float top = l[(int)(l.Length * .85f)]; for (int k = 0; k < c.Length; k++) { float g = Mathf.Clamp01(c[k].a < .02f ? .5f : c[k].grayscale / top); c[k] = new Color(g, g, g, c[k].a); } }
            void Png(string n, int z, Color[] c) { var t = new Texture2D(z, z, TextureFormat.RGBA32, false); t.SetPixels(c); t.Apply(); File.WriteAllBytes(D + n + ".png", t.EncodeToPNG()); Object.Destroy(t); }
            const int Z = 256; var sheet = new Color[Z * Relief.Side * Z * Relief.Side]; for (int k = 0; k < sheet.Length; k++) sheet[k] = new Color(.5f, .5f, .5f, 0);
            for (int i = 0; i < Relief.Order.Length; i++) { var o = Models.Node("Lettre", set); Logo.Glyph(o, Relief.Order[i], 1, .2f, 0, white, white); yield return Take(Z, Relief.Cell, -17, 13); Plain(got); int x = i % Relief.Side * Z, y = (Relief.Side - 1 - i / Relief.Side) * Z; for (int k = 0; k < got.Length; k++) sheet[(y + k / Z) * Z * Relief.Side + x + k % Z] = got[k]; Object.Destroy(o.gameObject); yield return null; }
            Png("lettres", Z * Relief.Side, sheet);
            { var o = Models.Node("Porcelaine", set); Logo.Disc(o, 1, .22f, .17f, white); yield return Take(512, 2.04f, -10, 0); Plain(got); Png("porcelaine", 512, got); Object.Destroy(o.gameObject); yield return null; }
            { var o = Models.Node("Filet", set); Logo.Ring(o, .95f, .042f, Art.Brass); yield return Take(512, 2.04f, 0, 0); Png("filet", 512, got); Object.Destroy(o.gameObject); yield return null; }
            foreach (var n in new[] { "saut", "bouffee", "jet", "fleche", "montre", "fourmi", "curseur" })
            {
                var o = Models.Node(n, set); float size = 2.1f, pitch = 6, yaw = 0; Transform Ball(Vector3 p, float r, Material m) => Models.Part(o, Shapes.Ball, m, p, Vector3.one * r); Transform Pot(Vector3 p, float turn, float roll, float k) { var t = Models.Anis(o); t.root.localPosition = p; t.root.localRotation = Quaternion.Euler(0, 0, roll) * Quaternion.Euler(0, turn, 0); t.root.localScale = Vector3.one * k; return t.root; }
                if (n == "saut") { Pot(new Vector3(0, -.22f, 0), 130, 8, 1.4f); for (int k = 0; k < 2; k++) { var a = Models.Node("Chevron", o, new Vector3(0, -.45f - k * .32f, 0)); Logo.Cut(a, new[] { new Vector2(0, .16f), new Vector2(-.46f, -.08f), new Vector2(-.46f, -.24f), new Vector2(0, 0), new Vector2(.46f, -.24f), new Vector2(.46f, -.08f) }, 1, .16f, 0, blue, blue); } }
                else if (n == "bouffee") { Pot(new Vector3(0, -.5f, 0), 142, 0, 1.25f); for (int k = 0; k < 11; k++) { float a = k * Mathf.PI * 2 / 11; Ball(new Vector3(Mathf.Cos(a) * .84f, Mathf.Sin(a) * .84f, .5f), .19f + k % 3 * .03f, white); } }
                else if (n == "jet") { Pot(new Vector3(-.42f, -.55f, 0), 100, 0, 1.25f); for (int k = 0; k < 7; k++) Ball(new Vector3(.36f + k * .08f, .2f + k * .035f + Mathf.Sin(k * 1.9f) * .05f, -.1f), .06f + k * .026f, white); }
                else if (n == "curseur") { size = 1.65f; pitch = -14; yaw = 12; var c = new[] { new Vector2(0, 1), new Vector2(0, .08f), new Vector2(.22f, .27f), new Vector2(.36f, -.06f), new Vector2(.56f, .03f), new Vector2(.42f, .35f), new Vector2(.7f, .37f) }.Select(p => p - new Vector2(.33f, .47f)).ToArray(); Logo.Cut(o, c, 1, .2f, .085f, Mat("FFF3D2", .6f), red); }
                else if (n == "fleche") { size = 1.5f; pitch = -15; yaw = 10; foreach (int s in new[] { -1, 1 }) Models.Part(o, Shapes.Tube(.13f, .13f, new Vector3(.26f, 0, 0), new Vector3(-.2f, s * .42f, 0)), red, default, Vector3.one); Ball(new Vector3(.26f, 0, 0), .13f, red); foreach (int s in new[] { -1, 1 }) Ball(new Vector3(-.2f, s * .42f, 0), .13f, red); }
                else if (n == "montre") { size = 2.3f; pitch = -8; yaw = 12; Logo.Disc(o, .8f, .3f, .12f, Art.Brass); var f = Models.Node("Cadran", o, new Vector3(0, 0, -.27f)); Logo.Disc(f, .64f, .06f, .03f, white); for (int k = 0; k < 12; k++) Ball(new Vector3(Mathf.Sin(k * Mathf.PI / 6) * .52f, Mathf.Cos(k * Mathf.PI / 6) * .52f, -.33f), k % 3 == 0 ? .055f : .032f, blue); foreach (var (a, l) in new[] { (0f, .42f), (115f, .3f) }) Models.Part(o, Shapes.Tube(.045f, .03f, new Vector3(0, 0, -.38f), Quaternion.Euler(0, 0, -a) * Vector3.up * l + Vector3.back * .38f), red, default, Vector3.one); Ball(new Vector3(0, .98f, -.1f), .15f, Art.Brass); }
                else { var a = Models.Ant(o, out _); a.localRotation = Quaternion.Euler(0, 125, 0); var b = new Bounds(a.position, Vector3.zero); foreach (var r in o.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); o.localPosition = set.position - b.center + o.localPosition; size = Mathf.Max(b.size.x, b.size.y) * 1.1f; pitch = 14; }
                yield return Take(256, size, pitch, yaw); if (n == "curseur") { int best = 0; for (int k = 0; k < got.Length; k++) if (got[k].a > .5f && k / 256 - k % 256 > best / 256 - best % 256) best = k; Debug.Log($"Pointe du curseur : {best % 256 / 256f:0.000} {1 - best / 256 / 256f:0.000}"); } Png(n, 256, got); Object.Destroy(o.gameObject); yield return null;
            }
        }

        /// Images de l'écran de chargement (Resources/Chargement) : quatre murs et une table qui se répètent sans couture, et les trois coureurs détourés. À relancer si les modèles changent.
        [UnityTest, Explicit] public IEnumerator PhotosDeChargement()
        {
            const string D = "Assets/PetiteVapeur/Resources/Chargement/"; Directory.CreateDirectory(D); yield return Boot(); var cam = Camera.main; var doc = g.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement; doc.style.display = UnityEngine.UIElements.DisplayStyle.None; if (Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>().profile.TryGet(out UnityEngine.Rendering.Universal.DepthOfField dof)) dof.active = false;
            // une photo un peu trop large, dont le bord droit se fond dans le bord gauche
            IEnumerator Strip(string n, float period, int w, int h, int blur, bool white = false)
            {
                int o = w / 10; cam.ResetProjectionMatrix(); cam.orthographic = true; cam.orthographicSize = period * h / w / 2; yield return Shot("bande", w + o, h); var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes("Logs/captures/bande.png")); var p = t.GetPixels(); var c = new Color[w * h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) c[y * w + x] = x < o ? Color.Lerp(p[y * (w + o) + x + w], p[y * (w + o) + x], x / (float)o) : p[y * (w + o) + x];
                for (int pass = 0; pass < (blur > 0 ? 2 : 0); pass++) { var q = new Color[c.Length]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var s = Color.clear; for (int k = -blur; k <= blur; k++) s += c[y * w + (x + k + w) % w]; q[y * w + x] = s / (blur * 2 + 1); } for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var s = Color.clear; for (int k = -blur; k <= blur; k++) s += q[Mathf.Clamp(y + k, 0, h - 1) * w + x]; c[y * w + x] = s / (blur * 2 + 1); } }
                if (white) { /* la teinte la plus courante, celle des carreaux, devient un blanc neutre */ float Mid(System.Func<Color, float> f) => c.Select(f).OrderBy(v => v).ElementAt(c.Length / 2); float a = .9f / Mid(v => v.r), b = .905f / Mid(v => v.g), d = .9f / Mid(v => v.b); for (int k = 0; k < c.Length; k++) c[k] = new Color(c[k].r * a, c[k].g * b, c[k].b * d); } var r = new Texture2D(w, h, TextureFormat.RGB24, false); r.SetPixels(c); r.Apply(); File.WriteAllBytes(D + n + ".png", r.EncodeToPNG()); cam.orthographic = false;
            }
            for (int i = 0; i < 4; i++)
            {
                g.Play(i); g.Invincible = true; g.Step(Dt); Art.Tiles.color = Color.white; g.transform.Find("Anis").gameObject.SetActive(false); g.transform.Find(Levels.All[i].name).gameObject.SetActive(false); foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name is "Lampe" or "Rail de la lampe" or "Premier plan") foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;
                cam.transform.SetPositionAndRotation(new Vector3(Stage.Pitch + .8f, 4, -5), Quaternion.identity); yield return Strip("mur" + (i + 1), 16, 2048, 1024, 2, true); // 16 : un nombre entier de carreaux
            }
            g.Play(0); g.Step(Dt); var set = Models.Node("Course", null, new Vector3(0, 60, 0)); const float P = 10, Tilt = 22; Kitchen.Block(set, Art.Wood, new Vector3(0, -.2f, -3.4f), new Vector3(P * 3.4f, .4f, 7.4f), .05f, 5);
            for (int k = -1; k <= 1; k++)
            {
                float x = k * P; void Turn(Transform t, float yaw) => t.localRotation = Quaternion.Euler(0, yaw, 0); Vector3 V(float a, float z) => new(x + a, 0, z); Food.Dish(set, V(-3.7f, -1.35f), .62f); Food.Croissant(set, V(-3.7f, -1.35f) + Vector3.up * .1f, 20, .8f); Food.Tomato(set, V(-1.9f, -1.7f)); Food.Tomato(set, V(-1.4f, -1.95f), .2f); Food.Cupcake(set, V(.7f, -2.1f), "F7B3C8"); Food.Macaron(set, V(1.45f, -1.2f), 1); Food.Macaron(set, V(1.95f, -1.45f), 3); Food.Candle(set, V(3.6f, -2), .3f); Food.Candle(set, V(4.15f, -2.2f), .2f, "8E1A22");
                for (int q = 0; q < 3; q++) { var s = Models.Sugar(set); s.localPosition = V(-2.2f + q * .62f, -5.9f + q % 2 * .3f) + Vector3.up * .16f; Turn(s, 20 + q * 37); } for (int q = 0; q < 3; q++) Models.Part(set, Shapes.Nugget, Art.Nugget, V(2.2f + q * .7f, -5.8f - q % 2 * .25f) + Vector3.up * .1f, new Vector3(.13f, .1f, .15f));
            }
            var look = Quaternion.Euler(Tilt, 0, 0); cam.transform.SetPositionAndRotation(set.position + new Vector3(P * .05f, 0, -P / 8 / Mathf.Sin(Tilt * Mathf.Deg2Rad)) - look * Vector3.forward * 12, look); yield return Strip("table", P, 2048, 512, 0); Object.Destroy(set.gameObject);
            // les coureurs, vus de côté, photographiés sur noir puis sur blanc
            set = Models.Node("Studio", null, new Vector3(0, 60, 0)); var eye = new GameObject("Photo").AddComponent<Camera>(); eye.transform.SetParent(set); eye.clearFlags = CameraClearFlags.SolidColor; eye.orthographic = true; eye.nearClipPlane = .1f; eye.enabled = false; const int Z = 512; var rt = new RenderTexture(Z, Z, 24) { antiAliasing = 8 };
            foreach (var n in new[] { "anis", "fourmi", "souris" })
            {
                var o = Models.Node(n, set); System.Action<float> pose; Transform body; Quaternion[] rest; Transform[] legs;
                if (n == "anis") { var t = Models.Anis(o); body = t.root; body.localRotation = Quaternion.Euler(0, 112, 0); var rig = new TeapotRig(t); rig.Reset(); float cycle = 2 * Mathf.PI / (14.5f * 1.45f), gone = 0; pose = u => { float to = (u + 12) * cycle; while (gone < to - 1e-5f) { float d = Mathf.Min(cycle / 64, to - gone); rig.Tick(d, 1.45f, 0, 0, 0); gone += d; } body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2)) * .05f; }; }
                else if (n == "fourmi") { body = Models.Ant(o, out legs); rest = legs.Select(l => l.localRotation).ToArray(); var ls = legs; pose = u => { float w0 = u * Mathf.PI * 2; body.localPosition = Vector3.up * (.015f + Mathf.Abs(Mathf.Sin(w0)) * .02f); body.localRotation = Quaternion.Euler(-7 + Mathf.Sin(w0 * 2) * 2, 106, 0); for (int k = 0; k < ls.Length; k++) { float w = w0 + (k % 2 == 0 ? 0 : Mathf.PI); ls[k].localRotation = Quaternion.Euler(0, Mathf.Sin(w) * 24, 0) * rest[k] * Quaternion.Euler(-Mathf.Max(0, Mathf.Cos(w)) * 16, 0, 0); } }; }
                else { body = Models.Mouse(o, out legs); rest = null; var ls = legs; pose = u => { float w0 = u * Mathf.PI * 2; body.localPosition = Vector3.up * (.02f + Mathf.Max(0, Mathf.Sin(w0)) * .07f); body.localRotation = Quaternion.Euler(Mathf.Cos(w0) * -8, 108, 0); for (int k = 0; k < 4; k++) ls[k].localRotation = Quaternion.Euler(Mathf.Sin(w0 + (k < 2 ? 0 : Mathf.PI * .8f) + k % 2 * .35f) * 46, 0, 0); }; }
                pose(0); yield return null; var b = new Bounds(body.position, Vector3.zero); foreach (var r in o.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); float size = Mathf.Max(b.size.x, b.size.y) * 1.14f; eye.orthographicSize = size / 2; eye.targetTexture = rt; var q = Quaternion.Euler(7, 0, 0); eye.transform.SetPositionAndRotation(new Vector3(b.center.x, set.position.y + size * (.5f - Loading.Foot), set.position.z) - q * Vector3.forward * 6, q);
                var atlas = new Texture2D(Z * 4, Z * 4, TextureFormat.RGBA32, false); for (int f = 0; f < Loading.Frames; f++)
                {
                    pose(f / (float)Loading.Frames); var two = new Color[2][]; for (int k = 0; k < 2; k++) { eye.backgroundColor = k == 0 ? Color.black : Color.white; eye.enabled = true; yield return null; yield return null; eye.enabled = false; RenderTexture.active = rt; var t = new Texture2D(Z, Z, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, Z, Z), 0, 0); RenderTexture.active = null; two[k] = t.GetPixels(); Object.Destroy(t); }
                    var c = new Color[Z * Z]; for (int k = 0; k < c.Length; k++) { float al = Mathf.Clamp01(1 - (two[1][k].g - two[0][k].g)); var e = al > .02f ? two[0][k] / al : new Color(.25f, .1f, .06f); e.a = al > .02f ? al : 0; c[k] = e; } atlas.SetPixels(f % 4 * Z, (3 - f / 4) * Z, Z, Z, c);
                }
                atlas.Apply(); File.WriteAllBytes(D + n + ".png", atlas.EncodeToPNG()); Object.Destroy(o.gameObject);
            }
        }

        /// Le livre terminé : il se feuillette, se referme, le grand titre arrive, puis le bilan ; et chaque lieu a sa musique.
        [UnityTest] public IEnumerator LeLivreTermine()
        {
            yield return Boot(); var ui = g.GetComponent<Ui>(); bool was = Prefs.Feted; g.Manual = false; IEnumerator Wait(System.Func<bool> ok, string why, float max = 8) { float t = Time.realtimeSinceStartup; while (!ok()) { Assert.Less(Time.realtimeSinceStartup - t, max, why); yield return null; } }
            yield return new WaitForSecondsRealtime(.3f); Assert.AreEqual("menu", g.Sfx.Playing); g.Play(2); yield return new WaitForSecondsRealtime(1.8f); Assert.AreEqual("gouter", g.Sfx.Playing); Assert.IsTrue(g.Sfx.Deck.isPlaying); Assert.IsTrue(g.Sfx.Deck.loop); if (Prefs.Music > 0) Assert.Greater(g.Sfx.Deck.volume, 0); foreach (var n in new[] { "menu", "matin", "midi", "gouter", "soir" }) { var c = Resources.Load<AudioClip>("Musique/" + n); Assert.IsNotNull(c, n); Assert.Greater(c.length, 40); }
            try
            {
                g.Finished = true; g.Finale(); Assert.IsFalse(g.Finished); Assert.IsTrue(Prefs.Feted); Assert.AreEqual(Mode.Finale, g.Mode); Assert.AreEqual(0, ui.Count); Assert.IsTrue(g.Map.Reading); yield return Wait(() => g.Map.Selected == 3, "le livre ne se feuillette pas"); yield return Shot("livre_1");
                yield return Wait(() => !g.Map.Reading, "le livre ne se referme pas"); yield return new WaitForSecondsRealtime(1.45f); yield return Shot("livre_2"); yield return Wait(() => ui.Count == 2, "le bilan n'arrive pas"); yield return new WaitForSecondsRealtime(2.6f); yield return Shot("livre_3"); Assert.AreEqual(3, g.Map.Selected); yield return Shot("livre_3b", 1152); ui.Press(); yield return Wait(() => g.Mode == Mode.Map, "le carnet ne s'ouvre pas"); Assert.AreEqual(0, g.Map.Selected);
            }
            finally { Prefs.Feted = was; PlayerPrefs.Save(); }
        }

        /// Touche gardée enfoncée : la vapeur ne s'arrête pas, la fourmi reste renversée, et le plateau ne tourne qu'une fois.
        [UnityTest] public IEnumerator LaBouffeeTenue()
        {
            yield return Boot(); g.Play(0); g.Step(Dt); var at = new Vector3(4, 0, -6.5f); g.Put(at); var ant = g.Spawn(Bug.Ant, new Vector3(2.9f, 0, -6.5f), new Vector3(6, 0, -6.5f), 0); g.Step(Dt); g.Holding = true; Assert.IsTrue(g.Blow()); for (int i = 0; i < 60; i++) g.Step(Dt); Assert.IsTrue(g.Blowing); for (int i = 0; i < 600; i++) { g.Step(Dt); Assert.IsTrue(g.Blowing); if (i > 30 && Stage.Flat(ant.t.position, g.Feet) < 1.5f) Assert.IsTrue(ant.Down, "la fourmi se relève dans la vapeur"); } Assert.AreEqual(3, g.Lives); yield return Shot("bouffee_tenue");
            var p = g.Feet; g.AutoWalk = Vector3.left; for (int i = 0; i < 30; i++) g.Step(Dt); Assert.Greater(Vector3.Distance(p, g.Feet), .5f, "on doit pouvoir marcher en soufflant"); g.AutoWalk = Vector3.zero; g.Holding = false; g.Step(Dt); Assert.IsFalse(g.Blowing); for (int i = 0; i < 30; i++) g.Step(Dt);
            var plate = g.Board.tools.First(t => t.tool == Tool.Plate); g.Put(plate.at + Vector3.back * 1.1f); g.Step(Dt); Assert.AreSame(plate, g.Board.Near(g.Feet)); g.Holding = true; Assert.IsTrue(g.Blow()); for (int i = 0; i < 180; i++) g.Step(Dt); for (int i = 0; i < 600 && !plate.built; i++) g.Step(Dt); Assert.IsTrue(plate.built, "V maintenu ne tourne pas le plateau jusqu'au chemin"); int a = plate.notch; for (int i = 0; i < 240; i++) g.Step(Dt); Assert.AreEqual(a, plate.notch, "il doit s'arrêter au chemin"); g.Holding = false; for (int i = 0; i < 40; i++) g.Step(Dt); g.Holding = true; Assert.IsTrue(g.Blow()); for (int i = 0; i < 90; i++) g.Step(Dt); Assert.AreNotEqual(a, plate.notch, "reprendre V doit continuer"); g.Holding = false; for (int i = 0; i < 60; i++) g.Step(Dt); a = plate.notch; for (int i = 0; i < 120; i++) g.Step(Dt); Assert.AreEqual(a, plate.notch, "relâché, il s'arrête");
        }

        /// V maintenu gonfle un pain jusqu'au chemin ; trop gonflé, il éclate ; relié, l'autre se dégonfle ; minuté, il retombe. X fait fondre le sucre et couler le caramel ; V ne lui fait rien.
        /// Le grille-pain soulève Anis ; les bols sautent d'une pile à l'autre, sans jamais se perdre.
        [UnityTest] public IEnumerator LeGrillePainEtLesBols()
        {
            yield return Boot(); g.Play(0); g.Invincible = true; IEnumerator See(string n) { g.GetComponent<Ui>().Quiet(); g.Rig.Aim(-12, 13); yield return new WaitForSecondsRealtime(.2f); yield return Shot(n); } void Run(float s) { for (int k = 0; k < s * 60; k++) g.Step(Dt); }
            float ox = Stage.Pitch; g.Goto(1); Run(1); var toast = g.Board.Toasters(1); Assert.AreEqual(2, toast.Count); yield return See("pain_1"); g.Put(new Vector3(toast[0].at.x, 0, -6.2f)); g.Step(Dt); Assert.IsTrue(g.Use()); Run(1.2f); Assert.AreEqual(toast[0].s.low, toast[0].angle, .001f, "le pain ne descend pas"); g.Put(new Vector3(ox - .9f, toast[0].angle, Stage.Lane)); Run(.5f); yield return See("pain_2");
            for (int k = 0; k < 600 && toast[0].clock > 0; k++) g.Step(Dt); Run(.2f); Assert.IsTrue(g.Board.Riding, "Anis ne monte pas"); Assert.Greater(g.Feet.y, .6f); yield return See("pain_3"); Run(1); Assert.AreEqual(toast[0].s.high, g.Feet.y, .001f); g.AutoWalk = Vector3.right; for (int k = 0; k < 300 && g.Feet.x < ox + 2.2f; k++) g.Step(Dt); g.AutoWalk = Vector3.zero; Run(.2f); yield return See("pain_4"); for (int k = 0; k < 600 && g.Feet.y < 2.69f; k++) g.Step(Dt); Assert.AreEqual(2.7f, g.Feet.y, .001f, "le second pain ne la porte pas");
            ox *= 2; g.Goto(2); Run(1); var piles = g.Board.plates.Where(p => p.table == 2 && p.Make == Make.Bowl).ToArray(); Assert.AreEqual(3, piles.Length); int Total() => piles.Sum(p => p.pile.Count); yield return See("bols_1"); g.Put(new Vector3(piles[0].at.x - .3f, 0, -6.2f)); g.Step(Dt); Assert.AreSame(piles[0], g.Board.Near(g.Feet)); g.Use(); Run(.3f); yield return See("bols_2"); Run(1); Assert.AreEqual(6, Total()); foreach (var p in piles) Assert.AreEqual(p.Bowls, p.pile.Count);
            g.Holding = true; Run(4); Assert.AreEqual(1, piles[0].Bowls, "V tenu ne s'arrête pas à la bonne hauteur"); Assert.IsTrue(piles[0].built); g.Holding = false; Run(.5f); g.Put(new Vector3(piles[1].at.x, 0, -6.2f)); g.Step(Dt); g.Holding = true; Run(4); g.Holding = false; Run(.5f); CollectionAssert.AreEqual(new[] { 1, 2, 3 }, piles.Select(p => p.Bowls).ToArray()); yield return See("bols_3");
            var last = g.Board.Toasters(2)[0]; g.Put(new Vector3(last.at.x, 0, -6.2f)); g.Step(Dt); while (!g.Use()) g.Step(Dt); g.Put(new Vector3(ox - 5.4f, 0, Stage.Lane)); g.AutoWalk = Vector3.right; for (int k = 0; k < 400 && g.Feet.x < ox + 2.1f; k++) g.Step(Dt); g.AutoWalk = Vector3.zero; Assert.AreEqual(last.s.low, g.Feet.y, .01f, "l'escalier de bols ne mène pas au pain"); yield return See("bols_4"); for (int k = 0; k < 700 && g.Feet.y < 2.59f; k++) g.Step(Dt); Run(.3f); yield return See("bols_5"); g.AutoWalk = Vector3.right; Run(2); Assert.IsTrue(g.Won, "la tasse n'est pas atteinte");
        }

        /// Une mécanique par étape : chacune est mal réglée, puis réglée, en photo ; robinet et présentoir s'arrêtent au bon moment, la cire garde l'ombre.
        [UnityTest] public IEnumerator UneMecaniqueParEtape([Values(1, 2, 3)] int i, [Values(1, 2, 3)] int step)
        {
            if (i < 3 && step == 1) yield break; int k = step - 1; yield return Boot(); g.Play(i); g.Invincible = true; float ox = k * Stage.Pitch; g.Goto(k); void Run(float s) { for (int q = 0; q < s * 60; q++) g.Step(Dt); } Run(4); int shot = 0; IEnumerator See() { g.GetComponent<Ui>().Quiet(); g.Rig.Aim(-12, 13); yield return new WaitForSecondsRealtime(.15f); yield return Shot($"etape{i + 1}{step}_{++shot}"); }
            Stage.Plate Of(Make m) => g.Board.plates.First(p => p.table == k && p.Make == m); void At(Stage.Plate p) { g.Put(new Vector3(p.at.x, 0, p.tool == Tool.Lamp ? -7.6f : -6.3f)); g.Step(Dt); Assert.AreSame(p, g.Board.Near(g.Feet)); } void Do() { while (!g.Use()) g.Step(Dt); } void Set(Stage.Plate p, int n = 0) { At(p); for (int q = 0; q < 9 && (p.notch % p.count + p.count) % p.count != n; q++) { if (p.tool == Tool.Lamp) At(p); if (g.Board.WaxOf(p) != null) while (!g.Blow()) g.Step(Dt); else Do(); do g.Step(Dt); while (p.Busy); } Assert.AreEqual(n, (p.notch % p.count + p.count) % p.count); Run(1.2f); }
            var lamp = g.Board.tools.FirstOrDefault(p => p.table == k && p.tool == Tool.Lamp); yield return See();
            switch (i * 10 + step)
            {
                case 12: { var b = Of(Make.Scale); float l = b.Y(0), h = b.Y(1); Set(Of(Make.Bread)); At(b); Do(); Run(1.5f); Assert.Greater(b.Y(0), l, "la gauche doit monter"); Assert.Less(b.Y(1), h, "la droite doit descendre"); Set(b); yield return See(); l = b.Y(0); g.Put(new Vector3(ox + .7f, l, Stage.Lane)); Run(.6f); Assert.AreEqual(l - .1f, g.Feet.y, .011f, "Anis doit peser"); yield return See(); break; }
                case 13: { Set(Of(Make.Scale)); var tap = Of(Make.Tap); At(tap); Do(); Run(1.5f); Assert.IsTrue(tap.run); yield return See(); for (int q = 0; q < 900 && tap.run; q++) g.Step(Dt); Run(3); Assert.Less(tap.angle, .1f, "trop plein, il se vide"); Do(); while (tap.notch != 0 || tap.angle < 2.8f) g.Step(Dt); Do(); Run(2); Assert.IsTrue(tap.built, "fermé à temps, la balance est juste"); Assert.IsTrue(g.Board.Ready(k)); yield return See(); break; }
                case 22: { Set(Of(Make.Sugar)); var c = Of(Make.Syrup); Set(c, 1); Run(1.5f); Assert.IsTrue(c.built, "la lumière bleue ouvre le chemin du sucre"); Assert.IsFalse(g.Board.Ready(k)); yield return See(); Set(c); Run(1.5f); Assert.IsTrue(g.Board.Ready(k)); yield return See(); break; }
                case 23: { var c = Of(Make.Spin); Assert.IsTrue(c.run); float a = c.angle; Run(1); Assert.AreNotEqual(a, c.angle, "il doit tourner seul"); At(c); while (c.notch % 8 != 0 || Mathf.Abs(Mathf.DeltaAngle(c.angle, 0)) > 8) g.Step(Dt); Do(); Run(2); Assert.IsTrue(c.built, "collé au bon moment"); yield return See(); Set(Of(Make.Syrup)); Run(1.5f); Assert.IsTrue(g.Board.Ready(k)); yield return See(); break; }
                case 31: { Set(g.Board.plates.First(p => p.table == k && p.Make == Make.Turn)); Assert.IsFalse(Of(Make.Still).built); Set(lamp); Run(1.5f); Assert.IsTrue(g.Board.Ready(k)); yield return See(); break; }
                default: { Set(lamp); var t = g.Board.plates.First(p => p.table == k && p.Make == Make.Turn); Set(t, 2); yield return See(); Assert.IsTrue(g.Seals(t)); Assert.IsTrue(g.Jet()); Run(1.5f); Assert.IsTrue(Of(Make.Wax).built, "la cire doit tenir"); Assert.IsFalse(t.built); while (!t.built) { while (!g.Blow()) g.Step(Dt); do g.Step(Dt); while (t.Busy); } Run(1.5f); Assert.IsTrue(Of(Make.Wax).built); yield return See(); if (step == 3) { Set(Of(Make.Mirror)); Run(1.5f); yield return See(); } Assert.IsTrue(g.Board.Ready(k), "crans " + string.Join(",", g.Board.State(k)) + " construits " + string.Join(",", g.Board.plates.Where(p => p.table == k).Select(p => p.Make + ":" + p.built + p.busy))); break; }
            }
        }

        /// Les étagères à sucre détachées du chemin : on n'y arrive qu'en sautant. Photos du four, froid puis chaud.
        [UnityTest] public IEnumerator LeFourEtLesSucresASauter()
        {
            yield return Boot(); foreach (var (i, k, x, y, from) in new[] { (1, 0, -3.2f, 2.02f, -1.95f), (1, 1, -2.7f, 1.88f, -1.45f), (2, 0, -2.9f, 2.1f, -1.6f), (2, 2, -2.62f, 2.03f, -1.35f), (3, 0, -2.62f, 2.06f, -1.35f) })
            {
                g.Play(i); g.Invincible = true; g.Goto(k); g.Step(Dt); float ox = k * Stage.Pitch; g.GetComponent<Ui>().Quiet(); if (k == 0) { g.Rig.Aim(0, 14); yield return Shot($"four{i + 1}_froid"); }
                if (i == 1) { var p = g.Board.plates.First(q => q.table == k && q.Make == Make.Bread); g.Put(new Vector3(p.at.x, 0, -6.3f)); g.Step(Dt); g.Blow(); for (int n = 0; n < 10; n++) g.Step(Dt); g.Rig.Aim(0, 14); yield return Shot($"four{k + 1}_chaud"); }
                g.Board.Solve(); for (int n = 0; n < 150; n++) g.Step(Dt); float low = g.Board.Below(new Vector3(from + ox, y - .15f, Stage.Lane)); string at = $"{Levels.All[i].name}, table {k + 1}"; Assert.Greater(low, 1, at + " : pas de chemin");
                g.Put(new Vector3(from + ox, low, Stage.Lane)); int before = g.Sugars; g.Step(Dt); g.Rig.Aim(0, 13); yield return Shot($"sucre{i + 1}{k + 1}_saut"); for (int n = 0; n < 40; n++) { g.AutoWalk = Vector3.left; g.Step(Dt); } Assert.AreEqual(before, g.Sugars, at + " : attrapé sans sauter"); g.Put(new Vector3(from + ox, low, Stage.Lane)); g.Step(Dt);
                bool up = false; for (int n = 0; n < 120 && g.Sugars == before; n++) { g.AutoWalk = Vector3.left; if (!up && g.Feet.x - ox < x + 1.1f) { up = true; g.Jump(); } g.Step(Dt); } g.AutoWalk = Vector3.zero; Assert.AreEqual(before + 1, g.Sugars, $"{at} : saut raté, Anis en {g.Feet}");
            }
        }

        [UnityTest] public IEnumerator LesPainsEtLeSucre()
        {
            yield return Boot(); void Run(float t) { for (int i = 0; i < t * 60; i++) g.Step(Dt); } Stage.Plate At(int k, int n) { var p = g.Board.tools.First(t => t.table == k && t.index == n); g.Goto(k); g.Put(p.at + Vector3.back * 1.6f); g.Step(Dt); Assert.AreSame(p, g.Board.Near(g.Feet)); return p; }
            IEnumerator See(string n) { g.GetComponent<Ui>().Quiet(); g.Rig.Aim(-12, 13); yield return new WaitForSecondsRealtime(.3f); yield return Shot(n); }
            g.Play(1); g.Invincible = true; g.Step(Dt); yield return new WaitForSecondsRealtime(4.4f); yield return See("pains_1"); var a = At(0, 0); float was = a.angle; Assert.IsTrue(g.Blow()); g.Holding = true; Run(1.2f); Assert.Greater(a.angle, was, "le pain ne gonfle pas"); for (int i = 0; i < 600 && !a.built; i++) g.Step(Dt); Assert.IsTrue(a.built); Run(3); Assert.IsTrue(a.built, "V tenu ne doit pas dépasser la bonne taille"); g.Holding = false; Run(1); Assert.IsTrue(g.Jet()); Run(2); Assert.IsTrue(a.built, "le jet ne touche pas aux pains");
            var b = At(0, 1); g.Holding = true; Assert.IsTrue(g.Blow()); for (int i = 0; i < 900 && !b.built; i++) g.Step(Dt); g.Holding = false; Run(3); Assert.IsTrue(a.built && b.built); yield return See("pains_2"); g.Blow(); Run(1.5f); Assert.Greater(b.angle, 1.1f, "trop gonflé"); Assert.IsFalse(b.built); g.Blow(); Run(1.5f); Assert.Less(b.angle, .5f, "il doit éclater");
            g.Play(2); g.Invincible = true; g.Step(Dt); yield return new WaitForSecondsRealtime(4.4f); yield return See("sucre_1"); a = At(0, 0); was = a.angle; g.Blow(); g.Holding = true; Run(2); g.Holding = false; Assert.AreEqual(was, a.angle, "la bouffée ne fait pas fondre le sucre"); Run(1.5f); Assert.IsTrue(g.Jet()); Run(1); Assert.Less(a.angle, was, "le sucre ne fond pas"); while (!a.built) { g.Use(); Run(.8f); } b = At(0, 1); while (!b.built) { g.Use(); Run(.8f); } Run(3); yield return See("sucre_2");
        }

        /// L'écran de chargement avance avec le vrai chargement, bloque les commandes, puis laisse la place au menu.
        [UnityTest] public IEnumerator LeChargement()
        {
            Game.Instant = false; SceneManager.LoadScene("Jeu"); yield return null; yield return null; g = Object.FindAnyObjectByType<Game>(); var l = g.Loading; Assert.IsNotNull(l, "pas d'écran de chargement"); Assert.IsFalse(g.Ready); float was = 0; int shot = 0; double start = Time.realtimeSinceStartupAsDouble;
            foreach (var (w, h, n) in new[] { (1280, 720, "charge_debut"), (1280, 720, "charge_milieu"), (1680, 720, "charge_21-9"), (1152, 720, "charge_fin") })
            {
                while (l.Shown < new[] { .02f, .5f, .7f, .97f }[shot]) { Assert.GreaterOrEqual(l.Shown, was); was = l.Shown; Assert.IsFalse(g.Ready); Assert.Less(Time.realtimeSinceStartupAsDouble - start, 30, "le chargement ne finit pas"); yield return null; }
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); l.Panel.targetTexture = rt; for (int i = 0; i < 4; i++) yield return null; Save(n, rt); l.Panel.targetTexture = null; shot++;
            }
            while (l && !g.Ready) { Assert.Less(Time.realtimeSinceStartupAsDouble - start, 30, "le menu n'arrive pas"); yield return null; } Assert.IsTrue(g.Ready); Assert.AreEqual(Mode.Title, g.Mode); Assert.AreEqual(6, g.GetComponent<Ui>().Count); Assert.IsTrue(g.GetComponent<Ui>().enabled); while (l) { Assert.Less(Time.realtimeSinceStartupAsDouble - start, 32, "l'écran ne s'en va pas"); yield return null; } g.Manual = true; yield return Shot("apres_chargement");
        }

        /// Photo détourée du logo (Resources/Icones/logo.png), pour l'écran titre. À relancer si le logo change.
        [UnityTest, Explicit] public IEnumerator LogoPhoto()
        {
            yield return Boot(); var set = Models.Node("Studio", null, new Vector3(0, 60, 0)); var o = Logo.Build(set); var cam = new GameObject("Photo").AddComponent<Camera>(); cam.transform.SetParent(set); cam.fieldOfView = 26.4f; cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .1f; cam.enabled = false; cam.transform.localPosition = new Vector3(0, 2.42f, -13.6f); cam.transform.localRotation = Quaternion.Euler(1.5f, 0, 0);
            var key = new GameObject("Clé").AddComponent<Light>(); key.type = LightType.Directional; key.intensity = .9f; key.color = Palette.Hex("FFEBCB"); key.transform.rotation = Quaternion.Euler(28, -24, 0); foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l != key && l.type == LightType.Directional) { l.transform.rotation = Quaternion.Euler(38, 26, 0); l.intensity = 1.5f; }
            var fx = g.transform.Find("Vapeur").GetComponent<ParticleSystem>(); var pot = o.GetComponentsInChildren<Transform>().First(t => t.name == "Anis"); var tip = pot.TransformPoint(new Vector3(0, .62f, .62f)); var list = new List<ParticleSystem.Particle>(); for (int k = 0; k < 11; k++) list.Add(new ParticleSystem.Particle { position = tip + new Vector3(.05f + Mathf.Sin(k * .6f) * .1f, k * .075f, 0), startSize = .3f + k * .04f, startLifetime = 1, remainingLifetime = .8f, startColor = new Color(1, 1, 1, .75f), rotation = k * 70, randomSeed = (uint)k }); fx.SetParticles(list.ToArray()); fx.Pause();
            const int W = 1536, H = 1024; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; var shots = new Color[2][]; for (int k = 0; k < 2; k++) { cam.backgroundColor = k == 0 ? Color.black : Color.white; cam.enabled = true; for (int w = 0; w < 6; w++) yield return null; cam.enabled = false; RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = null; shots[k] = t.GetPixels(); }
            var c = new Color[W * H]; for (int k = 0; k < c.Length; k++) { float a = Mathf.Clamp01(1 - (shots[1][k].g - shots[0][k].g)); if (a > .96f) a = 1; c[k] = a > .02f ? shots[0][k] / a : Color.clear; c[k].a = a > .02f ? a : 0; }
            var png = new Texture2D(W, H, TextureFormat.RGBA32, false); png.SetPixels(c); png.Apply(); File.WriteAllBytes("Assets/PetiteVapeur/Resources/Icones/logo.png", png.EncodeToPNG()); for (int k = 0; k < c.Length; k++) c[k] = Color.Lerp(Palette.Hex("F3EBDA"), c[k], c[k].a); png.SetPixels(c); png.Apply(); File.WriteAllBytes("Logs/captures/logo.png", png.EncodeToPNG());
        }

        /// Grande affiche : Anis file avec un sucre, les fourmis à ses trousses.
        [UnityTest] public IEnumerator Affiche()
        {
            yield return Boot(); g.Play(3); g.Invincible = true; g.Board.Solve(); g.Goto(2); for (int n = 0; n < 300; n++) g.Step(Dt); g.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None; g.transform.Find("Anis").gameObject.SetActive(false);
            foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name is "Lampe" or "Rail de la lampe") foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false; else if (t.name == "Premier plan") t.gameObject.SetActive(false); foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { l.intensity = 1.9f; l.color = Palette.Hex("FFE9CC"); }
            var s = Models.Node("Affiche", g.transform, new Vector3(Stage.Pitch * 2, 0, 0)); var one = Vector3.one;
            // Anis en pleine course, le sucre en équilibre sur le couvercle
            var a = Models.Anis(s); a.root.localPosition = new Vector3(-2.3f, .16f, -8.3f); a.root.localRotation = Quaternion.Euler(0, 222, 0); a.root.localScale = one * 2.5f; a.body.localRotation = Quaternion.Euler(9, 0, -7); for (int k = 0; k < 4; k++) a.legs[k].localRotation = Quaternion.Euler((k == 0 || k == 3 ? 1 : -1) * 34, 0, 0) * a.legs[k].localRotation;
            var su = Models.Sugar(a.body); su.localPosition = new Vector3(.02f, .9f, .02f); su.localRotation = Quaternion.Euler(8, 30, 12); su.localScale = one * 1.15f; a.lid.localRotation = Quaternion.Euler(6, 0, 4);
            void Ant(float x, float y, float z, float yaw, float size, float rear, int seed) { var t = Models.Ant(s, out var legs); t.localPosition = new Vector3(x, y, z); t.localRotation = Quaternion.Euler(-rear, yaw, 0); t.localScale = one * size; for (int k = 0; k < 6; k++) legs[k].localRotation = legs[k].localRotation * Quaternion.Euler(rear > 0 && k % 3 == 0 ? -38 : Mathf.Sin(seed + k * 2.1f) * 14, Mathf.Sin(seed * 2 + k * 2.4f) * 22, 0); }
            Ant(.2f, .1f, -7.9f, 248, 2.7f, 20, 1); Ant(2, 0, -7.3f, 240, 2.5f, 9, 2); Ant(3.5f, 0, -6.6f, 236, 2.1f, 14, 5); Ant(-4.55f, 0, -7.4f, 112, 2.3f, 24, 3);
            // un pont de boîtes à épices, la tasse au bout
            void Tin(float x, float z, float r, float h, Material m) { Models.Part(s, Shapes.Lathe(56, 0, 0, r * .97f, 0, r, .02f, r, h - .2f, 0, h - .2f), m, new Vector3(x, 0, z), one); Models.Part(s, Shapes.Lathe(56, r, h - .2f, r * 1.03f, h - .19f, r * 1.03f, h - .02f, r, h, 0, h), Art.Brass, new Vector3(x, 0, z), one); foreach (float y in new[] { .2f, .72f }) Models.Part(s, Shapes.Ring(r * 1.005f, .012f, 360, 56), Art.Gold, new Vector3(x, h * y, z), one); }
            Tin(-1.6f, -5.4f, .62f, 2.35f, Art.TinBlue); Tin(1.7f, -5.4f, .7f, 2.35f, Art.Tin); Kitchen.Block(s, Art.Wood, new Vector3(0, 2.46f, -5.4f), new Vector3(5.2f, .22f, 1.5f), .05f, 9); var cup = Models.Cup(s, out var tea); cup.localPosition = new Vector3(-2, 2.57f, -5.4f); cup.localScale = one * 1.25f; tea.localPosition = Vector3.up * .42f; tea.localScale = one; Ant(-.75f, 2.57f, -5.55f, 235, 1.35f, 0, 4); Ant(.15f, 2.57f, -5.35f, 225, 1.35f, 26, 6); Ant(1, 2.57f, -5.6f, 230, 1.2f, 0, 8);
            for (int k = 0; k < 7; k++) { var t = Models.Sugar(s); t.localPosition = new Vector3(new[] { 3.6f, 4.25f, 3.95f, -4.3f, 2.9f, 5.1f, -3.9f }[k], new[] { .24f, .24f, .7f, .2f, .2f, .22f, .2f }[k], new[] { -8.7f, -8.5f, -8.6f, -6.4f, -9.3f, -7.8f, -6.1f }[k]); t.localScale = one * 1.5f; t.localRotation = Quaternion.Euler(0, k * 41, 0); } Models.Bush(s, 2).localPosition = new Vector3(-4.7f, 0, -5.2f); for (int k = 0; k < 6; k++) Models.Part(s, Shapes.Nugget, Art.Nugget, new Vector3(-1.9f + k * .75f, .12f, -9.45f + k % 2 * .3f), new Vector3(.13f, .1f, .15f));
            var cam = Camera.main; cam.ResetProjectionMatrix(); cam.fieldOfView = 40; cam.transform.SetPositionAndRotation(new Vector3(Stage.Pitch * 2 - .05f, 1.9f, -15.6f), Quaternion.Euler(1.6f, 0, 0));
            // le logo en volume, devant l'objectif
            var sign = Logo.Build(cam.transform); sign.localPosition = new Vector3(2.35f, .62f, 6.6f); sign.localRotation = Quaternion.Euler(0, 6, 0); sign.localScale = one * .345f;
            Kitchen.Tag(s, Kitchen.OffLayer); Kitchen.Tag(sign, Kitchen.OffLayer);
            // vapeur : panache de course, tasse, souffle autour du titre
            var fx = g.transform.Find("Vapeur").GetComponent<ParticleSystem>(); var puffs = new List<ParticleSystem.Particle>(); Random.InitState(7); void Puff(Vector3 p, float size, float al) => puffs.Add(new ParticleSystem.Particle { position = p, startSize = size, startLifetime = 1, remainingLifetime = .75f, startColor = new Color(1, .98f, .95f, al), rotation = Random.Range(0, 360f), randomSeed = (uint)puffs.Count }); var tip = a.body.TransformPoint(new Vector3(0, .66f, .6f)); for (int k = 0; k < 22; k++) { float t = k / 21f; Puff(tip + new Vector3(.12f + t * t * 1.4f, -.12f + t * 2.8f + Mathf.Sin(t * 7) * .12f, t * .9f) + Random.insideUnitSphere * .22f * t, .5f + t * 1.1f, .95f - t * .5f); }
            for (int k = 0; k < 12; k++) { float t = k / 11f; Puff(cup.position + new Vector3(Mathf.Sin(t * 5) * .16f, .75f + t * 1.5f, 0), .4f + t * .55f, .6f - t * .4f); } for (int k = 0; k < 12; k++) Puff(a.root.position + new Vector3(.7f + k * .16f, .12f + Random.value * .18f, .25f) , .35f + Random.value * .3f, .4f); fx.SetParticles(puffs.ToArray()); fx.Pause(); yield return Shot("grande_affiche", 1920, 1080);
        }

        /// Le survol montre toutes les tables et la tasse, finit sur Anis, puis rend la main ; on peut aussi le passer.
        [UnityTest] public IEnumerator LeSurvol([ValueSource(nameof(Ids))] int i)
        {
            yield return Boot(); var rig = Object.FindAnyObjectByType<CameraRig>(); g.Play(i); Assert.IsFalse(g.Touring); rig.Tour(); Assert.IsTrue(g.Touring); Assert.IsFalse(g.Blow()); g.AutoWalk = Vector3.right; var cam = Camera.main; int n = g.Board.L.tables.Length; var seen = new HashSet<int>(); bool cup = false, anis = false; var at = cam.transform.position; float top = 0;
            bool Sees(Vector3 p, float far) { var v = cam.WorldToViewportPoint(p); return v.z > 0 && v.z < far && v.x is > .1f and < .9f && v.y is > .1f and < .9f; }
            for (float t = 0; t <= rig.TourLength; t += Dt) { rig.TourTo(t); g.Step(Dt); for (int k = 0; k < n; k++) if (rig.TourTable == k && Sees(new Vector3(k * Stage.Pitch, 0, -5), 30)) seen.Add(k); cup |= Sees(g.Goal, 8); anis |= Sees(g.Feet + Vector3.up * .4f, 6); if (t > 0) top = Mathf.Max(top, Vector3.Distance(at, cam.transform.position) / Dt); at = cam.transform.position; Assert.Less(at.z, -1, "caméra dans le mur"); Assert.Greater(at.y, .5f, "caméra sous la table"); }
            Assert.Greater(Vector3.Dot(g.transform.Find("Anis").forward, Vector3.back), .5f, "Anis ne se retourne pas"); Assert.AreEqual(n, seen.Count, "tables montrées"); Assert.IsTrue(cup, "tasse jamais montrée de près"); Assert.IsTrue(anis, "Anis jamais montrée de près"); Assert.Less(top, 45, "caméra trop rapide"); Assert.AreEqual(0, g.Clock); Assert.AreEqual(-3.6f, g.Feet.x, .001f); Debug.Log($"Survol {i + 1} : {rig.TourLength:0.0} s, pointe {top:0} unités/s");
            rig.Tour(); g.Skip(); Assert.IsFalse(g.Touring); for (int k = 0; k < 30; k++) g.Step(Dt); Assert.Greater(g.Feet.x, -3.5f); // la main est rendue
            if (i == 0) { g.Manual = false; g.Play(0); Assert.IsTrue(g.Touring); float t0 = Time.realtimeSinceStartup; while (g.Touring) { Assert.Less(Time.realtimeSinceStartup - t0, 25, "le survol ne finit pas"); yield return null; } Assert.Less(g.Clock, .2f); yield return new WaitForSecondsRealtime(.3f); g.AutoWalk = Vector3.right; yield return new WaitForSecondsRealtime(.6f); Assert.Greater(g.Feet.x, -3.4f, "la main n'est pas rendue"); }
            if (i < 2) yield break; g.Manual = true; g.Play(i); rig.Tour(); g.GetComponent<Ui>().Refresh(); for (int k = 0; k < 6; k++) { rig.TourTo(rig.TourLength * (k + .5f) / 6.2f); for (int q = 0; q < 40; q++) g.Step(Dt); yield return new WaitForSecondsRealtime(.25f); yield return Shot($"survol{i + 1}_{k}"); }
        }

        /// Tour de la pièce : meubles et détails.
        [UnityTest] public IEnumerator Mobilier()
        {
            yield return Boot(); g.Play(0); g.Invincible = true; g.Step(Dt); var cam = Camera.main; var root = g.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement; root.style.display = UnityEngine.UIElements.DisplayStyle.None;
            foreach (var (n, p, a) in new[] { ("cuisine_large", new Vector3(3, 5.5f, -27), new Vector3(10, 0, 0)), ("cuisine_gauche", new Vector3(-9, 3.5f, -17), new Vector3(14, -14, 0)), ("cuisine_droite", new Vector3(45, 3.5f, -17), new Vector3(12, 6, 0)), ("cuisine_face", new Vector3(-1, 2.6f, -19), new Vector3(18, 4, 0)) }) { cam.ResetProjectionMatrix(); cam.transform.SetPositionAndRotation(p, Quaternion.Euler(a)); yield return Shot(n); }
        }

        /// Photos du carnet (sans interface) et affiche du jeu.
        IEnumerator Photos()
        {
            var rig = Object.FindAnyObjectByType<CameraRig>(); var root = g.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement; root.style.display = UnityEngine.UIElements.DisplayStyle.None;
            for (int i = 0; i < 4; i++) { g.Play(i); g.Invincible = true; int k = i == 0 ? 0 : g.Board.L.tables.Length - 1; g.Board.Solve(); g.Goto(k); for (int n = 0; n < 200; n++) g.Step(Dt); rig.Aim(-16 + i * 9, 14); yield return Shot("recette" + (i + 1), 1024, 768); }
            g.Menu(); g.Manual = false; yield return new WaitForSecondsRealtime(4.5f); g.Manual = true; rig.Snap(); // la vapeur monte à sa vraie vitesse
            var cam = Camera.main; cam.ResetProjectionMatrix(); cam.transform.SetPositionAndRotation(new Vector3(.2f, 2.5f, -13.6f), Quaternion.Euler(5, 2.5f, 0)); yield return Shot("affiche", 1920, 1080); root.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        }

        /// Tous les menus se parcourent sans souris, et les options changent vraiment.
        [UnityTest] public IEnumerator LesMenusSeParcourentAuClavier()
        {
            yield return Boot(); var ui = g.GetComponent<Ui>(); IEnumerator Wait(System.Func<bool> ok, string why) { float t = Time.realtimeSinceStartup; while (!ok()) { Assert.Less(Time.realtimeSinceStartup - t, 5, why); yield return null; } yield return new WaitForSecondsRealtime(.2f); }
            Assert.AreEqual(Mode.Title, g.Mode); Assert.AreEqual(6, ui.Count); while (ui.Selected != 0) ui.Move(0, 1); for (int k = 0; k < 4; k++) { Assert.AreEqual(k, g.Map.Selected, "livre de la recette choisie"); ui.Move(0, 1); } Assert.AreEqual(4, ui.Selected); ui.Press(); Assert.IsTrue(ui.OptionsOpen); Assert.AreEqual(6, ui.Count); yield return new WaitForSecondsRealtime(.2f); while (ui.Selected != 4) ui.Move(0, 1); ui.Press(); Assert.AreEqual(1, ui.Count, "page des touches"); yield return Shot("touches"); ui.Back(); Assert.IsTrue(ui.OptionsOpen); Assert.AreEqual(6, ui.Count); Assert.AreEqual(4, ui.Selected); while (ui.Selected != 0) ui.Move(0, 1);
            float vol = Prefs.Music; ui.Move(vol > .5f ? -1 : 1, 0); Assert.AreNotEqual(vol, Prefs.Music); Prefs.Music = vol; ui.Back(); Assert.IsFalse(ui.OptionsOpen);
            yield return new WaitForSecondsRealtime(.2f); while (ui.Selected != 0) ui.Move(0, 1); ui.Press(); Assert.AreEqual(Mode.Map, g.Mode); while (g.Map.Selected > 0) ui.Move(-1, 0); Assert.AreEqual(1, ui.Count);
            yield return new WaitForSecondsRealtime(.2f); ui.Press(); yield return Wait(() => g.Mode == Mode.Playing, "le niveau ne s'ouvre pas"); Assert.AreEqual(0, g.Index);
            g.Pause(true); Assert.AreEqual(4, ui.Count); ui.Move(0, -1); Assert.AreEqual(3, ui.Selected); ui.Press(); yield return Wait(() => g.Mode == Mode.Map, "pas de retour au carnet"); ui.Back(); Assert.AreEqual(Mode.Title, g.Mode); Assert.AreEqual(1, Time.timeScale);
        }

        /// La vue rapprochée garde Anis visible dès qu'un angle le permet, partout où l'on peut marcher à découvert.
        [UnityTest] public IEnumerator LaCameraDegageLaVue()
        {
            yield return Boot(); g.Play(2); g.Step(Dt); var rig = Object.FindAnyObjectByType<CameraRig>(); int hidden = 0, all = 0;
            for (int yaw = -60; yaw <= 60; yaw += 20)
            {
                rig.Aim(yaw, 34, true); all++; var eye = g.Feet + Vector3.up * .45f; var to = rig.transform.position - eye; bool clear = true;
                for (float t = .4f; t < Mathf.Min(7, to.magnitude); t += .1f) clear &= !g.Board.Solid(eye + to.normalized * t); if (!clear) hidden++;
            }
            Assert.LessOrEqual(hidden, 1, $"Anis cachée dans {hidden} angles sur {all}");
        }

        /// Vraies touches, vrai clic : clavier, manette et souris simulés.
        [UnityTest] public IEnumerator LesCommandesRepondent()
        {
            var s = InputSystem.settings.backgroundBehavior; var ed = InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var kb = InputSystem.AddDevice<Keyboard>(); var gp = InputSystem.AddDevice<Gamepad>();
            IEnumerator Key(Key k) { InputSystem.QueueStateEvent(kb, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return new WaitForSecondsRealtime(.2f); }
            IEnumerator Pad(GamepadButton b) { InputSystem.QueueStateEvent(gp, new GamepadState(b)); yield return null; yield return null; InputSystem.QueueStateEvent(gp, new GamepadState()); yield return new WaitForSecondsRealtime(.2f); }
            try
            {
                yield return Boot(); g.Manual = false; yield return new WaitForSecondsRealtime(.3f); yield return Key(UnityEngine.InputSystem.Key.Enter); Assert.AreEqual(Mode.Map, g.Mode, "Entrée au titre");
                while (g.Map.Selected > 0) yield return Key(UnityEngine.InputSystem.Key.LeftArrow); yield return Pad(GamepadButton.South); float t = Time.realtimeSinceStartup; while (g.Mode != Mode.Playing) { Assert.Less(Time.realtimeSinceStartup - t, 5, "bouton du bas sur la carte"); yield return null; }
                yield return new WaitForSecondsRealtime(.8f); Assert.IsTrue(g.Touring, "survol au départ"); yield return Pad(GamepadButton.South); Assert.IsFalse(g.Touring, "on doit pouvoir passer le survol"); yield return new WaitForSecondsRealtime(.3f); var p = g.Feet; float yaw = g.Rig.Yaw; InputSystem.QueueStateEvent(gp, new GamepadState { leftStick = new Vector2(0, 1), rightStick = new Vector2(.45f, 0) }); yield return new WaitForSecondsRealtime(.6f); InputSystem.QueueStateEvent(gp, new GamepadState());
                Assert.Greater(Vector3.Distance(p, g.Feet), .3f, "stick gauche"); Assert.Greater(Mathf.Abs(g.Rig.Yaw - yaw), 10, "stick droit"); float y2 = g.Rig.Yaw; yield return new WaitForSecondsRealtime(.15f); Assert.Greater(Mathf.Abs(g.Rig.Yaw - y2), 1, "élan de la caméra");
                yield return Pad(GamepadButton.North); Assert.IsTrue(g.Rig.Close, "vue rapprochée"); yield return Key(UnityEngine.InputSystem.Key.C); Assert.IsFalse(g.Rig.Close); yield return Key(UnityEngine.InputSystem.Key.Escape); Assert.AreEqual(Mode.Paused, g.Mode, "Échap"); yield return Key(UnityEngine.InputSystem.Key.Escape); Assert.AreEqual(Mode.Playing, g.Mode);
            }
            finally { InputSystem.RemoveDevice(kb); InputSystem.RemoveDevice(gp); InputSystem.settings.backgroundBehavior = s; InputSystem.settings.editorInputBehaviorInPlayMode = ed; Time.timeScale = 1; }
        }

        /// Un vrai clic de souris, à l'endroit où le bouton est affiché.
        [UnityTest] public IEnumerator LaSourisCliqueSurLesBoutons()
        {
            var s = InputSystem.settings.backgroundBehavior; var ed = InputSystem.settings.editorInputBehaviorInPlayMode; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var ms = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return Boot(); g.Manual = false; yield return new WaitForSecondsRealtime(.8f); var root = g.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement; var b = UnityEngine.UIElements.UQueryExtensions.Q(root, "Options"); Assert.IsNotNull(b);
                var c = b.worldBound.center; var size = root.panel.visualTree.worldBound; var at = new Vector2(c.x / size.width * Screen.width, (1 - c.y / size.height) * Screen.height);
                InputSystem.QueueStateEvent(ms, new MouseState { position = at }); yield return new WaitForSecondsRealtime(.2f); Assert.AreEqual(4, g.GetComponent<Ui>().Selected, "survol"); InputSystem.QueueStateEvent(ms, new MouseState { position = at }.WithButton(MouseButton.Left)); yield return new WaitForSecondsRealtime(.1f); InputSystem.QueueStateEvent(ms, new MouseState { position = at }); yield return new WaitForSecondsRealtime(.2f);
                Assert.IsTrue(g.GetComponent<Ui>().OptionsOpen, "clic"); Assert.IsTrue(g.GetComponent<Ui>().HandShown, "pointeur"); g.GetComponent<Ui>().Freeze = .16f; yield return Shot("pointeur");
            }
            finally { InputSystem.RemoveDevice(ms); InputSystem.settings.backgroundBehavior = s; InputSystem.settings.editorInputBehaviorInPlayMode = ed; }
        }

        // Images écrites dans Logs/captures, hors du projet versionné.
        static void Save(string n, RenderTexture rt) { var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); RenderTexture.active = old; File.WriteAllBytes($"Logs/captures/{n}.png", t.EncodeToPNG()); Object.Destroy(t); }
        IEnumerator Shot(string n, int w = 1280, int h = 720)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
            var rt = new RenderTexture(w, h, 24); var cam = Camera.main; var panel = g.GetComponent<Ui>().Panel; cam.targetTexture = rt; panel.targetTexture = rt; panel.clearColor = false; if (g.Mode == Mode.Map && n != "livre_ouvre") g.Rig.Snap(); // cadrage au format de l'image
            for (int i = 0; i < 6; i++) yield return null; yield return new WaitForSecondsRealtime(.75f); yield return null;
            var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old;
            Directory.CreateDirectory("Logs/captures"); File.WriteAllBytes($"Logs/captures/{n}.png", t.EncodeToPNG()); cam.targetTexture = null; panel.targetTexture = null; Object.Destroy(t);
        }
    }
}
