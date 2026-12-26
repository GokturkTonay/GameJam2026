using UnityEngine;

namespace Ustten
{
    /// Üstten kamera: oyuncuyu izler, baktığı yöne hafif kayar. Bir düzenek çalışınca kısa süre orayı gösterir.
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        static CameraRig I;
        public float size = 6.2f;
        [Range(0.6f, 1f), Tooltip("Zeminin basıklığı: küçüldükçe bakış yere yaklaşır, 1 tam tepeden")] public float tilt = Level.Tilt;
        public float lookAhead = 0.9f;
        public float smooth = 0.18f;
        Camera cam;
        Vector3 vel;
        Vector2 lead, lookAt;
        float lookUntil, shake;
        Vector3 steady;

        void Awake() { I = this; cam = GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = size; }
        void Start() { transform.position = steady = Goal(); }

        public static void Shake(float power) { if (I != null) I.shake = Mathf.Max(I.shake, power); }

        public static void Look(Vector2 at, float time) { if (I == null) return; I.lookAt = at; I.lookUntil = Time.time + time; }

        /// Oyuncunun yeni yerine kaymadan geçer.
        public static void Atla()
        {
            if (I == null) return;
            I.lookUntil = I.shake = 0f;
            I.lead = Vector2.zero;
            I.vel = Vector3.zero;
            I.transform.position = I.steady = I.Goal();
        }

        /// Zemin dikeyde basılır; duvar ve karakterler Level.Stand ile aynı oranda uzatıldığı için dik durur.
        void ApplyTilt()
        {
            float h = cam.orthographicSize;
            cam.projectionMatrix = Matrix4x4.Ortho(-h * cam.aspect, h * cam.aspect, -h / tilt, h / tilt, cam.nearClipPlane, cam.farClipPlane);
        }

        void LateUpdate()
        {
            ApplyTilt();
            if (Time.deltaTime <= 0f) return;
            lead = Vector2.Lerp(lead, (Vector2)Level.I.hero.Facing * lookAhead, 1f - Mathf.Exp(-3f * Time.deltaTime));
            steady = Vector3.SmoothDamp(steady, Goal(), ref vel, smooth);
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 1.4f);
            transform.position = steady + (Vector3)(Random.insideUnitCircle * shake * 0.6f);
            // Gölgenin içinde görüş hafif daralır
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, Level.I.hero.Diving ? size * 0.94f : size, 1f - Mathf.Exp(-7f * Time.deltaTime));
        }

        Vector3 Goal()
        {
            var l = Level.I;
            Vector2 p = Time.time < lookUntil ? lookAt : l.hero.Pos + new Vector2(0f, 0.4f) + lead;
            float w = cam.orthographicSize * cam.aspect, h = cam.orthographicSize / tilt;
            p.x = l.W > 2 * w ? Mathf.Clamp(p.x, w - 0.5f, l.W - 0.5f - w) : (l.W - 1) * 0.5f;
            p.y = l.H > 2 * h ? Mathf.Clamp(p.y, h - 0.5f, l.H + 0.5f - h) : (l.H - 1) * 0.5f;
            return new Vector3(p.x, p.y, -10f);
        }
    }
}
