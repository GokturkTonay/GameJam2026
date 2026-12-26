using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// Oyun durumu, süre (yaklaşan atlılar), anahtarlar ve geçici arayüz.
public class GameManager : MonoBehaviour
{
    public enum State { Title, Playing, Paused, Won, Lost }
    public static GameManager Instance { get; private set; }

    [Tooltip("Atlıların kaleye varma süresi (saniye)")] public float timeLimit = 180f;
    public Player player;
    [Tooltip("Karanlıkta görülen mesafe (kare)")] public float darkViewRadius = 6f;
    [Range(0f, 1f), Tooltip("Uzağın ne kadar koyu olduğu")] public float darkAlpha = 0.8f;

    public State Current { get; private set; }
    public float Elapsed { get; private set; }
    public int CaughtCount { get; private set; }

    readonly bool[] keys = new bool[3];
    Vector2 checkpoint;
    string hint = "";
    float hintUntil, flashUntil;
    static bool skipTitle;

    void Awake()
    {
        Instance = this;
        checkpoint = player.transform.position;
        SetState(skipTitle ? State.Playing : State.Title);
        skipTitle = false;
    }

    void OnDestroy() { Time.timeScale = 1f; }

    void SetState(State s) { Current = s; Time.timeScale = s == State.Playing ? 1f : 0f; }
    public void StartGame() { if (Current == State.Title) SetState(State.Playing); }

