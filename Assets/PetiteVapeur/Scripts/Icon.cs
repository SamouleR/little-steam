using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PetiteVapeur
{
    public enum Glyph { Sugar, Flake, Pot, Watch, Flower, Steam, Check, Left, Right, Bell }

    /// Icônes dessinées au trait par le code, dans l'esprit des motifs de la vaisselle peinte.
    public class Icon : VisualElement
    {
        readonly Glyph glyph; readonly Color ink; readonly bool on;
        public Icon(Glyph g, float size, Color c, bool filled = true)
        {
            glyph = g; ink = c; on = filled; pickingMode = PickingMode.Ignore; style.width = style.height = size; style.flexShrink = 0; var pic = Relief.Printing ? null : g switch { Glyph.Left or Glyph.Right => Relief.Get("fleche"), Glyph.Watch => Relief.Get("montre"), Glyph.Steam => Relief.Get("fourmi"), Glyph.Flake => Resources.Load<Texture2D>("Icones/eclat"), Glyph.Bell => Resources.Load<Texture2D>("Icones/cloche"), _ => null };
            if (!pic) { generateVisualContent += Draw; return; } style.width = style.height = size * 1.25f; style.backgroundImage = pic; if (g == Glyph.Left) style.scale = new Scale(new Vector2(-1, 1));
        }
        void Draw(MeshGenerationContext x)
        {
            var p = x.painter2D; float s = contentRect.width; p.lineWidth = Mathf.Max(1.4f, s * .065f); p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; p.strokeColor = ink;
            Vector2 V(float a, float b) => new(a * s, b * s);
            void Poly(bool fill, Color c, bool close, params Vector2[] v) { p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); if (close) p.ClosePath(); if (fill) { p.fillColor = c; p.Fill(); } else { p.strokeColor = c; p.Stroke(); } }
            Vector2[] Oval(float cx, float cy, float rx, float ry, float rot = 0, float from = 0, float to = 360) { var l = new List<Vector2>(); for (int i = 0; i <= 24; i++) { float a = Mathf.Lerp(from, to, i / 24f) * Mathf.Deg2Rad, u = Mathf.Cos(a) * rx, w = Mathf.Sin(a) * ry, k = rot * Mathf.Deg2Rad; l.Add(V(cx + u * Mathf.Cos(k) - w * Mathf.Sin(k), cy + u * Mathf.Sin(k) + w * Mathf.Cos(k))); } return l.ToArray(); }
            var soft = new Color(ink.r, ink.g, ink.b, ink.a * .4f);
            switch (glyph)
            {
                case Glyph.Sugar: // morceau de sucre vu en volume
                    Vector2 t = V(.5f, .08f), r = V(.88f, .28f), l = V(.12f, .28f), m = V(.5f, .48f), rb = V(.88f, .7f), lb = V(.12f, .7f), b = V(.5f, .92f);
                    if (on) { Poly(true, ink, true, t, r, m, l); Poly(true, Color.Lerp(ink, Palette.Cobalt, .22f), true, l, m, b, lb); Poly(true, Color.Lerp(ink, Palette.Cobalt, .42f), true, m, r, rb, b); }
                    else { Poly(false, soft, true, t, r, rb, b, lb, l); Poly(false, soft, false, l, m, r); Poly(false, soft, false, m, b); }
                    break;
                case Glyph.Flake: // éclat d'or
                    Poly(true, ink, true, V(.3f, .12f), V(.68f, .06f), V(.94f, .4f), V(.8f, .82f), V(.42f, .94f), V(.08f, .6f)); Poly(true, Color.Lerp(ink, Color.white, .45f), true, V(.3f, .12f), V(.68f, .06f), V(.56f, .42f)); Poly(true, Color.Lerp(ink, Color.black, .3f), true, V(.56f, .42f), V(.8f, .82f), V(.42f, .94f)); break;
                case Glyph.Pot: // petite théière : une vie
                    var c0 = on ? ink : soft; Poly(on, c0, true, Oval(.5f, .6f, .27f, .25f)); Poly(on, c0, true, V(.36f, .34f), V(.64f, .34f), V(.6f, .26f), V(.4f, .26f)); Poly(on, c0, true, Oval(.5f, .19f, .05f, .05f));
                    p.lineWidth = s * .085f; Poly(false, c0, false, V(.74f, .62f), V(.86f, .5f), V(.93f, .32f)); p.lineWidth = s * .065f; Poly(false, c0, false, Oval(.24f, .57f, .15f, .16f, 0, 90, 270)); Poly(false, c0, false, V(.36f, .84f), V(.32f, .93f)); Poly(false, c0, false, V(.64f, .84f), V(.68f, .93f)); break;
                case Glyph.Watch: Poly(false, ink, true, Oval(.5f, .56f, .36f, .36f)); Poly(false, ink, false, V(.5f, .34f), V(.5f, .56f), V(.66f, .64f)); Poly(false, ink, false, V(.5f, .2f), V(.5f, .08f)); Poly(false, ink, false, V(.4f, .08f), V(.6f, .08f)); break;
                case Glyph.Flower: for (int i = 0; i < 6; i++) { float a = i * 60 * Mathf.Deg2Rad; Poly(true, ink, true, Oval(.5f + Mathf.Cos(a) * .28f, .5f + Mathf.Sin(a) * .28f, .19f, .105f, i * 60)); } Poly(true, Palette.Gold, true, Oval(.5f, .5f, .075f, .075f)); break;
                case Glyph.Steam: // trois volutes de vapeur
                    p.lineWidth = s * .115f; for (int i = 0; i < 3; i++) { float cx = .24f + i * .26f, hi = i == 1 ? .06f : .2f; p.strokeColor = ink; p.BeginPath(); p.MoveTo(V(cx, .92f)); p.BezierCurveTo(V(cx - .2f, .7f), V(cx + .22f, .5f), V(cx, (.92f + hi) / 2 - .08f)); p.BezierCurveTo(V(cx - .14f, .34f), V(cx + .1f, .24f), V(cx + .03f, hi)); p.Stroke(); } break;
                case Glyph.Check: p.lineWidth = s * .1f; Poly(false, soft, true, V(.1f, .22f), V(.76f, .22f), V(.76f, .9f), V(.1f, .9f)); if (on) { p.lineWidth = s * .15f; Poly(false, ink, false, V(.24f, .5f), V(.44f, .74f), V(.94f, .08f)); } break;
                case Glyph.Left: p.lineWidth = s * .1f; Poly(false, ink, false, V(.62f, .2f), V(.34f, .5f), V(.62f, .8f)); break;
                default: p.lineWidth = s * .1f; Poly(false, ink, false, V(.38f, .2f), V(.66f, .5f), V(.38f, .8f)); break;
            }
        }
    }
}
