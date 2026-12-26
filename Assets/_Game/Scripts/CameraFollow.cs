using UnityEngine;

/// Oyuncuyu yumuşakça izler, bölüm sınırlarının dışına çıkmaz, CameraZone içinde uzaklaşır.
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Rect bounds = new Rect(-1f, -1f, 62f, 20f);
    public float normalSize = 7f;
    public float smooth = 0.15f;
    public float zoomSmooth = 0.5f;
    Camera cam;
    Vector3 vel;
    float zoomVel;

    void Start() { cam = GetComponent<Camera>(); cam.orthographicSize = normalSize; transform.position = Goal(); }

    void LateUpdate()
    {
        var zone = CameraZone.At(target.position);
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, zone != null ? zone.cameraSize : normalSize, ref zoomVel, zoomSmooth);
        transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref vel, smooth);
    }

    Vector3 Goal()
    {
        float h = cam.orthographicSize, w = h * cam.aspect;
        float x = bounds.width > 2 * w ? Mathf.Clamp(target.position.x, bounds.xMin + w, bounds.xMax - w) : bounds.center.x;
        float y = bounds.height > 2 * h ? Mathf.Clamp(target.position.y + 2f, bounds.yMin + h, bounds.yMax - h) : bounds.center.y;
        return new Vector3(x, y, -10f);
    }
}
