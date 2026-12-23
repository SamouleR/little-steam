using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    /// Le grand titre de fin, en vrai volume : des lettres émaillées qui tombent en tournant et une pluie d'éclats d'or, filmées par leur propre caméra.
    /// Un mètre vaut 100 points de l'interface ; l'image, au fond transparent, est posée par-dessus l'écran.
    public class Trophy : MonoBehaviour
    {
        class Sign { public Transform t; public Vector3 home; public float delay, seed; public bool rung; }
        class Bit { public Transform t; public float x, z, speed, off, spin; public Vector3 axis; }
        const float View = 7.2f, Fov = 24; readonly List<Sign> signs = new(); readonly List<Bit> bits = new(); Transform word; Camera cam; float time, small, aspect = 16 / 9f, side; bool tidy; float since; System.Action<int> ring;
        public RenderTexture Image { get; private set; } public int Count => signs.Count;

        /// ring est appelé à l'arrivée de chaque lettre.
        public static Trophy Open(string[] words, System.Action<int> ring) { var t = new GameObject("Grand titre").AddComponent<Trophy>(); t.transform.position = new Vector3(0, 90, 0); t.ring = ring; t.Build(words); return t; }
        /// Range le titre en petit, en haut de l'écran, décalé de x points.
        public void Tidy(float x) { tidy = true; since = time; side = x / 100; }
        void Build(string[] words)
        {
            Material Mat(string c, float shine) { var m = new Material(Art.Porcelain) { color = Palette.Hex(c) }; m.SetTexture("_BaseMap", null); m.SetTexture("_BumpMap", null); m.SetFloat("_Smoothness", shine); return m; } var face = Mat("FFF3D2", .6f); var edge = Mat("1E4A9E", .82f); word = Models.Node("Titre", transform);
            for (int r = 0; r < words.Length; r++)
            {
                const float H = 1.72f; var s = words[r].ToUpperInvariant(); float w = -.2f; foreach (char c in s) w += c == ' ' ? .32f : Logo.Trace(c.ToString(), H, null) + .2f; float x = -w / 2; foreach (char c in s)
                {
                    float wide = Logo.Trace(c.ToString(), H, null); if (c == ' ') { x += .32f; continue; } var n = Models.Node(c.ToString(), word, new Vector3(x + wide / 2, 1.05f - r * 2.45f, 0)); Logo.Glyph(n, c, H, .5f, .115f, face, edge); int k = signs.Count; signs.Add(new Sign { t = n, home = n.localPosition, delay = .08f + k * .062f, seed = k * 1.7f }); x += wide + .2f;
                }
            }
            var rng = new System.Random(5); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); for (int i = 0; i < 54; i++) { var t = Models.Part(transform, Shapes.Nugget, Art.Nugget, new Vector3(0, 50, 0), new Vector3(.11f, .09f, .13f) * R(.7f, 1.6f)); bits.Add(new Bit { t = t, x = R(-.52f, .52f), z = i % 3 == 0 ? R(-2.5f, -1) : R(.8f, 3), speed = R(1.5f, 3), off = R(0, 3.2f), spin = R(90, 320), axis = new Vector3(R(-1, 1), R(-1, 1), R(-1, 1)).normalized }); }
            foreach (var (at, power, tone) in new[] { (new Vector3(-5, 6, -9), 150f, "FFF1DC"), (new Vector3(7, 1, -8), 70f, "FFE3C0") }) { var l = new GameObject("Projecteur").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = at; l.type = LightType.Point; l.range = 34; l.intensity = power; l.color = Palette.Hex(tone); l.shadows = LightShadows.None; }
            cam = new GameObject("Caméra du titre").AddComponent<Camera>(); cam.transform.SetParent(transform, false); cam.transform.localPosition = Vector3.back * (View / 2 / Mathf.Tan(Fov / 2 * Mathf.Deg2Rad)); cam.fieldOfView = Fov; cam.nearClipPlane = 1; cam.farClipPlane = 40; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f, .22f, .45f, 0); cam.allowHDR = false; Fit(aspect); Pose(0);
        }
        /// Adapte l'image à la forme de l'écran.
        public void Fit(float a)
        {
            if (float.IsNaN(a) || a < .3f || Image && Mathf.Abs(a - aspect) < .01f) return; aspect = a; var old = Image; Image = new RenderTexture(Mathf.RoundToInt(1080 * a), 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Grand titre" }; cam.targetTexture = Image; if (old) { old.Release(); Destroy(old); }
        }
        void Update() => Pose(Mathf.Min(.05f, Time.unscaledDeltaTime));
        void Pose(float dt)
        {
            time += dt; small = Mathf.MoveTowards(small, tidy ? 1 : 0, dt / .5f); float k = small * small * (3 - 2 * small), scale = Mathf.Lerp(1, .31f, k); word.localScale = Vector3.one * scale; word.localPosition = Vector3.Lerp(Vector3.zero, new Vector3(side, 2.74f, 0), k);
            foreach (var s in signs)
            {
                float u = (time - s.delay) / .62f; s.t.gameObject.SetActive(u > 0); if (u <= 0) continue; if (!s.rung) { s.rung = true; ring?.Invoke(signs.IndexOf(s)); } u = Mathf.Min(1, u); float e = 1 + 2.4f * Mathf.Pow(u - 1, 3) + 1.4f * Mathf.Pow(u - 1, 2), idle = Mathf.Clamp01(time - s.delay - .5f);
                s.t.localPosition = s.home + new Vector3(0, (1 - e) * 5.5f + Mathf.Sin(time * 2.4f + s.seed) * .045f * idle, (1 - u) * -3); s.t.localRotation = Quaternion.Euler(-9 + (1 - e) * 70, (1 - e) * -250 + Mathf.Sin(time * 1.5f + s.seed * .35f) * 17 * idle, Mathf.Sin(s.seed * 2) * 3);
            }
            foreach (var b in bits) { float f = (time - .3f - b.off) * b.speed; if (f < 0 || tidy && (since - .3f - b.off < 0 || Mathf.Floor(f / (View * 1.3f)) > Mathf.Floor((since - .3f - b.off) * b.speed / (View * 1.3f)))) { b.t.gameObject.SetActive(false); continue; } b.t.gameObject.SetActive(true); /* une fois le titre rangé, la pluie s'arrête */ b.t.localPosition = new Vector3(b.x * View * aspect * (1 + b.z * .05f) + Mathf.Sin(time * 1.4f + b.off * 5) * .2f, View * .62f - Mathf.Repeat(f, View * 1.3f), b.z); b.t.localRotation = Quaternion.AngleAxis(time * b.spin, b.axis); }
        }
        void OnDestroy() { if (cam) cam.targetTexture = null; if (Image) { Image.Release(); Destroy(Image); } }
    }
}
