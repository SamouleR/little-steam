using UnityEngine;
using UnityEngine.UIElements;

namespace PetiteVapeur
{
    /// Pièces d'interface en volume : des photos de vrais modèles 3D (Resources/Relief), teintées et étirées sans se déformer. Le test « PhotosDeRelief » les refait.
    public static class Relief
    {
        public const string Order = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-!.,:?/+'\u0301\u0300\u0302"; public const int Side = 8; /* cases par côté */ public const float Cell = 1.6f; /* une case, en hauteurs de lettre */
        /// Vrai pendant l'impression du livre : l'encre reste à plat sur le papier.
        public static bool Printing;
        static Texture2D letters; public static Texture2D Letters => letters ? letters : letters = Get("lettres");
        public static Texture2D Get(string n) => Resources.Load<Texture2D>("Relief/" + n);

        /// Donne à un élément un fond de porcelaine bombée, de rayon r.
        public static T Clay<T>(T e, Color tint, float r, string piece = "porcelaine") where T : VisualElement
        {
            var t = Get(piece); if (!t || Printing) { e.style.backgroundColor = tint; e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; return e; }
            e.style.backgroundColor = Color.clear; e.style.backgroundImage = t; e.style.unityBackgroundImageTintColor = tint; e.style.unitySliceLeft = e.style.unitySliceRight = e.style.unitySliceTop = e.style.unitySliceBottom = t.width / 2 - 1; e.style.unitySliceScale = r / (t.width / 2f); e.style.borderBottomWidth = e.style.borderTopWidth = e.style.borderLeftWidth = e.style.borderRightWidth = 0; return e;
        }
        /// Change la teinte d'une pièce, au survol par exemple.
        public static void Dye(VisualElement e, Color c) { if (Get("porcelaine")) e.style.unityBackgroundImageTintColor = c; else e.style.backgroundColor = c; }

        /// Écrit un texte en lettres moulées, hauteur h, coin haut gauche en at.
        public static void Write(MeshGenerationContext x, string s, float h, Vector2 at, Color ink)
        {
            var t = Letters; float k = h * Cell / 2; Logo.Glyphs(s, h, (c, p, a) =>
            {
                int i = Order.IndexOf(c); if (i < 0) return; float u = i % Side / (float)Side, v = 1 - (i / Side + 1) / (float)Side, w = 1f / Side, e = .002f, ca = Mathf.Cos(a), sa = Mathf.Sin(a); var m = x.Allocate(4, 6, t); Vector2 V(float q, float r) => at + p + new Vector2(q * ca - r * sa, q * sa + r * ca) * k;
                void P(float q, float r, float uu, float vv) { var d = V(q, r); m.SetNextVertex(new Vertex { position = new Vector3(d.x, d.y, Vertex.nearZ), uv = new Vector2(uu, vv), tint = ink }); } P(-1, -1, u + e, v + w - e); P(1, -1, u + w - e, v + w - e); P(1, 1, u + w - e, v + e); P(-1, 1, u + e, v + e); m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2); m.SetNextIndex(2); m.SetNextIndex(3); m.SetNextIndex(0);
            });
        }
    }
}
