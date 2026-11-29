using UnityEngine;

[RequireComponent(typeof(Shatterable))]
public class BreakableGlass : MonoBehaviour
{
    Shatterable shatterable;

    public bool IsBroken => shatterable.IsBroken;

    void Awake()
    {
        shatterable = GetComponent<Shatterable>();
    }

    public void Break(Vector2 impactVelocity, Vector2 impactPoint)
    {
        if (shatterable.IsBroken) return;

        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        foreach (var r in GetComponents<SpriteRenderer>()) r.enabled = false;

        shatterable.Break(impactVelocity, impactPoint);
        AudioManager.PlaySfx(Sfx.GlassBreak);
        Destroy(gameObject);
    }
}
