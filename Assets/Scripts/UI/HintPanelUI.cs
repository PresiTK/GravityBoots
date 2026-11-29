using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class HintPanelUI : MonoBehaviour
{
    public static HintPanelUI Instance { get; private set; }

    [SerializeField] RectTransform panel;
    [SerializeField] TMPro.TextMeshProUGUI title;
    [SerializeField] TMPro.TextMeshProUGUI body;
    [SerializeField] float fadeSpeed = 6f;
    [SerializeField] float slideDistance = 30f;

    CanvasGroup group;
    Vector2 restPosition;
    float visibility;
    bool wanted;

    void Awake()
    {
        Instance = this;
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        restPosition = panel.anchoredPosition;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Show(string heading, string text)
    {
        title.text = heading;
        body.text = text;
        wanted = true;
    }

    public void Hide() => wanted = false;

    void Update()
    {
        float target = wanted && !GamePause.IsPaused ? 1f : 0f;
        visibility = Mathf.MoveTowards(visibility, target, fadeSpeed * Time.unscaledDeltaTime);
        float eased = visibility * visibility * (3f - 2f * visibility);
        group.alpha = eased;
        panel.anchoredPosition = restPosition + Vector2.down * slideDistance * (1f - eased);
    }
}
