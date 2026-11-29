using UnityEngine;

[RequireComponent(typeof(GravityPlayer), typeof(InertiaCalculator))]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] SpriteRenderer spriteRenderer;

    [Header("Frames")]
    [SerializeField] Sprite[] idle;
    [SerializeField] Sprite[] walk;
    [Tooltip("1 = transición, 2-5 loop.")]
    [SerializeField] Sprite[] fall;
    [Tooltip("1-2 se hace bola, 3-8 giro en loop.")]
    [SerializeField] Sprite[] roll;
    [Tooltip("12 frames: 3 impacto, 4-7 arrastre, 8-9 pataleo, 10-12 levantarse.")]
    [SerializeField] Sprite[] faceplant;

    [Header("Velocidad (fps)")]
    [SerializeField] float idleFps = 6f;
    [SerializeField] float walkFps = 12f;
    [SerializeField] float fallFps = 10f;
    [SerializeField] float rollFps = 18f;
    [SerializeField] float dragFps = 12f;
    [SerializeField] float kickFps = 6f;

    [Header("Estados")]
    [Tooltip("Velocidad mínima sobre el suelo para usar Walk.")]
    [SerializeField] float walkThreshold = 0.3f;
    [Tooltip("Frames de la animación de andar en los que el pie toca el suelo (suena un paso).")]
    [SerializeField] int[] footstepFrames = { 2, 6 };
    [Tooltip("Segundos en el aire antes de que empiece a sonar el aire (evita que suene en saltitos).")]
    [SerializeField] float airSoundDelay = 0.15f;
    [Tooltip("Cuánto dura el Roll tras cambiar de gravedad (se corta al aterrizar).")]
    [SerializeField] float rollDuration = 0.5f;
    [Tooltip("Últimos segundos del aturdimiento usados para levantarse (frames 10-12).")]
    [SerializeField] float getUpTime = 0.6f;

    enum State { Idle, Walk, Fall, Roll, Slide, Stunned }

    GravityPlayer player;
    InertiaCalculator inertia;
    Rigidbody2D rb;
    State state;
    float stateTime;
    float rollTimer;
    bool facingLeft;
    Sprite overrideSprite;
    int lastWalkFrame = -1;
    float airTimer;
    bool airSound;

    public void SetOverride(Sprite sprite) => overrideSprite = sprite;

    void Awake()
    {
        player = GetComponent<GravityPlayer>();
        inertia = GetComponent<InertiaCalculator>();
        rb = GetComponent<Rigidbody2D>();
    }

    void OnEnable() => player.GravityChanged += OnGravityChanged;
    void OnDisable()
    {
        player.GravityChanged -= OnGravityChanged;
        SetAirSound(false);
    }

    void OnGravityChanged()
    {
        if (player.IsStunned) return;
        bool keepSpinning = state == State.Roll;
        rollTimer = rollDuration;
        if (!keepSpinning) SetState(State.Roll);
    }

    void Update()
    {
        UpdateAirSound();
        if (spriteRenderer == null) return;
        if (overrideSprite != null)
        {
            spriteRenderer.sprite = overrideSprite;
            spriteRenderer.flipX = facingLeft;
            return;
        }
        float dt = Time.deltaTime;
        stateTime += dt;
        rollTimer = Mathf.Max(0f, rollTimer - dt);

        State next = Decide();
        if (next != state) SetState(next);

        UpdateFacing();
        var sprite = CurrentFrame();
        if (sprite != null) spriteRenderer.sprite = sprite;
        UpdateFootsteps();
        spriteRenderer.flipX = facingLeft;
    }

    State Decide()
    {
        if (player.IsHovering) return State.Idle;
        if (player.IsSliding) return State.Slide;
        if (player.IsStunned) return State.Stunned;

        if (rollTimer > 0f)
        {
            bool landed = inertia.IsGrounded && state == State.Roll && stateTime > 0.15f;
            if (!landed) return State.Roll;
            rollTimer = 0f;
        }

        if (!inertia.IsGrounded) return State.Fall;
        return Mathf.Abs(SideSpeed()) > walkThreshold ? State.Walk : State.Idle;
    }

    void UpdateAirSound()
    {
        bool inAir = rb.simulated && !inertia.IsGrounded && !player.IsHovering;
        airTimer = inAir ? airTimer + Time.deltaTime : 0f;
        SetAirSound(inAir && airTimer >= airSoundDelay);
    }

    void SetAirSound(bool on)
    {
        if (on == airSound) return;
        airSound = on;
        AudioManager.SetLoop(Sfx.Air, on, on ? 0.25f : 0.12f);
    }

    void UpdateFootsteps()
    {
        if (state != State.Walk || Count(walk) == 0)
        {
            lastWalkFrame = -1;
            return;
        }
        int frame = Mathf.FloorToInt(stateTime * walkFps) % Count(walk);
        if (frame == lastWalkFrame) return;
        lastWalkFrame = frame;
        if (System.Array.IndexOf(footstepFrames, frame) >= 0) AudioManager.PlayStep();
    }

    void SetState(State next)
    {
        state = next;
        stateTime = 0f;
    }

    float SideSpeed()
    {
        Vector2 g = player.GravityDir;
        return Vector2.Dot(rb.linearVelocity, new Vector2(-g.y, g.x));
    }

    void UpdateFacing()
    {
        if (state == State.Roll || state == State.Stunned) return;
        float side = SideSpeed();
        if (Mathf.Abs(side) > 0.1f) facingLeft = side < 0f;
    }

    Sprite CurrentFrame()
    {
        switch (state)
        {
            case State.Idle: return Loop(idle, 0, Count(idle), idleFps, stateTime);
            case State.Walk: return Loop(walk, 0, Count(walk), walkFps, stateTime);
            case State.Fall: return IntroLoop(fall, 1, fallFps);
            case State.Roll: return IntroLoop(roll, 2, rollFps);
            case State.Slide:
                return IntroLoop(faceplant, 2, 3, 7, dragFps);
            case State.Stunned:
                float left = player.StunTimeLeft;
                if (left > getUpTime) return Loop(faceplant, 7, 9, kickFps, stateTime);
                int i = 9 + Mathf.Min(2, Mathf.FloorToInt((1f - left / getUpTime) * 3f));
                return Frame(faceplant, i);
        }
        return null;
    }

    Sprite IntroLoop(Sprite[] frames, int introCount, float fps) =>
        IntroLoop(frames, 0, introCount, Count(frames), fps);

    Sprite IntroLoop(Sprite[] frames, int introStart, int loopStart, int loopEnd, float fps)
    {
        int introFrames = loopStart - introStart;
        int f = Mathf.FloorToInt(stateTime * fps);
        if (f < introFrames) return Frame(frames, introStart + f);
        return Loop(frames, loopStart, loopEnd, fps, stateTime - introFrames / fps);
    }

    static Sprite Loop(Sprite[] frames, int start, int end, float fps, float time)
    {
        int length = end - start;
        if (length <= 0) return Frame(frames, start);
        int f = Mathf.FloorToInt(time * fps) % length;
        return Frame(frames, start + f);
    }

    static Sprite Frame(Sprite[] frames, int index)
    {
        if (frames == null || frames.Length == 0) return null;
        return frames[Mathf.Clamp(index, 0, frames.Length - 1)];
    }

    static int Count(Sprite[] frames) => frames != null ? frames.Length : 0;
}
