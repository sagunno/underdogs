using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Volume sliders for the settings menu (title screen now, pause menu later!!!)
// the sliders show 0 to 100 and the AudioManager keeps 0 to 1
public class SettingsMenu : MonoBehaviour
{
    [Header("Music")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TMP_Text musicValueText;

    [Header("Sound effects")]
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private TMP_Text sfxValueText;
    [Tooltip("Plays when the player lets go of the sound effects slider so they can hear the level")]
    [SerializeField] private string sfxPreviewId = "textboxclick";

    private void Awake()
    {
        Prepare(musicSlider);
        Prepare(sfxSlider);
        AddReleaseSound(sfxSlider);
    }

    // whole numbers 0 to 100 so the number text is just the slider value
    private static void Prepare(Slider slider)
    {
        if (slider == null)
            return;

        slider.minValue = 0f;
        slider.maxValue = 100f;
        slider.wholeNumbers = true;
    }

    // plays the preview sound when the mouse button comes up on the slider
    private void AddReleaseSound(Slider slider)
    {
        if (slider == null)
            return;

        EventTrigger trigger = slider.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = slider.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        entry.callback.AddListener(_ => PlayPreview());
        trigger.triggers.Add(entry);
    }

    // every time the menu opens, the sliders start at whatever the AudioManager is currently using
    private void OnEnable()
    {
        AudioManager manager = AudioManager.Instance;
        if (manager != null)
        {
            Show(musicSlider, musicValueText, manager.musicVolume);
            Show(sfxSlider, sfxValueText, manager.sfxVolume);
        }

        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(OnMusicChanged);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
    }

    private void OnDisable()
    {
        if (musicSlider != null)
            musicSlider.onValueChanged.RemoveListener(OnMusicChanged);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
    }

    // moves the slider without calling OnMusicChanged / OnSfxChanged
    private static void Show(Slider slider, TMP_Text text, float volume)
    {
        if (slider == null)
            return;

        slider.SetValueWithoutNotify(Mathf.Round(volume * 100f));
        SetText(text, slider.value);
    }

    private void OnMusicChanged(float value)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetMusicVolume(value / 100f);

        SetText(musicValueText, value);
    }

    private void OnSfxChanged(float value)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetSfxVolume(value / 100f);

        SetText(sfxValueText, value);
    }

    private void PlayPreview()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(sfxPreviewId);
    }

    private static void SetText(TMP_Text text, float value)
    {
        if (text != null)
            text.text = Mathf.RoundToInt(value).ToString();
    }
}
