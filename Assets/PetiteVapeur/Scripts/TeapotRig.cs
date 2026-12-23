using UnityEngine;

namespace PetiteVapeur
{
    /// L'ossature d'Anis : hanches et genoux, corps qui s'écrase et s'étire, couvercle, bec et anse qui suivent avec un peu de retard.
    public class TeapotRig
    {
        /// Ressort amorti : x rejoint sa cible en rebondissant un peu.
        struct Spring { public float x, v; public float Step(float to, float dt, float hz, float damp) { float w = hz * 6.2832f; v += ((to - x) * w * w - 2 * damp * w * v) * dt; return x += v * dt; } }
        readonly Models.Teapot pot; readonly Quaternion[] hip = new Quaternion[4]; Spring squash, pitch, roll, lid, spout, handle, tuck; float phase, time, yaw, last, still;
        /// Un pied vient de se poser.
        public System.Action OnStep;
        public TeapotRig(Models.Teapot p) { pot = p; for (int i = 0; i < 4; i++) hip[i] = p.legs[i].localRotation; }
        public Quaternion Rest(int leg) => hip[leg];
        /// Remet tout au repos (nouveau niveau, carnet).
        public void Reset()
        {
            squash = pitch = roll = lid = spout = handle = tuck = default; phase = still = 0; last = 0; yaw = pot.root.eulerAngles.y; for (int i = 0; i < 4; i++) { pot.legs[i].localRotation = hip[i]; pot.knees[i].localRotation = Quaternion.identity; }
            pot.body.localPosition = Vector3.zero; pot.body.localScale = Vector3.one; pot.body.localRotation = pot.spout.localRotation = pot.handle.localRotation = Quaternion.identity; pot.lid.localPosition = Vector3.up * .6f; pot.lid.localRotation = Quaternion.identity;
        }
        /// Elle plie les genoux, puis pousse sur ses pieds.
        public void Crouch() => squash.v -= 2.6f;
        public void Leap() { squash.v += 4.6f; lid.v -= .25f; spout.v -= 160; handle.v += 220; }
        /// Réception : plus la chute est rapide, plus elle s'écrase, et le couvercle saute.
        public void Land(float fall) { float k = Mathf.Clamp01(fall / 5); squash.v -= 5.2f * k; lid.v += 1.5f * k; spout.v += 260 * k; handle.v -= 320 * k; }

        /// Le couvercle claque quand elle avale un sucre ou un éclat.
        public void Gulp() { lid.v += .7f; squash.v += 1.3f; }

        /// run : allure de 0 à 1 ; air : hauteur du saut ; rise : vitesse verticale ; steam : pression qui la fait trembler, de 0 à 1.
        public void Tick(float dt, float run, float air, float rise, float steam)
        {
            time += dt; still = run > .05f || air > 0 ? 0 : still + dt; float was = phase; if (air <= 0) phase += dt * 14.5f * Mathf.Max(.45f, run) * (run > .05f ? 1 : 0); if (run > .05f && air <= 0 && Mathf.Floor(was / Mathf.PI) != Mathf.Floor(phase / Mathf.PI)) OnStep?.Invoke();
            float now = pot.root.eulerAngles.y, turn = Mathf.Clamp(Mathf.DeltaAngle(yaw, now) / Mathf.Max(dt, .001f), -500, 500); yaw = now; float push = Mathf.Clamp((run - last) / Mathf.Max(dt, .001f), -8, 8); last = run;
            float up = tuck.Step(air > 0 ? rise > 0 ? .55f : .9f : 0, dt, 5.5f, .75f), s = Mathf.Sin(phase), walk = air > 0 ? 0 : run;
            for (int i = 0; i < 4; i++)
            {
                float a = phase + (i == 0 || i == 3 ? 0 : Mathf.PI), swing = Mathf.Sin(a) * 27 * walk, lift = Mathf.Max(0, -Mathf.Cos(a)) * walk; // trot en diagonale ; le pied se lève quand il revient vers l'avant
                bool front = i < 2; pot.legs[i].localRotation = Quaternion.Euler(swing - lift * 9 + up * (front ? -30 : 26), 0, 0) * hip[i]; pot.knees[i].localRotation = Quaternion.Euler(lift * 40 + up * 48 - squash.x * 120, 0, 0);
            }
            float breath = Mathf.Sin(time * 2.1f) * .011f * (1 - run); squash.Step(air > 0 ? Mathf.Clamp(rise * .022f, -.05f, .11f) : 0, dt, 4.6f, .32f); float q = Mathf.Clamp(squash.x, -.26f, .24f) + breath;
            pot.body.localScale = new Vector3(1 - q * .55f, 1 + q, 1 - q * .55f); pot.body.localPosition = Vector3.up * (Mathf.Abs(s) * .022f * walk);
            float look = still > 3 ? Mathf.Sin((still - 3) * 1.1f) * 13 * Mathf.Clamp01(still - 3) * Mathf.Clamp01(Mathf.Sin((still - 3) * .37f) * 3) : 0; // au repos, elle regarde autour d'elle
            pitch.Step(run * 4.5f + push * 1.5f - (air > 0 ? rise * 2.6f : 0), dt, 2.8f, .42f); roll.Step(-turn * .028f * Mathf.Max(.3f, run), dt, 3, .5f); var shake = steam > 0 ? Quaternion.Euler(Mathf.Sin(time * 70) * steam * 1.8f, 0, Mathf.Cos(time * 83) * steam * 1.8f) : Quaternion.identity;
            pot.body.localRotation = Quaternion.Euler(pitch.x, look + s * 1.6f * walk, roll.x + s * 3.2f * walk) * shake;
            lid.Step(0, dt, 5, .28f); if (lid.x < 0) { lid.x = 0; lid.v = Mathf.Abs(lid.v) * .35f; } pot.lid.localPosition = Vector3.up * (.6f + Mathf.Min(.16f, lid.x) + (steam > .3f ? Mathf.Abs(Mathf.Sin(time * 46)) * .035f * steam : 0)); pot.lid.localRotation = Quaternion.Euler(lid.x * 70, 0, lid.x * 95 + s * 1.2f * walk);
            spout.Step(-pitch.v * .05f - s * walk * 1.5f, dt, 6, .3f); handle.Step(pitch.v * .07f + s * walk * 2, dt, 5, .25f); pot.spout.localRotation = Quaternion.Euler(Mathf.Clamp(spout.x, -14, 14), 0, 0); pot.handle.localRotation = Quaternion.Euler(Mathf.Clamp(handle.x, -16, 16), 0, 0);
        }
    }
}
