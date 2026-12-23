using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PetiteVapeur
{
    /// Caméra en orbite : elle garde son élan, propose deux distances, et se relève quand un mur cache Anis.
    public class CameraRig : MonoBehaviour
    {
        const float Home = -12, HomePitch = 13;
        public Game game; public float CloseUp = 1; // CloseUp : essais d'image
        public bool Close { get; private set; }
        public float Turned { get; private set; } // degrés parcourus par le joueur, pour les conseils
        public float Yaw => yaw;
        float yaw, pitch, yawV, pitchV, lift, dist, intro, kick, toYaw, toPitch; bool centering; Vector3 look; Vector2 shift; Camera cam; DepthOfField focus;
        public Quaternion Heading => Quaternion.Euler(0, Shown, 0);
        float Shown => yaw - 48 * Ease(intro);
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        void Awake() { cam = GetComponent<Camera>(); var v = FindAnyObjectByType<Volume>(); if (v) v.profile.TryGet(out focus); }
        float Wide => cam.pixelWidth / (float)Mathf.Max(1, cam.pixelHeight); // format réel de l'image, même si la fenêtre vient de changer
        public void Snap() { tour = -1; yaw = Home; pitch = HomePitch; yawV = pitchV = lift = intro = 0; centering = Close = false; dist = 0; Place(0); }
        public void Intro() { intro = 1; }

        // ---------- survol de présentation ----------
        // Points de passage : où regarder, à quelle distance, sous quel angle, à quel instant.
        struct Pass { public float t, dist, yaw, pitch; public Vector3 look; }
        readonly System.Collections.Generic.List<Pass> path = new(); float tour = -1;
        public bool Touring => tour >= 0;
        /// Vrai quand le survol arrive devant Anis.
        public bool AtAnis => Touring && tour > TourLength - 2.7f;
        public bool NearAnis => Touring && tour > TourLength - 3.6f;
        public float TourLength => path.Count > 0 ? path[^1].t : 0;
        /// Table que la caméra survole : c'est elle que la lampe éclaire.
        public int TourTable => Mathf.Max(0, Mathf.RoundToInt(look.x / Stage.Pitch));
        /// La caméra longe toute la cuisine à parcourir, s'arrête sur la tasse, puis revient se poser sur Anis.
        public void Tour()
        {
            path.Clear(); int last = game.Board.L.tables.Length - 1; float t = 0, end = last * Stage.Pitch; void Add(float wait, Vector3 l, float d, float y, float p) { t += wait; path.Add(new Pass { t = t, look = l, dist = d, yaw = y, pitch = p }); }
            Add(0, new Vector3(-9, 3, -3), 21, 26, 10); Add(1.6f, new Vector3(0, 2.4f, -2.2f), 17, 10, 14); for (int k = 1; k <= last; k++) Add(1.7f, new Vector3(k * Stage.Pitch, 2.4f, -2.2f), 17, k == last ? -6 : 8, 14);
            Add(1.5f, game.Goal + Vector3.up * .4f, 6, -20, 10); Add(.8f, game.Goal + Vector3.up * .4f, 5.6f, -16, 9);
            if (last > 0) Add(1.2f + last * .35f, new Vector3(end * .4f, 3, -3), 24, -4, 18);
            Add(1.5f, game.Feet + Vector3.up * .5f, 4.2f, 24, 12); Add(.9f, game.Feet + Vector3.up * .5f, 3.9f, 14, 10); Add(1.5f, game.Center + new Vector3((game.Feet.x - game.Center.x) * .12f, 0, 0), 19.5f, Home, HomePitch);
            tour = 0; TourTo(0);
        }
        /// Passe la présentation : la caméra rejoint tout de suite sa place de jeu.
        public void SkipTour() { if (!Touring) return; tour = -1; intro = 0; yaw = Home; pitch = HomePitch; yawV = pitchV = 0; dist = 0; Place(0); }
        /// Place la caméra à l'instant t du survol.
        public void TourTo(float t)
        {
            tour = Mathf.Min(t, TourLength); int i = 0; while (i < path.Count - 2 && path[i + 1].t <= tour) i++; Pass a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Count - 1, i + 2)]; float h = c.t - b.t, u = Mathf.Clamp01((tour - b.t) / h);
            // courbe qui passe par chaque point sans à-coup, même si les étapes n'ont pas la même durée ; départ et arrivée à l'arrêt
            float S(float p0, float p1, float p2, float p3) { float G(float x, float y, float dt) => (y - x) / Mathf.Max(.01f, dt); float M(float l, float r) => l * r <= 0 ? 0 : 2 * l * r / (l + r); float s = G(p1, p2, h), m1 = i == 0 ? 0 : M(G(p0, p1, b.t - a.t), s), m2 = i + 2 >= path.Count ? 0 : M(s, G(p2, p3, d.t - c.t)); float q = u * u, w = q * u; return (2 * w - 3 * q + 1) * p1 + (w - 2 * q + u) * h * m1 + (3 * q - 2 * w) * p2 + (w - q) * h * m2; }
            look = new Vector3(S(a.look.x, b.look.x, c.look.x, d.look.x), S(a.look.y, b.look.y, c.look.y, d.look.y), S(a.look.z, b.look.z, c.look.z, d.look.z)); dist = S(a.dist, b.dist, c.dist, d.dist) * Mathf.Max(1, 1.7f / Wide); yaw = S(a.yaw, b.yaw, c.yaw, d.yaw); pitch = S(a.pitch, b.pitch, c.pitch, d.pitch); intro = lift = 0; shift = default;
            var r = Quaternion.Euler(pitch, yaw, 0); transform.SetPositionAndRotation(look + r * Vector3.back * dist, r); cam.ResetProjectionMatrix(); if (focus) { focus.focalLength.Override(Mathf.Clamp(33 * Mathf.Sqrt(dist), 60, 200) * .5f); focus.focusDistance.Override(Mathf.Max(1, dist)); }
        }
        public void Kick(float k) => kick = k;
        public void Aim(float y, float p, bool close = false) { tour = -1; yaw = y; pitch = p; Close = close; intro = lift = 0; dist = 0; Place(0); }
        public void SetClose(bool on) { if (Close == on) return; Close = on; Prefs.Learn("zoom"); game.Sfx.Note(on ? 660 : 494, 0, .12f, .12f); }
        /// Se replace face au mur.
        public void Recenter() { centering = true; toYaw = Home; toPitch = HomePitch; yawV = pitchV = 0; }

        void LateUpdate()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); if (game.Manual || game.Mode == Mode.Paused) return;
            if (Touring) { TourTo(tour + Mathf.Min(.05f, Time.deltaTime)); if (tour >= TourLength) { tour = -1; yawV = pitchV = 0; game.Landed(); } return; }
            if (game.Mode == Mode.Playing) Controls(dt); else { yaw += yawV * dt; yawV *= Mathf.Exp(-dt * 3); }
            Place(dt);
        }
        void Controls(float dt)
        {
            var m = Mouse.current; var kb = Keyboard.current; var gp = Gamepad.current; float turn = Prefs.Turn, sx = Prefs.InvertX ? -1 : 1, sy = Prefs.InvertY ? -1 : 1, ax = 0, ay = 0; bool drag = false;
            if (m != null)
            {
                if (m.leftButton.isPressed || m.rightButton.isPressed)
                {
                    var d = m.delta.ReadValue(); d.x *= .28f * turn * sx; d.y *= -.2f * turn * sy; yaw += d.x; pitch += d.y; drag = true; if (d.sqrMagnitude > .1f) { centering = false; intro = Mathf.Min(intro, .2f); } Turned += Mathf.Abs(d.x);
                    float k = 1 - Mathf.Exp(-dt * 18); yawV = Mathf.Lerp(yawV, d.x / dt, k); pitchV = Mathf.Lerp(pitchV, d.y / dt, k);
                }
                float s = m.scroll.ReadValue().y; if (s > .1f) SetClose(true); else if (s < -.1f) SetClose(false);
            }
            if (kb != null) { ax = (kb.qKey.isPressed ? 1 : 0) - (kb.eKey.isPressed ? 1 : 0); if (kb.cKey.wasPressedThisFrame) SetClose(!Close); if (kb.fKey.wasPressedThisFrame) Recenter(); }
            if (gp != null) { var s = gp.rightStick.ReadValue(); ax -= s.x; ay += s.y; if (gp.buttonNorth.wasPressedThisFrame) SetClose(!Close); if (gp.rightStickButton.wasPressedThisFrame) Recenter(); }
            if (!drag)
            {
                ax *= turn * sx * 130; ay *= turn * sy * 75; if (Mathf.Abs(ax) + Mathf.Abs(ay) > 3) { centering = false; Turned += Mathf.Abs(ax) * dt; }
                yawV = Mathf.Abs(ax) > 3 ? Mathf.MoveTowards(yawV, ax, dt * 620) : yawV * Mathf.Exp(-dt * 3.4f); pitchV = Mathf.Abs(ay) > 3 ? Mathf.MoveTowards(pitchV, ay, dt * 420) : pitchV * Mathf.Exp(-dt * 6);
                yaw += yawV * dt; pitch += pitchV * dt;
            }
            if (centering) { float k = 1 - Mathf.Exp(-dt * 6); yaw = Mathf.LerpAngle(yaw, toYaw, k); pitch = Mathf.Lerp(pitch, toPitch, k); if (Mathf.Abs(Mathf.DeltaAngle(yaw, toYaw)) < .4f) centering = false; }
            if (Mathf.Abs(yaw) > 62) { yaw = Mathf.Lerp(yaw, 62 * Mathf.Sign(yaw), 1 - Mathf.Exp(-dt * 14)); yawV = 0; } // on reste devant le mur
            if (pitch < 3) { pitch = Mathf.Lerp(pitch, 3, 1 - Mathf.Exp(-dt * 14)); pitchV = 0; } else if (pitch > 64) { pitch = Mathf.Lerp(pitch, 64, 1 - Mathf.Exp(-dt * 14)); pitchV = 0; } // butées souples
        }

        /// De combien relever la vue pour qu'aucun mur ne cache Anis (0 si c'est impossible : la silhouette prend le relais).
        float Clearance()
        {
            var eye = game.Eye + Vector3.up * .45f;
            for (int l = 0; l <= 40; l += 8)
            {
                var d = Quaternion.Euler(Mathf.Min(80, pitch + l), Shown, 0) * Vector3.back; bool clear = true;
                for (float t = .35f; t < 7 && clear; t += .14f) clear = !game.Board.Solid(eye + d * t); if (clear) return l;
            }
            return 0;
        }

        void Place(float dt)
        {
            bool snap = dist == 0; var mode = game.Mode == Mode.Finale ? game.Map.Reading ? Mode.Map : Mode.Title : game.Mode; intro = Mathf.MoveTowards(intro, 0, dt / 2.1f); kick = Mathf.Lerp(kick, 0, 1 - Mathf.Exp(-dt * 7));
            Vector3 target; float want, y = Shown, p = pitch; Vector2 wantShift = default; bool near = Close || game.Won;
            if (mode == Mode.Title) { target = game.Map.Focus; want = 11; y = -4 + Mathf.Sin(Time.unscaledTime * .09f) * 7; p = 8; wantShift = new Vector2(-.4f, 0); }
            else if (mode == Mode.Map) { target = game.Map.Focus; want = 9.3f; y = 0; p = 61; }
            else
            {
                target = near ? game.Eye + Vector3.up * .45f : game.Center + new Vector3((game.Feet.x - game.Center.x) * .12f, game.Eye.y * .1f, 0); want = near ? game.Won ? 7 : 8.5f : 19.5f;
                float up = near && !game.Won ? Clearance() : 0; lift = snap ? up : Mathf.Lerp(lift, up, 1 - Mathf.Exp(-dt * 3.5f)); p = Mathf.Min(82, pitch + lift); want *= 1 + .3f * Ease(intro);
            }
            if (mode == Mode.Title || mode == Mode.Map) { float k = snap ? 1 : 1 - Mathf.Exp(-dt * 2.2f); yaw = y = Mathf.LerpAngle(yaw, y, k); pitch = p = Mathf.Lerp(pitch, p, k); }
            want *= Mathf.Max(1, 1.7f / Wide) * CloseUp;
            if (snap) { dist = want; look = target; shift = wantShift; } else { dist = Mathf.Lerp(dist, want, 1 - Mathf.Exp(-dt * 3.6f)); look = Vector3.Lerp(look, target, 1 - Mathf.Exp(-dt * (mode == Mode.Map ? 3 : 5))); shift = Vector2.Lerp(shift, wantShift, 1 - Mathf.Exp(-dt * 3)); }
            var q = Quaternion.Euler(p, y, 0); float n = Time.unscaledTime * 22; var shake = new Vector3(Mathf.PerlinNoise(n, 0) - .5f, Mathf.PerlinNoise(0, n) - .5f) * kick * .16f;
            transform.SetPositionAndRotation(look + q * (Vector3.back * (dist - kick * .4f) + shake), q);
            if (focus) { focus.focalLength.Override(mode == Mode.Map ? 45 : Mathf.Clamp(33 * Mathf.Sqrt(dist), 60, 200) * (mode == Mode.Playing && !near ? .5f : .8f));focus.focusDistance.Override(Mathf.Max(1, Vector3.Distance(transform.position, mode == Mode.Title || mode == Mode.Map ? look : game.Eye + Vector3.up * .3f))); }
            cam.ResetProjectionMatrix(); if (shift.sqrMagnitude > 1e-6f) { var m = Matrix4x4.Perspective(cam.fieldOfView, Wide, cam.nearClipPlane, cam.farClipPlane); m.m02 = shift.x; m.m12 = shift.y; cam.projectionMatrix = m; } // l'image se décale pour laisser la place aux textes
        }
    }
}
