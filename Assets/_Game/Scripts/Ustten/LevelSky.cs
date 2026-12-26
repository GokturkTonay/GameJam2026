using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Açık gökyüzüne bakan duvarlar (avlu ve surlar): mazgal dişleri, arkada gece ufku, güneyde aşağı inen sur yüzü.
    /// Yalnız görünüştür, yolu ve ışığı değiştirmez.
    public partial class Level
    {
        readonly List<KeyValuePair<SpriteRenderer, Color>> moonlit = new List<KeyValuePair<SpriteRenderer, Color>>();
        float moonlitAt = -1f;

        bool SkyFloor(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && ground[x, y] != '#' && moon[x, y] == Sky; }
        bool Blank(int x, int y) { return x < 0 || y < 0 || x >= W || y >= H || ground[x, y] == '#'; }

        void Battlements()
        {
            for (int y = 0; y < H; y++)
                for (int x = 0, run = 0; x < W; x++)
                {
                    if (ground[x, y] != '#') { run = 0; continue; }
                    if (SkyFloor(x, y - 1)) { North(x, y, run); run++; } else run = 0;
                    if (SkyFloor(x, y + 1)) South(x, y);
                }
        }

        void North(int x, int y, int i)
        {
            for (int k = 1; k <= 6; k++) if (!Blank(x, y + k)) return;
            float top = y - 0.5f + 2f / Tilt;
            Moonlit("Mazgal", Art.Piece("korkuluk_kuzey", x % 6 * 16, 0, 16, 30, Art.Mid), new Vector2(x, top + 15f / 16f / Tilt), Order(y) + 3, new Color(0.52f, 0.6f, 0.84f));
            // Ufuk: dört parça, yukarı ve uçlara doğru karanlığa karışır. Ay yalnız ilk turda görünür.
            int end = x;
            while (SkyFloor(end + 1, y - 1)) end++;
            float side = Mathf.Clamp01(Mathf.Min(i + 1, end - x + 1) / 4f);
            for (int r = 0; r < 4; r++)
            {
                int part = i < 16 || r < 2 ? i % 16 : i % 8;
                float a = side * (r == 3 ? 0.4f : r == 2 ? 0.8f : 1f);
                Moonlit("Ufuk", Art.Piece("ufuk_gece", part * 16, r * 16, 16, 16, Art.Mid), new Vector2(x, top + 1.1f + (r + 0.5f) / Tilt), Order(y) - 2, new Color(1f, 1f, 1f, a));
            }
        }

        void South(int x, int y)
        {
            for (int k = 1; k <= 4; k++) if (!Blank(x, y - k)) return;
            float top = y + 1f;
            for (int r = 0; r < 4; r++)
            {
                float k = r == 0 ? 0.74f : r == 1 ? 0.52f : r == 2 ? 0.3f : 0.12f;
                Moonlit("Sur yuzu", Art.Piece("korkuluk_guney", x % 6 * 16, 48 - r * 16, 16, 16, Art.Mid), new Vector2(x, top - (r + 0.5f) / Tilt), Order(y - 5) + 3, new Color(k * 0.8f, k * 0.94f, k * 1.3f));
            }
        }

        void Moonlit(string name, Sprite s, Vector2 at, int order, Color c)
        {
            if (s == null) return;
            var r = Draw(name, s, at, order, transform);
            r.sharedMaterial = Art.Plain;
            Stand(r.transform);
            r.color = c;
            moonlit.Add(new KeyValuePair<SpriteRenderer, Color>(r, c));
        }

        /// Bulut ayı kapatınca dişler ve ufuk da kararır.
        void ShadeMoonlit()
        {
            if (Mathf.Abs(moonlitAt - MoonLevel) < 0.01f) return;
            moonlitAt = MoonLevel;
            float k = Mathf.Lerp(0.45f, 1f, MoonLevel);
            foreach (var m in moonlit) m.Key.color = new Color(m.Value.r * k, m.Value.g * k, m.Value.b * k, m.Value.a);
        }
    }
}
