using Faultline.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Faultline.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Main Buttons")]
        [SerializeField] private Button playSingleplayerBtn;
        [SerializeField] private Button playMultiplayerBtn;
        [SerializeField] private Button settingsBtn;
        [SerializeField] private Button quitBtn;

        [Header("Settings Controls")]
        [SerializeField] private Slider mouseSensSlider;
        [SerializeField] private TMP_Text mouseSensValueText;
        [SerializeField] private Slider touchSensSlider;
        [SerializeField] private TMP_Text touchSensValueText;
        [SerializeField] private Button fpsToggleBtn;
        [SerializeField] private TMP_Text fpsValueText;
        [SerializeField] private Button langToggleBtn;
        [SerializeField] private TMP_Text langValueText;
        [SerializeField] private Button backBtn;

        [Header("Scene Names")]
        [SerializeField] private string singleplayerSceneName = "Level1";
        [SerializeField] private string multiplayerSceneName = "SampleScene";

        private readonly int[] fpsOptions = { 30, 60, 120 };
        private int fpsIndex = 1;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            LoadSavedSettings();
            BindEvents();
            ShowMainPanel();
        }

        private void LoadSavedSettings()
        {
            float mouseSens = PlayerPrefs.GetFloat("Pref_MouseSens", 0.05f);
            float touchSens = PlayerPrefs.GetFloat("Pref_TouchSens", 0.15f);
            int savedFps = PlayerPrefs.GetInt("Pref_TargetFPS", 60);

            if (InputReader.Instance != null)
            {
                InputReader.Instance.MouseSensitivity = mouseSens;
                InputReader.Instance.TouchSensitivity = touchSens;
            }

            if (mouseSensSlider != null) mouseSensSlider.value = mouseSens;
            if (touchSensSlider != null) touchSensSlider.value = touchSens;

            for (int i = 0; i < fpsOptions.Length; i++)
            {
                if (fpsOptions[i] == savedFps) fpsIndex = i;
            }
            ApplyFPS(fpsOptions[fpsIndex]);

            UpdateSettingsLabels();
        }

        private void BindEvents()
        {
            if (playSingleplayerBtn != null) playSingleplayerBtn.onClick.AddListener(() => SceneManager.LoadScene(singleplayerSceneName));
            if (playMultiplayerBtn != null) playMultiplayerBtn.onClick.AddListener(() => SceneManager.LoadScene(multiplayerSceneName));
            if (settingsBtn != null) settingsBtn.onClick.AddListener(ShowSettingsPanel);
            if (quitBtn != null) quitBtn.onClick.AddListener(Application.Quit);
            if (backBtn != null) backBtn.onClick.AddListener(ShowMainPanel);

            if (mouseSensSlider != null) mouseSensSlider.onValueChanged.AddListener(OnMouseSensChanged);
            if (touchSensSlider != null) touchSensSlider.onValueChanged.AddListener(OnTouchSensChanged);
            if (fpsToggleBtn != null) fpsToggleBtn.onClick.AddListener(CycleFPS);
            if (langToggleBtn != null) langToggleBtn.onClick.AddListener(ToggleLanguage);
        }

        private void OnMouseSensChanged(float val)
        {
            PlayerPrefs.SetFloat("Pref_MouseSens", val);
            if (InputReader.Instance != null) InputReader.Instance.MouseSensitivity = val;
            UpdateSettingsLabels();
        }

        private void OnTouchSensChanged(float val)
        {
            PlayerPrefs.SetFloat("Pref_TouchSens", val);
            if (InputReader.Instance != null) InputReader.Instance.TouchSensitivity = val;
            UpdateSettingsLabels();
        }

        private void CycleFPS()
        {
            fpsIndex = (fpsIndex + 1) % fpsOptions.Length;
            int newFps = fpsOptions[fpsIndex];
            PlayerPrefs.SetInt("Pref_TargetFPS", newFps);
            ApplyFPS(newFps);
            UpdateSettingsLabels();
        }

        private void ApplyFPS(int fps)
        {
            Application.targetFrameRate = fps;
        }

        private void ToggleLanguage()
        {
            GameLanguage next = LocalizationManager.CurrentLanguage == GameLanguage.EN ? GameLanguage.RU : GameLanguage.EN;
            LocalizationManager.SetLanguage(next);
            UpdateSettingsLabels();
        }

        private void UpdateSettingsLabels()
        {
            if (mouseSensValueText != null && mouseSensSlider != null)
                mouseSensValueText.text = mouseSensSlider.value.ToString("F2");

            if (touchSensValueText != null && touchSensSlider != null)
                touchSensValueText.text = touchSensSlider.value.ToString("F2");

            if (fpsValueText != null)
                fpsValueText.text = fpsOptions[fpsIndex].ToString();

            if (langValueText != null)
                langValueText.text = LocalizationManager.CurrentLanguage.ToString();
        }

        private void ShowMainPanel()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void ShowSettingsPanel()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }
    }
}
