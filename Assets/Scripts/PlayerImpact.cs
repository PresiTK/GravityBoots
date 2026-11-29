using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(GravityPlayer), typeof(InertiaCalculator), typeof(Shatterable))]
public class PlayerImpact : MonoBehaviour
{
    [SerializeField] LayerMask groundLayers;
    [SerializeField] LayerMask glassLayers;
    [Tooltip("Capa de los pinchos: tocarlos te mata siempre.")]
    [SerializeField] LayerMask spikeLayers;
    [Tooltip("Distancia mínima a cualquier pincho para guardar un sitio como seguro (donde revives tras pincharte).")]
    [SerializeField] float safeDistanceFromSpikes = 1.5f;
    [SerializeField] CameraFollow cameraFollow;
    [SerializeField] ReviveMinigame reviveMinigame;

    [Header("Cristal")]
    [Tooltip("Fracción de la velocidad que conserva el jugador al atravesar el cristal.")]
    [SerializeField, Range(0f, 1f)] float glassBrakeFactor = 0.3f;
    [Tooltip("Si rompes un cristal con inercia mortal, tu inercia baja a estos segundos (no a 0) y el siguiente golpe contra el suelo te aturde en vez de romperte.")]
    [SerializeField] float lethalGlassInertia = 5f;
    [Tooltip("Velocidad mínima del deslizamiento al caer amortiguado por el cristal.")]
    [SerializeField] float cushionedSlideSpeed = 4f;

    [Header("Deslizar (choque salvado)")]
    [Tooltip("Si cambias de gravedad como mucho estos segundos antes de chocar contra el nuevo suelo, deslizas en vez de romperte.")]
    [SerializeField] float slideSaveWindow = 0.75f;
    [Tooltip("Fracción de la velocidad de impacto con la que empiezas a deslizar.")]
    [SerializeField, Range(0f, 1f)] float slideSpeedFactor = 0.7f;

    [Header("Romperse")]
    [Tooltip("Segundos viendo los fragmentos antes de que empiece el minijuego.")]
    [SerializeField] float minigameDelay = 1.2f;
    [Tooltip("Cambios de gravedad con los que revives (se recargan al despegarte y volver a pisar suelo).")]
    [SerializeField] int gravityChangesAfterRevive = 1;
    [Tooltip("Si ya estás tocando la roca (todo el nivel es un único collider), un golpe cuenta cuando entras " +
             "en otra superficie a esta velocidad o más. Por encima de la de caminar para que empujar una pared no cuente.")]
    [SerializeField] float stayImpactSpeed = 8f;
    [Tooltip("Al reaparecer tras morir flotas quieto, separado como mucho esto de la superficie, hasta que pulses flechas o WASD.")]
    [SerializeField] float respawnHoverLift = 1f;

    static bool respawnAfterDeath;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => respawnAfterDeath = false;

