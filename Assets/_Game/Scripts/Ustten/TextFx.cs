using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Titreyen, dalgalanan renkli yazı. İşaretler: *kırmızı titrek*  ~mor dalga~  _altın_  ^buz mavisi^
    public static class TextFx
    {
        struct Glyph { public char c; public byte fx; }
        class Parsed { public Glyph[] g; }
        static readonly Dictionary<string, Parsed> cache = new Dictionary<string, Parsed>();
        static readonly Dictionary<char, GUIContent> contents = new Dictionary<char, GUIContent>();
        static readonly Color[] colors = { new Color(0.95f, 0.93f, 0.88f), new Color(1f, 0.45f, 0.38f), new Color(0.9f, 0.8f, 1f), new Color(1f, 0.9f, 0.55f), new Color(0.72f, 0.92f, 1f) };
        const string marks = "*~_^";
        static Font font;
        static GUIStyle style;
        static readonly List<int> ends = new List<int>();
        static readonly List<float> widths = new List<float>();

        static Parsed Parse(string s)
        {
            Parsed p;
            if (cache.TryGetValue(s, out p)) return p;
            var list = new List<Glyph>();
            byte fx = 0;
            foreach (char c in s)
            {
                int m = marks.IndexOf(c);
                if (m >= 0) { fx = fx == m + 1 ? (byte)0 : (byte)(m + 1); continue; }
                list.Add(new Glyph { c = c, fx = fx });
            }
            p = new Parsed { g = list.ToArray() };
            if (cache.Count > 200) cache.Clear();
            cache[s] = p;
            return p;
        }

        /// İşaretler sayılmadan harf sayısı.
        public static int Length(string s) { return Parse(s).g.Length; }

        /// shown: kaç harf göründü (daktilo etkisi). Yazının yüksekliğini döner.
        public static float Draw(string s, Rect area, float size, float shown = 9999f, bool center = true, float alpha = 1f)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (style == null) style = new GUIStyle { font = font, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft, wordWrap = false, clipping = TextClipping.Overflow };
            int px = Mathf.Max(6, (int)size);
            style.fontSize = px;
            var g = Parse(s).g;
            float lineH = size * 1.35f;
            if (Event.current.type != EventType.Repaint) return lineH;
            font.RequestCharactersInTexture(s, px, FontStyle.Bold);

            // Satırlara böl
            ends.Clear(); widths.Clear();
            float x = 0f, wordStart = 0f; int space = -1;
            for (int i = 0; i < g.Length; i++)
            {
                if (g[i].c == '\n') { ends.Add(i); widths.Add(x); x = 0f; space = -1; continue; }
                if (g[i].c == ' ') { space = i; wordStart = x; }
                x += Advance(g[i].c, px);
                if (x > area.width && space >= 0) { ends.Add(space); widths.Add(wordStart); i = space; x = 0f; space = -1; }
            }
            ends.Add(g.Length); widths.Add(x);

            float t = Time.unscaledTime, u = size / 20f;
            int from = 0;
            for (int l = 0; l < ends.Count; l++)
            {
                x = center ? area.x + (area.width - widths[l]) * 0.5f : area.x;
                float y = area.y + l * lineH;
                for (int i = from; i < ends[l] && i < shown; i++)
                {
                    float a = Advance(g[i].c, px);
                    if (g[i].c != ' ')
                    {
                        float dx = 0f, dy = 0f, fresh = Mathf.Clamp01((shown - i) / 3f); // yeni harf yukarıdan oturur
                        dy -= (1f - fresh) * 7f * u;
                        if (g[i].fx == 1) { float k = Mathf.Floor(t * 24f); dx += (Hash(i, k) - 0.5f) * 3.4f * u; dy += (Hash(i + 57, k) - 0.5f) * 3.4f * u; }
                        else if (g[i].fx == 2) dy += Mathf.Sin(t * 5f + i * 0.55f) * 2.6f * u;
                        else if (g[i].fx == 3) dy += Mathf.Max(0f, Mathf.Sin(t * 4f - i * 0.4f)) * -1.6f * u;
                        else if (g[i].fx == 4) dx += Mathf.Sin(t * 2.4f + i * 0.8f) * 1.2f * u;
                        var c = colors[g[i].fx];
                        if (g[i].fx == 2) c = Color.Lerp(c, new Color(0.78f, 0.64f, 1f), 0.5f + 0.5f * Mathf.Sin(t * 3f + i * 0.4f));
                        c.a = alpha * fresh;
                        GUIContent gc;
                        if (!contents.TryGetValue(g[i].c, out gc)) contents[g[i].c] = gc = new GUIContent(g[i].c.ToString());
                        var r = new Rect(x + dx, y + dy, a + 4f, lineH);
                        style.normal.textColor = new Color(0f, 0f, 0f, 0.8f * c.a);
                        style.Draw(new Rect(r.x + 1.6f * u, r.y + 1.6f * u, r.width, r.height), gc, false, false, false, false);
                        style.normal.textColor = c;
                        style.Draw(r, gc, false, false, false, false);
                    }
                    x += a;
                }
                from = l < ends.Count - 1 ? ends[l] + 1 : ends[l];
            }
            return ends.Count * lineH;
        }

        static float Advance(char c, int px) { CharacterInfo ci; return font.GetCharacterInfo(c, out ci, px, FontStyle.Bold) ? ci.advance : px * 0.5f; }
        static float Hash(int a, float b) { return Mathf.Repeat(Mathf.Sin(a * 12.99f + b * 78.23f) * 43758.55f, 1f); }
    }
}
