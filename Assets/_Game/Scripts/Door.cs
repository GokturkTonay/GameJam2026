using UnityEngine;

/// Yukarı açılan kapı. Anahtarla (keyIndex >= 0) ya da Open() çağrılınca açılır.
[RequireComponent(typeof(BoxCollider2D))]
public class Door : MonoBehaviour
{
    [Tooltip("-1: anahtarla açılmaz, kol açar")] public int keyIndex = -1;
    public float openDistance = 1.5f;
    public float openHeight = 3f;
    public float openSpeed = 5f;
    Player player;
    BoxCollider2D box;
    Vector3 closed;
    public bool IsOpen { get; private set; }

    void Start() { player = FindFirstObjectByType<Player>(); box = GetComponent<BoxCollider2D>(); closed = transform.position; }

    void FixedUpdate()
    {
        if (IsOpen)
        {
            transform.position = Vector3.MoveTowards(transform.position, closed + Vector3.up * openHeight, openSpeed * Time.fixedDeltaTime);
            return;
        }
        if (keyIndex < 0 || player == null || box.bounds.SqrDistance(player.Center) > openDistance * openDistance) return;
        if (GameManager.Instance.HasKey(keyIndex)) Open();
        else GameManager.Instance.ShowHint("Kapı kilitli. Bir anahtar gerek.");
    }

    public void Open() { IsOpen = true; box.enabled = false; }
}
