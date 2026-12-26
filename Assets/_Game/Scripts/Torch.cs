using System.Collections.Generic;
using UnityEngine;

/// E ile söndürülüp yakılan meşale. Yanarken litArea içindekiler görünür olur.
public class Torch : Interactable
{
    static readonly List<Torch> torches = new List<Torch>();

    [Tooltip("Aydınlatılan alan, meşaleye göre")] public Rect litArea = new Rect(-4f, -2f, 8f, 5f);
    public bool startOn = true;
    public SpriteRenderer flame;
    public SpriteRenderer glow;

    public bool On { get; private set; } = true;
    /// Söndüğünden beri geçen süre.
    public float OffTime { get { return On ? 0f : Time.time - offAt; } }
    float offAt;

    public override string Prompt { get { return On ? "Söndür" : "Yak"; } }
    public override void Use(Player p) { Set(!On); }

    protected override void OnEnable() { base.OnEnable(); torches.Add(this); }
    protected override void OnDisable() { base.OnDisable(); torches.Remove(this); }
    void Start() { Set(startOn); }

    /// Bölüm başındaki haline döner.
    public void ResetTorch() { Set(startOn); }

    public void Set(bool on)
    {
        if (On && !on) offAt = Time.time;
        On = on;
        if (flame != null) flame.color = on ? new Color(1f, 0.6f, 0.15f) : new Color(0.25f, 0.2f, 0.2f);
        if (glow != null) glow.color = on ? new Color(1f, 0.75f, 0.3f, 0.16f) : new Color(0f, 0f, 0.05f, 0.3f);
    }

    /// Yanan bir meşalenin alanında ve bir gölge köşesinde değilse aydınlıktadır.
    public static bool IsLit(Vector2 p)
    {
        if (ShadowSpot.Contains(p)) return false;
        foreach (var t in torches)
            if (t.On && t.litArea.Contains(p - (Vector2)t.transform.position)) return true;
        return false;
    }

    void Update()
    {
        if (On && flame != null) flame.transform.localScale = new Vector3(0.45f, 0.7f + 0.1f * Mathf.Sin(Time.time * 14f), 1f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position + (Vector3)litArea.center, litArea.size);
    }
}
