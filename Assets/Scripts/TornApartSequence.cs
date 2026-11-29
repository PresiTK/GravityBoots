using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(GravityPlayer), typeof(InertiaCalculator), typeof(PlayerImpact))]
public class TornApartSequence : MonoBehaviour
{
    public const string CursePrefKey = "GravityBoots.GravityCurse";

    public static bool Armed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Armed = false;

    [Header("Disparador")]
    [Tooltip("Movimientos (flechas o WASD) en la nueva partida antes de desgarrarse.")]
    [SerializeField] int movesToTrigger = 3;

    [Header("Sprites (32 px por unidad, pivote abajo-centro)")]
    [SerializeField] Sprite[] frames;
    [SerializeField] Sprite topHalf;
    [SerializeField] Sprite legs;
    [SerializeField] Sprite bloodPool;
    [SerializeField] Sprite[] pieces;

    [Header("Tiempos")]
    [SerializeField] float fps = 12f;
    [SerializeField] float holdLastFrame = 0.25f;
    [Tooltip("Segundos tras partirse hasta cerrar el juego.")]
    [SerializeField] float quitDelay = 5f;

    [Header("Física")]
    [Tooltip("Altura del corte desde los pies: las piernas miden 32 px (1 unidad).")]
    [SerializeField] float tearHeight = 1f;
    [SerializeField] float topLaunchSpeed = 3f;
    [SerializeField] float pieceSpeedMin = 2f;
    [SerializeField] float pieceSpeedMax = 6f;
    [SerializeField] string debrisLayer = "Fragmentos";

    [Header("Efectos")]
    [SerializeField] CameraFollow cameraFollow;
    [SerializeField] int sortingOrder = 10;

    public bool IsPlaying { get; private set; }

    GravityPlayer player;
    InertiaCalculator inertia;
    PlayerImpact impact;
    Rigidbody2D rb;
    int moves;

    void Awake()
    {
        player = GetComponent<GravityPlayer>();
        inertia = GetComponent<InertiaCalculator>();
        impact = GetComponent<PlayerImpact>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (IsPlaying)
        {
            UpdatePlayback(Time.deltaTime);
            return;
        }
        if (!Armed || !rb.simulated || player.IsStunned || GamePause.IsPaused) return;

        var kb = Keyboard.current;
        if (kb != null && moves < movesToTrigger)
        {
            if (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame ||
                kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                kb.wKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame ||
                kb.sKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                moves++;
        }

        if (moves >= movesToTrigger && inertia.IsGrounded)
        {
            Armed = false;
            impact.TearApart(this);
        }
    }

    public static bool IsCursed => PlayerPrefs.GetInt(CursePrefKey, 0) == 1;

    public static void SetCursed(bool cursed)
    {
        PlayerPrefs.SetInt(CursePrefKey, cursed ? 1 : 0);
        PlayerPrefs.Save();
    }

    enum Phase { Animating, Split }

    Phase phase;
    float phaseTime;
    int lastFrameShown;
    Vector2 feetPoint;
    Vector2 gravityDir;
    Quaternion rotation;
    Transform root;
    SpriteRenderer anim;

    float FrameTime => 1f / Mathf.Max(1f, fps);

    public void Play(Vector2 feet, Vector2 gravity)
    {
        if (IsPlaying) return;
        IsPlaying = true;
        feetPoint = feet;
        gravityDir = gravity.normalized;
        rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, gravityDir));

        root = new GameObject("TornApart").transform;
        root.SetPositionAndRotation(feetPoint, rotation);
        anim = CreateSprite("Animation", root, frames.Length > 0 ? frames[0] : null, Vector2.zero, sortingOrder);
        phase = Phase.Animating;
        phaseTime = 0f;
        lastFrameShown = 0;
    }

    void UpdatePlayback(float dt)
    {
        phaseTime += dt;
        if (phase == Phase.Animating)
        {
            int frame = Mathf.Min(Mathf.FloorToInt(phaseTime / FrameTime), frames.Length - 1);
            if (frame != lastFrameShown && frame >= 0)
            {
                anim.sprite = frames[frame];
                if (frame == frames.Length - 4 && cameraFollow != null) cameraFollow.Shake(4f * FrameTime, 0.25f);
                lastFrameShown = frame;
            }
            if (phaseTime >= frames.Length * FrameTime + holdLastFrame)
            {
                Split();
                phase = Phase.Split;
                phaseTime = 0f;
            }
        }
        else if (phaseTime >= quitDelay)
        {
            IsPlaying = false;
            SetCursed(true);
            Quit();
        }
    }

    void Split()
    {
        Vector2 up = -gravityDir;
        Destroy(anim.gameObject);

        if (bloodPool != null) CreateSprite("BloodPool", root, bloodPool, Vector2.zero, sortingOrder - 1);
        CreateSprite("Legs", root, legs, Vector2.zero, sortingOrder);
        Vector2 feet = feetPoint;

        Vector2 tear = feet + up * tearHeight;
        var top = CreateSprite("TopHalf", null, topHalf, Vector2.zero, sortingOrder);
        top.transform.SetPositionAndRotation(tear, rotation);
        top.gameObject.AddComponent<BoxCollider2D>();
        var topBody = top.gameObject.AddComponent<Rigidbody2D>();
        topBody.gravityScale = -1f;
        topBody.linearVelocity = up * topLaunchSpeed;
        topBody.angularVelocity = Random.Range(-90f, 90f);

        for (int i = 0; i < pieces.Length; i++)
        {
            if (pieces[i] == null) continue;
            var piece = CreateSprite("Piece", null, pieces[i], Vector2.zero, sortingOrder + 1);
            piece.transform.position = tear + Random.insideUnitCircle * 0.3f;
            piece.transform.rotation = rotation;
            piece.gameObject.AddComponent<BoxCollider2D>();
            var body = piece.gameObject.AddComponent<Rigidbody2D>();
            bool goesUp = i % 2 == 0;
            body.gravityScale = goesUp ? -1f : 1f;
            Vector2 dir = (Random.insideUnitCircle + (goesUp ? up : -up) * 0.5f).normalized;
            body.linearVelocity = dir * Random.Range(pieceSpeedMin, pieceSpeedMax);
            body.angularVelocity = Random.Range(-540f, 540f);
            body.mass = 0.05f;
        }

        if (cameraFollow != null) cameraFollow.Shake(0.6f, 0.6f);
    }

    SpriteRenderer CreateSprite(string name, Transform parent, Sprite sprite, Vector2 localPosition, int order)
    {
        var go = new GameObject(name);
        int layer = LayerMask.NameToLayer(debrisLayer);
        if (layer >= 0) go.layer = layer;
        if (parent != null)
        {
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
        }
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
