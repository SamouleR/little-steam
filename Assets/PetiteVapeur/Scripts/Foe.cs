using UnityEngine;

namespace PetiteVapeur
{
    public enum Bug { Ant, Beetle, Wasp, Mouse }
    public enum Mind { Patrol, Alert, Chase, Dash, Dizzy, Search, Return }

    /// Un insecte de la cuisine. La fourmi fait sa ronde, repère Anis, donne l'alerte et la poursuit ; le scarabée charge tout droit ; la guêpe pique d'en haut.
    /// Une bouffée les renverse tous. Le jet brûlant les chasse, sauf le scarabée debout : sa carapace le protège, il faut d'abord le retourner.
    public class Foe
    {
        public readonly Bug Kind; public readonly Transform t; public Mind Mind { get; private set; } public bool Gone { get; private set; }
        public Vector3 At => at + Vector3.up * high; public bool Down => stun > 0; public bool Soft => Kind != Bug.Beetle || stun > 0 || Mind == Mind.Dizzy;
        /// Signe au-dessus de la tête : repérée, ou elle cherche.
        public char Mark => Gone || Down ? ' ' : Mind == Mind.Alert ? '!' : Mind == Mind.Search ? '?' : ' '; public float Since => since;
        public int Hit; // dernier jet reçu

        readonly Transform[] legs, wings; readonly Quaternion[] rest; readonly Vector3 a, b; readonly int table; readonly float seed;
        Vector3 at, look, push, last, dir; float high, since, stun, flip, lost, wait, walk, buzz, stuck, outT; bool toB = true; float yaw, tilt;

        public Foe(Bug kind, Vector3 from, Vector3 to, int table, Transform root)
        {
            Kind = kind; a = at = from; b = to; this.table = table; seed = from.x * 3 + from.z; wings = new Transform[0]; t = kind == Bug.Mouse ? Models.Mouse(root, out legs) : kind == Bug.Ant ? Models.Ant(root, out legs) : kind == Bug.Beetle ? Models.Beetle(root, out legs) : Models.Wasp(root, out legs, out wings);
            rest = System.Array.ConvertAll(legs, l => l.localRotation); look = (to - from).normalized; yaw = Quaternion.LookRotation(look).eulerAngles.y; high = kind == Bug.Wasp ? 1.15f : 0; Kitchen.Tag(t, Kitchen.NearLayer); Pose(0, 0);
        }
        void Go(Mind m) { Mind = m; since = 0; stuck = 0; }

        // ---------- ce qu'il subit ----------
        /// Une bouffée : l'insecte se retrouve sur le dos.
        public void Stun(Vector3 from, float time) { if (Gone) return; stun = time; Shove(from, 3.2f); Go(Mind.Search); }
        public void Shove(Vector3 from, float force) { var d = at - from; d.y = 0; push = d.sqrMagnitude > .001f ? d.normalized * force : Vector3.zero; }
        /// Le jet brûlant : il s'envole et disparaît.
        public void Leave(Vector3 from) { if (Gone) return; Gone = true; outT = .7f; Shove(from, 7); }

        // ---------- ce qu'il voit ----------
        bool Clear(Stage s, Vector3 to) { for (float k = .1f; k < 1; k += .08f) { var p = Vector3.Lerp(at, to, k); foreach (var o in s.tools) if (o.tool == Tool.Plate && Stage.Flat(o.at, p) < .85f) return false; } return true; }
        public bool Sees(Stage s, Vector3 feet)
        {
            if (s.Zone(feet.x) != table || feet.y > .3f || s.Hidden(feet)) return false; float d = Stage.Flat(at, feet); bool hunting = Mind == Mind.Chase; if (d < 1.2f) return true;
            float far = hunting ? 6 : Kind is Bug.Ant or Bug.Mouse ? 3.9f : Kind == Bug.Beetle ? 5 : 4.2f; if (d > far) return false; var to = feet - at; to.y = 0; return (hunting || Vector3.Angle(look, to) < 62) && Clear(s, feet);
        }
        public bool Warn(int where, Vector3 from, Vector3 feet) { if (Kind != Bug.Ant || Gone || Down || table != where || Mind is not (Mind.Patrol or Mind.Return or Mind.Search) || Stage.Flat(at, from) > 7) return false; last = feet; Go(Mind.Alert); return true; }

