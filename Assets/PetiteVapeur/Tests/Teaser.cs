using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace PetiteVapeur.Tests
{
    /// Tournage du teaser : chaque plan est joué par le vrai jeu, image par image, et envoyé à l'encodeur vidéo.
    /// Lancé par Travail/outils/teaser.sh ; les plans à filmer sont dans Travail/teaser/liste.txt.
    public class Teaser
    {
        const int Fps = 60, W = 2560, H = 1440; const float Dt = 1f / Fps, Ox = Stage.Pitch;
        const string Dir = "Travail/teaser/", Ff = @"C:\Program Files\Streamlabs OBS\resources\app.asar.unpacked\node_modules\obs-studio-node\ffmpeg.exe";
        Game g; Camera cam; DepthOfField focus; RenderTexture rt; PanelSettings panel; VisualElement page; float shake; Titles titles; bool front;
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        [UnityTest, Explicit, Timeout(1800000)] public IEnumerator Tourner()
        {
            var plans = new Dictionary<string, System.Func<IEnumerator>> { ["01_tasse"] = Tasse, ["02_cuisine"] = Cuisine, ["03_anis"] = Anis, ["04_tourne"] = Tourne, ["05_saute"] = Saute, ["06_lampe"] = Lampe, ["07_courroie"] = Courroie, ["08_manivelle"] = Manivelle, ["09_minuteur"] = Minuteur, ["10_fourmi"] = Fourmi, ["11_scarabee"] = Scarabee, ["12_guepe"] = Guepe, ["13_souris"] = Souris, ["14_attaque"] = Attaque, ["15_gelee"] = Gelee, ["16_popcorn"] = Popcorn, ["17_diner"] = Diner, ["18_livre"] = Livre, ["19_gateau"] = Gateau, ["20_roti"] = Roti, ["21_verse"] = Verse, ["22_logo"] = Fin };
            foreach (var n in File.ReadAllText(Dir + "liste.txt").Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries)) { name = n; yield return Boot(); yield return plans[n](); Shut(); }
        }

        // ---------- plateau de tournage ----------
        string name;
        IEnumerator Boot()
        {
            Time.captureDeltaTime = Dt; Time.timeScale = 1; Game.Instant = true; SceneManager.LoadScene("Jeu"); yield return null; yield return null; g = Object.FindAnyObjectByType<Game>(); g.Manual = true; Random.InitState(11); cam = Camera.main; front = false; shake = 0; done.Clear(); marks.Clear();
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.profile.TryGet(out DepthOfField d)) focus = d;
            rt = new RenderTexture(W, H, 24) { antiAliasing = 1 }; cam.targetTexture = rt; g.GetComponent<UIDocument>().rootVisualElement.style.display = DisplayStyle.None;
            panel = Object.Instantiate(g.GetComponent<Ui>().Panel); panel.referenceResolution = new Vector2Int(1280, 720); panel.targetTexture = rt; panel.clearColor = false; panel.sortingOrder = 50; var doc = new GameObject("Titres").AddComponent<UIDocument>(); doc.panelSettings = panel; page = doc.rootVisualElement; page.style.flexGrow = 1; titles = new Titles(page);
        }
        void Shut() { cam.targetTexture = null; titles.Close(); rt.Release(); Object.Destroy(rt); Time.captureDeltaTime = 0; Time.timeScale = 1; Sfx.Heard = null; }

        /// Joue `secs` secondes : act avance l'histoire, view place la caméra. warm : secondes jouées avant, sans filmer.
        IEnumerator Film(float secs, System.Action<float> act, System.Action<float> view, float warm = 1, System.Func<float, float> speed = null)
        {
            if (name != "06_lampe") foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name == "Lampe") foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;
            if (!front) foreach (var t in g.GetComponentsInChildren<Transform>()) if (t.name == "Premier plan") t.gameObject.SetActive(false);
            for (int i = 0; i < warm * Fps; i++) { g.Step(Dt); g.Guide.Hide(); if (i > warm * Fps - 14) { view(0); titles.At(0); yield return null; } }
            var sound = new float[(int)((secs + 2.5f) * 44100)]; float now = 0; var cache = new Dictionary<AudioClip, float[]>();
            Sfx.Heard = (c, delay, vol) => { if (!cache.TryGetValue(c, out var d)) c.GetData(cache[c] = d = new float[c.samples], 0); int at = (int)((now + delay) * 44100); vol /= Mathf.Max(.05f, Prefs.Effects); for (int i = 0; i < d.Length && at + i < sound.Length; i++) sound[at + i] += d[i] * vol; };
            var p = new System.Diagnostics.Process { StartInfo = new System.Diagnostics.ProcessStartInfo(Ff, $"-y -loglevel error -f rawvideo -pix_fmt rgb24 -s {W}x{H} -r {Fps} -i - -vf \"vflip,scale=1920:1080:flags=lanczos:out_color_matrix=bt709:out_range=tv,format=yuv420p\" -colorspace bt709 -color_primaries bt709 -color_trc bt709 -c:v libx264 -preset veryfast -crf 13 {Dir}plans/{name}.mp4") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true } }; p.Start(); var pipe = p.StandardInput.BaseStream;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false); int n = Mathf.RoundToInt(secs * Fps);
            for (int f = 0; f <= n; f++)
            {
                if (f > 0) { var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); RenderTexture.active = old; var b = tex.GetRawTextureData(); pipe.Write(b, 0, b.Length); if (f == n) break; }
                now = f * Dt; float k = speed?.Invoke(now) ?? 1; Time.timeScale = k; act(now); g.Step(Dt * k); g.Guide.Hide(); Signs(); view(now); titles.At(now); shake *= .9f; yield return null;
            }
            pipe.Close(); p.WaitForExit(); Assert.AreEqual(0, p.ExitCode, name); Object.Destroy(tex); Wav(sound); Sfx.Heard = null; Debug.Log($"Plan {name} : {secs} s");
        }
        void Wav(float[] d)
        {
            using var w = new BinaryWriter(File.Create($"{Dir}plans/{name}.wav")); void S(string s) { foreach (char c in s) w.Write((byte)c); } S("RIFF"); w.Write(36 + d.Length * 2); S("WAVEfmt "); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(44100); w.Write(88200); w.Write((short)2); w.Write((short)16); S("data"); w.Write(d.Length * 2); foreach (var x in d) w.Write((short)(System.Math.Tanh(x * .8f) * 32000));
        }

        /// Courbe douce passant par des couples (instant, valeur).
        static float K(float t, params float[] k)
        {
            if (t <= k[0]) return k[1]; for (int i = 2; i < k.Length; i += 2) if (t <= k[i]) { float u = (t - k[i - 2]) / (k[i] - k[i - 2]); return Mathf.Lerp(k[i - 1], k[i + 1], u * u * (3 - 2 * u)); } return k[^1];
        }
        /// Caméra : point visé, distance, angles, ouverture ; un léger tremblé la rend vivante. blur : force du flou d'arrière-plan.
        void Eye(Vector3 look, float dist, float yaw, float pitch, float fov = 28, float blur = .7f, float roll = 0)
        {
            float n = Time.unscaledTime; float N(float s) => Mathf.PerlinNoise(n * .55f, s) - .5f; float q = Time.frameCount * .9f; var r = Quaternion.Euler(pitch + N(1) * .7f + (Mathf.PerlinNoise(q, 5) - .5f) * shake * 3, yaw + N(4) * .9f + (Mathf.PerlinNoise(q, 9) - .5f) * shake * 3, roll);
            cam.ResetProjectionMatrix(); cam.fieldOfView = fov; cam.transform.SetPositionAndRotation(look + r * Vector3.back * dist, r); if (focus) { focus.focalLength.Override(Mathf.Clamp(33 * Mathf.Sqrt(dist) * blur, 12, 200)); focus.focusDistance.Override(Mathf.Max(.6f, dist)); }
        }
        void Quiet() { foreach (var f in g.Foes) f.Leave(f.At); }
        void Set(int level, int table, Vector3 at, float yaw = 0, bool solve = false) { g.Play(level); g.Invincible = true; Quiet(); g.Put(at + Vector3.right * (table * Ox)); g.Hero.rotation = Quaternion.Euler(0, yaw, 0); g.AutoWalk = Vector3.zero; if (solve) g.Board.Solve(); }
        Stage.Plate Tool(int table, int index) => g.Board.tools.First(p => p.table == table && p.index == index);
        void Notch(int table, params int[] n) { for (int i = 0; i < n.Length; i++) { var p = Tool(table, i); p.notch = n[i]; p.busy = true; } }
        readonly HashSet<int> done = new(); bool Once(float t, float at, int id) { if (t < at || !done.Add(id)) return false; return true; }
        List<Vector2> Way(int level, int table) { var L = Levels.All[level]; var e = Stage.Exit(L.tables[table]); return Stage.Route(L, table, Stage.Solved(L, table), e.x, e.y); }
        /// Anis suit le chemin d'ombre et saute les vides.
        void Follow(List<Vector2> way, int table) { float x = g.Feet.x - table * Ox; int i = 0; for (int k = 1; k < way.Count; k++) if (Mathf.Abs(way[k].x - x) < Mathf.Abs(way[i].x - x)) i = k; g.AutoWalk = Vector3.right; if (i + 1 < way.Count && g.Hop == 0 && Stage.Leaps(way[i], way[i + 1])) g.Jump(); }

        // le « ! » des insectes, en relief au-dessus de leur tête
        readonly Dictionary<Foe, Transform> marks = new();
        void Signs()
        {
            foreach (var f in g.Foes)
            {
                if (f.Mark != '!') { if (marks.TryGetValue(f, out var o) && o) o.gameObject.SetActive(false); continue; }
                if (!marks.TryGetValue(f, out var m) || !m) { m = marks[f] = Models.Node("!", g.transform); Logo.Glyph(m, '!', .32f, .1f, .03f, Titles.Mat("FFD45C", .6f), Titles.Mat("B3261E", .8f)); Kitchen.Tag(m, Kitchen.HeroLayer); foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; }
                m.gameObject.SetActive(true); float u = Mathf.Clamp01(f.Since / .22f); m.position = f.At + Vector3.up * ((f.Kind == PetiteVapeur.Bug.Ant ? .7f : f.Kind == PetiteVapeur.Bug.Wasp ? .3f : .78f) + Mathf.Sin(f.Since * 12) * .02f) + cam.transform.right * .42f; m.rotation = Quaternion.Euler(0, cam.transform.eulerAngles.y, 0); m.localScale = Vector3.one * (u + Mathf.Sin(u * Mathf.PI) * .5f);
            }
        }

        // ---------- ouverture ----------
        IEnumerator Tasse()
        {
            Set(0, 1, V(-5, 0, -6.9f), 0, true); titles.Big("UNE TASSE VIDE...", 640, 560, 62, 1.1f); var c = g.Goal + Vector3.up * .3f;
            yield return Film(4, t => { }, t => Eye(c, K(t, -1, 6.4f, 5, 3.6f), K(t, -1, -34, 5, -4), K(t, -1, 20, 5, 11), 28, 1), 3);
        }
        IEnumerator Cuisine()
        {
            Set(2, 0, V(-5, 0, -6.9f), 0, true); g.Hero.localScale = Vector3.one * .001f; titles.Big("UNE CUISINE", 640, 545, 66, .3f); titles.Big("PLEINE D'OMBRES", 640, 632, 66, 1.1f);
            yield return Film(4, t => g.Put(V(K(t, -.6f, -3, 4.4f, 31), 0, -6.9f)), t => Eye(V(K(t, -.6f, -3, 4.6f, 33), 2.5f, -2), 13, K(t, -.6f, 26, 4.6f, -22), 9, 34, .3f), 3);
        }
        IEnumerator Anis()
        {
            Set(0, 0, V(2.4f, 0, -2f), 180); titles.Name("ANIS", "UNE THÉIÈRE À VAPEUR", 1.5f);
            yield return Film(4, t => { g.AutoWalk = t < 1.35f ? Vector3.back : Vector3.zero; if (Once(t, 1.75f, 1)) { g.Blow(); shake = .5f; } if (Once(t, 2.9f, 2)) g.Jump(); }, t => Eye(V(K(t, 1, 2.4f, 2.4f, 1.75f), .5f + K(t, 0, .1f, 1.5f, 0), Mathf.Max(g.Feet.z, -5.7f)), K(t, -.5f, 3.4f, 1.6f, 3.3f, 4.5f, 4f), K(t, -.5f, 24, 4.5f, -20), K(t, -.5f, 3, 4.5f, 8), 30, .8f), .5f);
        }

        // ---------- mécanismes ----------
        IEnumerator Tourne()
        {
            Set(0, 0, V(-.6f, 0, -6.3f)); Notch(0, 6); titles.Name("TOURNE", "L'OMBRE DEVIENT UN CHEMIN", .5f); done.Clear();
            yield return Film(6, t => { if (Once(t, .9f, 1) || Once(t, 1.75f, 2)) { g.Blow(); shake = .4f; } g.AutoWalk = t < 3 ? Vector3.zero : g.Feet.x > -5.3f && g.Feet.z < -5 ? Vector3.left : V(.35f, 0, .94f); }, t => Eye(V(K(t, 1.5f, -.6f, 5, -.5f), K(t, 1.6f, .75f, 4.2f, 1.6f), K(t, 1.6f, -4.9f, 4.2f, -1)), K(t, -.5f, 5.2f, 1.6f, 5.6f, 5, 10.5f), K(t, -.5f, -42, 1.6f, -30, 6.5f, 6), K(t, -.5f, 24, 1.6f, 17, 5, 9), 30, .6f), 1.6f);
        }
        IEnumerator Saute()
        {
            Set(0, 0, V(-5, 0, -6.9f), 90, true); for (int i = 0; i < 260; i++) g.Step(Dt); var way = Way(0, 0); int jump = Enumerable.Range(0, way.Count - 1).First(i => way[i].x > -2.2f && Stage.Leaps(way[i], way[i + 1])); var a = way[Mathf.Max(0, jump - 42)]; Debug.Log($"Saut du teaser : {way[jump]} vers {way[jump + 1]}, départ {a}"); g.Put(V(a.x, a.y, Stage.Lane)); g.Hero.rotation = Quaternion.Euler(0, 90, 0);
            foreach (var x in g.Board.plates) if (x.table == 0 && x.tr) foreach (var r in x.tr.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly; titles.Name("SAUTE", "PAR-DESSUS LE VIDE", .3f); var at = g.Eye;
            yield return Film(4, t => { Follow(way, 0); if (Once(t, 3.1f, 1)) g.Jump(); }, t => { at = Vector3.Lerp(at, g.Eye + V(.35f, .45f, 0), .12f); Eye(at, K(t, -.5f, 5.4f, 2, 4.4f, 4.5f, 5.4f), K(t, -.5f, 24, 4.5f, -18), K(t, -.5f, 2, 4.5f, 10), 30, .6f); }, .1f, t => g.Hop > .05f && g.Feet.x < 0 ? .26f : .72f);
        }
        IEnumerator Lampe()
        {
            Set(1, 1, V(0, 0, -7.6f)); Notch(1, 0, 0, 2); for (int i = 0; i < 90; i++) g.Step(Dt); g.Put(V(Tool(1, 2).at.x, 0, -7.6f)); titles.Name("ÉCLAIRE", "FAIS GLISSER LA LAMPE", .2f);
            yield return Film(3, t => { if (Once(t, .55f, 1)) { if (!g.Blow()) Debug.Log("lampe : pas soufflé"); shake = .4f; } }, t => Eye(V(Ox + K(t, -.5f, -.8f, 3.5f, .9f), 1.1f, -3.2f), K(t, -.5f, 14.5f, 3.5f, 13), K(t, -.5f, 14, 3.5f, -10), 13, 34, .3f), 1.2f);
        }
        IEnumerator Courroie()
        {
            Set(1, 0, V(-2.03f, 0, -6.3f)); Notch(0, 6, 6); titles.Name("RELIE", "UN PLATEAU ENTRAÎNE L'AUTRE", .2f);
            yield return Film(3, t => { if (Once(t, .4f, 1) || Once(t, 1.05f, 2)) { g.Blow(); shake = .4f; } }, t => Eye(V(K(t, -.5f, -.9f, 3.4f, .1f), K(t, 1, .5f, 3.4f, 1.3f), K(t, 1, -4.6f, 3.4f, -2)), K(t, -.5f, 7.5f, 3.4f, 10.5f), K(t, -.5f, 26, 3.4f, -8), K(t, .2f, 38, 3.2f, 15), 30, .5f), 1.6f);
        }
        IEnumerator Manivelle()
        {
            Set(2, 1, V(0, 0, -6.3f)); Notch(1, 0, 0, 1); for (int i = 0; i < 90; i++) g.Step(Dt); var c = Tool(1, 2).at; g.Put(V(c.x, 0, -6.3f)); titles.Name("SOULÈVE", "UNE MANIVELLE, UNE ÉTAGÈRE", .2f);
            yield return Film(3, t => { if (Once(t, .4f, 1) || Once(t, 1.5f, 2)) { g.Blow(); shake = .4f; } }, t => Eye(V(Mathf.Lerp(c.x, Ox - 1.1f, K(t, .2f, .45f, 2.4f, .8f)), 1.3f, -2.6f), K(t, -.5f, 9.5f, 3.4f, 8), K(t, -.5f, -26, 3.4f, 10), 12, 31, .5f), 1.6f);
        }
        IEnumerator Minuteur()
        {
            Set(0, 1, V(.34f, 0, -6.3f)); Notch(1, 7); titles.Name("FAIS VITE", "LE MINUTEUR TOURNE", .2f); var p = Tool(1, 0);
            yield return Film(3, t => { if (Once(t, .35f, 1)) { g.Blow(); shake = .4f; } g.AutoWalk = t < 1.05f ? Vector3.zero : t < 2.0f ? Vector3.left : V(-.5f, 0, 1).normalized; }, t => Eye(Vector3.Lerp(p.at + V(0, .45f, -.4f), g.Feet + Vector3.up * .6f, K(t, 1, .1f, 2.4f, .6f)), K(t, -.5f, 4.2f, 1.2f, 4.6f, 3.4f, 7), K(t, -.5f, 34, 3.4f, 6), K(t, -.5f, 30, 3.4f, 14), 31, .6f), 1.6f);
        }

        // ---------- petites bêtes ----------
        Foe Bug(Bug kind, float x, float z, float u, float w, int table = 0) => g.Spawn(kind, V(x, 0, z), V(u, 0, w), table);
        IEnumerator Fourmi()
        {
            Set(0, 0, V(-6.4f, 0, -6.4f), 90); for (int i = 0; i < 60; i++) g.Step(Dt); var a = Bug(PetiteVapeur.Bug.Ant, 3.4f, -6.4f, -4, -6.4f); Bug(PetiteVapeur.Bug.Ant, 5f, -5.8f, 6, -5.8f); Bug(PetiteVapeur.Bug.Ant, 5.6f, -6.9f, 6.4f, -6.9f); titles.Name("LA FOURMI", "ELLE DONNE L'ALERTE", .3f); var look = a.At;
            yield return Film(4, t => { if (Once(t, 1.25f, 1)) g.Put(V(a.At.x - 3.4f, 0, -6.4f)); if (Once(t, 1.3f, 2)) shake = .3f; g.AutoWalk = t > 1.9f ? Vector3.left : Vector3.zero; }, t => { look = Vector3.Lerp(look, a.At, t < .1f ? 1 : .14f); Eye(look + V(K(t, 1.9f, -.1f, 3, .5f), .42f, 0), K(t, -.5f, 2.3f, 1.2f, 2.1f, 1.9f, 1.9f, 3.6f, 4.4f), K(t, -.5f, 22, 1.8f, 42, 4.5f, 50), K(t, -.5f, 7, 4.5f, 11), 32, 1); }, .3f);
        }
        IEnumerator Scarabee()
        {
            Set(2, 0, V(-6.5f, 0, -6.4f), 90); for (int i = 0; i < 60; i++) g.Step(Dt); var a = Bug(PetiteVapeur.Bug.Beetle, 3.4f, -6.5f, -4, -6.5f); titles.Name("LE SCARABÉE", "IL CHARGE TOUT DROIT", .3f); var look = a.At;
            yield return Film(4, t => { if (Once(t, 1f, 1)) { g.Put(V(a.At.x - 4, 0, -6.5f)); g.Hero.rotation = Quaternion.Euler(0, 90, 0); } if (Once(t, 2.1f, 2)) g.Jump(); if (a.Mind == Mind.Dash) shake = .16f; }, t => { look = Vector3.Lerp(look, a.At, t < .1f ? 1 : .2f); Eye(look + V(K(t, 1.4f, 0, 2.1f, -.9f, 4, 0), K(t, 1.4f, .4f, 2.2f, .7f), 0), K(t, -.5f, 3, 1.3f, 2.5f, 2.1f, 5.2f, 4.4f, 4.4f), K(t, -.5f, 58, 1.4f, 48, 2.3f, 8, 4.5f, -8), K(t, -.5f, 5, 4.5f, 11), 32, .9f); }, .3f, t => g.Hop > .1f ? .4f : 1);
        }
        IEnumerator Guepe()
        {
            Set(1, 0, V(-6.5f, 0, -6.4f), 90); for (int i = 0; i < 60; i++) g.Step(Dt); var a = Bug(PetiteVapeur.Bug.Wasp, 3.6f, -6.3f, -4, -6.3f); titles.Name("LA GUÊPE", "ELLE PIQUE D'EN HAUT", .3f); var look = a.At;
            yield return Film(4, t => { if (Once(t, 1.1f, 1)) { g.Put(V(a.At.x - 3.6f, 0, -6.3f)); g.Hero.rotation = Quaternion.Euler(0, 90, 0); } g.AutoWalk = t > 1.95f && t < 2.7f ? V(-.2f, 0, .98f) : Vector3.zero; }, t => { look = Vector3.Lerp(look, a.At, t < .1f ? 1 : .16f); Eye(look + V(K(t, 1.5f, 0, 2.2f, -.8f), K(t, 1.4f, .05f, 2.3f, -.25f), 0), K(t, -.5f, 2.9f, 1.4f, 2.3f, 2.4f, 5), K(t, -.5f, 60, 1.6f, 36, 4.5f, 4), K(t, -.5f, -4, 1.4f, -2, 2.3f, 13, 4.5f, 14), 32, .9f); }, .3f, t => a.Mind == Mind.Dash ? .55f : 1);
        }
        IEnumerator Souris()
        {
            Set(2, 0, V(-6.5f, 0, -6.4f), 90); for (int i = 0; i < 60; i++) g.Step(Dt); g.Invincible = false; var a = Bug(PetiteVapeur.Bug.Mouse, 5.9f, -6.2f, -4, -6.2f); titles.Name("LA SOURIS", "ELLE CHIPE TON OR", .3f); var look = a.At; bool stolen = false;
            yield return Film(4, t =>
            {
                if (Once(t, .85f, 1)) { g.Put(V(a.At.x - 2.7f, 0, -6.2f)); g.Hero.rotation = Quaternion.Euler(0, 200, 0); }
                if (!stolen && a.Mind == Mind.Return && t > 1.2f) { stolen = true; shake = .6f; for (int i = 0; i < 3; i++) { var n = Models.Part(a.t, Shapes.Nugget, Art.Nugget, V((i - 1) * .13f, .62f + i % 2 * .09f, -.1f + i % 2 * .12f), V(.13f, .11f, .15f)); Kitchen.Tag(n, Kitchen.NearLayer); } }
            }, t => { look = Vector3.Lerp(look, a.At, t < .1f ? 1 : .15f); Eye(look + V(K(t, 1.3f, -.1f, 2.2f, -.5f, 3.4f, .2f), .45f, 0), K(t, -.5f, 3.2f, 1.2f, 2.6f, 2.3f, 4.4f, 4.4f, 3.6f), K(t, -.5f, 52, 1.4f, 34, 4.5f, -34), K(t, -.5f, 5, 4.5f, 13), 32, .9f); }, .3f);
        }
        IEnumerator Attaque()
        {
            Set(0, 0, V(2.6f, 0, -6.2f), 200); for (int i = 0; i < 60; i++) g.Step(Dt); var c = V(2.6f, 0, -6.2f); for (int i = 0; i < 6; i++) { var d = Quaternion.Euler(0, i * 60 + 20, 0) * Vector3.forward; d.z *= .55f; Bug(i == 2 ? PetiteVapeur.Bug.Wasp : i == 4 ? PetiteVapeur.Bug.Beetle : PetiteVapeur.Bug.Ant, c.x + d.x * 2.6f, Mathf.Max(-7.5f, c.z + d.z * 2.6f), c.x + d.x * 1.1f, c.z + d.z * 1.1f); } titles.Name("RIPOSTE !", "SOUFFLE, PUIS ÉBOUILLANTE", .5f);
            yield return Film(4, t => { if (Once(t, .95f, 1)) { g.Blow(); shake = 1.2f; } if (Once(t, 2f, 2) || Once(t, 3.35f, 3)) { g.Jet(); shake = .8f; } }, t => Eye(c + V(0, .55f, 0), K(t, -.5f, 4.6f, .9f, 4f, 1.4f, 5.4f, 4.5f, 5.8f), K(t, -.5f, -38, 4.5f, 34), K(t, -.5f, 14, 1.2f, 24, 4.5f, 20), 32, .6f), .2f, t => t > .98f && t < 1.5f ? .35f : 1);
        }

        // ---------- montage rapide ----------
        IEnumerator Gelee()
        {
            Set(0, 0, V(2.2f, 0, -1.8f)); titles.Big("QUATRE RECETTES", 640, 620, 70, .1f);
            yield return Film(1, t => g.AutoWalk = g.Feet.y > .01f || t > .5f ? Vector3.zero : Vector3.forward, t => Eye(V(K(t, 0, 2.4f, 1, 4.2f), K(t, 0, .8f, .6f, 1.7f), -.8f), 6, K(t, -.3f, -26, 1.3f, 8), 8, 32, .5f), .5f);
        }
        IEnumerator Diner()
        {
            Set(3, 0, V(-5, 0, -6.9f), 90, true); for (int i = 0; i < 260; i++) g.Step(Dt); var way = Way(3, 0); int k = way.Count / 3; g.Put(V(way[k].x, way[k].y, Stage.Lane)); g.Hero.rotation = Quaternion.Euler(0, 90, 0); titles.Big("QUATRE RECETTES", 640, 620, 70, -3); var at = g.Eye;
            yield return Film(1, t => Follow(way, 0), t => { at = Vector3.Lerp(at, g.Eye + Vector3.up * .5f, .15f); Eye(at, 6.5f, K(t, -.3f, 22, 1.3f, -14), 7, 32, .5f); }, .1f);
        }
        IEnumerator Livre()
        {
            g.OpenMap(); titles.Big("QUATRE RECETTES", 640, 620, 70, -3); while (g.Map.Selected > 0) { g.Map.Go(-1); for (int i = 0; i < 80; i++) g.Step(Dt); }
            yield return Film(1, t => { if (Once(t, .02f, 1)) g.Map.Go(1); }, t => Eye(g.Map.Focus, K(t, -.3f, 9.6f, 1.3f, 8.4f), K(t, -.3f, -9, 1.3f, 7), 52, 28, .3f), 3);
        }
        IEnumerator Secret(int level, float yaw, float dist, float up, string s, float delay, float late = 0)
        {
            front = true; Set(level, 0, default); var e = g.Secret; g.Put(V(e.At.x + .85f, 0, -7.9f)); g.Hero.rotation = Quaternion.Euler(0, -120, 0); for (int i = 0; i < 40; i++) g.Step(Dt); g.Blow(); for (int i = 0; i < 90; i++) g.Step(Dt); titles.Big(s, 640, 620, 70, delay);
            if (late > 0) { done.Add(1); g.Blow(); g.Put(V(e.At.x + (level == 3 ? 3.2f : .85f), 0, -7.4f)); } yield return Film(1, t => { if (Once(t, .08f, 1)) { g.Blow(); shake = .5f; } }, t => Eye(e.At + V(.2f, up, 0), dist, K(t, -.3f, yaw - 9, 1.3f, yaw + 9), 14, 32, .5f), Mathf.Max(.1f, late)); front = false;
        }
        IEnumerator Popcorn() => Secret(1, 10, 5, .8f, "DES SECRETS PARTOUT", .05f);
        IEnumerator Gateau() => Secret(2, -10, 4.6f, .7f, "DES SECRETS PARTOUT", -3, .7f);
        IEnumerator Roti() => Secret(3, 22, 4.4f, .6f, "DES SECRETS PARTOUT", -3, 1.2f);

        // ---------- final ----------
        IEnumerator Verse()
        {
            Set(0, 1, V(-5, 0, -6.9f), 90, true); for (int i = 0; i < 200; i++) g.Step(Dt); g.Put(V(g.Goal.x - 1.5f, g.Goal.y, Stage.Lane)); g.Hero.rotation = Quaternion.Euler(0, 90, 0); titles.Big("REMPLIS TA TASSE !", 640, 590, 66, 1.6f);
            yield return Film(4, t => g.AutoWalk = Vector3.right, t => Eye(g.Goal + V(-.25f, .65f, 0), K(t, -.5f, 6, 4.5f, 4), K(t, -.5f, -26, 4.5f, 14), K(t, -.5f, 6, 4.5f, 13), 30, .9f), .1f);
        }
        IEnumerator Fin()
        {
            Set(3, 0, V(-6.6f, 0, -7.2f), 90); for (int i = 0; i < 60; i++) g.Step(Dt); foreach (Transform t in g.transform) if (t.name == Levels.All[3].name) foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false; foreach (var x in g.Board.plates) if (x.tr) x.tr.gameObject.SetActive(false);
            var logo = Logo.Build(g.transform); logo.localScale = Vector3.one * .82f; Kitchen.Tag(logo, Kitchen.OffLayer); foreach (var (at, power) in new[] { (V(-3.5f, 5, -12), 80f), (V(5, 2.5f, -12), 38f) }) { var l = new GameObject("Projecteur du logo").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = at; l.type = LightType.Point; l.range = 40; l.intensity = power; l.color = Palette.Hex("FFE9CC"); l.shadows = LightShadows.None; l.GetUniversalAdditionalLightData().renderingLayers = Kitchen.OffLayer | Kitchen.HeroLayer | Kitchen.NearLayer; } var home = V(0, .86f, -4.2f); Foe[] pack = null; titles.Plate("JOUE MAINTENANT SUR LITTLESTEAM.RALAIKOA.COM", 640, 664, 22, 2.4f);
            yield return Film(7, t =>
            {
                float u = Mathf.Clamp01(t / .45f), fall = (1 - u * u) * 6, b = t > .45f ? Mathf.Exp(-(t - .45f) * 7) * Mathf.Abs(Mathf.Sin((t - .45f) * 13)) * .35f : 0; logo.localPosition = home + Vector3.up * (fall + b); logo.localRotation = Quaternion.Euler(0, Mathf.Sin(t * .5f) * 4, (1 - u) * 5); if (Once(t, .45f, 1)) shake = 1.4f;
                if (Once(t, 1.6f, 2)) { pack = new[] { Bug(PetiteVapeur.Bug.Ant, -6.55f, -7.4f, 6, -7.4f), Bug(PetiteVapeur.Bug.Ant, -6.6f, -6.7f, 6, -6.7f), Bug(PetiteVapeur.Bug.Mouse, -6.6f, -7.1f, 6, -7.1f) }; g.Put(V(-5f, 0, -7.2f)); foreach (var r in pack.SelectMany(f => f.t.GetComponentsInChildren<Renderer>())) r.enabled = true; } g.AutoWalk = t > 1.65f && g.Feet.x < 6.4f ? Vector3.right : Vector3.zero;
            }, t => Eye(V(0, K(t, 0, 2.1f, 6, 1.75f), -4.6f), K(t, -.5f, 15.6f, 7.5f, 14), K(t, 0, -5, 7, 5), 6, 28, .3f), 1);
        }

        // ---------- titres ----------
        /// Les titres en lettres émaillées, filmés par leur propre caméra sur fond transparent ; 100 points de l'écran (1280 x 720) valent un mètre.
        class Titles
        {
            class Let { public Transform t; public Vector3 home; public float at, seed; }
            readonly List<Let> lets = new(); readonly List<(VisualElement e, float at)> plates = new(); readonly VisualElement page, shade; readonly Transform root; readonly Camera eye; readonly RenderTexture image; float shadeAt = 99; bool top; 
            public static Material Mat(string c, float shine) { var m = new Material(Art.Porcelain) { color = Palette.Hex(c) }; m.SetTexture("_BaseMap", null); m.SetTexture("_BumpMap", null); m.SetFloat("_Smoothness", shine); return m; }
            public Titles(VisualElement p)
            {
                page = p; root = new GameObject("Titres du teaser").transform; root.position = new Vector3(0, 160, 0); image = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                foreach (var (at, power, tone) in new[] { (new Vector3(-5, 6, -9), 150f, "FFF1DC"), (new Vector3(7, 1, -8), 70f, "FFE3C0") }) { var l = new GameObject("Projecteur").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = at; l.type = LightType.Point; l.range = 34; l.intensity = power; l.color = Palette.Hex(tone); l.shadows = LightShadows.None; }
                eye = new GameObject("Caméra des titres").AddComponent<Camera>(); eye.transform.SetParent(root, false); eye.transform.localPosition = Vector3.back * (3.6f / Mathf.Tan(12 * Mathf.Deg2Rad)); eye.fieldOfView = 24; eye.nearClipPlane = 1; eye.farClipPlane = 40; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(.12f, .22f, .45f, 0); eye.allowHDR = false; eye.targetTexture = image; eye.depth = -5;
                // un voile sombre en bas, pour lire les titres sur n'importe quelle image
                var g = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 64; y++) { float k = 1 - y / 63f; g.SetPixel(0, y, new Color(.03f, .05f, .12f, k * k * (3 - 2 * k) * .78f)); } g.Apply(); shade = Full(g); shade.style.top = Length.Percent(52); shade.style.opacity = 0; var view = Full(null); view.style.backgroundImage = Background.FromRenderTexture(image); 
            }
            VisualElement Full(Texture2D t) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; if (t) e.style.backgroundImage = t; e.style.backgroundSize = new BackgroundSize(Length.Percent(100), Length.Percent(100)); page.Add(e); return e; }
            static float Measure(string s, float h) { float w = -h * .117f; foreach (char c in s) w += (c == ' ' ? h * .28f : Logo.Trace(c.ToString(), h, null) + h * .117f); return w; }
            void Letters(string s, float x, float y, float px, float at)
            {
                float h = px / 100; var face = Mat("FFF3D2", .6f); var edge = Mat("1E4A9E", .82f); x = x / 100 - 6.4f; foreach (char c in s) { if (c == ' ') { x += h * .28f; continue; } float w = Logo.Trace(c.ToString(), h, null); var n = Models.Node(c.ToString(), root, new Vector3(x + w / 2, 3.6f - y / 100, 0)); Logo.Glyph(n, c, h, h * .29f, h * .067f, face, edge); lets.Add(new Let { t = n, home = n.localPosition, at = at + lets.Count * .028f, seed = lets.Count * 1.7f }); x += w + h * .117f; }
                shadeAt = Mathf.Min(shadeAt, at);
            }
            /// Grande phrase centrée ; y : milieu de la ligne.
            public void Big(string s, float cx, float y, float px, float at) => Letters(s, cx - Measure(s, px) / 2, y, px, at);
            /// Nom en bas à gauche, et sa légende sur une plaque émaillée.
            public void Name(string s, string under, float at) { top = true; Letters(s, 64, 96, 92, at); Plate(under, 0, 184, 24, at + .35f, 56); }
            public void Plate(string s, float cx, float y, float px, float at, float left = -1)
            {
                float w = Logo.Trace(s, px, null) + 44, h = px * 1.95f; var e = Relief.Clay(new VisualElement(), Palette.Hex("1E4A9E"), h / 2); e.style.position = Position.Absolute; e.style.width = w; e.style.height = h; e.style.left = left >= 0 ? left : cx - w / 2; e.style.top = y - h / 2; e.generateVisualContent += x => Relief.Write(x, s, px, new Vector2(22, (h - px) / 2), Palette.Hex("FFF3D2")); page.Add(e); plates.Add((e, at)); shadeAt = Mathf.Min(shadeAt, at);
            }
            public void At(float t)
            {
                shade.style.top = top ? 0 : Length.Percent(52); shade.style.bottom = top ? Length.Percent(56) : 0; shade.style.scale = new Scale(new Vector2(1, top ? -1 : 1)); shade.style.opacity = Mathf.Clamp01((t - shadeAt + .1f) / .4f) * (top ? .75f : 1);
                foreach (var l in lets) { float u = Mathf.Clamp01((t - l.at) / .42f); l.t.gameObject.SetActive(u > 0); if (u <= 0) continue; float e = 1 + 2.4f * Mathf.Pow(u - 1, 3) + 1.4f * Mathf.Pow(u - 1, 2); l.t.localPosition = l.home + new Vector3(0, (e - 1) * 2.2f, (1 - u) * -2); l.t.localRotation = Quaternion.Euler(-7 + (1 - e) * -60, (1 - e) * 120 + Mathf.Sin(t * 1.9f + l.seed * .35f) * 9, Mathf.Sin(l.seed * 2) * 3); }
                foreach (var (e, at) in plates) { float u = Mathf.Clamp01((t - at) / .3f); u = 1 - Mathf.Pow(1 - u, 3); e.style.opacity = u; e.style.translate = new Translate((1 - u) * -46, 0); }
            }
            public void Close() { eye.targetTexture = null; image.Release(); }
        }
    }
}
