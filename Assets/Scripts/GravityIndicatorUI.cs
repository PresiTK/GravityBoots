using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class GravityIndicatorUI : MonoBehaviour
{
    [SerializeField] GravityPlayer player;
    [SerializeField] Canvas canvas;
    [Tooltip("Contenedor que gira: tamaño de la diagonal de la pantalla para cubrirla siempre al rotar.")]
    [SerializeField] RectTransform rotating;
    [SerializeField] UnityEngine.UI.RawImage chevrons;

    [Header("Tiempos (s)")]
    [SerializeField] float fadeInTime = 0.08f;
    [SerializeField] float rotateTime = 0.35f;
    [SerializeField] float holdTime = 0.45f;
    [SerializeField] float fadeOutTime = 0.4f;

    [Header("Aspecto")]
    [Tooltip("Opacidad máxima de toda la interfaz: baja para ver mejor el juego debajo.")]
    [SerializeField, Range(0f, 1f)] float maxAlpha = 0.45f;
    [Tooltip("Tamaño de cada baldosa de chevrones en unidades del canvas (32 texels → 8 unidades por texel).")]
    [SerializeField] float chevronTileSize = 256f;
    [Tooltip("Baldosas por segundo que avanzan los chevrones hacia la gravedad.")]
    [SerializeField] float chevronScrollSpeed = 1.25f;

    CanvasGroup group;
    RectTransform canvasRect;
    float startAngle;
    float targetAngle;
    float timer;
    float scroll;
    bool visible;

    float TotalTime => rotateTime + holdTime + fadeOutTime;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        canvasRect = canvas != null ? (RectTransform)canvas.transform : (RectTransform)transform;
        if (canvas != null) canvas.enabled = false;
    }

    void Start()
    {
        if (player != null) SetAngle(GravityAngle(player.GravityDir));
    }

    void OnEnable()
    {
        if (player != null) player.GravityChanged += OnGravityChanged;
    }

    void OnDisable()
    {
        if (player != null) player.GravityChanged -= OnGravityChanged;
    }

    void OnGravityChanged()
    {
        startAngle = rotating.localEulerAngles.z;
        targetAngle = GravityAngle(player.GravityDir);
        timer = 0f;
        visible = true;
        if (canvas != null) canvas.enabled = true;
    }

    void Update()
    {
        if (!visible) return;
        timer += Time.deltaTime;

        Vector2 screen = canvasRect.rect.size;
        float diagonal = screen.magnitude;
        rotating.sizeDelta = new Vector2(diagonal, diagonal);

        float tiles = diagonal / Mathf.Max(1f, chevronTileSize);
        scroll = Mathf.Repeat(scroll + chevronScrollSpeed * Time.deltaTime, 1f);
        chevrons.uvRect = new Rect(0f, scroll, tiles, tiles);

        float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, rotateTime));
        SetAngle(Mathf.LerpUnclamped(startAngle, startAngle + Mathf.DeltaAngle(startAngle, targetAngle), EaseOutBack(t)));

        float alpha = Mathf.Clamp01(timer / Mathf.Max(0.01f, fadeInTime));
        float fadeStart = rotateTime + holdTime;
        if (timer > fadeStart) alpha = 1f - Mathf.Clamp01((timer - fadeStart) / Mathf.Max(0.01f, fadeOutTime));
        group.alpha = alpha * maxAlpha;

        if (timer >= TotalTime)
        {
            visible = false;
            group.alpha = 0f;
            SetAngle(targetAngle);
            if (canvas != null) canvas.enabled = false;
        }
    }

    void SetAngle(float angle) => rotating.localRotation = Quaternion.Euler(0f, 0f, angle);

    static float GravityAngle(Vector2 gravity) => Vector2.SignedAngle(Vector2.down, gravity);

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
}
