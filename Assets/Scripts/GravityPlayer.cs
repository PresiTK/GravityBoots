using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class GravityPlayer : MonoBehaviour
{
    [Header("Gravedad")]
    [SerializeField] float gravityStrength = 9.81f;
    [SerializeField] float maxFallSpeed = 20f;

    [Header("Inercia mortal (> 8 s en el aire)")]
    [Tooltip("Aceleración extra (u/s²) al entrar en inercia mortal; la caída deja de tener tope.")]
    [SerializeField] float lethalExtraAcceleration = 6f;
    [Tooltip("Cuánto crece esa aceleración extra por cada segundo que sigues en inercia mortal (u/s³).")]
    [SerializeField] float lethalAccelerationGrowth = 4f;
    [Tooltip("Límite de seguridad para que la física no se rompa.")]
    [SerializeField] float lethalSpeedLimit = 100f;

    [Header("Inercia al cambiar de gravedad")]
    [Tooltip("Fracción de la velocidad de caída que se conserva hacia la gravedad anterior.")]
    [SerializeField, Range(0f, 1f)] float switchCarryOver = 0.5f;
    [Tooltip("Segundos que tarda en desaparecer esa inercia residual.")]
    [SerializeField] float switchCarryOverDuration = 0.5f;

    [Header("Movimiento")]
    [SerializeField] float moveSpeed = 7f;
    [SerializeField] float acceleration = 60f;

    [Header("Deslizar / aturdido")]
    [Tooltip("Frenada (u/s²) mientras se desliza tras un choque salvado.")]
    [SerializeField] float slideDeceleration = 12f;
    [Tooltip("Segundos parado después de deslizar.")]
    [SerializeField] float stunDuration = 3f;

    [Header("Límite de cambios")]
    [Tooltip("Cambios de gravedad (con WASD) permitidos hasta volver a tocar el suelo.")]
    [SerializeField] int maxGravityChangesUntilGround = 3;

    [Header("Visual")]
    [Tooltip("Hijo que se rota para que los pies apunten a la gravedad. El collider no rota.")]
    [SerializeField] Transform visual;
    [SerializeField] float rotationSpeed = 900f;

    Rigidbody2D rb;
    InertiaCalculator inertia;
    Vector2 moveInput;
    bool sliding;
    float slideSpeed;
    float stunTimer;
    Vector2 carryVelocity;
    float carryDecel;
    Vector2 lastSetVelocity;
    bool skipCarryLossCheck;
    int gravityChangesInAir;
    bool refillBlockedUntilAirborne;

    public Vector2 GravityDir { get; private set; } = Vector2.down;
    public Vector2 VelocityBeforeCollision { get; private set; }
    public Vector2 PreviousGravityDir { get; private set; } = Vector2.down;
    public float TimeSinceGravitySwitch { get; private set; } = float.MaxValue;
    public bool IsSliding => sliding;
    public bool IsStunned => sliding || stunTimer > 0f;
    public float StunTimeLeft => stunTimer;
    public event System.Action GravityChanged;
    public bool InputLocked { get; set; }
    public int GravityChangesLeft => Mathf.Max(0, maxGravityChangesUntilGround - gravityChangesInAir);
    public bool IsHovering { get; private set; }

    public void HoldInAir(float lift)
    {
        rb.linearVelocity = Vector2.zero;
        ClearCarryOver();
        if (lift > 0f)
        {
            var hits = new RaycastHit2D[4];
            var filter = new ContactFilter2D { useTriggers = false };
            int count = rb.Cast(-GravityDir, filter, hits, lift);
            float distance = lift;
            for (int i = 0; i < count; i++) distance = Mathf.Min(distance, hits[i].distance - 0.05f);
            if (distance > 0f)
            {
                rb.position += -GravityDir * distance;
                transform.position = rb.position;
            }
        }
        rb.gravityScale = 0f;
        IsHovering = true;
    }

    void ReleaseHover()
    {
        IsHovering = false;
        rb.gravityScale = 1f;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        inertia = GetComponent<InertiaCalculator>();
        rb.gravityScale = 1f;
        rb.freezeRotation = true;
        SetGravity(Vector2.down, false);
    }

    void Update()
    {
        UpdateVisualRotation();

        var kb = Keyboard.current;
        if (kb == null || !rb.simulated || GamePause.IsPaused) return;

        if (IsStunned || InputLocked)
        {
            moveInput = Vector2.zero;
            return;
        }

        if (IsHovering)
        {
            bool any = kb.wKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame ||
                       kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame;
            if (!any)
            {
                moveInput = Vector2.zero;
                return;
            }
            ReleaseHover();
        }

        if (kb.wKey.wasPressedThisFrame) TryChangeGravity(Vector2.up);
        else if (kb.sKey.wasPressedThisFrame) TryChangeGravity(Vector2.down);
        else if (kb.aKey.wasPressedThisFrame) TryChangeGravity(Vector2.left);
        else if (kb.dKey.wasPressedThisFrame) TryChangeGravity(Vector2.right);

        moveInput = Vector2.zero;
        if (kb.leftArrowKey.isPressed) moveInput.x -= 1f;
        if (kb.rightArrowKey.isPressed) moveInput.x += 1f;
        if (kb.downArrowKey.isPressed) moveInput.y -= 1f;
        if (kb.upArrowKey.isPressed) moveInput.y += 1f;
    }

    public void RefillGravityChanges()
    {
        gravityChangesInAir = 0;
        refillBlockedUntilAirborne = false;
    }

    public void SetGravityChangesLeft(int left)
    {
        gravityChangesInAir = Mathf.Clamp(maxGravityChangesUntilGround - left, 0, maxGravityChangesUntilGround);
        refillBlockedUntilAirborne = true;
    }

    void TryChangeGravity(Vector2 dir)
    {
        if (dir == GravityDir) return;
        if (gravityChangesInAir >= maxGravityChangesUntilGround) return;
        gravityChangesInAir++;
        SetGravity(dir);
    }

    public void Launch(Vector2 velocity, float decayTime)
    {
        ClearStun();
        carryVelocity = velocity;
        carryDecel = velocity.magnitude / Mathf.Max(decayTime, 0.01f);
        rb.linearVelocity = velocity;
        lastSetVelocity = velocity;
        skipCarryLossCheck = true;
        VelocityBeforeCollision = velocity;
    }

    void UpdateVisualRotation()
    {
        if (visual == null || !rb.simulated) return;

        if (IsStunned)
        {
            SnapVisual();
            return;
        }

        float target = Vector2.SignedAngle(Vector2.down, GravityDir);
        float z = Mathf.MoveTowardsAngle(visual.eulerAngles.z, target, rotationSpeed * Time.deltaTime);
        visual.rotation = Quaternion.Euler(0f, 0f, z);
    }

    void FixedUpdate()
    {
        Vector2 g = GravityDir;
        Vector2 tangent = new Vector2(-g.y, g.x);

        if (TimeSinceGravitySwitch < float.MaxValue) TimeSinceGravitySwitch += Time.fixedDeltaTime;
        if (inertia != null && inertia.AirTime > 0.1f) refillBlockedUntilAirborne = false;
        if (inertia != null && inertia.IsGroundedOnSolid && TimeSinceGravitySwitch > 0.05f && !refillBlockedUntilAirborne)
            gravityChangesInAir = 0;

        if (IsHovering)
        {
            rb.linearVelocity = Vector2.zero;
            lastSetVelocity = VelocityBeforeCollision = Vector2.zero;
            return;
        }

        if (sliding)
        {
            SlideStep(g, tangent);
            return;
        }
        if (stunTimer > 0f) stunTimer = Mathf.Max(0f, stunTimer - Time.fixedDeltaTime);

        ApplyCarryLossFromCollisions();
        Vector2 v = rb.linearVelocity - carryVelocity;

        float fall = FallSpeed(Vector2.Dot(v, g));
        float side = Vector2.Dot(v, tangent);
        float targetSide = Vector2.Dot(moveInput, tangent) * moveSpeed;
        side = Mathf.MoveTowards(side, targetSide, acceleration * Time.fixedDeltaTime);

        carryVelocity = Vector2.MoveTowards(carryVelocity, Vector2.zero, carryDecel * Time.fixedDeltaTime);
        rb.linearVelocity = g * fall + tangent * side + carryVelocity;
        lastSetVelocity = rb.linearVelocity;
        VelocityBeforeCollision = rb.linearVelocity;
    }

    void ApplyCarryLossFromCollisions()
    {
        float carry = carryVelocity.magnitude;
        if (skipCarryLossCheck || carry <= 0f)
        {
            skipCarryLossCheck = false;
            return;
        }

        Vector2 carryDir = carryVelocity / carry;
        Vector2 expected = lastSetVelocity + Physics2D.gravity * rb.gravityScale * Time.fixedDeltaTime;
        float loss = Vector2.Dot(expected - rb.linearVelocity, carryDir);
        if (loss > 0.01f)
            carryVelocity = carryDir * Mathf.Max(0f, carry - loss);
    }

    float FallSpeed(float current)
    {
        if (inertia == null || !inertia.HasLethalInertia)
            return Mathf.Min(current, maxFallSpeed);

        float overTime = inertia.AirTime - inertia.LethalInertiaTime;
        float extra = (lethalExtraAcceleration + lethalAccelerationGrowth * overTime) * Time.fixedDeltaTime;
        return Mathf.Min(current + extra, lethalSpeedLimit);
    }

    public void ClearCarryOver()
    {
        carryVelocity = Vector2.zero;
    }

    public void StartSlide(float speedAlongTangent)
    {
        ClearCarryOver();
        moveInput = Vector2.zero;
        sliding = true;
        SnapVisual();
        slideSpeed = speedAlongTangent;
        Vector2 g = GravityDir;
        rb.linearVelocity = new Vector2(-g.y, g.x) * slideSpeed;
        lastSetVelocity = rb.linearVelocity;
        VelocityBeforeCollision = rb.linearVelocity;
    }

    void SlideStep(Vector2 g, Vector2 tangent)
    {
        float actual = Vector2.Dot(rb.linearVelocity, tangent);
        if (Mathf.Abs(actual) < Mathf.Abs(slideSpeed) - 0.5f) slideSpeed = actual;

        slideSpeed = Mathf.MoveTowards(slideSpeed, 0f, slideDeceleration * Time.fixedDeltaTime);
        float fall = FallSpeed(Vector2.Dot(rb.linearVelocity, g));
        rb.linearVelocity = g * fall + tangent * slideSpeed;
        lastSetVelocity = rb.linearVelocity;
        VelocityBeforeCollision = rb.linearVelocity;

        if (Mathf.Abs(slideSpeed) < 0.05f)
        {
            sliding = false;
            stunTimer = stunDuration;
        }
    }

    public void ClearStun()
    {
        sliding = false;
        stunTimer = 0f;
    }

    public void SetGravity(Vector2 dir, bool keepFallSpeed = true)
    {
        Vector2 newDir = dir.normalized;
        if (!keepFallSpeed)
        {
            ClearCarryOver();
        }
        else if (newDir != GravityDir && rb != null && rb.simulated)
        {
            float fallSpeed = Mathf.Max(0f, Vector2.Dot(rb.linearVelocity - carryVelocity, GravityDir));
            carryVelocity += GravityDir * fallSpeed * switchCarryOver;
            carryDecel = carryVelocity.magnitude / Mathf.Max(switchCarryOverDuration, 0.01f);

            rb.linearVelocity = newDir * fallSpeed + carryVelocity;
            lastSetVelocity = rb.linearVelocity;
            skipCarryLossCheck = true;
            VelocityBeforeCollision = rb.linearVelocity;
        }

        bool changed = newDir != GravityDir;
        if (changed)
        {
            PreviousGravityDir = GravityDir;
            TimeSinceGravitySwitch = 0f;
        }
        GravityDir = newDir;
        Physics2D.gravity = GravityDir * gravityStrength;

        if (changed && keepFallSpeed)
        {
            AudioManager.PlaySfx(Sfx.GravitySwitch);
            GravityChanged?.Invoke();
        }
    }

    public void SnapVisual()
    {
        if (visual != null)
            visual.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, GravityDir));
    }
}
