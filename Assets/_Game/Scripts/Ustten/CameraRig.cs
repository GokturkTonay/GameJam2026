using UnityEngine;

namespace Ustten
{
    /// Üstten kamera: oyuncuyu izler, baktığı yöne hafif kayar. Bir düzenek çalışınca kısa süre orayı gösterir.
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        static CameraRig I;
        public float size = 6.2f;
        public float lookAhead = 0.9f;
        public float smooth = 0.18f;
        Camera cam;
        Vector3 vel;
        Vector2 lead, lookAt;
        float lookUntil;

        void Awake() { I = this; cam = GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = size; }
        void Start() { transform.position = Goal(); }

        public static void Look(Vector2 at, float time) { if (I == null) return; I.lookAt = at; I.lookUntil = Time.time + time; }

        void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            lead = Vector2.Lerp(lead, (Vector2)Level.I.hero.Facing * lookAhead, 1f - Mathf.Exp(-3f * Time.deltaTime));
            transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref vel, smooth);
        }

        Vector3 Goal()
        {
            var l = Level.I;
            Vector2 p = Time.time < lookUntil ? lookAt : l.hero.Pos + new Vector2(0f, 0.4f) + lead;
            float h = cam.orthographicSize, w = h * cam.aspect;
            p.x = l.W > 2 * w ? Mathf.Clamp(p.x, w - 0.5f, l.W - 0.5f - w) : (l.W - 1) * 0.5f;
            p.y = l.H > 2 * h ? Mathf.Clamp(p.y, h - 0.5f, l.H - 0.5f - h) : (l.H - 1) * 0.5f;
            return new Vector3(p.x, p.y, -10f);
        }
    }
}
