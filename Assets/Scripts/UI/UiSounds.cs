using UnityEngine;

public static class UiSounds
{
    public static void HookButtons(GameObject root)
    {
        foreach (var button in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            button.onClick.AddListener(() => AudioManager.PlaySfx(Sfx.UiClick));
    }
}
