using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class LevelFlow : MonoBehaviour
{
    [SerializeField] ReviveMinigame reviveMinigame;

    float startTime;
    float completedTime = -1f;

    public bool IsCompleted => completedTime >= 0f;

    void Start()
    {
        startTime = Time.time;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || GamePause.IsPaused) return;
        bool inMinigame = reviveMinigame != null && reviveMinigame.IsRunning;
        if (kb.rKey.wasPressedThisFrame && !inMinigame) Restart();
    }

    public void Complete()
    {
        if (IsCompleted) return;
        completedTime = Time.time - startTime;
    }

    public static void Restart()
    {
        GamePause.Set(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnGUI()
    {
        if (GamePause.IsPaused || !IsCompleted) return;

        var style = new GUIStyle(GUI.skin.box) { fontSize = 32, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        GUI.Box(new Rect(Screen.width / 2f - 260, Screen.height / 2f - 70, 520, 140),
            $"¡NIVEL COMPLETADO!\nTiempo: {completedTime:0.0}s\nR para jugar otra vez · Esc: menú", style);
    }
}
