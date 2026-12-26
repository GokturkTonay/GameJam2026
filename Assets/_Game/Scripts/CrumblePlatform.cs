using UnityEngine;

/// Çürük platform: basınca titrer, kısa süre sonra düşer, bir süre sonra geri gelir.
[RequireComponent(typeof(BoxCollider2D))]
public class CrumblePlatform : MonoBehaviour
{
    public float holdTime = 0.7f;
    public float returnTime = 3f;
    public SpriteRenderer visual;
    Player player;
    BoxCollider2D box;
    float touchedAt = -1f, fellAt = -1f;
    Color color;
    Vector3 home;

    void Start()
    {
        player = FindFirstObjectByType<Player>();
        box = GetComponent<BoxCollider2D>();
        color = visual.color;
        home = visual.transform.position;
    }

    void FixedUpdate()
    {
        if (fellAt >= 0f)
        {
            if (Time.time - fellAt < returnTime || box.bounds.Intersects(player.Bounds)) return;
            fellAt = touchedAt = -1f;
            box.enabled = true;
            visual.color = color;
            visual.transform.position = home;
            return;
        }
        if (touchedAt < 0f)
        {
            var b = box.bounds;
            var p = player.Bounds;
            if (player.Grounded && p.max.x > b.min.x && p.min.x < b.max.x && Mathf.Abs(p.min.y - b.max.y) < 0.1f) touchedAt = Time.time;
            return;
        }
        visual.transform.position = home + new Vector3(0.05f * Mathf.Sin(Time.time * 60f), 0f, 0f);
        if (Time.time - touchedAt < holdTime) return;
        fellAt = Time.time;
        home = transform.position;
        box.enabled = false;
        visual.color = new Color(color.r, color.g, color.b, 0.12f);
    }
}
