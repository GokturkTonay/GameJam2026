using System.Collections.Generic;
using UnityEngine;

/// Özel zemin parçası. Saman: yavaş, sessiz. Su: yavaş, sesli. Çömlek: basınca çok sesli.
/// Hiçbirinin üzerinde değilse zemin taş sayılır.
public class Surface : MonoBehaviour
{
    public enum Kind { Stone = 0, Straw = 1, Water = 3, Pottery = 4 }
    static readonly List<Surface> all = new List<Surface>();
    public Kind kind;
    public Vector2 size = new Vector2(2f, 0.6f);

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    public static Kind At(Vector2 feet)
    {
        foreach (var s in all)
        {
            Vector2 d = feet - (Vector2)s.transform.position;
            if (Mathf.Abs(d.x) < s.size.x * 0.5f && Mathf.Abs(d.y) < s.size.y * 0.5f) return s.kind;
        }
        return Kind.Stone;
    }

    /// Sesin kaç kare uzağa duyulduğu.
    public static float Radius(Kind k, bool crouched)
    {
        switch (k)
        {
            case Kind.Straw: return 0f;
            case Kind.Water: return crouched ? 3f : 8f;
            case Kind.Pottery: return crouched ? 8f : 10f;
            default: return crouched ? 1f : 4f;
        }
    }

    /// Yürüme hızının kaçta kaça düştüğü.
    public static float Speed(Kind k)
    {
        return k == Kind.Straw ? 0.55f : k == Kind.Water ? 0.65f : 1f;
    }

    void OnDrawGizmos() { Gizmos.color = Color.magenta; Gizmos.DrawWireCube(transform.position, size); }
}
