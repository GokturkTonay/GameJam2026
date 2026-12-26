using UnityEngine;

/// Duvara kazınmış ipucu. onlyInDark açıksa sütlü harçla yazılmıştır: ışıkta silik, karanlıkta parlak.
public class WallClue : MonoBehaviour
{
    public bool onlyInDark;
    public Color color = new Color(0.9f, 0.9f, 0.85f, 0.9f);
    public Color glowColor = new Color(0.75f, 0.95f, 1f, 1f);
    SpriteRenderer[] parts;
    float shown;

    void Start() { parts = GetComponentsInChildren<SpriteRenderer>(); }

    void Update()
    {
        bool dark = !Torch.IsLit(transform.position);
        shown = Mathf.MoveTowards(shown, !onlyInDark || dark ? 1f : 0f, Time.deltaTime * 3f);
        Color c = onlyInDark ? glowColor : color;
        c.a *= Mathf.Lerp(0.05f, 1f, shown);
        foreach (var p in parts) p.color = c;
    }
}
