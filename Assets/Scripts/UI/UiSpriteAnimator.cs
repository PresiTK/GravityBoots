using UnityEngine;

[RequireComponent(typeof(UnityEngine.UI.Image))]
public class UiSpriteAnimator : MonoBehaviour
{
    [SerializeField] Sprite[] frames;
    [SerializeField] float fps = 6f;

    UnityEngine.UI.Image image;

    void Awake() => image = GetComponent<UnityEngine.UI.Image>();

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        image.sprite = frames[Mathf.FloorToInt(Time.unscaledTime * fps) % frames.Length];
    }
}
