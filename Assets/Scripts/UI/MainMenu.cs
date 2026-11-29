using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public const string SceneName = "MainMenu";
    public const string GameSceneName = "GravityLevel";

    [SerializeField] GameObject mainPanel;
    [SerializeField] OptionsPanel options;
    [SerializeField] UnityEngine.UI.Button playButton;
    [SerializeField] UnityEngine.UI.Button optionsButton;
    [SerializeField] UnityEngine.UI.Button quitButton;

    void Awake()
    {
        GamePause.Set(false);
        playButton.onClick.AddListener(Play);
        optionsButton.onClick.AddListener(OpenOptions);
        quitButton.onClick.AddListener(Quit);
        UiSounds.HookButtons(gameObject);
        options.gameObject.SetActive(false);
    }

    void Start() => Select(playButton.gameObject);

    void Play() => SceneManager.LoadScene(GameSceneName);

    void OpenOptions()
    {
        mainPanel.SetActive(false);
        options.Open(() =>
        {
            mainPanel.SetActive(true);
            Select(optionsButton.gameObject);
        });
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static void Select(GameObject go)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
    }
}
