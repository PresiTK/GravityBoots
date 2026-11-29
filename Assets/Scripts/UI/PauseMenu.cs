using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] GameObject root;
    [SerializeField] GameObject pausePanel;
    [SerializeField] OptionsPanel options;
    [SerializeField] UnityEngine.UI.Button resumeButton;
    [SerializeField] UnityEngine.UI.Button optionsButton;
    [SerializeField] UnityEngine.UI.Button restartButton;
    [SerializeField] UnityEngine.UI.Button menuButton;

    void Awake()
    {
        resumeButton.onClick.AddListener(Resume);
        optionsButton.onClick.AddListener(OpenOptions);
        restartButton.onClick.AddListener(Restart);
        menuButton.onClick.AddListener(GoToMenu);
        UiSounds.HookButtons(gameObject);
        root.SetActive(false);
        options.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (GamePause.IsPaused) GamePause.Set(false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

        if (!GamePause.IsPaused) Pause();
        else if (options.IsOpen) options.Close();
        else Resume();
    }

    void Pause()
    {
        GamePause.Set(true);
        root.SetActive(true);
        pausePanel.SetActive(true);
        Select(resumeButton.gameObject);
    }

    void Resume()
    {
        root.SetActive(false);
        GamePause.Set(false);
    }

    void OpenOptions()
    {
        pausePanel.SetActive(false);
        options.Open(() =>
        {
            pausePanel.SetActive(true);
            Select(optionsButton.gameObject);
        });
    }

    void Restart() => LevelFlow.Restart();

    void GoToMenu()
    {
        GamePause.Set(false);
        SceneManager.LoadScene(MainMenu.SceneName);
    }

    static void Select(GameObject go)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
    }
}
