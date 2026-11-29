using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(GravityPlayer))]
public class InertiaCalculator : MonoBehaviour
{
    [SerializeField] float highInertiaTime = 5f;
    [Tooltip("A partir de estos segundos en el aire, comerte el suelo te rompe aunque cambies la gravedad a tiempo.")]
    [SerializeField] float lethalInertiaTime = 8f;
    [Tooltip("Cuánto debe oponerse la normal del contacto a la gravedad para contar como suelo.")]
    [SerializeField, Range(0f, 1f)] float groundNormalThreshold = 0.5f;
    [Tooltip("Texto de depuración con el tiempo en el aire (solo para probar).")]
    [SerializeField] bool showDebugHud = false;

    Rigidbody2D rb;
    GravityPlayer player;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
    ContactFilter2D solidContacts;

    public float AirTime { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool IsGroundedOnSolid { get; private set; }
    public bool HasHighInertia => AirTime >= highInertiaTime;
    public float HighInertiaTime => highInertiaTime;
    public bool HasLethalInertia => AirTime >= lethalInertiaTime;
    public float LethalInertiaTime => lethalInertiaTime;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        player = GetComponent<GravityPlayer>();
        solidContacts = new ContactFilter2D { useTriggers = false };
    }

    void FixedUpdate()
    {
        if (!rb.simulated) return;

        IsGrounded = CheckGrounded();
        if (IsGrounded || player.IsHovering) AirTime = 0f;
        else AirTime += Time.fixedDeltaTime;
    }

    bool CheckGrounded()
    {
        int count = rb.GetContacts(solidContacts, contacts);
        Vector2 up = -player.GravityDir;
        bool grounded = false;
        IsGroundedOnSolid = false;
        for (int i = 0; i < count; i++)
        {
            if (Vector2.Dot(contacts[i].normal, up) <= groundNormalThreshold) continue;
            grounded = true;
            var c = contacts[i].collider;
            if (c != null && c.GetComponent<HoloSurface>() == null) IsGroundedOnSolid = true;
        }
        return grounded;
    }

    public void ResetAirTime() => AirTime = 0f;
    public void SetAirTime(float seconds) => AirTime = Mathf.Max(0f, seconds);

    void OnGUI()
    {
        if (!showDebugHud || !rb.simulated || GamePause.IsPaused) return;
        string state = HasLethalInertia ? "¡INERCIA MORTAL!" : HasHighInertia ? "¡INERCIA ALTA!" : "";
        GUI.color = HasLethalInertia ? Color.magenta : HasHighInertia ? Color.red : Color.white;
        GUI.Label(new Rect(10, 10, 400, 22), $"Tiempo en el aire: {AirTime:0.00}s {state}");
        GUI.color = Color.white;
    }
}
