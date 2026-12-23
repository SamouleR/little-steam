using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    public enum Wave { Sine, Triangle, Saw }

    /// Les bruits sont synthétisés par le code ; la musique vient de Resources/Musique.
    public class Sfx : MonoBehaviour
    {
        float MusicVol => Prefs.Music; float SfxVol => Prefs.Effects; AudioSource wind;
        readonly AudioSource[] pool = new AudioSource[24];
        readonly Dictionary<(int, int, Wave), AudioClip> cache = new();
        AudioClip hiss; AudioSource gust; int next;

        void Awake()
        {
            for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            const int R = 44100; int n = (int)(R * .6f); var d = new float[n]; float lo = 0, hi = 0; var rng = new System.Random(4);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, x = (float)rng.NextDouble() * 2 - 1, k = Mathf.Lerp(.25f, .65f, t); lo += k * (x - lo); hi += .12f * (lo - hi);
                d[i] = (lo - hi) * .7f * Mathf.Min(1, t * 40) * Mathf.Exp(-t * 5) + Mathf.Sin(i * Mathf.PI * 2 * (1250 + 300 * t) / R) * .1f * Mathf.Exp(-t * 7);
            }
            hiss = AudioClip.Create("vapeur", n, 1, R, false); hiss.SetData(d, 0);
            // souffle de la bouilloire et de la pièce : bruit très grave, bouclé sans raccord
            int w = R * 8, x0 = R; var e = new float[w + x0]; float a1 = 0, a2 = 0; for (int i = 0; i < e.Length; i++) { a1 += .012f * ((float)rng.NextDouble() * 2 - 1 - a1); a2 += .02f * (a1 - a2); e[i] = a2 * 9; }
            var o = new float[w]; for (int i = 0; i < w; i++) { float k = Mathf.Min(1, i / (float)x0); o[i] = i < x0 ? e[i] * Mathf.Sqrt(k) + e[w + i] * Mathf.Sqrt(1 - k) : e[i]; }
            var c = AudioClip.Create("souffle", w, 1, R, false); c.SetData(o, 0); wind = gameObject.AddComponent<AudioSource>(); wind.clip = c; wind.loop = true; wind.volume = 0; wind.Play();
            // la bouffée tenue : souffle clair, bouclé lui aussi
            w = R * 2; x0 = R / 2; e = new float[w + x0]; lo = hi = 0; for (int i = 0; i < e.Length; i++) { lo += .5f * ((float)rng.NextDouble() * 2 - 1 - lo); hi += .1f * (lo - hi); e[i] = (lo - hi) * .7f; } o = new float[w]; for (int i = 0; i < w; i++) { float k = Mathf.Min(1, i / (float)x0); o[i] = i < x0 ? e[i] * Mathf.Sqrt(k) + e[w + i] * Mathf.Sqrt(1 - k) : e[i]; }
            c = AudioClip.Create("bouffée tenue", w, 1, R, false); c.SetData(o, 0); gust = gameObject.AddComponent<AudioSource>(); gust.clip = c; gust.loop = true; gust.playOnAwake = false; gust.volume = 0; for (int i = 0; i < 2; i++) { deck[i] = gameObject.AddComponent<AudioSource>(); deck[i].playOnAwake = false; deck[i].loop = true; deck[i].volume = 0; }
        }

        AudioClip Clip(float f, float len, Wave w)
        {
            var key = (Mathf.RoundToInt(f), Mathf.RoundToInt(len * 100), w); if (cache.TryGetValue(key, out var c)) return c;
            const int R = 44100; int n = (int)(R * len); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float p = Mathf.Repeat(key.Item1 * (i / (float)R), 1), t = i / (float)n;
                float s = w == Wave.Sine ? Mathf.Sin(p * Mathf.PI * 2) : w == Wave.Triangle ? 1 - 4 * Mathf.Abs(p - .5f) : (p * 2 - 1) * .5f;
                d[i] = s * Mathf.Min(1, i / 400f) * Mathf.Exp(-t * 5.5f) * Mathf.Min(1, (1 - t) * 12);
            }
            c = AudioClip.Create("note", n, 1, R, false); c.SetData(d, 0); return cache[key] = c;
        }
        /// Son, retard, volume : écouté par le tournage du teaser.
        public static System.Action<AudioClip, float, float> Heard;
        void Out(AudioClip c, float delay, float vol) { Heard?.Invoke(c, delay, vol); var s = pool[next++ % pool.Length]; s.clip = c; s.volume = vol; s.PlayDelayed(delay); }

        public void Note(float f, float delay = 0, float len = .4f, float vol = .4f, Wave w = Wave.Sine) => Out(Clip(f, len, w), delay, vol * SfxVol);
        public void Arpeggio(float step, float len, float vol, params float[] f) { for (int i = 0; i < f.Length; i++) Note(f[i], i * step, len, vol); }
        public void Steam() => Out(hiss, 0, .8f * SfxVol);

        /// Le thé qui coule : des bulles de plus en plus aiguës à mesure que la tasse se remplit.
        public void Pour() { for (int i = 0; i < 34; i++) Note(Mathf.Round((380 + i * 14 + Random.Range(-60, 60)) / 20) * 20, i * .045f, .09f, .1f); }
        /// Une page qui tourne.
        public void Page() { for (int i = 0; i < 7; i++) Note(900 + i * 180, i * .022f, .06f, .035f, Wave.Saw); Note(220, .17f, .08f, .1f, Wave.Triangle); }
        public void Tick() => Note(1320, 0, .05f, .07f, Wave.Triangle); // on passe sur un bouton
        public void Tap() { Note(520, 0, .05f, .1f, Wave.Triangle); Note(1040, .02f, .07f, .05f); } // clic de souris
        public void Click() { Note(1760, 0, .5f, .12f); Note(2637, .015f, .35f, .06f); } // porcelaine qui tinte

        // ---------- musique ----------
        /// Un morceau par lieu : le menu, puis chacun des quatre repas. Composés par Travail/outils/musique.js.
        static readonly string[] Songs = { "menu", "matin", "midi", "gouter", "soir" };
        readonly AudioSource[] deck = new AudioSource[2]; readonly AudioClip[] songs = new AudioClip[5]; int on, playing = -1; float duck = 1;
        /// Morceau voulu, et part de volume (plus bas en pause et pendant les fanfares).
        public int Song; public float Duck = 1; public string Playing => playing < 0 ? "" : Songs[playing]; public AudioSource Deck => deck[on];
        /// Vrai tant qu'Anis souffle sans s'arrêter.
        public bool Blowing;

        void Update()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); wind.volume = SfxVol * (.09f + .06f * Mathf.PerlinNoise(Time.unscaledTime * .13f, 3)); gust.volume = Mathf.MoveTowards(gust.volume, Blowing ? .32f * SfxVol : 0, dt * 3); if (gust.volume > 0 && !gust.isPlaying) gust.Play(); else if (gust.volume <= 0 && gust.isPlaying) gust.Stop();
            if (Song != playing) { var c = songs[Song] ? songs[Song] : songs[Song] = Resources.Load<AudioClip>("Musique/" + Songs[Song]); playing = Song; on = 1 - on; deck[on].clip = c; deck[on].volume = 0; deck[on].Play(); }
            duck = Mathf.MoveTowards(duck, Duck, dt * 1.2f); for (int i = 0; i < 2; i++) { bool here = i == on; fade[i] = Mathf.MoveTowards(fade[i], here ? 1 : 0, dt / 1.4f); deck[i].volume = fade[i] * duck * MusicVol * .8f; if (!here && fade[i] <= 0 && deck[i].isPlaying) deck[i].Stop(); }
        }
        readonly float[] fade = new float[2];
    }
}
