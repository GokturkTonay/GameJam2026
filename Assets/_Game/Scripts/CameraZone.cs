using System.Collections.Generic;
using UnityEngine;

/// Oyuncu içindeyken kamera uzaklaşır veya yaklaşır: büyük odalarda yol önceden görülsün.
public class CameraZone : MonoBehaviour
{
    static readonly List<CameraZone> all = new List<CameraZone>();
    public Rect area = new Rect(0f, 0f, 30f, 20f);
    public float cameraSize = 10f;

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public static CameraZone At(Vector2 p)
    {
        foreach (var z in all) if (z.area.Contains(p)) return z;
        return null;
    }

    void OnDrawGizmos() { Gizmos.color = Color.white; Gizmos.DrawWireCube(area.center, area.size); }
}
