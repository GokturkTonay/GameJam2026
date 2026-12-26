using System.Collections;
using UnityEngine;

/// Sembollü plakalara doğru sırayla basılır. Sıra gösterilmez, duvarlardaki WallClue'lardan bulunur.
public class PlatePuzzle : MonoBehaviour
{
    public enum State { Waiting, Wrong, Solved }

    public SpriteRenderer[] plates;
    [Tooltip("Basılacak plakalar, 0 = en soldaki")] public int[] sequence = { 2, 0, 3, 1 };
    [Tooltip("Bu kadar yanlıştan sonra yardım yazısı çıkar")] public int failsForHelp = 2;

    static readonly Color idle = new Color(0.55f, 0.55f, 0.6f), ok = new Color(0.3f, 0.9f, 0.4f), bad = new Color(0.95f, 0.2f, 0.2f);

    public State Current { get; private set; }
    public int Progress { get; private set; }
    Player player;
    int standingOn = -1, fails;

    void Start() { player = FindFirstObjectByType<Player>(); Paint(idle); }

    void Paint(Color c) { foreach (var p in plates) p.color = c; }

    int PlateUnderPlayer()
    {
        if (!player.Grounded) return -1;
        var pb = player.Bounds;
        for (int i = 0; i < plates.Length; i++)
        {
            var b = plates[i].bounds;
            if (pb.max.x > b.min.x && pb.min.x < b.max.x && Mathf.Abs(pb.min.y - b.min.y) < 0.2f) return i;
        }
        return -1;
    }

    void FixedUpdate()
    {
        if (player == null || Current == State.Solved) return;
        int now = PlateUnderPlayer();
        bool pressed = now >= 0 && now != standingOn;
        standingOn = now;
        if (!pressed || Current != State.Waiting) return;
        for (int i = 0; i < Progress; i++) if (sequence[i] == now) return; // zaten yeşil olana basmak bozmaz

        if (now != sequence[Progress]) { StartCoroutine(Fail()); return; }
        plates[now].color = ok;
        Progress++;
        if (Progress < sequence.Length) return;
        Current = State.Solved;
        GameManager.Instance.ShowHint("Bir şey yerine oturdu. Kol artık çekilebilir.");
    }

    IEnumerator Fail()
    {
        Current = State.Wrong;
        Progress = 0;
        fails++;
        Paint(bad);
        GameManager.Instance.ShowHint(fails >= failsForHelp
            ? "Mahkûmlar sırayı duvarlara kazımış. Bazı yazılar yalnız karanlıkta parlar."
            : "Yanlış sıra. Plakalar sıfırlandı.");
        yield return new WaitForSeconds(0.8f);
        Paint(idle);
        Current = State.Waiting;
    }
}
