using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LevelGoal : MonoBehaviour
{
    [SerializeField] LevelFlow levelFlow;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<GravityPlayer>() == null) return;
        if (levelFlow != null) levelFlow.Complete();
    }
}
