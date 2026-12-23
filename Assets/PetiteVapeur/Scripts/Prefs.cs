using UnityEngine;

namespace PetiteVapeur
{
    /// Options et records, gardés d'une partie à l'autre.
    public static class Prefs
    {
        static float F(string k, float d) => PlayerPrefs.GetFloat("pv." + k, d);
        static void F(string k, float v, bool _) => PlayerPrefs.SetFloat("pv." + k, v);
        static int I(string k, int d) => PlayerPrefs.GetInt("pv." + k, d);
        static void I(string k, int v, bool _) => PlayerPrefs.SetInt("pv." + k, v);

        public static float Music { get => F("music", .7f); set => F("music", value, true); }
        public static float Effects { get => F("sfx", .8f); set => F("sfx", value, true); }
        public static float Sensitivity { get => F("sens", .5f); set => F("sens", value, true); } // 0..1
        public static float Turn => Mathf.Lerp(.4f, 1.6f, Sensitivity);
        public static bool InvertX { get => I("invx", 0) == 1; set => I("invx", value ? 1 : 0, true); }
        public static bool InvertY { get => I("invy", 0) == 1; set => I("invy", value ? 1 : 0, true); }
        public static int TextSize { get => I("text", 0); set => I("text", value, true); }
        public static float TextScale => 1 + TextSize * .15f;
        public static int Quality { get => I("quality", 1); set => I("quality", value, true); } // 0 légère, 1 belle, 2 superbe
        /// Finesse de l'image. Dans l'éditeur on ne touche pas au réglage du projet.
        public static void Render() { if (!Application.isEditor && UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset a) a.renderScale = Quality == 0 ? .75f : Quality == 1 ? 1 : 1.3f; }
        /// Version pour navigateur : pas de bouton Quitter, et c'est la page qui règle la taille de l'image.
#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool Web = true;
#else
        public const bool Web = false;
#endif
        public static bool Full { get => Screen.fullScreen; set { if (Web) { Screen.fullScreen = value; return; } var r = Screen.currentResolution; if (value) Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow); else Screen.SetResolution(1280, 720, FullScreenMode.Windowed); } }

        /// Réserve de vapeur : le nombre de chocs qu'Anis peut encaisser (3 à 9).
        public static int Steam { get => Mathf.Clamp(I("vapeur", 3), 3, 9); set => I("vapeur", Mathf.Clamp(value, 3, 9), true); }
        /// Vrai quand les quatre recettes sont réussies ; Feted : la fête du livre a déjà eu lieu.
        public static bool Complete { get { for (int i = 0; i < Levels.All.Length; i++) if (Sugars(i) < 0) return false; return true; } }
        public static bool Feted { get => I("fete", 0) == 1; set => I("fete", value ? 1 : 0, true); }
        public static string Day(int i) => PlayerPrefs.GetString("pv.jour" + i, "");
        /// Surprises trouvées, une par recette.
        public static int Found { get { int n = 0; for (int i = 0; i < Surprise.Count; i++) n += I("surprises", 0) >> i & 1; return n; } }
        public static void Find(int i) { I("surprises", I("surprises", 0) | 1 << i, true); PlayerPrefs.Save(); }
        // records : -1 ou 0 = niveau jamais terminé
        public static int Sugars(int i) => I("cuisine" + i, 0) - 1;
        public static int Flakes(int i) => I("or" + i, 0);
        public static float Time(int i) => F("duree" + i, 0);
        /// Garde le meilleur résultat ; renvoie vrai si le temps est un nouveau record.
        public static bool Record(int i, int sugars, int flakes, float time)
        {
            PlayerPrefs.SetString("pv.jour" + i, System.DateTime.Now.ToString("dd/MM/yyyy")); bool best = Time(i) <= 0 || time < Time(i); I("cuisine" + i, Mathf.Max(I("cuisine" + i, 0), sugars + 1), true); I("or" + i, Mathf.Max(Flakes(i), flakes), true); if (best) F("duree" + i, time, true); PlayerPrefs.Save(); return best;
        }
        /// Cloches dorées déjà prises dans une recette, un bit par cloche : elles restent acquises.
        public static void Ring(int i, int n) { I("cloches" + i, I("cloches" + i, 0) | 1 << n, true); PlayerPrefs.Save(); }
        public static int Bells(int i) { int n = 0; for (int b = I("cloches" + i, 0); b > 0; b >>= 1) n += b & 1; return n; }
        /// Conseils déjà compris : ils ne reviennent plus.
        public static int Learned(string k) => I("learn." + k, 0);
        public static void Learn(string k) => I("learn." + k, Learned(k) + 1, true);
    }
}