    Rigidbody2D rb;
    GravityPlayer player;
    InertiaCalculator inertia;
    Shatterable shatterable;
    Vector2 deathPosition;
    Vector2 deathGravity;
    Vector2 lastSafePosition;
    Vector2 lastSafeGravity = Vector2.down;
    bool dead;
    bool glassCushion;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[8];

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        player = GetComponent<GravityPlayer>();
        inertia = GetComponent<InertiaCalculator>();
        shatterable = GetComponent<Shatterable>();
        lastSafePosition = transform.position;
    }

    void Start()
    {
        if (!respawnAfterDeath) return;
        respawnAfterDeath = false;
        player.HoldInAir(respawnHoverLift);
        player.SnapVisual();
    }

    void OnEnable() => player.GravityChanged += OnGravityChanged;
    void OnDisable() => player.GravityChanged -= OnGravityChanged;

    void FixedUpdate()
    {
        if (glassCushion && !inertia.HasHighInertia) glassCushion = false;

        groundedSteps = !dead && rb.simulated && inertia.IsGrounded ? groundedSteps + 1 : 0;
        if (groundedSteps >= 3 && !NearSpikes())
        {
            lastSafePosition = rb.position;
            lastSafeGravity = player.GravityDir;
        }
    }

    int groundedSteps;

    bool NearSpikes() =>
        spikeLayers.value != 0 && Physics2D.OverlapCircle(rb.position, safeDistanceFromSpikes, spikeLayers) != null;

    void OnTriggerEnter2D(Collider2D other) => CheckSpikes(other);
    void OnTriggerStay2D(Collider2D other) => CheckSpikes(other);

    void CheckSpikes(Collider2D other)
    {
        if (dead || !rb.simulated) return;
        if ((spikeLayers.value & (1 << other.gameObject.layer)) == 0) return;
        Die(other.ClosestPoint(rb.position), Sfx.SpikeDeath);
        deathPosition = lastSafePosition;
        deathGravity = lastSafeGravity;
    }

    void OnGravityChanged()
    {
        if (dead || !inertia.HasHighInertia || player.IsStunned) return;

        int count = rb.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            var c = contacts[i];
            if (c.collider == null || c.collider.isTrigger) continue;
            if ((groundLayers.value & (1 << c.collider.gameObject.layer)) == 0) continue;
            if (Vector2.Dot(c.normal, -player.GravityDir) > 0.5f)
            {
                if (inertia.HasLethalInertia) Die(c.point);
                else Slide();
                return;
            }
        }
    }

    void OnCollisionEnter2D(Collision2D collision) => HandleCollision(collision, true);

    void OnCollisionStay2D(Collision2D collision) => HandleCollision(collision, false);

    void HandleCollision(Collision2D collision, bool isEnter)
    {
        if (!dead && (glassLayers.value & (1 << collision.gameObject.layer)) != 0)
            player.RefillGravityChanges();

        if (dead || player.IsStunned || !inertia.HasHighInertia) return;

        int count = collision.GetContacts(contacts);
        if (count == 0) return;

        Vector2 v = player.VelocityBeforeCollision;
        int best = 0;
        float bestSpeed = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            float into = -Vector2.Dot(v, contacts[i].normal);
            if (into > bestSpeed)
            {
                bestSpeed = into;
                best = i;
            }
        }
        if (!isEnter && bestSpeed < stayImpactSpeed) return;

        var hit = contacts[best];
        int layerBit = 1 << collision.gameObject.layer;
        if ((glassLayers.value & layerBit) != 0)
        {
            var glass = collision.collider.GetComponentInParent<BreakableGlass>();
            if (glass != null) HitGlass(glass, hit.point);
        }
        else if ((groundLayers.value & layerBit) != 0)
        {
            if (glassCushion && !inertia.HasLethalInertia) Slide(cushioned: true);
            else if (CanSlide(hit.normal)) Slide();
            else Die(hit.point);
        }
    }

    bool CanSlide(Vector2 normal)
    {
        if (inertia.HasLethalInertia) return false;
        if (player.TimeSinceGravitySwitch > slideSaveWindow) return false;
        return Vector2.Dot(normal, -player.GravityDir) > 0.5f;
    }

    void Slide(bool cushioned = false)
    {
        Vector2 v = player.VelocityBeforeCollision;
        Vector2 g = player.GravityDir;
        Vector2 tangent = new Vector2(-g.y, g.x);

        float side = Vector2.Dot(v, tangent);
        float speed = cushioned ? Mathf.Max(Mathf.Abs(side), cushionedSlideSpeed) : v.magnitude * slideSpeedFactor;
        if (Mathf.Abs(side) < 0.1f) side = Vector2.Dot(player.PreviousGravityDir, tangent);
        float dir = side >= 0f ? 1f : -1f;

        glassCushion = false;
        player.StartSlide(dir * speed);
        inertia.ResetAirTime();
        if (cameraFollow != null) cameraFollow.Shake(0.4f, 0.5f);
    }

    void HitGlass(BreakableGlass glass, Vector2 impactPoint)
    {
        Vector2 impactVelocity = player.VelocityBeforeCollision;
        bool wasLethal = inertia.HasLethalInertia;
        glass.Break(impactVelocity, impactPoint);

        player.ClearCarryOver();
        rb.linearVelocity = impactVelocity * glassBrakeFactor;
        if (wasLethal)
        {
            inertia.SetAirTime(lethalGlassInertia);
            glassCushion = true;
        }
        else
        {
            inertia.ResetAirTime();
        }
        if (cameraFollow != null) cameraFollow.Shake(0.25f, 0.35f);
    }

    void Die(Vector2 impactPoint, Sfx sound = Sfx.Death)
    {
        dead = true;
        glassCushion = false;
        deathPosition = rb.position;
        deathGravity = player.GravityDir;

        shatterable.Break(player.VelocityBeforeCollision, impactPoint);
        AudioManager.PlaySfx(sound);
        SetVisible(false);
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        if (cameraFollow != null) cameraFollow.Shake(0.5f, 0.6f);
        Invoke(nameof(StartMinigame), minigameDelay);
    }

    void StartMinigame()
    {
        if (reviveMinigame != null)
            reviveMinigame.Begin(Revive, RestartLevel);
        else
            Revive();
    }

    void Revive()
    {
        shatterable.Restore();
        rb.position = deathPosition;
        transform.position = deathPosition;
        if (player.GravityDir != deathGravity) player.SetGravity(deathGravity, false);
        player.SetGravityChangesLeft(gravityChangesAfterRevive);
        rb.linearVelocity = Vector2.zero;
        player.ClearCarryOver();
        player.ClearStun();
        rb.simulated = true;
        inertia.ResetAirTime();
        player.SnapVisual();
        SetVisible(true);
        player.HoldInAir(respawnHoverLift);
        if (cameraFollow != null) cameraFollow.SnapToTarget();
        dead = false;
    }

    public void TearApart(TornApartSequence sequence)
    {
        if (dead) return;
        dead = true;
        glassCushion = false;
        player.ClearStun();
        player.ClearCarryOver();
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        SetVisible(false);

        Vector2 feet = rb.position + player.GravityDir * 0.45f;
        sequence.Play(feet, player.GravityDir);
    }

    void RestartLevel()
    {
        respawnAfterDeath = true;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    void SetVisible(bool visible)
    {
        foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            r.enabled = visible;
    }
}
