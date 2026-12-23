using System.Collections.Generic;
using UnityEngine;

namespace PetiteVapeur
{
    /// Donne vie au décor : les objets apparaissent en rebondissant, se balancent, et sautent de joie quand une énigme est réussie.
    public class Lively
    {
        class Thing { public Transform t; public Vector3 at, size; public Quaternion turn; public float x, wait, age, joy, sway; }
        readonly List<Thing> all = new(); float time; bool busy;
        public IEnumerable<Transform> Moving { get { foreach (var a in all) yield return a.t; } }
        /// Ajoute chaque objet d'un groupe (sauf les étagères et la barre, qui restent en place).
        public void Add(Transform group)
        {
            foreach (Transform t in group)
            {
                string n = t.name; if (n is "Étagère" or "Barre") continue; float sway = n is "Lanterne" ? 5 : n is "Bol à anse" ? 4 : n is "Fanion" ? 7 : n is "Herbes" ? 3 : 0;
                all.Add(new Thing { t = t, at = t.localPosition, size = t.localScale, turn = t.localRotation, x = t.localPosition.x, sway = sway, age = 9 });
            }
        }
        /// Tout apparaît, de gauche à droite.
        public void Appear(float late = 0) { busy = true; foreach (var a in all) { a.age = 0; a.joy = 0; a.wait = late + (a.x + 7) * .075f; a.t.localScale = a.size * .001f; } }
        /// Tout est à sa place, sans animation (photos et essais).
        public void Settle() { foreach (var a in all) { a.age = 9; a.joy = a.wait = 0; Pose(a); } }
        /// Une vague de petits bonds part du point x.
        public void Cheer(float x, float force = 1) { busy = true; foreach (var a in all) { if (a.age < .6f) continue; a.joy = force; a.wait = Mathf.Abs(a.x - x) * .06f; } }
        public void Tick(float dt)
        {
            time += dt; bool any = false;
            foreach (var a in all)
            {
                if (busy) { if (a.wait > 0) { a.wait -= dt; any = true; if (a.age < .6f) continue; } else { if (a.age < .6f) { a.age += dt; any = true; } if (a.joy > 0) { a.joy = Mathf.Max(0, a.joy - dt * 1.7f); any = true; } } } else if (a.sway == 0) continue;
                Pose(a);
            }
            busy = any;
        }
        void Pose(Thing a)
        {
            float u = Mathf.Clamp01(a.age / .6f), grow = u >= 1 ? 1 : 1 - Mathf.Exp(-6.5f * u) * Mathf.Cos(u * 11), j = a.wait > 0 ? 0 : a.joy, w = (1 - j) * 9.42f, hop = j > 0 ? Mathf.Abs(Mathf.Sin(w)) * j : 0, flat = j > 0 ? Mathf.Cos(w * 2) * j * .13f : 0;
            grow = Mathf.Max(.001f, grow); a.t.localScale = new Vector3(a.size.x * grow * (1 + flat * .5f), a.size.y * grow * (1 - flat), a.size.z * grow * (1 + flat * .5f)); a.t.localPosition = a.at + Vector3.up * (a.sway > 0 ? 0 : hop * .26f);
            a.t.localRotation = a.sway > 0 ? Quaternion.Euler(0, 0, Mathf.Sin(time * 1.5f + a.x * 1.3f) * a.sway * (.35f + 3 * j)) * a.turn : a.turn;
        }
    }
}
