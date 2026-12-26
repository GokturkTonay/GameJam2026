using UnityEngine;
using UnityEngine.InputSystem;

/// Joscelin: koşma, zıplama, tek atılma, yuvarlanma, eğilme, gölgeye ve eşyaya saklanma, ayak sesi.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Player : MonoBehaviour
{
    [Header("Yürüme")]
    public float runSpeed = 8f;
    public float crouchSpeed = 3.5f;
    public float groundAccel = 90f;
    public float airAccel = 60f;

    [Header("Zıplama")]
    public float jumpVelocity = 16.7f;
    public float riseGravity = 40f;
    public float fallGravity = 50f;
    public float maxFall = 20f;
    public float coyoteTime = 0.10f;
    public float jumpBuffer = 0.12f;

    [Header("Atılma (havada)")]
    public float dashSpeed = 26f;
    public float dashTime = 0.15f;

    [Header("Yuvarlanma (yerde)")]
    public float rollSpeed = 12f;
    public float rollTime = 0.35f;
    public float rollCooldown = 0.35f;

    [Header("Gölge ve ses")]
    [Tooltip("Gölgede bu kadar hareketsiz durunca saklanır")] public float meldTime = 0.5f;
    public float stepInterval = 0.3f;
    [Tooltip("İnme ve yuvarlanma koşmaktan bu kadar uzağa duyulur")] public float loudExtra = 2f;

    [Header("Boyut")]
    public float width = 0.7f;
    public float standHeight = 1.6f;
    public float crouchHeight = 0.9f;
    public LayerMask solidMask = 1;
    public Transform visual;
    public SpriteRenderer visualRenderer;

    // Girdi. externalInput açıkken klavye okunmaz (test ve ara sahneler için).
    [System.NonSerialized] public bool externalInput;
    [System.NonSerialized] public Vector2 move;
    [System.NonSerialized] public bool jumpHeld;
    float jumpPressedAt = -9f, dashPressedAt = -9f, interactPressedAt = -9f;
    public void PressJump() { jumpPressedAt = Time.time; }
    public void PressDash() { dashPressedAt = Time.time; }
    public void PressInteract() { interactPressedAt = Time.time; }

    enum Mode { Normal, Dash, Roll }
    Mode mode;
    Rigidbody2D rb;
    BoxCollider2D box;
    Vector2 velocity, dashDir;
    float modeUntil, lastGrounded = -9f, rollReadyAt;
    bool dashReady = true, jumpCut;
    int facing = 1;

    public bool Grounded { get; private set; }
    public bool Crouching { get; private set; }
    public bool IsDashing { get { return mode == Mode.Dash; } }
    public bool IsRolling { get { return mode == Mode.Roll; } }
    public bool DashReady { get { return dashReady; } }
    public Bounds Bounds { get { return box.bounds; } }
    public Vector2 Center { get { return box.bounds.center; } }
    public Vector2 Head { get { return new Vector2(box.bounds.center.x, box.bounds.max.y - 0.1f); } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        box.sharedMaterial = new PhysicsMaterial2D("Kaygan") { friction = 0f, bounciness = 0f };
        SetHeight(standHeight);
    }

    void Update()
    {
        if (externalInput || Time.timeScale == 0f) return;
        var k = Keyboard.current;
        if (k == null) return;
        move.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
        move.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
        jumpHeld = k.spaceKey.isPressed;
        if (k.spaceKey.wasPressedThisFrame) PressJump();
        if (k.jKey.wasPressedThisFrame || k.xKey.wasPressedThisFrame) PressDash();
        if (k.eKey.wasPressedThisFrame) PressInteract();
    }

    HideObject hiddenIn;
    float stillTime, nextStep, fallSpeed;
    bool wasGrounded = true;
    public bool Melded { get; private set; }
    /// Gölgede ya da bir eşyanın içinde: nöbetçi göremez ve dokunsa da yakalayamaz.
    public bool Hidden { get { return Melded || hiddenIn != null; } }
    public bool InObject { get { return hiddenIn != null; } }
    public Interactable Target { get; private set; }

    public void EnterHide(HideObject h)
    {
        hiddenIn = h;
        velocity = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        rb.position = new Vector2(h.transform.position.x, rb.position.y);
    }

    void UpdateMeld(float dt)
    {
        bool still = Grounded && mode == Mode.Normal && Mathf.Abs(move.x) < 0.1f && Mathf.Abs(velocity.x) < 0.1f;
        stillTime = still ? stillTime + dt : 0f;
        if (!still || Torch.IsLit(Center)) Melded = false;
        else if (!Melded && stillTime >= meldTime && !Guard.AnyoneSees()) Melded = true;
    }

    void MakeNoise(float extra)
    {
        var kind = Surface.At(rb.position);
        float r = Surface.Radius(kind, extra <= 0f && Crouching);
        if (r <= 0f) return; // saman: hiç ses yok
        Noise.Emit(rb.position, r + extra, kind, visualRenderer.sharedMaterial);
    }

    void UpdateNoise()
    {
        if (Grounded && !wasGrounded && fallSpeed > 6f) { MakeNoise(loudExtra); nextStep = Time.time + stepInterval; }
        else if (Grounded && mode == Mode.Normal && Mathf.Abs(velocity.x) > 1f && Time.time >= nextStep)
        {
            MakeNoise(0f);
            nextStep = Time.time + stepInterval;
        }
        wasGrounded = Grounded;
        fallSpeed = Grounded ? 0f : -velocity.y;
    }

    public void Teleport(Vector2 pos)
    {
        mode = Mode.Normal;
        hiddenIn = null;
        Melded = Crouching = false;
        stillTime = 0f;
        velocity = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        rb.position = pos;
        transform.position = pos;
        dashReady = true;
        jumpPressedAt = dashPressedAt = interactPressedAt = -9f;
        SetHeight(standHeight);
        Physics2D.SyncTransforms();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        velocity = rb.linearVelocity; // çarpışmada kaybolan hız buradan geri okunur
        Grounded = velocity.y <= 0.05f && Overlaps(new Vector2(0f, -0.04f), new Vector2(width - 0.06f, 0.08f));
        if (Grounded)
        {
            lastGrounded = Time.time;
            jumpCut = false;
            if (mode != Mode.Dash) dashReady = true;
        }
        bool use = Time.time - interactPressedAt < 0.15f;
        if (use) interactPressedAt = -9f;
        if (hiddenIn != null)
        {
            Target = null;
            rb.linearVelocity = Vector2.zero;
            if (use) hiddenIn = null;
            UpdateVisual();
            return;
        }
        Target = mode == Mode.Normal ? Interactable.Nearest(this) : null;
        if (use && Target != null)
        {
            Target.Use(this);
            if (hiddenIn != null) { UpdateVisual(); return; }
        }

        if (Mathf.Abs(move.x) > 0.1f && mode == Mode.Normal) facing = move.x > 0 ? 1 : -1;

        if (mode != Mode.Normal && Time.time >= modeUntil) EndSpecial();
        if (Time.time - dashPressedAt < 0.10f) TryDashOrRoll();

        if (mode == Mode.Dash) velocity = dashDir * dashSpeed;
        else if (mode == Mode.Roll)
        {
            velocity.x = dashDir.x * rollSpeed;
            velocity.y = Mathf.Max(velocity.y - fallGravity * dt, -maxFall);
        }
        else NormalMove(dt);

        rb.linearVelocity = velocity;
        UpdateMeld(dt);
        UpdateNoise();
        UpdateVisual();
    }

    void NormalMove(float dt)
    {
        bool wantCrouch = Grounded && move.y < -0.1f;
        if (wantCrouch && !Crouching) { Crouching = true; SetHeight(crouchHeight); }
        else if (!wantCrouch && Crouching && CanStand()) { Crouching = false; SetHeight(standHeight); }

        float target = move.x * (Crouching ? crouchSpeed : runSpeed) * (Grounded ? Surface.Speed(Surface.At(rb.position)) : 1f);
        velocity.x = Mathf.MoveTowards(velocity.x, target, (Grounded ? groundAccel : airAccel) * dt);

        if (Time.time - jumpPressedAt < jumpBuffer && Time.time - lastGrounded < coyoteTime && CanStand())
        {
            jumpPressedAt = lastGrounded = -9f;
            Crouching = false;
            SetHeight(standHeight);
            velocity.y = jumpVelocity;
            Grounded = false;
        }
        if (!jumpHeld && velocity.y > 0f && !jumpCut) { velocity.y *= 0.5f; jumpCut = true; }
        velocity.y = Mathf.Max(velocity.y - (velocity.y > 0f ? riseGravity : fallGravity) * dt, -maxFall);
    }

    void TryDashOrRoll()
    {
        if (mode != Mode.Normal) return;
        bool wantsUp = move.y > 0.1f;
        if (Grounded && !wantsUp)
        {
            if (Time.time < rollReadyAt) return;
            mode = Mode.Roll;
            dashDir = new Vector2(facing, 0f);
            modeUntil = Time.time + rollTime;
            Crouching = true;
            SetHeight(crouchHeight);
            MakeNoise(loudExtra);
        }
        else
        {
            if (!dashReady) return;
            Vector2 dir = move.sqrMagnitude > 0.01f ? move.normalized : new Vector2(facing, 0f);
            if (Crouching && !CanStand()) return;
            Crouching = false;
            SetHeight(standHeight);
            mode = Mode.Dash;
            dashReady = false;
            dashDir = dir;
            modeUntil = Time.time + dashTime;
        }
        dashPressedAt = -9f;
    }

    void EndSpecial()
    {
        if (mode == Mode.Dash)
        {
            velocity = new Vector2(dashDir.x * runSpeed, dashDir.y * runSpeed * 0.6f);
            jumpCut = true;
        }
        else rollReadyAt = Time.time + rollCooldown;
        mode = Mode.Normal; // alçak yerdeyse NormalMove ayağa kaldırmaz
    }

    bool CanStand()
    {
        float extra = standHeight - crouchHeight;
        return !Crouching || !Overlaps(new Vector2(0f, crouchHeight + extra * 0.5f + 0.02f), new Vector2(width - 0.06f, extra));
    }

    bool Overlaps(Vector2 offset, Vector2 size)
    {
        var f = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = solidMask };
        return Physics2D.OverlapBox(rb.position + offset, size, 0f, f, hits) > 0;
    }
    readonly Collider2D[] hits = new Collider2D[4];

    // Nesnenin merkezi ayaklarda, boy yukarı doğru uzar.
    void SetHeight(float h)
    {
        box.size = new Vector2(width, h);
        box.offset = new Vector2(0f, h * 0.5f);
        if (visual != null)
        {
            visual.localPosition = new Vector3(0f, h * 0.5f, 0f);
            visual.localScale = new Vector3(width, h, 1f);
        }
    }

    void UpdateVisual()
    {
        if (visualRenderer == null) return;
        visualRenderer.enabled = hiddenIn == null;
        visualRenderer.color = Melded ? new Color(0.25f, 0.30f, 0.50f, 0.45f)
            : mode != Mode.Normal ? Color.white
            : Torch.IsLit(Center) ? new Color(0.95f, 0.80f, 0.45f)
            : new Color(0.45f, 0.55f, 0.80f); // mavi = gölgede, görünmüyorsun
    }
}
