using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace PetiteVapeur
{
    public enum Mode { Title, Map, Playing, Paused, Ended, Finale }

    /// Chef d'orchestre : charge un niveau, fait avancer la simulation, gère victoire et défaite.
    public class Game : MonoBehaviour
    {
        [Header("Réglages")]
        [SerializeField] float walkSpeed = 2.7f;
        [SerializeField] float stunTime = 4f;

        public Mode Mode { get; private set; }
        public int Index { get; private set; }
        public Stage Board { get; private set; }
        public int Sugars { get; private set; }
        public int Flakes { get; private set; }
        public int Lives { get; private set; }
        public float Clock { get; private set; }
        public bool Won => endT > 0 && Lives > 0;
        public Vector3 Feet => feet;
        public Transform Hero => pot.root;
        public Vector3 Center { get; private set; }
        public float Size { get; private set; }
        public Sfx Sfx { get; private set; }
        public Carnet Map { get; private set; }
        public CameraRig Rig => rig;
        public bool Record { get; private set; } // le temps de cette partie est le meilleur
        public float Still { get; private set; } // secondes sans bouger, pour les conseils
        /// Direction de marche imposée (monde), et mode manuel : utilisés par les tests.
        public Vector3? AutoWalk; public bool Manual, Invincible;

        class Item { public Transform t; public Vector3 at, size, home; public bool got; public float fly; }
        readonly List<Item> sugars = new(), flakes = new(); readonly List<Foe> foes = new(); public IReadOnlyList<Foe> Foes => foes; public int Chased { get; private set; } float jetT, jetCool; int jets;
        /// Pression revenue pour un nouveau jet, de 0 à 1 ; et pour une bouffée.
        public float JetReady => Mathf.Clamp01(1 - jetCool / JetWait); public float PuffReady => Mathf.Clamp01(1 - cool / .55f); const float JetWait = 1.3f;
        TeapotRig bones; ReflectionProbe probe; Vector3 speed;
        /// Hauteur du saut au-dessus du sol. Le saut passe par-dessus les insectes, mais ne raccourcit pas les énigmes.
        public float Hop { get; private set; } float hopV, crouch, wish, thud, arc = -1; Vector3 arcA, arcB; /// Hauteur où regarder Anis : elle ne plonge pas quand elle passe au-dessus d'un vide.
        public Vector3 Eye => new(feet.x, cling && Hop > 0 ? Mathf.Max(feet.y, Mathf.Min(leapY, feet.y + Hop)) : feet.y, feet.z); bool cling, over; float leapY, leapFrom, fallT;
        /// La flèche au sol.
        public Guide Guide { get; private set; } public float JumpReady => Hop > 0 || crouch > 0 ? 0 : 1;
        Models.Teapot pot; Transform root, tea; Ui ui; Kitchen kitchen; Transform pour; CameraRig rig; ParticleSystem steamFx, sparkFx; 
        Vector3 feet, goal; float vy, drop = -1, rise, cool, hurtT, endT, dripT; bool cardShown, poured;

        /// Sans écran de chargement : tout est prêt dès la première image (essais).
        public static bool Instant; public bool Ready { get; private set; } public Loading Loading { get; private set; }
        void Awake()
        {
            var steps = Build(); if (Instant) { while (steps.MoveNext()) { } Ready = true; Arguments(); } else StartCoroutine(Load(steps));
        }
        /// Chaque étape rend son avancement ; l'écran de chargement se redessine entre deux étapes.
        System.Collections.IEnumerator Load(IEnumerator<float> steps)
        {
            Application.runInBackground = true; Loading = Loading.Open(); yield return null; // le chargement continue même si une autre fenêtre passe devant
            while (!SplashScreen.isFinished) yield return null; yield return null; float t = Time.realtimeSinceStartup; int n = 0;
            while (true) { float s = Time.realtimeSinceStartup; bool more = steps.MoveNext(); if (Sfx) Sfx.enabled = false; if (ui) ui.enabled = false; Debug.Log($"Chargement : étape {n++}, {(Time.realtimeSinceStartup - s) * 1000:0} ms"); if (!more) break; Loading.Goal = steps.Current; yield return null; }
            Loading.Goal = 1; while (!Loading.Full) yield return null; Debug.Log($"Chargement : {Time.realtimeSinceStartup - t:0.0} s"); Loading.Close(ui.Dye, () => { Ready = ui.enabled = Sfx.enabled = true; Caption(); Arguments(); });
        }
        IEnumerator<float> Build()
        {
            Art.Init(); yield return .1f;
            QualitySettings.realtimeReflectionProbes = true; Application.targetFrameRate = Prefs.Web ? -1 : 120; Sfx = gameObject.AddComponent<Sfx>(); yield return .2f; pot = Models.Anis(transform);
            bones = new TeapotRig(pot) { OnStep = () => { Sfx.Note(Random.Range(22, 27) * 80, 0, .06f, .05f); Sfx.Note(Random.Range(6, 8) * 40, 0, .05f, .09f, Wave.Triangle); } };
            steamFx = Particles("Vapeur", -.035f, 2.4f, true); sparkFx = Particles("Éclats", 1, 0, false);
            yield return .25f; kitchen = Kitchen.Create(transform, FindAnyObjectByType<Light>()); yield return .45f; Map = new Carnet(transform); yield return .55f; Kitchen.Tag(pot.root, Kitchen.HeroLayer); pour = Models.Part(transform, Shapes.Cylinder(.02f, .028f, 1, 16), Art.Tea, default, Vector3.one); pour.name = "Filet de thé"; pour.gameObject.SetActive(false);
            rig = Camera.main.gameObject.AddComponent<CameraRig>(); rig.game = this; ui = gameObject.AddComponent<Ui>(); ui.Init(this); yield return .6f; Map.Cover(ui.Cover()); Map.Book.Print(ui.Sheet());
            probe = Models.Node("Sonde de reflets", transform).gameObject.AddComponent<ReflectionProbe>(); probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; probe.resolution = 256; probe.size = Vector3.one * 400; probe.clearFlags = ReflectionProbeClearFlags.SolidColor; probe.backgroundColor = Palette.Hex("5A4636"); probe.hdr = true; probe.cullingMask = ~(1 << 4);
            if (!Instant) for (int i = 0; i < Levels.All.Length; i++) { kitchen.Dress(i); yield return .68f + i * .08f; } // les quatre décors sont prêts d'avance
            Guide = new Guide(transform); Wear(Prefs.Found >= Surprise.Count); Menu();
        }
        void Arguments()
        {
            if (Prefs.Web) return; var arg = System.Environment.GetCommandLineArgs(); if (System.Array.IndexOf(arg, "-muet") >= 0) AudioListener.volume = 0; /* essais en silence */ int at = System.Array.IndexOf(arg, "-ile"); // essai direct : PetiteVapeur.exe -ile 2
            if (at >= 0 && at + 1 < arg.Length && int.TryParse(arg[at + 1], out int n)) { Debug.Log($"Fluidité : prêt après {Time.realtimeSinceStartup:0.0} s"); StartCoroutine(Pace()); if (n is > 0 and < 5) Play(n - 1); if (System.Array.IndexOf(arg, "-options") >= 0) ui.OpenOptions(); if (System.Array.IndexOf(arg, "-carnet") >= 0) OpenMap(); }
        }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Le titre de la fenêtre est changé ici : renommer le produit dans Unity ferait perdre les options et les records déjà enregistrés.
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern System.IntPtr GetActiveWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern bool SetWindowTextW(System.IntPtr w, string s);
        void Start() => Caption(); void Caption() { var w = GetActiveWindow(); if (w != System.IntPtr.Zero) SetWindowTextW(w, "Little Steam"); }
#else
        void Caption() { }
#endif
        System.Collections.IEnumerator Pace() { while (true) { int f = Time.frameCount; yield return new WaitForSecondsRealtime(3); Debug.Log($"Fluidité : {(Time.frameCount - f) / 3f:0} images/s en {Screen.width}x{Screen.height}"); } }

        ParticleSystem Particles(string n, float gravity, float drag, bool soft)
        {
            var p = Models.Node(n, transform).gameObject.AddComponent<ParticleSystem>(); var m = p.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity; m.maxParticles = 500;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, gravity > 0 ? AnimationCurve.Linear(0, 1, 1, 0) : new AnimationCurve(new Keyframe(0, .4f), new Keyframe(.35f, 1), new Keyframe(1, 0)));
            if (drag > 0) { var l = p.limitVelocityOverLifetime; l.enabled = true; l.limit = 100; l.drag = drag; }
            var r = p.GetComponent<ParticleSystemRenderer>(); if (soft)
            {
                r.sharedMaterial = Art.Smoke; r.sortMode = ParticleSystemSortMode.Distance; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .35f, 1, 1.5f)); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
                var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(.55f, .5f), new GradientAlphaKey(0, 1) }); var c = p.colorOverLifetime; c.enabled = true; c.color = g;
                var o = p.rotationOverLifetime; o.enabled = true; o.z = new ParticleSystem.MinMaxCurve(-.6f, .6f);
            }
            else { r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Shapes.Nugget; r.sharedMaterial = Art.Spark; }
            return p;
        }
        static void Emit(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c) => p.Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation = Random.Range(0f, 360f) }, 1);
        static readonly Color Mist = new(1f, .97f, .93f, .68f), MistThin = new(1f, .97f, .93f, .26f);
        static float Rnd(float a, float b) => Random.Range(a, b);
        void Burst(Vector3 at, int n, Color c) { for (int i = 0; i < n; i++) Emit(sparkFx, at, new Vector3(Rnd(-2, 2), Rnd(1.5f, 4), Rnd(-2, 2)), Rnd(.025f, .06f), Rnd(.5f, .9f), c); }

        // ---------- navigation ----------
        public static bool Unlocked(int i) => true; // mode libre : toutes les recettes sont ouvertes
        /// Première recette encore jamais réussie : le carnet s'ouvre à cette page.
        public static int Furthest { get { int i = 0; while (i < Levels.All.Length - 1 && Prefs.Sugars(i) >= 0) i++; return i; } }
        public void Menu() { if (Mode == Mode.Map) { Map.Reading = false; Mode = Mode.Title; ui.Refresh(); return; } Leave(Furthest); Mode = Mode.Title; rig.Snap(); ui.Refresh(); }
        public void OpenMap() { Mode = Mode.Map; Map.Reading = true; ui.Refresh(); }
        /// Retour au carnet, ouvert à la page demandée.
        public void ToMap(int page) { Leave(page); Map.Show(page, true); Map.Step(0, pot, Puff); Mode = Mode.Map; rig.Snap(); ui.Refresh(); }
        /// Les quatre recettes sont réussies : la fête du livre. Finished : elle attend derrière les résultats.
        public bool Finished;
        public void Finale() { if (Finished) { Finished = false; Prefs.Feted = true; PlayerPrefs.Save(); } Leave(0); Map.Show(0, true); Map.Step(0, pot, Puff); Mode = Mode.Finale; rig.Snap(); ui.Refresh(); }
        void Leave(int at)
        {
            Clear(); kitchen.Dress(-1); Ground(); Time.timeScale = 1; Board = null; kitchen.Slide = null; kitchen.Tint = null; for (int k = 0; k < 3; k++) kitchen.Clear(k, false); endT = rise = 0; pour.gameObject.SetActive(false); Lives = 3; hurtT = cool = 0; Map.Show(at); pot.root.gameObject.SetActive(true); pot.body.gameObject.SetActive(true); foreach (var leg in pot.legs) leg.gameObject.SetActive(true); pot.body.localRotation = Quaternion.identity; Map.Step(0, pot, Puff);
            Center = Vector3.zero; kitchen.Stage = false; kitchen.Follow(0, Map.Ship, 0); Mirror(0); steamFx.Clear(); sparkFx.Clear();
        }
        /// Les reflets sont pris depuis la table où l'on se trouve.
        void Mirror(int k) { probe.transform.position = new Vector3(k * Stage.Pitch, 3.5f, -6); probe.RenderProbe(); }
        void Puff(Vector3 at, Vector3 v) => Emit(steamFx, at + new Vector3(Rnd(-.3f, .3f), 0, Rnd(-.3f, .3f)), v, Rnd(.35f, .7f), Rnd(1.6f, 2.8f), new Color(1, .98f, .95f, .42f));
        public void Play(int i) { Mode = Mode.Playing; Load(i); Time.timeScale = 1; if (!Manual) { rig.Tour(); kitchen.Follow(0, feet, 0); } ui.Refresh(); if (!Touring) ui.Banner(); }
        /// Vrai pendant le survol de présentation : Anis attend, le chronomètre aussi.
        public bool Touring => rig.Touring;
        public Vector3 Goal => goal;
        /// Le survol est fini : à toi de jouer.
        public void Landed() { Mirror(0); ui.Refresh(); ui.Banner(); Sfx.Arpeggio(.08f, .5f, .25f, 523, 659, 784); }
        public void Skip() { if (!Touring) return; rig.SkipTour(); kitchen.Follow(0, feet, 0); Landed(); }
        /// Pose Anis devant une table donnée (essais et photos).
        public void Goto(int table) { feet = new Vector3(table * Stage.Pitch - 3.6f, 0, -6.9f); drop = -1; }
        public void Put(Vector3 at) { feet = at; rise = at.y; drop = -1; }
        public void Pause(bool on) { if (Mode != (on ? Mode.Playing : Mode.Paused)) return; Mode = on ? Mode.Paused : Mode.Playing; Time.timeScale = on ? 0 : 1; ui.Refresh(); }

        void Clear()
        {
            if (root) { root.gameObject.SetActive(false); Destroy(root.gameObject); root = null; }
            Secret?.Reset(); Secret = null; Guide.Hide(); sugars.Clear(); flakes.Clear(); foes.Clear(); Chased = 0; jetT = jetCool = 0;
        }
        void Load(int i)
        {
            Clear(); Map.Hide(); pot.root.localScale = Vector3.one; Record = false; Still = 0;
            Index = i; var L = Levels.All[i]; Board = new Stage(L) { OnPlank = Plank, OnPath = Path, OnRing = _ => { Sfx.Note(1568, 0, .25f, .3f); Sfx.Note(1568, .14f, .25f, .3f); Sfx.Note(1568, .28f, .4f, .3f); } }; kitchen.Slide = Board.LampX; kitchen.Tint = Board.Tint; kitchen.Dress(Board.Mood); for (int k = 0; k < 3; k++) kitchen.Clear(k, k < L.tables.Length && L.tables[k].lamp != null); root = Models.Node(L.name, transform); Board.Build(root); int last = L.tables.Length - 1;
            foreach (var s in L.sugar) { var at = new Vector3(s.x + s.w * Stage.Pitch, s.y, s.z); var t = Models.Sugar(root); t.localPosition = at + Vector3.up * .42f; Kitchen.Tag(t, at.z < -2 ? Kitchen.NearLayer : Kitchen.WallLayer); sugars.Add(new Item { t = t, at = at }); }
            foreach (var f in L.flakes) { var t = Models.Part(root, Shapes.Nugget, Art.Nugget, f + Vector3.up * .3f, new Vector3(.09f, .072f, .105f)); t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; flakes.Add(new Item { t = t, at = f }); }
            for (int k = 0; k <= last; k++) foreach (var (kind, from, to) in L.tables[k].foes) Spawn(kind, from, to, k);
            var e = Stage.Exit(L.tables[last]); goal = new Vector3(last * Stage.Pitch + e.x, e.y, -.48f); Models.Cup(root, out tea).localPosition = goal; pour.gameObject.SetActive(false);
            feet = new Vector3(-3.6f, 0, -6.9f); vy = cool = hurtT = endT = Clock = rise = 0; drop = -1; Sugars = Flakes = 0; Lives = Manual ? 3 : Prefs.Steam; cardShown = poured = false; AutoWalk = null; speed = Vector3.zero; zone = 0;
            pot.root.gameObject.SetActive(true); pot.root.SetPositionAndRotation(feet, Quaternion.identity); Ground();
            Center = new Vector3(0, 2.05f, -2.2f); kitchen.Stage = true; kitchen.Follow(0, feet, 0); Mirror(0); rig.Snap(); steamFx.Clear(); sparkFx.Clear(); kitchen.Appear(Manual); Secret = Surprise.Create(i, kitchen.Front, Sfx);
        }

        // ---------- boucle ----------
        void Update()
        {
            if (Manual || !Ready) return;
            var kb = Keyboard.current; var gp = Gamepad.current; Sfx.Song = Mode is Mode.Title or Mode.Map or Mode.Finale ? 0 : Index + 1; Sfx.Duck = Mode == Mode.Paused ? .45f : Won ? .3f : 1; Holding = false;
            if (Mode == Mode.Playing && !ui.Busy && !Touring)
            {
                Holding = kb != null && kb.vKey.isPressed || gp != null && gp.buttonEast.isPressed;
                if (kb != null && kb.spaceKey.wasPressedThisFrame || gp != null && gp.buttonSouth.wasPressedThisFrame) Jump(); if (kb != null && kb.vKey.wasPressedThisFrame || gp != null && gp.buttonEast.wasPressedThisFrame) wantPuff = true; if (!Holding && !wantPuff) { } else if (wantPuff && Blow() || !Holding) wantPuff = false; var hot = Board?.Near(feet); bool jet = kb != null && kb.xKey.isPressed || gp != null && gp.buttonWest.isPressed, tap = kb != null && kb.xKey.wasPressedThisFrame || gp != null && gp.buttonWest.wasPressedThisFrame; if (tap) { sated = null; Jet(); if (Melts(hot)) sated = null; } else if (!jet) sated = null; else if (Melts(hot) && sated != hot && !hot.Busy) { if (hot.built || hot.tool == Tool.Crank || hot.Make == Make.Spin) sated = hot; else Jet(); } // X maintenu : le sucre fond jusqu'à ce que le chemin sorte
                if (kb != null && kb.rKey.wasPressedThisFrame) ui.Fade(() => Play(Index));
            }
            float dt = Mathf.Min(.05f, Time.deltaTime); Step(dt / 2); Step(dt / 2); Sfx.Blowing = Blowing && Mode == Mode.Playing;
        }

        Vector3 WalkInput()
        {
            if (AutoWalk.HasValue) return AutoWalk.Value;
            var v = Vector2.zero; var kb = Keyboard.current; // touches physiques : WASD en QWERTY = ZQSD en AZERTY
            if (kb != null)
            {
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x++; if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x--;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y++; if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y--;
            }
            if (Gamepad.current != null) v += Gamepad.current.leftStick.ReadValue();
            return rig.Heading * Vector3.ClampMagnitude(new Vector3(v.x, 0, v.y), 1);
        }

        /// Fait avancer le monde de dt secondes.
        public void Step(float dt)
        {
            if (Mode == Mode.Paused || dt <= 0) return;
            if (Mode is Mode.Title or Mode.Map or Mode.Finale) { Map.Joy = Mode == Mode.Finale && !Map.Reading; if (Map.Joy && Random.value < dt * 2.5f) Burst(Map.Ship + new Vector3(Rnd(-1, 1), Rnd(1.6f, 2.6f), 0), 9, Palette.Gold); Map.Step(dt, pot, Puff); kitchen.Follow(0, Map.Ship, dt); for (int i = 0; i < 4; i++) pot.legs[i].localRotation = bones.Rest(i); Drip(dt); return; }
            kitchen.Live(dt); Fly(dt); Secret?.Step(dt, feet);
            if (Touring)
            {
                // Anis tourne le dos, puis se retourne vers la caméra et la salue d'un jet de vapeur
                kitchen.Follow(rig.TourTable, feet, dt); cool = Mathf.Max(0, cool); if (rig.AtAnis) { if (!hello) { hello = true; cool = .55f; Sfx.Steam(); for (int i = 0; i < 26; i++) Emit(steamFx, feet + Vector3.up * .72f, new Vector3(Rnd(-.5f, .5f), Rnd(.9f, 2.4f), Rnd(-.5f, .5f)), Rnd(.3f, .7f), Rnd(.8f, 1.7f), Mist); } } else hello = false;
                Guide.Step(dt, false, false); pot.root.rotation = Quaternion.Slerp(pot.root.rotation, Quaternion.Euler(0, rig.TourTable == 0 && rig.NearAnis ? 215 : 0, 0), 1 - Mathf.Exp(-dt * 5)); Animate(dt, false); return;
            }
            if (Mode == Mode.Playing && endT == 0) Clock += dt;
            cool -= dt; hurtT -= dt; Blast(dt); Board.Tricks(dt); if (Board.Turn(dt)) turnT = .2f; else turnT -= dt; bool rode = Board.Riding; if (Board.Heave(ref feet, dt)) { rise = feet.y; if (rode && !Board.Riding) { bones.Land(3); Sfx.Arpeggio(.05f, .25f, .3f, 392, 523, 784); for (int i = 0; i < 8; i++) Emit(steamFx, feet + Vector3.up * .05f, new Vector3(Rnd(-1.2f, 1.2f), .25f, Rnd(-1, .2f)), .28f, .6f, MistThin); } }
            var dir = Mode == Mode.Playing && endT == 0 && (drop < 0 || fallT < Coyote) ? WalkInput() : Vector3.zero;
            speed = AutoWalk.HasValue ? dir : Vector3.MoveTowards(speed, dir, dt * (dir.sqrMagnitude > speed.sqrMagnitude ? 6.5f : 9)); dir = speed; bool moving = dir.sqrMagnitude > .015f; Still = moving ? 0 : Still + dt; // la théière est lourde : elle prend et perd son élan
            Leap(dt); if (arc >= 0) Soar(dt); else { feet.x += Board.Carry(feet); Move(dir, dt, moving); foreach (var g in Board.gadgets) if (Hop <= 0 && drop < 0 && endT == 0 && g.Bounces(feet, out var up)) { arc = 0; arcA = feet; arcB = up; hopV = 6; bones.Leap(); Sfx.Arpeggio(.05f, .3f, .4f, 262, 392, 523, 784); for (int i = 0; i < 10; i++) Emit(sparkFx, feet + Vector3.up * .3f, new Vector3(Rnd(-2, 2), Rnd(2, 4), Rnd(-1, 1)), Rnd(.03f, .07f), .8f, Palette.Red); break; } } Board.Tread(feet, Hop > 0 ? 0 : 1 + thud, dt); thud = 0; int z = Board.Zone(feet.x); if (z != zone) { zone = z; Mirror(z); kitchen.Cheer(z, -7, .6f); Sfx.Arpeggio(.1f, .6f, .25f, 392, 523, 659); }
            kitchen.Follow(zone, Eye, dt); Center = Vector3.Lerp(Center, new Vector3(zone * Stage.Pitch, 2.05f, -2.2f), 1 - Mathf.Exp(-dt * 2.5f)); Ticking(dt);
            rise = feet.y < rise - .01f && drop < 0 ? Mathf.MoveTowards(rise, feet.y, dt * 5) : drop >= 0 ? feet.y : Mathf.MoveTowards(rise, feet.y, dt * 3.2f); if (endT == 0) pot.root.position = new Vector3(feet.x, rise + Hop, feet.z);
            Animate(dt, moving); Items(dt); Bells(); Bugs(dt); Ending(dt); Guide.Step(dt, Hop > 0 || crouch > 0 || drop >= 0 || arc >= 0, Mode == Mode.Playing && endT == 0);
        }
        /// La surprise de la recette, et la couronne quand les quatre sont trouvées.
        public Surprise Secret { get; private set; } public Transform Crown { get; private set; }
        public void Wear(bool on) { if (on && !Crown) Crown = Surprise.Crown(pot); if (Crown) Crown.gameObject.SetActive(on); }
        void Reveal()
        {
            if (!Manual) Prefs.Find(Secret.Id); Sfx.Arpeggio(.08f, .6f, .4f, 659, 784, 988, 1319, 1568); rig.Kick(.4f); kitchen.Cheer(zone, Secret.At.x - zone * Stage.Pitch, .7f); foreach (var c in new[] { Palette.Gold, Palette.Red, Palette.Ivory }) Burst(Secret.At + Vector3.up * .8f, Secret.Id == 2 ? 40 : 14, c); ui.Surprise(Secret.Text, Manual ? 1 : Prefs.Found); if (!Manual) Wear(Prefs.Found >= Surprise.Count);
        }
        int zone; float turnT, tick; bool hello;
        /// Le tic-tac du minuteur s'accélère quand il reste peu de temps.
        void Ticking(float dt)
        {
            foreach (var p in Board.plates) if (p.run && p.Make == Make.Tap) { if ((tick -= dt) <= 0) { tick = .22f; Sfx.Note(p.notch == 0 ? 990 : 380 + 90 * p.angle, 0, .06f, p.notch == 0 ? .25f : .12f, Wave.Triangle); } return; }
            float left = 99; foreach (var p in Board.plates) if (p.clock > 0) left = Mathf.Min(left, p.clock); if (left > 90) { tick = 0; return; } if ((tick -= dt) > 0) return; tick = left < 4 ? .25f : .5f; Sfx.Note(left < 4 ? 2100 : 1700, 0, .03f, .12f, Wave.Triangle);
        }
        /// Une planche sort du mur : un peu de poussière, une note plus haute à chaque fois.
        void Plank(Vector3 at, int i)
        {
            int[] scale = { 0, 2, 4, 7, 9 }; Sfx.Note(262 * Mathf.Pow(2, (scale[i % 5] + 12 * (i / 5)) / 12f), 0, .3f, .22f, Wave.Triangle); Sfx.Note(130, 0, .06f, .2f); for (int k = 0; k < 5; k++) Emit(steamFx, at + new Vector3(Rnd(-.2f, .2f), Rnd(-.1f, .1f), Rnd(-.1f, .3f)), new Vector3(Rnd(-.5f, .5f), Rnd(-.3f, .5f), Rnd(-.9f, -.2f)), Rnd(.2f, .4f), Rnd(.5f, .9f), new Color(.86f, .78f, .66f, .35f));
        }
        void Path(Stage.Plate p, bool on)
        {
            if (!on) { Sfx.Note(196, 0, .2f, .3f, Wave.Triangle); Sfx.Note(147, .1f, .3f, .3f, Wave.Triangle); return; }
            rig.Kick(.45f); if (p.tr) Burst(p.tr.position + Vector3.up * .5f, 16, Palette.Gold); foreach (var o in Board.plates) if (o.table == p.table && !o.built) return; Sfx.Arpeggio(.1f, .6f, .35f, 523, 659, 784, 1047); kitchen.Cheer(p.table, p.s?.x ?? 0); // toute la table est réglée
        }
        /// Sur la table on marche partout ; contre le mur, on suit le haut des ombres et des étagères.
        void Move(Vector3 dir, float dt, bool moving)
        {
            var p = feet;
            if (drop >= 0)
            {
                fallT += dt; vy -= 16 * dt; p.y += vy * dt;
                if (p.y <= drop) { p.y = drop; drop = -1; Sfx.Note(150, 0, .15f, .4f); bones.Land(-vy); if (vy < -3) for (int i = 0; i < 8; i++) Emit(steamFx, p + Vector3.up * .05f, new Vector3(Rnd(-1.5f, 1.5f), .2f, Rnd(-1.5f, 1.5f)), .35f, .8f, new Color(.62f, .55f, .46f, .3f)); vy = 0; }
                feet = p; return;
            }
            if (Hop > 0 && (cling || p.z > -.6f && dir.z >= -Mathf.Abs(dir.x) * .7f - .01f))
            {
                // en l'air contre le mur : on se dirige, et on se pose sur la première plateforme trouvée en descendant
                float drawn = rise + Hop, alt = p.y + Hop; p.z = cling ? Mathf.MoveTowards(p.z, Stage.Lane, dt * 2) : Mathf.Min(Stage.Lane, p.z + Mathf.Max(0, dir.z) * walkSpeed * dt); Board.Glide(ref p, dir.x * walkSpeed * dt, alt); Hop = Mathf.Max(.0005f, alt - p.y); rise = drawn - Hop; cling |= p.y > .01f; over |= p.y < leapY - .4f;
                if (Mathf.Abs(dir.x) > .03f) pot.root.rotation = Quaternion.Slerp(pot.root.rotation, Quaternion.LookRotation(Vector3.right * dir.x), 1 - Mathf.Exp(-13 * dt)); feet = p; return;
            }
            bool high = p.y > .01f; if (high && !Board.Holds(p)) { Fall(Board.Below(p)); return; } if (high) p.z = Mathf.MoveTowards(p.z, Stage.Lane, dt * 2);
            if (!moving) { feet = p; return; } var d = dir * (walkSpeed * dt); bool wall = p.z > -.6f && (high || d.z > -Mathf.Abs(d.x) * .7f);
            if (wall)
            {
                if (!high) p.z = Mathf.Min(Stage.Lane, p.z + Mathf.Max(0, d.z)); if (Mathf.Abs(d.x) > 1e-5f && (high || Mathf.Abs(d.x) > Mathf.Abs(d.z) * .3f)) { Board.Along(ref p, d.x, out float to); if (to >= 0) { feet = p; Fall(to); if (crouch > 0) Rescue(); return; } if (!Manual && p.y > .3f) Prefs.Learn("climb"); }
                if (high) dir.z = 0;
            }
            else
            {
                var to = p + d; to.z = Mathf.Min(to.z, Stage.Lane); float mid = Board.Zone(p.x) * Stage.Pitch; to.x = Mathf.Clamp(to.x, mid - Stage.Edge + .15f, mid + Stage.Edge - .15f); if (Board.Free(to)) p = to;
                else { var dx = new Vector3(d.x, 0, 0); var dz = new Vector3(0, 0, d.z); if (dx.sqrMagnitude > 1e-9f && Board.Free(p + dx)) p += dx; else if (dz.sqrMagnitude > 1e-9f && Board.Free(p + dz)) p += dz; }
            }
            if (dir.sqrMagnitude > .001f) pot.root.rotation = Quaternion.Slerp(pot.root.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-13 * dt)); feet = p;
        }

        void Animate(float dt, bool moving)
        {
            float steam = cool > .15f && !Won ? Mathf.Clamp01((cool - .15f) * 2.5f) : 0; if (!Won) bones.Tick(dt, moving ? dir01() : 0, arc >= 0 ? .5f : Hop, hopV, steam); // toute la pose vient de l'ossature
            if (Lives > 0) { bool seen = !(hurtT > 0 && (int)(hurtT * 12) % 2 == 1); pot.body.gameObject.SetActive(seen); foreach (var leg in pot.legs) leg.gameObject.SetActive(seen); } // elle clignote en entier, pieds compris
            Drip(dt);
        }
        void Drip(float dt)
        {
            if ((dripT -= dt) < 0 && Lives > 0) { dripT = Rnd(.07f, .14f); Emit(steamFx, pot.root.TransformPoint(0, .735f, .56f), Vector3.up * Rnd(.35f, .6f) + pot.root.forward * .15f, Rnd(.12f, .2f), Rnd(1, 1.7f), MistThin); }
        }

        float dir01() => Mathf.Clamp01(speed.magnitude);

        void Items(float dt)
        {
            foreach (var s in sugars)
            {
                if (s.got) continue; s.t.localRotation = Quaternion.Euler(0, Time.time * 38, 11); s.t.localPosition = s.at + Vector3.up * (.42f + Mathf.Sin(Time.time * 1.6f + s.at.x) * .03f);
                if (!Reach(s.at, .55f, .42f)) continue; /* sur une étagère haute, il faut sauter */ Take(s); Sugars++; Sfx.Arpeggio(.09f, .5f, .4f, 523, 659, 784, 1047); Burst(s.t.position, 26, Palette.Ivory); rig.Kick(.5f); ui.Hud(true);
            }
            foreach (var f in flakes)
            {
                if (f.got) continue; f.t.localRotation = Quaternion.Euler(12, Time.time * 60 + f.at.x * 50, 0); f.t.localPosition = f.at + Vector3.up * (.3f + Mathf.Sin(Time.time * 2.2f + f.at.x * 2) * .035f);
                if (!Reach(f.at, .5f)) continue; Take(f); Flakes++; Sfx.Arpeggio(.06f, .22f, .22f, 1175, 1568); Burst(f.t.position, 7, Palette.Gold); ui.Hud(false);
            }
        }
        /// Les cloches dorées des défis : chacune rend une bouffée de vapeur.
        void Bells()
        {
            foreach (var g in Board.gadgets) if (!g.won && Reach(g.prize, .5f)) { g.won = true; if (!Manual) Prefs.Ring(Index, Board.gadgets.IndexOf(g)); Lives = Mathf.Min(9, Lives + 1); Sfx.Arpeggio(.08f, .7f, .42f, 523, 659, 784, 1047, 1319, 1568); Burst(g.prize + Vector3.up * .3f, 40, Palette.Gold); kitchen.Cheer(g.table, g.prize.x - g.table * Stage.Pitch, 1.2f); rig.Kick(.6f); ui.Hud(true); }
        }
        bool Reach(Vector3 at, float r, float tall = .7f) => Mode == Mode.Playing && Stage.Flat(at, feet) < r && (Mathf.Abs(at.y - feet.y) < tall || Hop > 0 && Mathf.Abs(at.y - feet.y - Hop) < tall);
        readonly List<Item> flying = new();
        /// Ce qu'on ramasse file en tournant jusque dans la théière.
        void Take(Item i) { i.got = true; if (Manual) { i.t.gameObject.SetActive(false); return; } i.size = i.t.localScale; i.home = i.at; i.at = i.t.position; i.fly = .001f; flying.Add(i); }
        void Fly(float dt)
        {
            for (int k = flying.Count - 1; k >= 0; k--) { var i = flying[k]; if (!i.t) { flying.RemoveAt(k); continue; } i.fly += dt / .42f; float u = Mathf.Clamp01(i.fly); i.t.position = Vector3.Lerp(i.at, pot.root.position + Vector3.up * .8f, u * u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * .55f); i.t.localScale = i.size * (1 + Mathf.Sin(u * Mathf.PI) * .35f - u * u * .9f); i.t.Rotate(0, dt * 720, 0); if (u >= 1) { i.t.gameObject.SetActive(false); flying.RemoveAt(k); bones.Gulp(); } }
        }

        /// Pose un insecte sur une table ; sa ronde va de a à b (dans le repère de la table).
        public Foe Spawn(Bug kind, Vector3 a, Vector3 b, int table) { var o = Vector3.right * (table * Stage.Pitch); var f = new Foe(kind, o + a, o + b, table, root); foes.Add(f); return f; }
        void Bugs(float dt)
        {
            bool live = Mode == Mode.Playing && endT == 0; jetCool -= dt; if (jetT > 0) { jetT -= dt; Spray(); } for (int i = 0; i < foes.Count; i++) foes[i].Step(dt, this, live);
        }
        /// Le jet sort du bec : tout ce qui est devant, à portée, est touché une fois.
        void Spray()
        {
            var way = pot.root.forward; var tip = pot.root.TransformPoint(0, .72f, .6f); for (int i = 0; i < 4; i++) Emit(steamFx, tip, Quaternion.Euler(Rnd(-5, 7), Rnd(-9, 9), 0) * way * Rnd(6.5f, 11) + Vector3.down * Rnd(.2f, 1.4f), Rnd(.22f, .5f), Rnd(.4f, .8f), Mist);
            foreach (var f in foes)
            {
                if (f.Gone || f.Hit == jets) continue; var d = f.t.position - feet; d.y = 0; if (d.magnitude > 3.3f || d.magnitude > .7f && Vector3.Angle(way, d) > 27 || Mathf.Abs(f.At.y - feet.y) > 1.8f) continue; f.Hit = jets;
                if (!f.Soft) { f.Shove(feet, 5); Sfx.Note(1480, 0, .25f, .3f, Wave.Triangle); Sfx.Note(1976, .03f, .2f, .2f); Burst(f.t.position + Vector3.up * .3f, 6, Palette.Ivory); continue; } // la vapeur glisse sur la carapace
                f.Leave(feet); Chased++; if (!Manual) Prefs.Learn("jet"); Sfx.Arpeggio(.05f, .2f, .35f, 880, 1175, 1760); Burst(f.t.position + Vector3.up * .25f, 18, Palette.Gold); for (int i = 0; i < 14; i++) Emit(steamFx, f.t.position + Vector3.up * .2f, new Vector3(Rnd(-1.6f, 1.6f), Rnd(.3f, 2), Rnd(-1.6f, 1.6f)), Rnd(.3f, .7f), Rnd(.6f, 1.2f), Mist); rig.Kick(.35f);
            }
        }

        // ---------- situation du joueur, pour les conseils ----------
        public bool NearVent => Board != null && (Board.Near(feet) != null || Board.Trick(feet) != null);
        /// De la glace à faire fondre, juste devant.
        public bool NearIce { get { if (Board != null) foreach (var g in Board.gadgets) if (g.kind == PetiteVapeur.Trick.Ice && !g.won && Stage.Flat(g.at, feet) < 3) return true; return false; } }
        /// Ce que fera un souffle ici.
        public string VentTip
        {
            get
            {
                var trick = Board?.Trick(feet); if (trick != null) return trick.Tip(feet); var p = Board?.Near(feet); if (p == null) return ""; if (p.tool == Tool.Lamp) return p.notch == 0 ? "La bougie est au bon endroit" : "Souffler pour pousser la bougie : l'ombre bouge avec elle"; if (p.Make == Make.Spin) return !p.run ? p.built ? "Bien collé !" : "Jet brûlant : décoller le présentoir" : p.notch % 8 == 0 ? "Maintenant ! Jet brûlant" : "Jet brûlant : coller le présentoir quand l'ombre monte vers la droite"; if (p.Make == Make.Tap) return !p.run ? p.built ? "Bien équilibré !" : "Souffler pour ouvrir le robinet : l'eau alourdit la balance" : p.notch == 0 ? "Maintenant ! Ferme le robinet" : "L'eau monte : prépare-toi à fermer le robinet"; if (p.Make == Make.Scale) return "Souffler : le pain grossit, son plateau descend et l'autre monte"; if (p.Make == Make.Syrup) return "Souffler : changer la couleur de la lumière"; if (p.Make == Make.Mirror) return "Souffler : la cloche polie retourne l'ombre"; if (Seals(p)) return "Jet brûlant : la cire garde ce morceau de chemin"; if (Board.WaxOf(p) != null) return Board.WaxOf(p).notch == 1 ? "Tourne le plateau : un morceau de chemin va sortir" : "La cire tient ! Tourne encore pour faire l'autre morceau"; bool belt = Board.Linked(p);
                if (Melts(p)) return p.tool == Tool.Crank ? "Jet brûlant : le caramel coule et durcit en pont" : belt ? "Jet brûlant : la chaleur passe aussi dans le sucre voisin" : "Garder la touche : le sucre fond jusqu'au chemin";
                if (p.Make == Make.Toast) return p.clock > 0 ? "Vite, monte sur la tartine avant qu'elle saute !" : "Souffler pour baisser la manette, puis monter vite sur la tartine"; if (p.Make == Make.Bowl) return "Souffler : le bol du dessus saute sur la pile suivante";
                if (p.Make == Make.Bread) return Board.Of(p).timed == p.index ? "Gonfle ce pain en dernier : il se dégonfle, fais vite" : belt ? "Garder la touche : l'un gonfle, l'autre se dégonfle" : "Garder la touche : le four chauffe, le pain gonfle et son ombre aussi";
                if (p.tool == Tool.Crank) return belt ? "Souffler : l'étagère rouge bouge, et la courroie tourne un plateau" : "Souffler pour déplacer l'étagère rouge";
                if (Board.Of(p).timed == p.index) return Index == 0 ? "Souffle jusqu'à voir le chemin, puis fais vite : le minuteur tourne" : "Souffler, puis faire vite : le minuteur ramène le plateau"; if (Index == 0) return "Garde la touche enfoncée : le plateau tourne jusqu'au chemin"; return belt ? "Souffler : la courroie entraîne un autre plateau" : "Souffler pour tourner le plateau";
            }
        }
        /// Au pied du mur alors qu'une ombre part d'assez bas pour monter.
        public bool NearWall => Board != null && feet.y < .02f && feet.z > -1.6f;
        /// L'insecte le plus proche, s'il est assez près pour qu'on s'en occupe.
        public Foe Threat { get { Foe best = null; float m = 3.4f; foreach (var f in foes) if (!f.Gone && Stage.Flat(f.t.position, feet) < m) { m = Stage.Flat(f.t.position, feet); best = f; } return best; } }

        // ---------- saut ----------
        const float JumpSpeed = Stage.Spring, Gravity = Stage.Weight, Coyote = .12f;
        /// Plus rien sous les pieds : elle tombe jusqu'à y.
        void Fall(float y) { drop = y; vy = 0; fallT = 0; }
        /// Saut demandé juste avant ou juste après le bord : il part quand même.
        void Rescue() { float alt = feet.y; feet.y = rise = drop; drop = -1; vy = 0; Launch(alt); }
        void Launch(float alt)
        {
            crouch = 0; cling = alt > .01f; over = false; leapY = alt; Hop = alt - feet.y + .001f; hopV = JumpSpeed; bones.Leap(); if (!Manual) Prefs.Learn("jump"); Sfx.Note(330, 0, .1f, .3f, Wave.Triangle); Sfx.Note(494, .05f, .14f, .28f, Wave.Triangle); for (int i = 0; i < 10; i++) Emit(steamFx, new Vector3(feet.x, alt + .08f, feet.z), new Vector3(Rnd(-1.1f, 1.1f), Rnd(-.1f, .3f), Rnd(-1.1f, 1.1f)), Rnd(.2f, .4f), Rnd(.4f, .7f), MistThin);
        }
        /// Grand saut lancé par la gelée : un bel arc jusqu'à l'étagère.
        void Soar(float dt)
        {
            float was = feet.y; arc += dt / .95f; float u = Mathf.Min(1, arc); feet = Vector3.Lerp(arcA, arcB, u); feet.y = Mathf.Lerp(arcA.y, arcB.y, u) + 4 * u * (1 - u) * .7f; rise = feet.y; hopV = (feet.y - was) / dt; var d = arcB - arcA; d.y = 0; pot.root.rotation = Quaternion.Slerp(pot.root.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-10 * dt));
            if (u < 1) return; arc = -1; feet = arcB; rise = feet.y; hopV = 0; drop = -1; thud = 1.4f; bones.Land(5); Sfx.Note(150, 0, .12f, .35f);
        }
        void Ground() { arc = -1; cling = over = false; Hop = hopV = crouch = wish = 0; bones.Reset(); }
        /// Saut : une petite flexion, puis l'élan. Un appui juste avant de toucher le sol est gardé en mémoire.
        public bool Jump()
        {
            if (Mode != Mode.Playing || Touring || endT > 0 || arc >= 0) return false; if (drop >= 0) { if (fallT > Coyote) return false; Rescue(); return true; } if (Hop > 0 || crouch > 0) { wish = .14f; return false; } crouch = .075f; leapFrom = feet.y; bones.Crouch(); return true;
        }
        void Leap(float dt)
        {
            wish -= dt; if (crouch > 0 && (crouch -= dt) <= 0) Launch(Mathf.Max(feet.y, Mathf.Min(leapFrom, feet.y + .4f))); /* descendue d'une marche pendant l'élan : elle saute quand même de là où l'on a appuyé */
            if (Hop <= 0) return; hopV -= Gravity * dt; Hop += (hopV + Gravity * dt / 2) * dt; if (Hop > 0) return; float fall = -hopV; if (over && feet.y > leapY - .4f) { if (!Manual) Prefs.Learn("gap"); Sfx.Arpeggio(.05f, .15f, .22f, 784, 1047); } cling = over = false; Hop = hopV = 0; thud = fall * .3f; bones.Land(fall); Sfx.Note(150, 0, .12f, .35f); Sfx.Note(1760, .02f, .08f, .08f); rig.Kick(.15f);
            for (int i = 0; i < 9; i++) Emit(steamFx, feet + Vector3.up * .05f, new Vector3(Rnd(-1.4f, 1.4f), .15f, Rnd(-1.4f, 1.4f)), .3f, .6f, new Color(.72f, .65f, .56f, .28f));
            foreach (var f in foes) if (!f.Gone && f.Kind is Bug.Ant or Bug.Mouse && Stage.Flat(f.t.position, feet) < .85f && Mathf.Abs(f.At.y - feet.y) < .6f) { f.Stun(feet, stunTime); Sfx.Note(700, .05f, .15f, .3f, Wave.Triangle); } // retomber à côté d'une fourmi la renverse
            if (wish > 0) { wish = 0; Jump(); }
        }

        // ---------- actions ----------
        public bool Blow()
        {
            if (Mode != Mode.Playing || Touring || endT > 0 || cool > 0 || drop >= 0 || arc >= 0) return false; cool = .55f; Sfx.Steam(); rig.Kick(.3f);
            for (int i = 0; i < 70; i++) Emit(steamFx, feet + Vector3.up * Rnd(.3f, .6f), Quaternion.Euler(0, i / 70f * 720, 0) * new Vector3(0, Rnd(.05f, 1), Rnd(1.2f, 4.4f)), Rnd(.45f, 1), Rnd(.8f, 1.9f), Mist);
            var plate = Board.Near(feet); if (plate != null && !Melts(plate)) Spin(plate);
            var trick = Board.Trick(feet); if (trick != null && (plate == null || Stage.Flat(trick.at, feet) < Stage.Flat(plate.at, feet)) && trick.Press()) { for (int i = 0; i < 3; i++) Sfx.Note(new[] { 330f, 415, 523 }[i], i * .09f, .35f, .28f, Wave.Triangle); if (trick.kind == PetiteVapeur.Trick.Mist) for (int i = 0; i < 40; i++) Emit(steamFx, trick.prize + new Vector3(Rnd(-2, -.7f), Rnd(-.4f, .1f), Rnd(-.4f, 0)), new Vector3(Rnd(-.3f, .3f), Rnd(-.1f, .3f), Rnd(-.2f, .1f)), Rnd(.4f, .8f), Rnd(1, 2), Mist); }
            if (Secret != null && Secret.Blow(feet)) Reveal();
            foreach (var f in foes) if (!f.Gone && Stage.Flat(f.t.position, feet) < 1.9f && Mathf.Abs(f.At.y - feet.y) < 1.8f) { if (!Manual) Prefs.Learn("ant"); f.Stun(feet, stunTime); Sfx.Note(700, .05f, .15f, .3f, Wave.Triangle); }
            return true;
        }
        /// Touche gardée enfoncée : Anis souffle sans s'arrêter, même en marchant. Les petites bêtes restent renversées ; un plateau ne tourne qu'à l'appui.
        /// Ce mécanisme fond au jet brûlant au lieu d'obéir à la bouffée.
        public bool Melts(Stage.Plate p) => p != null && (p.Make is Make.Sugar or Make.Spin || p.tool == Tool.Crank && Board.Of(p).caramel);
        /// La cire peut figer ce chemin, et c'est ce qu'il faut faire maintenant.
        public bool Seals(Stage.Plate p) => Board != null && Board.Waxes(p) && Board.WaxOf(p).notch == 1;
        /// Le bon geste devant ce mécanisme : bouffée, ou jet sur du sucre.
        public bool Use() => Melts(Board?.Near(feet)) || Seals(Board?.Near(feet)) ? Jet() : Blow();
        void Fuse(Stage.Plate p)
        {
            Board.Press(p); if (!Manual) Prefs.Learn("vent"); Sfx.Arpeggio(.07f, .25f, .3f, 1319, 1047, 784, 523); for (int i = 0; i < 22; i++) Emit(steamFx, p.at + new Vector3(Rnd(-.7f, .7f), Rnd(.3f, 1.5f), Rnd(-.4f, .4f)), Vector3.up * Rnd(.3f, 1), Rnd(.3f, .6f), Rnd(.8f, 1.6f), Mist); for (int i = 0; i < 10; i++) Emit(steamFx, p.at + new Vector3(Rnd(-.7f, .7f), Rnd(.5f, 1.4f), Rnd(-.4f, .1f)), new Vector3(Rnd(-.3f, .3f), Rnd(-.6f, -.1f), Rnd(-.3f, .1f)), Rnd(.06f, .12f), Rnd(.4f, .8f), new Color(1, .72f, .36f, .8f));
        }
        void Spin(Stage.Plate p) { Board.Press(p); if (!Manual) Prefs.Learn("vent"); for (int i = 0; i < 3; i++) Sfx.Note(new[] { 196f, 261, 330 }[i], i * .12f, .4f, .3f, Wave.Triangle); }
        /// Bouffée tenue devant un mécanisme : il avance cran après cran, et s'arrête dès qu'un chemin sort du mur. Relâcher et reprendre pour continuer.
        Stage.Plate spun; float spinT; bool spinDone; const float SpinWait = .4f;
        void Keep(float dt)
        {
            var p = Board.Near(feet); var trick = Board.Trick(feet); if (trick != null && p != null && Stage.Flat(trick.at, feet) < Stage.Flat(p.at, feet)) p = null; if (p != spun) { spun = p; spinT = SpinWait; spinDone = false; } if (p == null || spinDone || Melts(p)) return; if (p.Make == Make.Tap) { spinDone = true; return; } if (p.Make == Make.Toast) { spinDone = true; if (p.clock <= 0) Spin(p); return; } if (p.Make == Make.Bowl && !p.Busy && p.Bowls == 0) { spinDone = true; return; }
            foreach (var o in Board.tools) if (o.table == p.table && o.Busy) { spinT = SpinWait; return; } if (p.tool == Tool.Plate && p.built || p.tool == Tool.Lamp && p.notch == 0) { spinDone = true; return; } if (Still < .1f) { spinT = SpinWait; return; } if ((spinT -= dt) > 0) return; spinT = SpinWait; Spin(p);
        }
        Stage.Plate sated; public bool Holding, Blowing; bool wantPuff; float blastT;
        void Blast(float dt)
        {
            Blowing = Holding && !wantPuff && Mode == Mode.Playing && !Touring && endT == 0 && Lives > 0 && drop < 0 && arc < 0 && cool < .32f; if (!Holding) { spun = null; spinDone = false; } if (!Blowing) return; cool = .3f; Keep(dt);
            for (int i = 0; i < 2; i++) Emit(steamFx, feet + Vector3.up * (Hop + Rnd(.25f, .6f)), Quaternion.Euler(0, Rnd(0, 360), 0) * new Vector3(0, Rnd(.05f, .9f), Rnd(1.6f, 4.2f)), Rnd(.4f, .85f), Rnd(.6f, 1.2f), MistThin);
            if ((blastT -= dt) > 0) return; blastT = .08f; foreach (var f in foes) if (!f.Gone && Stage.Flat(f.t.position, feet) < 1.9f && Mathf.Abs(f.At.y - feet.y) < 1.8f) { if (!f.Down) { Sfx.Note(700, 0, .15f, .3f, Wave.Triangle); if (!Manual) Prefs.Learn("ant"); } f.Stun(feet, stunTime); }
        }
        /// Attaque : un jet brûlant droit devant. Anis se tourne d'elle-même vers l'insecte le plus proche.
        public bool Jet()
        {
            if (Mode != Mode.Playing || Touring || endT > 0 || drop >= 0 || arc >= 0 || jetCool > 0) return false; jetCool = JetWait; jetT = .36f; jets++; cool = Mathf.Max(cool, .3f); Sfx.Steam(); Sfx.Note(98, 0, .4f, .35f, Wave.Saw); rig.Kick(.5f);
            Foe aim = null; float m = Melts(Board.Near(feet)) ? 1.7f : 3.9f; foreach (var f in foes) { var d = f.t.position - feet; d.y = 0; if (!f.Gone && d.magnitude < m && Vector3.Angle(pot.root.forward, d) < 100) { m = d.magnitude; aim = f; } } if (aim != null && m > .05f) { var d = aim.t.position - feet; d.y = 0; pot.root.rotation = Quaternion.LookRotation(d); }
            var sweet = Board.Near(feet); if (Melts(sweet)) foreach (var g in Board.gadgets) if (g.kind == PetiteVapeur.Trick.Ice && !g.won && Stage.Flat(g.at, feet) < 3.3f && Vector3.Angle(pot.root.forward, g.at - feet) < Vector3.Angle(pot.root.forward, sweet.at - feet)) { sweet = null; break; } /* elle regarde le glaçon du défi, pas le sucre */ if (Melts(sweet) && aim == null) { var d = sweet.at - feet; d.y = 0; if (d.sqrMagnitude > .01f) pot.root.rotation = Quaternion.LookRotation(d); } if (Melts(sweet)) { jetCool = .7f; Fuse(sweet); }
            var cast = Board.Near(feet); if (Board.Waxes(cast)) { jetCool = .7f; var d = cast.at - feet; d.y = 0; if (d.sqrMagnitude > .01f) pot.root.rotation = Quaternion.LookRotation(d); Fuse(Board.WaxOf(cast)); }
            foreach (var g in Board.gadgets) if (g.Melt(feet, pot.root.forward)) { Sfx.Arpeggio(.07f, .2f, .3f, 1568, 1319, 1047, 784); for (int i = 0; i < 16; i++) Emit(steamFx, g.at + new Vector3(Rnd(-.4f, .4f), Rnd(.3f, 1.4f), Rnd(-.4f, .4f)), Vector3.up * Rnd(.4f, 1), Rnd(.3f, .6f), Rnd(.8f, 1.5f), Mist); } return true;
        }
        /// La souris chipe jusqu'à trois éclats d'or ; ils retournent à leur place, à reprendre.
        public void Steal(Foe thief)
        {
            if (hurtT > 0 || endT > 0 || Invincible) return; hurtT = 1.2f; rig.Kick(.6f); Sfx.Arpeggio(.05f, .12f, .4f, 1568, 1175, 880); int n = 0; for (int i = flakes.Count - 1; i >= 0 && n < 3; i--) { var f = flakes[i]; if (!f.got) continue; flying.Remove(f); f.got = false; if (f.size.x > 0) { f.t.localScale = f.size; f.at = f.home; } f.t.localPosition = f.at + Vector3.up * .3f; f.t.gameObject.SetActive(true); Flakes--; n++; }
            Burst(feet + Vector3.up * .5f, 6 + n * 6, Palette.Gold); ui.Hud(false);
        }
        public void Hurt()
        {
            if (hurtT > 0 || endT > 0 || Invincible) return; Lives--; hurtT = 1.8f; rig.Kick(1.2f);
            Sfx.Note(180, 0, .3f, .5f, Wave.Saw); Sfx.Note(120, .12f, .4f, .5f, Wave.Saw); Burst(feet + Vector3.up * .4f, 14, Palette.Red); ui.Hud(false);
            if (Lives <= 0) { if (!Manual) Prefs.Steam = 3; endT = .001f; pot.root.gameObject.SetActive(false); Burst(feet + Vector3.up * .4f, 30, Palette.Red); }
        }
        void Ending(float dt)
        {
            if (Mode == Mode.Playing && endT == 0 && Mathf.Abs(goal.x - feet.x) < .92f && Mathf.Abs(goal.y - feet.y) < .1f && drop < 0 && Hop <= 0)
            {
                endT = .001f; Sfx.Arpeggio(.13f, .8f, .4f, 392, 523, 659, 784, 1047, 1319); Burst(goal + Vector3.up * .6f, 36, Palette.Gold); 
                if (!Manual) { Record = Prefs.Record(Index, Sugars, Flakes, Clock); Prefs.Steam = Lives + 1; Finished = Prefs.Complete && (!Prefs.Feted || Index == Levels.All.Length - 1); } // une recette réussie rend une bouffée de vapeur
            }
            if (endT <= 0) return; endT += dt;
            if (Won)
            {
                // la vapeur la soulève au bord de la tasse, puis elle s'incline et verse
                float side = feet.x < goal.x ? -1 : 1, up = Mathf.SmoothStep(0, 1, endT / .7f), tilt = Mathf.SmoothStep(0, 1, (endT - .55f) / .5f), k = Mathf.Clamp01((endT - 1.05f) / 1.5f), down = Mathf.SmoothStep(0, 1, (endT - 2.6f) / .5f); tilt *= 1 - down;
                pot.root.SetPositionAndRotation(Vector3.Lerp(new Vector3(feet.x, rise, feet.z), goal + new Vector3(side * .92f, .56f + Mathf.Sin(endT * 6) * .012f, 0), up), Quaternion.Slerp(pot.root.rotation, Quaternion.LookRotation(Vector3.right * -side), 1 - Mathf.Exp(-dt * 9))); pot.body.localRotation = Quaternion.Euler(38 * tilt, 0, 0);
                for (int i = 0; i < 4; i++) pot.legs[i].localRotation = Quaternion.Euler(-18 * up, 0, 0) * bones.Rest(i); if (endT > .1f && endT < 3 && Random.value < dt * 60) Emit(steamFx, pot.root.position + new Vector3(Rnd(-.15f, .15f), .05f, Rnd(-.15f, .15f)), new Vector3(Rnd(-.3f, .3f), -1.1f, Rnd(-.3f, .3f)), Rnd(.2f, .4f), .6f, MistThin);
                float surface = goal.y + .2f + k * .24f; tea.localPosition = Vector3.up * (.2f + k * .24f); tea.localScale = new Vector3(.7f + .3f * k, 1, .7f + .3f * k); var lip = pot.body.TransformPoint(0, .57f, .56f); bool flow = endT > 1.02f && endT < 2.6f; pour.gameObject.SetActive(flow);
                if (flow) { pour.position = new Vector3(lip.x, surface, lip.z); pour.localScale = new Vector3(1, Mathf.Max(.02f, lip.y - surface), 1); if (!poured) { poured = true; Sfx.Pour(); } }
                if (endT > 1.3f && Random.value < dt * 14) Emit(steamFx, goal + new Vector3(Rnd(-.2f, .2f), .55f, Rnd(-.2f, .2f)), Vector3.up * .5f, .3f, 1.8f, MistThin);
            }
            if (endT > (Won ? 3.4f : 1.2f) && !cardShown) { cardShown = true; Mode = Mode.Ended; ui.Refresh(); }
        }
    }
}
