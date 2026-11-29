using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(GravityPlayer), typeof(InertiaCalculator), typeof(PlayerAnimator))]
public class GravityCrush : MonoBehaviour
{
    [Header("Sprites (32 px por unidad)")]
    [SerializeField] Sprite[] crushFrames;
    [SerializeField] Sprite[] blackHoleFrames;
    [SerializeField] Sprite[] whiteHoleFrames;
    [SerializeField] Sprite radiusRing;
    [Tooltip("Hijo que se encoge y gira al caer en el agujero.")]
    [SerializeField] Transform visual;

    [Header("Aplastamiento")]
    [Tooltip("Segundos manteniendo la tecla hasta que aparece el agujero negro. Todo (estirón + aplastarse) dura exactamente esto.")]
    [SerializeField] float holdTime = 3f;
    [Tooltip("Sprite del cuerpo (pivote en los pies) que se estira y encoge en el stretch & pull.")]
    [SerializeField] Transform spriteBody;

    [Header("Stretch & pull (antes de aplastarse)")]
    [Tooltip("Segundos estirándose hacia arriba.")]
    [SerializeField] float stretchTime = 0.4f;
    [Tooltip("Segundos tirando hacia abajo (squash).")]
    [SerializeField] float pullTime = 0.2f;
    [Tooltip("Segundos volviendo a escala normal mientras empieza a aplastarse.")]
    [SerializeField] float settleTime = 0.15f;
    [SerializeField] Vector2 stretchScale = new Vector2(0.85f, 1.25f);
    [SerializeField] Vector2 pullScale = new Vector2(1.15f, 0.85f);

    [Header("Agujeros")]
    [SerializeField] float holeFps = 12f;
    [Tooltip("Altura del centro del agujero negro sobre el centro del jugador (para que asome del suelo).")]
    [SerializeField] float blackHoleLift = 0.55f;
    [SerializeField] float swallowTime = 0.6f;
    [Tooltip("Distancia máxima del agujero blanco al negro.")]
    [SerializeField] float clickRadius = 6f;
    [Tooltip("Radio del jugador para no abrir el agujero blanco dentro de una pared.")]
    [SerializeField] float playerRadius = 0.45f;
    [SerializeField] LayerMask blockingLayers;
    [SerializeField] float closeTime = 0.4f;
    [Tooltip("Segundos del sonido del agujero blanco que suenan antes del golpe al lanzarte.")]
    [SerializeField] float whiteHoleSoundLead = 0.15f;

    [Header("Lanzamiento")]
    [SerializeField] float launchSpeed = 22f;
    [Tooltip("Segundos que tarda en apagarse el impulso del lanzamiento.")]
    [SerializeField] float launchDecay = 1f;

    enum State { Idle, Charging, Swallowing, Aiming }

    GravityPlayer player;
    InertiaCalculator inertia;
    PlayerAnimator animator;
    Rigidbody2D rb;
    State state;
    float timer;
    Key heldKey;

    SpriteRenderer blackHole;
    SpriteRenderer whiteHole;
    SpriteRenderer ring;
    Vector2 swallowStart;
    float holeTime;
    float closingTimer = -1f;

    public bool IsActive => state != State.Idle;

    void Awake()
    {
        player = GetComponent<GravityPlayer>();
        inertia = GetComponent<InertiaCalculator>();
        animator = GetComponent<PlayerAnimator>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (GamePause.IsPaused) return;
        float dt = Time.deltaTime;
        AnimateHoles(dt);

        switch (state)
        {
            case State.Idle: TryStart(); break;
            case State.Charging: UpdateCharging(dt); break;
            case State.Swallowing: UpdateSwallowing(dt); break;
            case State.Aiming: UpdateAiming(); break;
        }
    }

    void TryStart()
    {
        var kb = Keyboard.current;
        if (kb == null || !rb.simulated || player.IsStunned || player.InputLocked || !inertia.IsGrounded) return;
        Key key = KeyFor(player.GravityDir);
        if (!kb[key].wasPressedThisFrame) return;

        heldKey = key;
        timer = 0f;
        state = State.Charging;
        player.InputLocked = true;
    }

