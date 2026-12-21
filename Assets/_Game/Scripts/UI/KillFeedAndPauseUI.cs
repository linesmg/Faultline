using Faultline.Core;
using Faultline.Level1;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Faultline.UI
{
    public class KillFeedAndPauseUI : MonoBehaviour
    {
        [Header("Kill Feed")]
        [SerializeField] private CanvasGroup killFeedGroup;
        [SerializeField] private TMP_Text killFeedText;
        [SerializeField] private float feedDuration = 3.5f;

        [Header("Pause Menu")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeBtn;
        [SerializeField] private Button restartBtn;
        [SerializeField] private Button menuBtn;

        private LevelActorMarker[] actors;
        private float feedTimer;
        private bool isPaused;

        private void OnEnable()
        {
            actors = FindObjectsByType<LevelActorMarker>(FindObjectsSortMode.None);
            foreach (LevelActorMarker actor in actors)
            {
                if (actor != null) actor.OnDied += HandleActorDied;
            }

            if (resumeBtn != null) resumeBtn.onClick.AddListener(TogglePause);
            if (restartBtn != null) restartBtn.onClick.AddListener(RestartScene);
            if (menuBtn != null) menuBtn.onClick.AddListener(LoadMainMenu);

            if (pausePanel != null) pausePanel.SetActive(false);
            if (killFeedGroup != null) killFeedGroup.alpha = 0f;
        }

        private void OnDisable()
        {
            if (actors != null)
            {
                foreach (LevelActorMarker actor in actors)
                {
                    if (actor != null) actor.OnDied -= HandleActorDied;
                }
            }

            if (resumeBtn != null) resumeBtn.onClick.RemoveListener(TogglePause);
            if (restartBtn != null) restartBtn.onClick.RemoveListener(RestartScene);
            if (menuBtn != null) menuBtn.onClick.RemoveListener(LoadMainMenu);
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
            }

            if (feedTimer > 0f && killFeedGroup != null)
            {
                feedTimer -= Time.deltaTime;
                killFeedGroup.alpha = Mathf.Clamp01(feedTimer * 1.5f);
            }
        }

        private void HandleActorDied(LevelActorMarker deadActor)
        {
            if (killFeedText == null || killFeedGroup == null) return;

            bool isEnemy = deadActor.Alignment == ActorAlignment.Enemy;
            string victimColor = isEnemy ? "#FF4D4D" : "#3BE38C";
            string victimName = isEnemy ? "enemy" : "friendly";

            killFeedText.text = $"you  <color=#8E96A4>eliminated</color>  <color={victimColor}>{victimName}</color>";
            feedTimer = feedDuration;
            killFeedGroup.alpha = 1f;
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            if (pausePanel != null) pausePanel.SetActive(isPaused);

            Time.timeScale = isPaused ? 0f : 1f;
            Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isPaused;
        }

        private void RestartScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void LoadMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