        // ---------- ce qu'il fait ----------
        public void Step(float dt, Game g, bool live)
        {
            since += dt; float moved = 0;
            if (Gone) { if (outT <= 0) return; outT -= dt; at += push * dt; high += dt * 2.2f; t.localPosition = At; t.localRotation = Quaternion.Euler(outT * 900, yaw, outT * 500); t.localScale = Vector3.one * Mathf.Clamp01(outT / .45f); if (outT <= 0) t.gameObject.SetActive(false); return; }
            if (push.sqrMagnitude > .01f) { Slide(g.Board, push * dt); push = Vector3.MoveTowards(push, Vector3.zero, dt * 11); }
            if (stun > 0) { stun -= dt; since = 0; } flip = Mathf.MoveTowards(flip, stun > 0 ? 1 : 0, dt * 5); float fly = Kind == Bug.Wasp ? stun > 0 ? .1f : Mind == Mind.Alert ? 1.45f : 1.15f : 0; if (Mind != Mind.Dash) high = Mathf.MoveTowards(high, fly, dt * (stun > 0 ? 4 : 1.6f));
            if (stun <= 0 && flip <= 0)
            {
                var before = at; bool sees = live && Sees(g.Board, g.Feet); if (sees) last = g.Feet; Think(dt, g, sees); moved = Stage.Flat(before, at);
                if (live && Stage.Flat(at, g.Feet) < (Kind == Bug.Beetle ? .62f : .5f) && Mathf.Abs(high - g.Feet.y) < .6f && Mind != Mind.Dizzy && g.Hop < (Kind == Bug.Wasp ? 1.2f : .2f)) { if (Kind == Bug.Mouse) { g.Steal(this); Shove(g.Feet, 5); wait = 3.5f; Go(Mind.Return); } else { g.Hurt(); Shove(g.Feet, 3); } if (Kind == Bug.Ant) { last = g.Feet; Go(Mind.Search); } }
            }
            Pose(dt, moved);
        }
        void Think(float dt, Game g, bool sees)
        {
            switch (Mind)
            {
                case Mind.Patrol:
                    if (sees && wait <= 0) { Spot(g); return; } wait -= dt; if (wait > 0) { Turn(Quaternion.Euler(0, Mathf.Sin(since * 4) * 50, 0) * dir, dt, 5); return; }
                    var to = toB ? b : a; if (Walk(g.Board, to, Kind == Bug.Beetle ? .75f : Kind == Bug.Wasp ? 1.3f : Kind == Bug.Mouse ? 1.6f : 1.15f, dt) || stuck > 1.2f) { toB = !toB; dir = look; wait = Kind == Bug.Ant ? .8f : .25f; since = 0; stuck = 0; } break;
                case Mind.Alert:
                    Turn(last - at, dt, 9); if (since < (Kind == Bug.Ant ? .55f : .8f)) return; dir = last - at; dir.y = 0; dir = dir.sqrMagnitude > .01f ? dir.normalized : look; Go(Kind is Bug.Ant or Bug.Mouse ? Mind.Chase : Mind.Dash); lost = 0; if (Kind == Bug.Mouse) g.Sfx.Arpeggio(.04f, .08f, .3f, 1976, 2349, 1976); else if (Kind != Bug.Ant) g.Sfx.Note(Kind == Bug.Beetle ? 90 : 420, 0, .35f, .4f, Wave.Saw); break;
                case Mind.Chase:
                    lost = sees ? 0 : lost + dt; if (Walk(g.Board, last, Kind == Bug.Mouse ? 2.5f : 2.1f, dt) && lost > .2f || lost > 1.8f) Go(Mind.Search); break;
                case Mind.Dash:
                    look = dir; yaw = Quaternion.LookRotation(dir).eulerAngles.y;
                    if (Kind == Bug.Beetle) { bool hit = !Slide(g.Board, dir * (6 * dt), true); if (hit) { g.Sfx.Note(110, 0, .2f, .5f, Wave.Triangle); Shove(at + dir, 2); } if (hit || since > .85f) Go(Mind.Dizzy); }
                    else { float k = Mathf.Clamp01(since / .75f); high = Mathf.Lerp(1.45f, .3f, Mathf.Sin(k * Mathf.PI)); Slide(g.Board, dir * (5.2f * dt)); if (k >= 1) { wait = 1.4f; Go(Mind.Return); } } break;
                case Mind.Dizzy: if (since > 1.7f) { wait = .6f; Go(Mind.Return); } break;
                case Mind.Search:
                    if (sees && since > .5f) { Spot(g); return; } if (since < .5f) dir = look; Turn(Quaternion.Euler(0, Mathf.Sin(since * 3.4f) * 75, 0) * dir, dt, 7); if (since > 2.1f) Go(Mind.Return); break;
                case Mind.Return:
                    if (sees && wait <= 0) { Spot(g); return; } wait -= dt; var line = b - a; var home = a + line * Mathf.Clamp01(Vector3.Dot(at - a, line) / line.sqrMagnitude); if (Walk(g.Board, home, Kind == Bug.Mouse ? 2.6f : 1.3f, dt)) { wait = Mathf.Max(0, wait); Go(Mind.Patrol); } break;
            }
        }
        /// Anis est repérée : il se dresse, et la fourmi prévient celles de la même table.
        void Spot(Game g) { Go(Mind.Alert); g.Sfx.Arpeggio(.07f, .16f, .35f, 740, 1109); if (Kind == Bug.Ant) foreach (var f in g.Foes) if (f != this) f.Warn(table, at, last); }

