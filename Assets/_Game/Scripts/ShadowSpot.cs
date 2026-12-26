using System.Collections.Generic;
using UnityEngine;

/// Meşale yansa da karanlık kalan köşe (sütun arkası, niş).
public class ShadowSpot : MonoBehaviour
{
    static readonly List<ShadowSpot> all = new List<ShadowSpot>();
    public Vector2 size = new Vector2(1.4f, 2.4f);

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public static bool Contains(Vector2 p)
    {
        foreach (var s in all)
        {
            Vector2 d = p - (Vector2)s.transform.position;
            if (Mathf.Abs(d.x) < s.size.x * 0.5f && Mathf.Abs(d.y) < s.size.y * 0.5f) return true;
        }
        return false;
    }

    void OnDrawGizmos() { Gizmos.color = Color.blue; Gizmos.DrawWireCube(transform.position, size); }
}
