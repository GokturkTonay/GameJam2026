using System.Collections.Generic;
using UnityEngine;

namespace Ustten
{
    /// Karakterin yere düşen gölgesi. En yakın iki ışığın tersine uzanır, ateşte hafifçe titrer, ay ışığında sabit durur.
    /// Yalnız görünüştür: içine dalınan gölgeyle ilgisi yoktur, karanlıkta kendiliğinden kaybolur.
    public class CastShadow : MonoBehaviour
    {
        const int Count = 2;
        const float Darkest = 0.93f;
        static readonly Dictionary<Texture, Material> materials = new Dictionary<Texture, Material>();
        static readonly int[] quad = { 0, 1, 2, 2, 1, 3 };
        readonly MeshRenderer[] cast = new MeshRenderer[Count];
        readonly Mesh[] mesh = new Mesh[Count];
        readonly Vector3[] v = new Vector3[4];
        readonly Vector2[] uv = new Vector2[4];
        readonly Color[] tone = new Color[4];
        readonly Vector2[] dir = new Vector2[Count], wantDir = new Vector2[Count];
        readonly float[] power = new float[Count], wantPower = new float[Count];
        SpriteRenderer body;
        Guard self;
        float seed;

        public static void Add(SpriteRenderer body)
        {
            if (Art.ShadeMat == null) return;
            body.gameObject.AddComponent<CastShadow>().body = body;
        }

        void Start()
        {
            self = GetComponent<Guard>();
            seed = transform.position.x * 3.1f + transform.position.y;
            for (int i = 0; i < Count; i++)
            {
                var g = new GameObject("Dusen golge");
                g.transform.SetParent(transform.parent, false);
                mesh[i] = new Mesh();
                mesh[i].MarkDynamic();
                g.AddComponent<MeshFilter>().sharedMesh = mesh[i];
                cast[i] = g.AddComponent<MeshRenderer>();
                cast[i].sortingOrder = -59;
            }
            Find();
            for (int i = 0; i < Count; i++) { dir[i] = wantDir[i]; power[i] = wantPower[i]; }
        }

        void Offer(Vector2 d, float p)
        {
            if (p <= wantPower[1]) return;
            if (p > wantPower[0]) { wantDir[1] = wantDir[0]; wantPower[1] = wantPower[0]; wantDir[0] = d; wantPower[0] = p; }
            else { wantDir[1] = d; wantPower[1] = p; }
        }

        void Fire(Vector2 at, Vector2 from, float reach)
        {
            Vector2 away = at - from;
            float d = away.magnitude;
            if (d >= reach || d < 0.05f || !Level.I.Clear(at, from)) return;
            float near = 1f - d / reach;
            Offer(away / d * Mathf.Lerp(0.95f, 0.45f, near) * Mathf.Clamp01(d / 0.9f), Mathf.Clamp01(near * 4f) * Mathf.Lerp(0.72f, 1f, near));
        }

        void Find()
        {
            wantPower[0] = wantPower[1] = 0f;
            var L = Level.I;
            Vector2 at = transform.position;
            foreach (var t in L.things)
            {
                var torch = t as Torch;
                if (torch != null && torch.On) Fire(at, torch.LightPoint, L.torchRadius);
            }
            foreach (var g in L.guards) if (g != self && g.lantern) Fire(at, g.Pos, 3f);
            Vector2 moon;
            float m = L.MoonShadow(at, out moon);
            if (m > 0f) Offer(moon, m);
        }

        void LateUpdate()
        {
            if (Level.I == null || body == null) return;
            Find();
            // Işıklar yer değiştirince gölge zıplamasın: eski yönüne yakın olan ışık aynı gölgede kalır
            if ((dir[0] - wantDir[0]).sqrMagnitude + (dir[1] - wantDir[1]).sqrMagnitude > (dir[0] - wantDir[1]).sqrMagnitude + (dir[1] - wantDir[0]).sqrMagnitude && power[1] > 0.05f)
            {
                var d = wantDir[0]; wantDir[0] = wantDir[1]; wantDir[1] = d;
                float p = wantPower[0]; wantPower[0] = wantPower[1]; wantPower[1] = p;
            }
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime), total = Mathf.Max(1f, (wantPower[0] + wantPower[1]) * 0.72f);
            for (int i = 0; i < Count; i++)
            {
                if (wantPower[i] > 0f) dir[i] = power[i] < 0.03f ? wantDir[i] : Vector2.Lerp(dir[i], wantDir[i], k);
                power[i] = Mathf.Lerp(power[i], wantPower[i] / total, k);
                var c = cast[i];
                float dik = Mathf.Clamp01(transform.up.y); // yerde yatanın ayakta duran gölgesi olmaz
                c.enabled = body.enabled && power[i] * dik > 0.02f;
                if (!c.enabled) continue;
                // Alevle birlikte küçük titreme: boyu ve yönü biraz oynar
                float t = Time.time * 7f + seed + i * 9f;
                Lay(i, dir[i] * (0.95f + 0.1f * Mathf.PerlinNoise(t, 0.2f)) + new Vector2(Mathf.PerlinNoise(t * 0.8f, 4.1f) - 0.5f, 0f) * 0.07f, Darkest * power[i] * dik * body.color.a);
            }
        }

        /// Çizimin silüetini ayak noktasından yere yatırır. along: bir birimlik boyun yerde uzandığı yol.
        void Lay(int i, Vector2 along, float dark)
        {
            var s = body.sprite;
            if (s == null) { cast[i].enabled = false; return; }
            Material m;
            if (!materials.TryGetValue(s.texture, out m) || m == null) { m = new Material(Art.ShadeMat) { mainTexture = s.texture }; materials[s.texture] = m; }
            cast[i].sharedMaterial = m;
            Rect r = s.textureRect;
            float unit = s.pixelsPerUnit, w = s.texture.width, h = s.texture.height, wide = Mathf.Abs(transform.lossyScale.x);
            Vector2 low = (s.textureRectOffset - s.pivot) / unit, high = low + r.size / unit;
            Vector3 foot = transform.position;
            for (int k = 0; k < 4; k++)
            {
                bool right = (k & 1) == 1, top = k > 1;
                float x = (right ? high.x : low.x) * (body.flipX ? -1f : 1f) * wide, y = top ? high.y : low.y;
                v[k] = foot + new Vector3(x + along.x * y, along.y * y, 0f);
                uv[k] = new Vector2((right ? r.xMax : r.xMin) / w, (top ? r.yMax : r.yMin) / h);
                tone[k] = new Color(0f, 0f, 0f, dark * (top ? 0.78f : 1f)); // ayaktan uzaklaştıkça açılır
            }
            mesh[i].vertices = v; mesh[i].uv = uv; mesh[i].colors = tone;
            if (mesh[i].GetIndexCount(0) == 0) mesh[i].triangles = quad;
            mesh[i].RecalculateBounds();
        }

        void OnDestroy() { for (int i = 0; i < Count; i++) { if (cast[i] != null) Destroy(cast[i].gameObject); if (mesh[i] != null) Destroy(mesh[i]); } }
        void OnDisable() { for (int i = 0; i < Count; i++) if (cast[i] != null) cast[i].enabled = false; }
    }
}