        void Turn(Vector3 to, float dt, float speed) { to.y = 0; if (to.sqrMagnitude < .001f) return; look = Vector3.Slerp(look, to.normalized, 1 - Mathf.Exp(-speed * dt)); look.y = 0; look.Normalize(); yaw = Quaternion.LookRotation(look).eulerAngles.y; }
        /// Avance vers un point, en contournant les plateaux ; vrai à l'arrivée.
        bool Walk(Stage s, Vector3 to, float speed, float dt)
        {
            var d = to - at; d.y = 0; if (d.magnitude < .06f) return true; var from = at; var step = Vector3.ClampMagnitude(d.normalized * (speed * dt), d.magnitude); Turn(d, dt, 8);
            if (!Slide(s, step) && Stage.Flat(from, at) < speed * dt * .5f) { var side = Vector3.Cross(Vector3.up, d.normalized) * (Mathf.Sin(seed) > 0 ? 1 : -1); if (!Slide(s, side * (speed * dt))) Slide(s, -side * (speed * dt)); stuck += dt; if (stuck > 2.5f) { at += step; } } return false;
        }
        bool Free(Stage s, Vector3 p) { if (Mathf.Abs(p.x - table * Stage.Pitch) > Stage.Edge - .4f || p.z < -7.7f || p.z > -.9f) return false; return Kind == Bug.Wasp && high > .8f || s.Free(p); }
        bool Slide(Stage s, Vector3 d, bool straight = false) { if (Free(s, at + d) || !Free(s, at)) { at += d; return true; } if (straight) return false; var x = new Vector3(d.x, 0, 0); var z = new Vector3(0, 0, d.z); if (Free(s, at + x)) at += x; else if (Free(s, at + z)) at += z; return false; }

        void Pose(float dt, float moved)
        {
            float speed = dt > 0 ? moved / dt : 0; walk += moved * 13; bool up = Mind == Mind.Alert && stun <= 0; tilt = Mathf.Lerp(tilt, up ? Kind is Bug.Ant or Bug.Mouse ? -24 : Kind == Bug.Beetle ? 9 : -30 : Mind == Mind.Dash && Kind == Bug.Wasp ? 26 : 0, 1 - Mathf.Exp(-dt * 14));
            float roll = Mind == Mind.Dizzy ? Mathf.Sin(since * 13) * 11 : up && Kind == Bug.Beetle ? Mathf.Sin(since * 50) * 3 : 0, back = Kind == Bug.Mouse ? .42f : Kind == Bug.Ant ? .33f : Kind == Bug.Beetle ? .4f : .22f, bob = Kind == Bug.Wasp && flip < .1f ? Mathf.Sin(Time.time * 3.1f + seed) * .07f : 0;
            t.localPosition = At + Vector3.up * (back * flip + bob + (up && Kind == Bug.Ant ? .05f : 0)); t.localRotation = Quaternion.Euler(tilt, yaw, flip * 180 + roll);
            for (int i = 0; i < legs.Length; i++)
            {
                if (flip > 0) { legs[i].localRotation = rest[i] * Quaternion.Euler(Mathf.Sin(Time.time * (stun < 1 ? 26 : 9) + i * 2) * 13 - 12, 0, 0); continue; } if (Kind == Bug.Wasp) { legs[i].localRotation = rest[i]; continue; }
                if (Kind == Bug.Mouse) { legs[i].localRotation = Quaternion.Euler(Mathf.Sin(walk * 1.4f + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 38 * Mathf.Clamp01(speed * 2), 0, 0); continue; } float w = walk + (i % 2 == 0 ? 0 : Mathf.PI), on = Mathf.Clamp01(speed * 2), paw = up && i % 3 == 0 ? Mathf.Sin(since * 24 + i) * 20 : 0; legs[i].localRotation = Quaternion.Euler(0, Mathf.Sin(w) * 17 * on + paw, 0) * rest[i] * Quaternion.Euler(-Mathf.Max(0, Mathf.Cos(w)) * 11 * on, 0, 0); // marche en trépied
            }
            buzz += dt; for (int i = 0; i < wings.Length; i++) wings[i].localRotation = Quaternion.Euler(0, i < 2 ? -18 - i * 24 : 18 + (i - 2) * 24, (i < 2 ? 1 : -1) * (stun > 0 ? 6 : 12 + Mathf.Sin(buzz * 95 + i) * 34));
        }
    }
}
