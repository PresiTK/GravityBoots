using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class OptionsPanel : MonoBehaviour
{
    [SerializeField] UnityEngine.UI.Slider masterSlider;
    [SerializeField] UnityEngine.UI.Slider musicSlider;
    [SerializeField] UnityEngine.UI.Slider sfxSlider;
    [SerializeField] TMPro.TextMeshProUGUI masterValue;
    [SerializeField] TMPro.TextMeshProUGUI musicValue;
    [SerializeField] TMPro.TextMeshProUGUI sfxValue;
    [SerializeField] UnityEngine.UI.Button backButton;

    Action onBack;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        Bind(masterSlider, masterValue, VolumeChannel.Master);
        Bind(musicSlider, musicValue, VolumeChannel.Music);
        Bind(sfxSlider, sfxValue, VolumeChannel.Sfx);
        if (backButton != null) backButton.onClick.AddListener(Close);
    }

    void Bind(UnityEngine.UI.Slider slider, TMPro.TextMeshProUGUI label, VolumeChannel channel)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.AddListener(v =>
        {
            AudioManager.SetVolume(channel, v);
            if (label != null) label.text = Mathf.RoundToInt(v * 100f) + "%";
            if (channel == VolumeChannel.Sfx || channel == VolumeChannel.Master) AudioManager.PlaySfx(Sfx.UiClick, 0.6f);
        });
    }

    public void Open(Action back)
    {
        onBack = back;
        gameObject.SetActive(true);
        Refresh(masterSlider, masterValue, VolumeChannel.Master);
        Refresh(musicSlider, musicValue, VolumeChannel.Music);
        Refresh(sfxSlider, sfxValue, VolumeChannel.Sfx);
        if (masterSlider != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(masterSlider.gameObject);
    }

    static void Refresh(UnityEngine.UI.Slider slider, TMPro.TextMeshProUGUI label, VolumeChannel channel)
    {
        if (slider == null) return;
        float v = AudioManager.GetVolume(channel);
        slider.SetValueWithoutNotify(v);
        if (label != null) label.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    public void Close()
    {
        AudioManager.SaveVolumes();
        gameObject.SetActive(false);
        var back = onBack;
        onBack = null;
        back?.Invoke();
    }
}
