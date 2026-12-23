using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace PetiteVapeur
{
    /// Recrée la scène, les matières de base et les réglages du projet. Menu "Petite Vapeur > Réinstaller la scène".
    public static class ProjectSetup
    {
        const string Dir = "Assets/PetiteVapeur/", Res = Dir + "Resources/", ScenePath = Dir + "Jeu.unity";

        [MenuItem("Petite Vapeur/Réinstaller la scène")]
        public static void Run()
        {
            if (!Resources.Load<Material>("Matieres/Bois") || System.Environment.CommandLine.Contains("-textures")) TextureForge.Run();
            Mat("PVLit", "Universal Render Pipeline/Lit", m => { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; });
            Mat("PVSteam", "Universal Render Pipeline/Particles/Simple Lit", m => { m.DisableKeyword("_EMISSION"); m.renderQueue = 2300; });
            Mat("PVShade", "Universal Render Pipeline/Unlit", m => { m.SetColor("_BaseColor", new Color(.05f, .045f, .085f, .9f)); m.SetFloat("_Surface", 1); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", 10); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0); m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 2900; });
            Mat("PVGhost", "PetiteVapeur/Ghost", m => m.SetColor("_BaseColor", new Color(.34f, .13f, .1f)));

            const string tss = Dir + "Resources/PVTheme.tss"; System.IO.File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss);
            var ps = Asset<PanelSettings>(Res + "PVPanel.asset"); ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss);
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize; ps.referenceResolution = new Vector2Int(1280, 720); ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; ps.match = .7f; EditorUtility.SetDirty(ps);

            AssetDatabase.DeleteAsset(Dir + "Image.asset"); var vp = Asset<VolumeProfile>(Dir + "Image.asset");
            T Fx<T>() where T : VolumeComponent { var c = vp.Add<T>(true); c.SetAllOverridesTo(false); AssetDatabase.AddObjectToAsset(c, vp); return c; }
            Fx<Tonemapping>().mode.Override(TonemappingMode.ACES); var bl = Fx<Bloom>(); bl.intensity.Override(.22f); bl.threshold.Override(1.1f);
            Fx<Vignette>().intensity.Override(.27f); var ca = Fx<ColorAdjustments>(); ca.saturation.Override(2); ca.contrast.Override(6); ca.postExposure.Override(.7f); var gr = Fx<FilmGrain>(); gr.intensity.Override(.16f); gr.response.Override(.8f);
            var df = Fx<DepthOfField>(); df.mode.Override(DepthOfFieldMode.Bokeh); df.focalLength.Override(190); df.aperture.Override(9); df.focusDistance.Override(20); df.bladeCount.Override(7); EditorUtility.SetDirty(vp);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Caméra", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>(); cam.fieldOfView = 28; cam.nearClipPlane = .5f; cam.farClipPlane = 150; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.Hex("17110D"); cam.transform.position = new Vector3(-8, 14, -24); cam.transform.LookAt(new Vector3(4, 1, -4));
            var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var sun = new GameObject("Lumière de la pièce", typeof(Light)).GetComponent<Light>(); sun.type = LightType.Directional; sun.color = Palette.Hex("FFE0B8"); sun.intensity = 2.6f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(58, 28, 0);
            var vol = new GameObject("Post-traitement", typeof(Volume)).GetComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = vp;
            new GameObject("Jeu", typeof(Game));
            RenderSettings.skybox = null; RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Palette.Hex("93A9CC"); RenderSettings.ambientEquatorColor = Palette.Hex("A6A6AE"); RenderSettings.ambientGroundColor = Palette.Hex("8C8C94");
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.defaultReflectionResolution = 256; RenderSettings.reflectionIntensity = 1; RenderSettings.fog = false;
            EditorSceneManager.SaveScene(scene, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); urp.shadowDistance = 45; var su = new SerializedObject(urp); su.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096; su.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue = 2048; su.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8; su.ApplyModifiedPropertiesWithoutUndo(); urp.supportsCameraDepthTexture = true; urp.supportsCameraOpaqueTexture = false; urp.shadowCascadeCount = 1; urp.mainLightShadowmapResolution = 4096; urp.msaaSampleCount = 4; EditorUtility.SetDirty(urp);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset")) if (o && o.name == "ScreenSpaceAmbientOcclusion")
            { var so = new SerializedObject(o); so.FindProperty("m_Settings.Intensity").floatValue = 1.6f; so.FindProperty("m_Settings.Radius").floatValue = .28f; so.FindProperty("m_Settings.DirectLightingStrength").floatValue = .45f; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o); }
            PlayerSettings.productName = "Petite Vapeur"; PlayerSettings.companyName = "Petite Vapeur"; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Petite Vapeur/Construire pour Windows")]
        public static void Build()
        {
            var r = BuildPipeline.BuildPlayer(new[] { ScenePath }, (System.Environment.GetEnvironmentVariable("PV_BUILD") ?? "Builds/Windows") + "/PetiteVapeur.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log("Construction : " + r.summary.result + ", erreurs : " + r.summary.totalErrors);
            if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// Version pour navigateur. Elle se construit dans une copie du projet (Travail/outils/web.sh), pour ne pas convertir celui-ci.
        public static void BuildWeb()
        {
            PlayerSettings.WebGL.template = "PROJECT:LittleSteam"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.nameFilesAsHashes = true; PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance; PlayerSettings.WebGL.initialMemorySize = 256; PlayerSettings.runInBackground = true;
            var r = BuildPipeline.BuildPlayer(new[] { ScenePath }, System.Environment.GetEnvironmentVariable("PV_BUILD"), BuildTarget.WebGL, BuildOptions.None); Debug.Log("Construction : " + r.summary.result + ", erreurs : " + r.summary.totalErrors);
            if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static Material Mat(string n, string shader, System.Action<Material> f)
        {
            var s = Shader.Find(shader); if (!s) throw new System.Exception("Shader introuvable : " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(Res + n + ".mat");
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, Res + n + ".mat"); } m.shader = s; f(m); EditorUtility.SetDirty(m); return m;
        }
        static T Asset<T>(string path) where T : ScriptableObject { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); } return a; }
    }
}
