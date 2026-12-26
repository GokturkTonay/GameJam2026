using UnityEngine;

namespace Ustten
{
    /// Eşyanın çıkardığı ses (çan, çark, kapı, kutu): nöbetçilere haber verir ve ne kadar uzağa duyulduğunu gösterir. Adımlar ses çıkarmaz.
    public class Noise : MonoBehaviour
    {
        LineRenderer line;
        float radius, age;
        const float Life = 0.4f;

        public static void Emit(Vector2 pos, float radius, char ground)
        {
            if (radius <= 0f || (Hikaye.I != null && Hikaye.I.Sessiz(pos))) return; // hikâyede orta salon sessizdir
            var g = new GameObject("Ses");
            g.transform.position = pos;
            var n = g.AddComponent<Noise>();
            n.radius = radius;
            n.line = g.AddComponent<LineRenderer>();
            n.line.sharedMaterial = Art.Plain;
            n.line.useWorldSpace = false;
            n.line.loop = true;
            n.line.positionCount = 40;
            n.line.sortingOrder = 5001;
            n.Draw();
            var kind = ground == '~' ? Surface.Kind.Water : ground == ';' ? Surface.Kind.Pottery : Surface.Kind.Stone;
            if (ground != ';' || !Ses.Cal("comlek_kirik", Mathf.Clamp01(radius / 8f))) global::Noise.Play(kind, pos, Mathf.Clamp01(radius / 12f));
            foreach (var guard in Level.I.guards) guard.Hear(pos, radius);
        }

        void Update() { age += Time.deltaTime; if (age >= Life) Destroy(gameObject); else Draw(); }

        void Draw()
        {
            float t = Mathf.Clamp01(age / Life), r = radius * Mathf.Lerp(0.15f, 1f, t);
            for (int i = 0; i < line.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            line.startWidth = line.endWidth = 0.05f;
            line.startColor = line.endColor = new Color(1f, 1f, 1f, Mathf.Lerp(0.15f, 0.45f, radius / 10f) * (1f - t));
        }
    }
}
