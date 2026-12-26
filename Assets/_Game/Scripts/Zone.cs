using UnityEngine;

/// Oyuncu girince bir kez çalışan alan: kayıt noktası veya bölüm çıkışı.
public class Zone : MonoBehaviour
{
    public enum Kind { Checkpoint, Exit }
    public Kind kind;
    public Vector2 size = new Vector2(1f, 3f);
    Player player;

    void Start() { player = FindFirstObjectByType<Player>(); }

    void FixedUpdate()
    {
        if (player == null || !new Bounds(transform.position, new Vector3(size.x, size.y, 10f)).Intersects(player.Bounds)) return;
        enabled = false;
        if (kind == Kind.Exit) GameManager.Instance.Win();
        else GameManager.Instance.SetCheckpoint(new Vector2(transform.position.x, transform.position.y - size.y * 0.5f + 0.05f));
    }

    void OnDrawGizmos()
    {
        Gizmos.color = kind == Kind.Exit ? Color.green : Color.cyan;
        Gizmos.DrawWireCube(transform.position, size);
    }
}
