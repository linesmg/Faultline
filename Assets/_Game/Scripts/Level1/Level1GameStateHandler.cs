using Faultline.Core;
using Faultline.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Faultline.Level1
{
    [RequireComponent(typeof(AudioSource))]
    public class Level1GameStateHandler : MonoBehaviour
    {
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Level1ObjectiveManager objectiveManager;
        [SerializeField] private Image damageFlashImage;
        [SerializeField] private CanvasGroup gameOverGroup;
        [SerializeField] private TMP_Text gameOverText;
        [SerializeField] private float restartDelay = 2.2f;

        private AudioSource audioSource;
        private AudioClip hurtClip;
        private float flashAlpha;
        private bool isGameOver;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            hurtClip = GenerateHurtClip();
        }

        private void OnEnable()
        {
            if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (objectiveManager == null) objectiveManager = FindFirstObjectByType<Level1ObjectiveManager>();

            if (playerHealth != null)
            {
                playerHealth.OnDamaged += HandlePlayerDamaged;
                playerHealth.OnDied += HandlePlayerDied;
            }

            if (objectiveManager != null)
            {
                objectiveManager.OnFriendlyKilled += HandleFriendlyPenalty;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDamaged -= HandlePlayerDamaged;
                playerHealth.OnDied -= HandlePlayerDied;
            }

            if (objectiveManager != null)
            {
                objectiveManager.OnFriendlyKilled -= HandleFriendlyPenalty;
            }
        }

        private void Update()
        {
            if (flashAlpha > 0f && damageFlashImage != null)
            {
                flashAlpha = Mathf.Max(0f, flashAlpha - Time.deltaTime * 2.8f);
                Color c = damageFlashImage.color;
                c.a = flashAlpha;
                damageFlashImage.color = c;
            }
        }

        private void HandlePlayerDamaged(DamageInfo info)
        {
            if (isGameOver) return;

            flashAlpha = 0.45f;
            if (damageFlashImage != null)
            {
                damageFlashImage.color = new Color(0.88f, 0.12f, 0.16f, flashAlpha);
            }

            audioSource.pitch = Random.Range(0.92f, 1.08f);
            audioSource.PlayOneShot(hurtClip, 0.8f);
        }

        private void HandlePlayerDied()
        {
            TriggerGameOver("you died // mission failed");
        }

        private void HandleFriendlyPenalty(int friendlyKills, int totalPunishment)
        {
            TriggerGameOver("friendly killed // mission failed");
        }

        private void TriggerGameOver(string reason)
        {
            if (isGameOver) return;
            isGameOver = true;

            if (playerHealth != null && playerHealth.TryGetComponent(out RigidController rc))
            {
                rc.enabled = false;
            }

            if (gameOverGroup != null)
            {
                gameOverGroup.alpha = 1f;
            }

            if (gameOverText != null)
            {
                gameOverText.text = reason;
            }

            Invoke(nameof(ReloadScene), restartDelay);
        }

        private void ReloadScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private AudioClip GenerateHurtClip()
        {
            int sampleRate = 22050;
            int length = sampleRate / 9;
            float[] samples = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float env = Mathf.Pow(1f - t, 2.2f);
                float thud = Mathf.Sin(2f * Mathf.PI * 65f * (1f - t * 0.5f) * (i / (float)sampleRate));
                samples[i] = thud * env;
            }

            AudioClip clip = AudioClip.Create("PlayerHurt", length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
