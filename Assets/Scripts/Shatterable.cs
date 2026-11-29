using UnityEngine;

public class Shatterable : MonoBehaviour
{
    [SerializeField] float fragmentImpulse = 3f;
    [SerializeField, Range(0f, 1f)] float inheritImpactVelocity = 0.4f;
    [SerializeField] float fragmentTorque = 2f;
    [Tooltip("Segundos hasta destruir los fragmentos. <= 0: no se destruyen y se pueden recomponer con Restore().")]
    [SerializeField] float fragmentLifetime = 4f;

    struct FragmentPose
    {
        public Transform parent;
        public Vector3 localPosition;
        public Quaternion localRotation;
    }

    Rigidbody2D[] fragments;
    FragmentPose[] poses;

    public bool IsBroken { get; private set; }

    void Awake()
    {
        var ownBody = GetComponent<Rigidbody2D>();
        var all = GetComponentsInChildren<Rigidbody2D>(true);
        int count = 0;
        foreach (var rb in all)
            if (rb != ownBody) count++;

        fragments = new Rigidbody2D[count];
        poses = new FragmentPose[count];
        int i = 0;
        foreach (var rb in all)
        {
            if (rb == ownBody) continue;
            fragments[i] = rb;
            poses[i] = new FragmentPose
            {
                parent = rb.transform.parent,
                localPosition = rb.transform.localPosition,
                localRotation = rb.transform.localRotation,
            };
            rb.gameObject.SetActive(false);
            i++;
        }
    }

    public void Break(Vector2 impactVelocity, Vector2 impactPoint)
    {
        if (IsBroken) return;
        IsBroken = true;

        foreach (var f in fragments)
        {
            if (f == null) continue;
            f.transform.SetParent(null, true);
            f.gameObject.SetActive(true);
            f.bodyType = RigidbodyType2D.Dynamic;
            f.linearVelocity = Vector2.zero;
            f.angularVelocity = 0f;

            Vector2 away = (f.position - impactPoint).normalized;
            f.AddForce(away * fragmentImpulse + impactVelocity * inheritImpactVelocity * f.mass, ForceMode2D.Impulse);
            f.AddTorque(Random.Range(-fragmentTorque, fragmentTorque), ForceMode2D.Impulse);
            if (fragmentLifetime > 0f)
                Destroy(f.gameObject, fragmentLifetime + Random.Range(0f, 1f));
        }
    }

    public void Restore()
    {
        for (int i = 0; i < fragments.Length; i++)
        {
            var f = fragments[i];
            if (f == null) continue;
            f.gameObject.SetActive(false);
            f.transform.SetParent(poses[i].parent, false);
            f.transform.localPosition = poses[i].localPosition;
            f.transform.localRotation = poses[i].localRotation;
        }
        IsBroken = false;
    }
}