    void UpdateCharging(float dt)
    {
        var kb = Keyboard.current;
        bool held = kb != null && kb[heldKey].isPressed;
        if (!held || !rb.simulated || player.IsStunned || !inertia.IsGrounded)
        {
            Cancel();
            return;
        }

        timer += dt;
        AnimateCrush(timer);
        StartBlackHoleSound();
        if (timer >= holdTime) OpenBlackHole();
    }

    void AnimateCrush(float t)
    {
        if (crushFrames.Length == 0) return;
        float pullEnd = stretchTime + pullTime;
        Vector2 scale = Vector2.one;
        int frame = 0;

        if (t < stretchTime)
        {
            scale = Vector2.Lerp(Vector2.one, stretchScale, EaseOutQuad(t / Mathf.Max(0.01f, stretchTime)));
        }
        else if (t < pullEnd)
        {
            scale = Vector2.Lerp(stretchScale, pullScale, EaseInQuad((t - stretchTime) / Mathf.Max(0.01f, pullTime)));
        }
        else
        {
            float crushTime = Mathf.Max(0.01f, holdTime - pullEnd);
            float progress = Mathf.Clamp01((t - pullEnd) / crushTime);
            frame = Mathf.Min(Mathf.FloorToInt(progress * crushFrames.Length), crushFrames.Length - 1);
            scale = Vector2.Lerp(pullScale, Vector2.one, EaseOutQuad((t - pullEnd) / Mathf.Max(0.01f, settleTime)));
        }

        animator.SetOverride(crushFrames[frame]);
        SetBodyScale(scale);
    }

    void SetBodyScale(Vector2 scale)
    {
        if (spriteBody != null) spriteBody.localScale = new Vector3(scale.x, scale.y, 1f);
    }

    static float EaseOutQuad(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }
    static float EaseInQuad(float t) { t = Mathf.Clamp01(t); return t * t; }

    void StartBlackHoleSound()
    {
        if (AudioManager.IsSyncedPlaying(Sfx.BlackHole)) return;
        float startAt = holdTime - AudioManager.PeakTime(Sfx.BlackHole);
        if (timer < startAt) return;
        AudioManager.PlaySynced(Sfx.BlackHole, timer - startAt);
    }

    void Cancel()
    {
        AudioManager.StopSynced(Sfx.BlackHole);
        state = State.Idle;
        animator.SetOverride(null);
        SetBodyScale(Vector2.one);
        player.InputLocked = false;
    }

    void OpenBlackHole()
    {
        SetBodyScale(Vector2.one);
        Vector2 up = -player.GravityDir;
        Vector2 center = rb.position + up * blackHoleLift;
        blackHole = CreateSprite("BlackHole", center, blackHoleFrames.Length > 0 ? blackHoleFrames[0] : null, 15);
        if (!AudioManager.IsSyncedPlaying(Sfx.BlackHole))
            AudioManager.PlaySynced(Sfx.BlackHole, AudioManager.PeakTime(Sfx.BlackHole));
        holeTime = 0f;
        closingTimer = -1f;

        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        player.ClearCarryOver();
        swallowStart = rb.position;
        timer = 0f;
        state = State.Swallowing;
    }

