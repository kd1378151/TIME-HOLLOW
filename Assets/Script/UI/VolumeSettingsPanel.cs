using TimeHollow.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TimeHollow.UI
{
    public sealed class VolumeSettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider soundEffectsSlider;
        [SerializeField] private TMP_Text masterValue;
        [SerializeField] private TMP_Text musicValue;
        [SerializeField] private TMP_Text soundEffectsValue;

        private GameAudio gameAudio;
        private Image masterFill;
        private Image musicFill;
        private Image soundEffectsFill;
        private bool started;

        private void Start()
        {
            started = true;
            Bind();
        }

        private void OnEnable()
        {
            if (started)
                Bind();
        }

        private void Bind()
        {
            SetupSliderFill(masterSlider, ref masterFill);
            SetupSliderFill(musicSlider, ref musicFill);
            SetupSliderFill(soundEffectsSlider, ref soundEffectsFill);

            gameAudio = GameAudio.Instance;
            if (gameAudio == null)
                return;

            masterSlider.SetValueWithoutNotify(gameAudio.MasterVolume);
            musicSlider.SetValueWithoutNotify(gameAudio.MusicVolume);
            UpdateSliderFill(masterSlider, masterFill);
            UpdateSliderFill(musicSlider, musicFill);
            ShowPercent(masterValue, gameAudio.MasterVolume);
            ShowPercent(musicValue, gameAudio.MusicVolume);
            masterSlider.onValueChanged.AddListener(SetMaster);
            musicSlider.onValueChanged.AddListener(SetMusic);
            if (soundEffectsSlider != null && soundEffectsValue != null)
            {
                soundEffectsSlider.SetValueWithoutNotify(gameAudio.SoundEffectsVolume);
                UpdateSliderFill(soundEffectsSlider, soundEffectsFill);
                ShowPercent(soundEffectsValue, gameAudio.SoundEffectsVolume);
                soundEffectsSlider.onValueChanged.AddListener(SetSoundEffects);
            }
        }

        private void OnDisable()
        {
            masterSlider.onValueChanged.RemoveListener(SetMaster);
            musicSlider.onValueChanged.RemoveListener(SetMusic);
            if (soundEffectsSlider != null)
                soundEffectsSlider.onValueChanged.RemoveListener(SetSoundEffects);
            if (gameAudio != null)
                gameAudio.SaveVolumes();
            gameAudio = null;
        }

        private void SetMaster(float value)
        {
            if (gameAudio != null)
            {
                gameAudio.SetMasterVolume(value);
                ShowPercent(masterValue, gameAudio.MasterVolume);
            }
            UpdateSliderFill(masterSlider, masterFill);
        }

        private void SetMusic(float value)
        {
            if (gameAudio != null)
            {
                gameAudio.SetMusicVolume(value);
                ShowPercent(musicValue, gameAudio.MusicVolume);
            }
            UpdateSliderFill(musicSlider, musicFill);
        }

        private void SetSoundEffects(float value)
        {
            if (gameAudio != null)
            {
                gameAudio.SetSoundEffectsVolume(value);
                ShowPercent(soundEffectsValue, gameAudio.SoundEffectsVolume);
            }
            UpdateSliderFill(soundEffectsSlider, soundEffectsFill);
        }

        private static void SetupSliderFill(Slider slider, ref Image fill)
        {
            if (slider == null)
                return;

            if (fill == null && slider.fillRect != null)
                fill = slider.fillRect.GetComponent<Image>();
            if (fill == null)
                return;

            RectTransform fillArea = fill.rectTransform.parent as RectTransform;
            if (fillArea != null)
            {
                fillArea.anchorMin = new Vector2(0f, 0.25f);
                fillArea.anchorMax = new Vector2(1f, 0.75f);
                fillArea.anchoredPosition = Vector2.zero;
                fillArea.sizeDelta = new Vector2(0f, -6f);
            }

            Image background = slider.transform.Find("Background")?.GetComponent<Image>();
            if (background != null)
                background.type = Image.Type.Sliced;

            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fillRect.sizeDelta = Vector2.zero;

            fill.type = Image.Type.Sliced;
            fill.raycastTarget = false;

            // Slider標準のFillRect縮小で細い水色部分がつまみに隠れないよう、描画を別管理する。
            slider.fillRect = null;
            UpdateSliderFill(slider, fill);
        }

        private static void UpdateSliderFill(Slider slider, Image fill)
        {
            if (slider == null || fill == null)
                return;

            float normalized = Mathf.InverseLerp(slider.minValue, slider.maxValue, slider.value);
            if (normalized <= 0f)
            {
                fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 0f);
                return;
            }

            RectTransform fillArea = fill.rectTransform.parent as RectTransform;
            RectTransform handleArea = slider.handleRect != null
                ? slider.handleRect.parent as RectTransform
                : null;
            float fillWidth = fillArea != null ? fillArea.rect.width : 0f;
            if (fillArea == null || handleArea == null || fillWidth <= 0f)
            {
                fill.rectTransform.SetSizeWithCurrentAnchors(
                    RectTransform.Axis.Horizontal,
                    fillWidth * normalized);
                return;
            }

            float handleRight = fillArea.InverseTransformPoint(
                slider.handleRect.TransformPoint(new Vector3(slider.handleRect.rect.xMax, 0f, 0f))).x;
            float fillStart = fillArea.rect.xMin;
            float width = Mathf.Clamp(handleRight - fillStart, 0f, fillWidth);
            fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        private static void ShowPercent(TMP_Text label, float value) =>
            label.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
}
