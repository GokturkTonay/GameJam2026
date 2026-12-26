using UnityEngine;

/// Üç anahtardan biri. Dokununca alınır.
public class KeyPickup : MonoBehaviour
{
    [Range(0, 2)] public int keyIndex;
    public Vector2 size = new Vector2(1f, 1f);
    Player player;
    Vector3 start;

    void Start() { player = FindFirstObjectByType<Player>(); start = transform.position; }

    void FixedUpdate()
    {
        transform.position = start + new Vector3(0f, 0.12f * Mathf.Sin(Time.time * 3f), 0f);
        if (player == null || !new Bounds(start, new Vector3(size.x, size.y, 10f)).Intersects(player.Bounds)) return;
        GameManager.Instance.CollectKey(keyIndex);
        gameObject.SetActive(false);
    }
}