    void Update()
    {
        var k = Keyboard.current;
        if (k != null)
        {
            bool enter = k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
            if (Current == State.Title && enter) StartGame();
            else if (Current == State.Playing && k.escapeKey.wasPressedThisFrame) SetState(State.Paused);
            else if (Current == State.Paused && k.escapeKey.wasPressedThisFrame) SetState(State.Playing);
            else if (Current != State.Playing && Current != State.Title && k.rKey.wasPressedThisFrame)
            {
                skipTitle = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        if (Current != State.Playing) return;
        Elapsed += Time.deltaTime;
        if (Elapsed >= timeLimit) SetState(State.Lost);
    }

    public bool HasKey(int i) { return keys[i]; }
    public void CollectKey(int i) { keys[i] = true; ShowHint("Anahtarı aldın! Kilitli kapıyı bul."); }
    public void SetCheckpoint(Vector2 p) { checkpoint = p; }
    public void ShowHint(string text) { hint = text; hintUntil = Time.time + 4f; }
    public void Win() { if (Current == State.Playing) SetState(State.Won); }

    public void PlayerCaught()
    {
        if (Current != State.Playing) return;
        CaughtCount++;
        flashUntil = Time.time + 0.3f;
        player.Teleport(checkpoint);
        foreach (var g in FindObjectsByType<Guard>(FindObjectsSortMode.None)) g.ResetGuard();
        foreach (var t in FindObjectsByType<Torch>(FindObjectsSortMode.None)) t.ResetTorch();
        ShowHint("Yakalandın! Atlılar yaklaşmaya devam ediyor.");
    }

    float darkness;
    Texture2D fog;

    // Karanlıkta görüş mesafesini kısar: karakterin çevresi açık, uzağı koyu.
    void DrawDarkness()
    {
        if (Current != State.Playing || Camera.main == null) return;
        if (Event.current.type == EventType.Repaint)
            darkness = Mathf.MoveTowards(darkness, Torch.IsLit(player.Center) ? 0f : 1f, Time.unscaledDeltaTime * 3f);
        if (darkness <= 0.01f) return;
        if (fog == null)
        {
            const int n = 128;
            fog = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    fog.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f - 0.55f) / 0.42f)));
            fog.Apply();
        }
        var cam = Camera.main;
        Vector3 c = cam.WorldToScreenPoint(player.Center);
        float r = darkViewRadius * Screen.height / (2f * cam.orthographicSize), cy = Screen.height - c.y;
        var col = new Color(0.01f, 0.01f, 0.04f, darkAlpha * darkness);
        float l = Mathf.Round(c.x - r), t = Mathf.Round(cy - r), rr = Mathf.Round(c.x + r), b = Mathf.Round(cy + r);
        Box(new Rect(0, 0, Screen.width, t), col);
        Box(new Rect(0, b, Screen.width, Screen.height - b), col);
        Box(new Rect(0, t, l, b - t), col);
        Box(new Rect(rr, t, Screen.width - rr, b - t), col);
        var old = GUI.color;
        GUI.color = col;
        GUI.DrawTexture(new Rect(l, t, rr - l, b - t), fog);
        GUI.color = old;
    }

    // --- Geçici arayüz. Gerçek ekranlar yapılınca kaldırılacak. ---
    void Box(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    void OnGUI()
    {
        DrawDarkness();
        float u = Screen.height / 100f, w = Screen.width;
        var small = new GUIStyle(GUI.skin.label) { fontSize = (int)(3f * u), alignment = TextAnchor.MiddleCenter, wordWrap = true };
        var big = new GUIStyle(small) { fontSize = (int)(6.5f * u), fontStyle = FontStyle.Bold };
        small.normal.textColor = big.normal.textColor = Color.white;

        if (Time.time < flashUntil) Box(new Rect(0, 0, w, Screen.height), new Color(1f, 0f, 0f, 0.35f));

        // Yol çizgisi: atlılar soldan sağdaki kaleye ilerler
        float left = w * 0.2f, len = w * 0.6f, y = 5f * u, p = Mathf.Clamp01(Elapsed / timeLimit);
        bool late = timeLimit - Elapsed < 60f;
        Box(new Rect(left, y, len, 0.5f * u), new Color(1f, 1f, 1f, 0.4f));
        Box(new Rect(left, y, len * p, 0.5f * u), late ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.7f, 0.2f));
        for (int i = 0; i < 3; i++)
            Box(new Rect(left + len * p - (1f + i * 2f) * u, y - (1.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 8f + i))) * u, 1.4f * u, 1.8f * u), new Color(0.75f, 0.35f, 0.2f));
        Box(new Rect(left + len, y - 3f * u, 4f * u, 3.5f * u), new Color(0.6f, 0.6f, 0.7f));
        for (int i = 0; i < 3; i++) Box(new Rect(left + len + i * 1.5f * u, y - 4f * u, 1f * u, 1f * u), new Color(0.6f, 0.6f, 0.7f));

        int n = 0;
        foreach (bool key in keys) if (key) n++;
        GUI.Label(new Rect(1f * u, 2f * u, w * 0.17f, 5f * u), "Anahtar " + n + "/3", small);

        if (Current == State.Playing)
        {
            string prompt = player.InObject ? "E: Çık" : player.Target != null ? "E: " + player.Target.Prompt : player.Melded ? "Gölgedesin" : "";
            if (prompt != "") GUI.Label(new Rect(w * 0.2f, 80f * u, w * 0.6f, 6f * u), prompt, small);
            if (Time.time < hintUntil)
            {
                Box(new Rect(w * 0.2f, 87f * u, w * 0.6f, 7f * u), new Color(0f, 0f, 0f, 0.65f));
                GUI.Label(new Rect(w * 0.2f, 87f * u, w * 0.6f, 7f * u), hint, small);
            }
            return;
        }
        Box(new Rect(0, 0, w, Screen.height), new Color(0.03f, 0.04f, 0.1f, 0.85f));
        string title = Current == State.Title ? "Harput Kalesi'nden Kaçış" : Current == State.Paused ? "Durakladı"
            : Current == State.Won ? "Zindandan çıktın!" : "Belek Gazi kaleye döndü";
        string body = Current == State.Title
                ? "Yıl 1122. Joscelin zindanda, Belek Gazi'nin atlıları dönüş yolunda.\nOnlar varmadan kaç.\n\nYürü: A/D veya oklar     Zıpla: Space     Eğil: S\nJ veya X: yerde yuvarlan, havada atıl\nE: meşale söndür/yak, saklan, kol çek\n\nGölgede hareketsiz dur: görünmez olursun. Koşarsan sesin duyulur, eğil.\n\nBaşla: Space veya Enter"
            : Current == State.Paused ? "Devam: Esc     Baştan başla: R"
            : Current == State.Won ? "Süre: " + Mathf.FloorToInt(Elapsed) + " sn     Yakalanma: " + CaughtCount + "\n\nSıradaki bölüm: Kale içi\n\nTekrar oyna: R"
            : "Kaçış yolu kapandı.\n\nTekrar dene: R";
        GUI.Label(new Rect(0, 18f * u, w, 12f * u), title, big);
        GUI.Label(new Rect(w * 0.08f, 32f * u, w * 0.84f, 52f * u), body, small);
    }
}
