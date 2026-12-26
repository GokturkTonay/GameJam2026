using System.Collections.Generic;
using UnityEngine;

/// E ile kullanılan her şeyin temeli: meşale, kol, saklanılan eşya.
public abstract class Interactable : MonoBehaviour
{
    static readonly List<Interactable> all = new List<Interactable>();
    public float reach = 1.5f;

    public abstract string Prompt { get; }
    public virtual bool CanUse(Player p) { return true; }
    public abstract void Use(Player p);

    protected virtual void OnEnable() { all.Add(this); }
    protected virtual void OnDisable() { all.Remove(this); }

    public static Interactable Nearest(Player p)
    {
        Interactable best = null;
        float bestDist = float.MaxValue;
        foreach (var i in all)
        {
            float d = Vector2.Distance(p.Center, i.transform.position);
            if (d <= i.reach && d < bestDist && i.CanUse(p)) { best = i; bestDist = d; }
        }
        return best;
    }
}