    void UpdateSwallowing(float dt)
    {
        timer += dt;
        float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, swallowTime));
        Vector2 center = blackHole.transform.position;
        transform.position = Vector2.Lerp(swallowStart, center, t * t);
        if (visual != null)
        {
            visual.localScale = Vector3.one * (1f - t);
            visual.localRotation = Quaternion.Euler(0f, 0f, visual.localEulerAngles.z + 720f * dt);
        }
        if (t < 1f) return;

        ring = CreateSprite("WhiteHoleRange", center, radiusRing, 14);
        if (radiusRing != null)
        {
            float ringUnits = radiusRing.bounds.size.x;
            ring.transform.localScale = Vector3.one * (clickRadius * 2f / Mathf.Max(0.01f, ringUnits));
        }
        whiteHole = CreateSprite("WhiteHole", center, whiteHoleFrames.Length > 0 ? whiteHoleFrames[0] : null, 15);
        whiteHole.color = new Color(1f, 1f, 1f, 0.4f);
        whiteHole.enabled = false;
        state = State.Aiming;
    }

    void UpdateAiming()
    {
        var mouse = Mouse.current;
        var cam = Camera.main;
        if (mouse == null || cam == null) return;

        Vector2 center = blackHole.transform.position;
        Vector2 mouseWorld = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        Vector2 target = WhiteHolePosition(center, mouseWorld);
        whiteHole.transform.position = target;
        bool valid = (target - center).sqrMagnitude > 0.25f;
        whiteHole.enabled = valid;

        if (valid && mouse.leftButton.wasPressedThisFrame)
            LaunchToward(mouseWorld);
    }

    public bool LaunchToward(Vector2 wanted)
    {
        if (state != State.Aiming) return false;
        Vector2 center = blackHole.transform.position;
        Vector2 target = WhiteHolePosition(center, wanted);
        if ((target - center).sqrMagnitude <= 0.25f) return false;
        whiteHole.transform.position = target;
        whiteHole.enabled = true;
        LaunchFrom(center, target);
        return true;
    }

    Vector2 WhiteHolePosition(Vector2 center, Vector2 wanted)
    {
        Vector2 offset = wanted - center;
        float distance = Mathf.Min(offset.magnitude, clickRadius);
        if (distance < 0.001f) return center;
        Vector2 dir = offset / offset.magnitude;

        var hit = Physics2D.CircleCast(center, playerRadius, dir, distance, blockingLayers);
        if (hit.collider != null) distance = Mathf.Max(0f, hit.distance - 0.05f);
        return center + dir * distance;
    }

    void LaunchFrom(Vector2 blackCenter, Vector2 whiteCenter)
    {
        whiteHole.color = Color.white;
        AudioManager.StopSynced(Sfx.BlackHole, 0.3f);
        AudioManager.PlaySynced(Sfx.WhiteHole, Mathf.Max(0f, AudioManager.PeakTime(Sfx.WhiteHole) - whiteHoleSoundLead));
        Destroy(ring.gameObject);
        ring = null;

        Vector2 dir = (whiteCenter - blackCenter).normalized;
        transform.position = whiteCenter;
        rb.position = whiteCenter;
        rb.simulated = true;
        if (visual != null)
        {
            visual.localScale = Vector3.one;
            player.SnapVisual();
        }
        animator.SetOverride(null);
        player.InputLocked = false;
        inertia.ResetAirTime();
        player.Launch(dir * launchSpeed, launchDecay);

        closingTimer = closeTime;
        state = State.Idle;
    }

    void AnimateHoles(float dt)
    {
        if (blackHole == null && whiteHole == null) return;
        holeTime += dt;
        SetFrame(blackHole, blackHoleFrames);
        SetFrame(whiteHole, whiteHoleFrames);

        if (closingTimer < 0f) return;
        closingTimer -= dt;
        float scale = Mathf.Clamp01(closingTimer / Mathf.Max(0.01f, closeTime));
        if (blackHole != null) blackHole.transform.localScale = Vector3.one * scale;
        if (whiteHole != null) whiteHole.transform.localScale = Vector3.one * scale;
        if (closingTimer > 0f) return;
        if (blackHole != null) Destroy(blackHole.gameObject);
        if (whiteHole != null) Destroy(whiteHole.gameObject);
        blackHole = whiteHole = null;
        closingTimer = -1f;
    }

    void SetFrame(SpriteRenderer sr, Sprite[] frames)
    {
        if (sr == null || frames == null || frames.Length == 0) return;
        sr.sprite = frames[Mathf.FloorToInt(holeTime * holeFps) % frames.Length];
    }

    static SpriteRenderer CreateSprite(string name, Vector2 position, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    static Key KeyFor(Vector2 gravity)
    {
        if (gravity == Vector2.up) return Key.W;
        if (gravity == Vector2.left) return Key.A;
        if (gravity == Vector2.right) return Key.D;
        return Key.S;
    }
}
