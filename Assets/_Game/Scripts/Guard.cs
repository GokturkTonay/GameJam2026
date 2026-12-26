using System.Collections.Generic;
using UnityEngine;

/// Yerinde bekler. Işıkta görürse kovalar, sese bakmaya gider, sönen meşaleyi yakar, sonra yerine döner.
public class Guard : MonoBehaviour
{
    public enum State { Waiting, Noticed, Chasing, Searching, Returning, Investigating, Relighting }
    static readonly List<Guard> all = new List<Guard>();

    public int startFacing = -1;
    public float viewDistance = 7f;
    public float chaseViewDistance = 9f;
    [Tooltip("Karanlıkta ancak bu kadar yakını görür")] public float darkViewDistance = 2f;
    public float noticeTime = 0.5f;
    public float loseTime = 0.4f;
    public float searchTime = 2f;
    public float chaseSpeed = 6f;
    public float returnSpeed = 3f;
    public float minX = -100f, maxX = 100f;
    [Tooltip("Sönerse gidip yaktığı meşaleler")] public Torch[] watchedTorches = new Torch[0];
    public float relightDelay = 1.5f;
    [Tooltip("Meşaleyi yakmak için oyalandığı süre")] public float relightTime = 1.5f;
    public LayerMask solidMask = 1;
    public Vector2 size = new Vector2(0.8f, 1.8f);
    public SpriteRenderer view;
    public TextMesh sign;

    public State Current { get; private set; }
    Player player;
    Torch torchToLight;
    Vector3 home;
    int facing;
    float stateTime, unseen, targetX, workTime;

    void OnEnable() { all.Add(this); Noise.Heard += OnNoise; }
    void OnDisable() { all.Remove(this); Noise.Heard -= OnNoise; }

    void Start()
    {
        player = FindFirstObjectByType<Player>();
        home = transform.position;
        ResetGuard();
    }

    public void ResetGuard()
    {
        transform.position = home;
        facing = startFacing;
        unseen = 0f;
        Set(State.Waiting);
    }

    /// Şu an oyuncuyu gören bir nöbetçi var mı? Varken saklanılamaz.
    public static bool AnyoneSees()
    {
        foreach (var g in all)
            if (g.player != null && g.CanSee(g.Current == State.Chasing)) return true;
        return false;
    }

    void Set(State s) { Current = s; stateTime = 0f; UpdateVisual(); }

    void OnNoise(Vector2 pos, float radius)
    {
        if (Current == State.Chasing || Current == State.Noticed) return;
        if (Vector2.Distance((Vector2)transform.position + Vector2.up, pos) > radius) return;
        targetX = pos.x;
        if (Current == State.Investigating) stateTime = 0f; else Set(State.Investigating);
    }

    bool CanSee(bool chasing)
    {
        if (player.Hidden) return false;
        Vector2 eye = (Vector2)transform.position + new Vector2(0f, 1.4f);
        Vector2 to = player.Head - eye;
        float distance = !Torch.IsLit(player.Center) ? darkViewDistance : chasing ? chaseViewDistance : viewDistance;
        if (Mathf.Abs(to.x) > distance || Mathf.Abs(to.y) > 2.6f) return false;
        if (!chasing && to.x * facing < 0f) return false;
        var f = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = solidMask };
        return Physics2D.Linecast(eye, player.Head, f, hits) == 0;
    }
    readonly RaycastHit2D[] hits = new RaycastHit2D[2];

    void FixedUpdate()
    {
        if (player == null) return;
        float dt = Time.fixedDeltaTime;
        stateTime += dt;

        switch (Current)
        {
            case State.Waiting:
                if (CanSee(false)) { Set(State.Noticed); break; }
                foreach (var t in watchedTorches)
                    if (t != null && t.OffTime > relightDelay) { torchToLight = t; workTime = 0f; Set(State.Relighting); break; }
                break;
            case State.Noticed:
                if (!CanSee(false)) Set(State.Returning);
                else if (stateTime >= noticeTime) { unseen = 0f; targetX = player.Center.x; Set(State.Chasing); }
                break;
            case State.Chasing:
                if (CanSee(true)) { unseen = 0f; targetX = player.Center.x; }
                else unseen += dt;
                MoveTo(targetX, chaseSpeed * dt);
                if (unseen >= loseTime) Set(State.Searching);
                break;
            case State.Investigating:
                if (CanSee(false)) Set(State.Noticed);
                else if (MoveTo(targetX, returnSpeed * dt)) Set(State.Searching);
                break;
            case State.Relighting:
                if (CanSee(false)) Set(State.Noticed);
                else if (torchToLight.On) Set(State.Returning);
                else if (MoveTo(torchToLight.transform.position.x, returnSpeed * dt) && (workTime += dt) >= relightTime) { torchToLight.Set(true); Set(State.Returning); }
                break;
            case State.Searching:
                if (MoveTo(targetX, returnSpeed * dt)) facing = (int)(stateTime / 0.6f) % 2 == 0 ? 1 : -1;
                UpdateVisual();
                if (CanSee(false)) Set(State.Noticed);
                else if (stateTime >= searchTime) Set(State.Returning);
                break;
            case State.Returning:
                if (CanSee(false)) Set(State.Noticed);
                else if (MoveTo(home.x, returnSpeed * dt)) { facing = startFacing; Set(State.Waiting); }
                break;
        }

        if (player.Hidden || player.IsRolling || player.IsDashing || GameManager.Instance == null) return;
        var body = new Bounds(transform.position + new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x, size.y, 10f));
        if (body.Intersects(player.Bounds)) GameManager.Instance.PlayerCaught();
    }

    bool MoveTo(float x, float step)
    {
        x = Mathf.Clamp(x, minX, maxX);
        var p = transform.position;
        if (Mathf.Abs(x - p.x) > 0.05f) facing = x > p.x ? 1 : -1;
        p.x = Mathf.MoveTowards(p.x, x, step);
        transform.position = p;
        UpdateVisual();
        return Mathf.Abs(p.x - x) < 0.01f;
    }

    void UpdateVisual()
    {
        bool alert = Current == State.Noticed || Current == State.Searching || Current == State.Investigating;
        if (view != null)
        {
            float d = Current == State.Chasing ? chaseViewDistance : viewDistance;
            view.transform.localPosition = new Vector3(facing * d * 0.5f, 1f, 0f);
            view.transform.localScale = new Vector3(d, 2f, 1f);
            view.color = Current == State.Chasing ? new Color(1f, 0.15f, 0.1f, 0.30f)
                : alert ? new Color(1f, 0.8f, 0.1f, 0.25f) : new Color(1f, 1f, 1f, 0.12f);
        }
        if (sign != null) sign.text = Current == State.Chasing ? "!" : alert ? "?" : Current == State.Relighting ? "..." : "";
    }
}
