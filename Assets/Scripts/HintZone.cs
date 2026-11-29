using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class HintZone : MonoBehaviour
{
    [SerializeField] string title;
    [SerializeField, TextArea(2, 6)] string text;

    static HintZone active;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<GravityPlayer>() == null) return;
        active = this;
        if (HintPanelUI.Instance != null) HintPanelUI.Instance.Show(title, text);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (active != this || other.GetComponent<GravityPlayer>() == null) return;
        active = null;
        if (HintPanelUI.Instance != null) HintPanelUI.Instance.Hide();
    }

    void OnDisable()
    {
        if (active != this) return;
        active = null;
        if (HintPanelUI.Instance != null) HintPanelUI.Instance.Hide();
    }

    void OnGUI()
    {
        if (HintPanelUI.Instance != null || active != this || string.IsNullOrEmpty(text) || GamePause.IsPaused) return;
        var style = new GUIStyle(GUI.skin.box) { fontSize = 18, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        float w = Mathf.Min(720f, Screen.width - 40f);
        GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height - 110f, w, 90f), text, style);
    }
}
