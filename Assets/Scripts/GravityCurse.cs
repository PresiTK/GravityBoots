using UnityEngine;

[RequireComponent(typeof(GravityPlayer))]
public class GravityCurse : MonoBehaviour
{
    [SerializeField] float minInterval = 30f;
    [SerializeField] float maxInterval = 60f;

    static readonly Vector2[] Directions = { Vector2.down, Vector2.up, Vector2.left, Vector2.right };

    GravityPlayer player;
    Rigidbody2D rb;
    float timer;

    public bool IsActive { get; private set; }

    void Awake()
    {
        player = GetComponent<GravityPlayer>();
        rb = GetComponent<Rigidbody2D>();
        IsActive = TornApartSequence.IsCursed;
        ResetTimer();
    }

    void Update()
    {
        if (!IsActive) return;
        if (!rb.simulated || player.IsStunned) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        ResetTimer();

        Vector2 current = player.GravityDir;
        Vector2 next;
        do next = Directions[Random.Range(0, Directions.Length)];
        while (next == current);
        player.SetGravity(next);
    }

    void ResetTimer() => timer = Random.Range(minInterval, maxInterval);
}
