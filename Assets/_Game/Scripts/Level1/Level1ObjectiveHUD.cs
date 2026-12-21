using Faultline.Level1;
using TMPro;
using UnityEngine;

namespace Faultline.UI
{
    public class Level1ObjectiveHUD : MonoBehaviour
    {
        [SerializeField] private Level1ObjectiveManager objectiveManager;
        [SerializeField] private TMP_Text objectiveText;

        private void OnEnable()
        {
            if (objectiveManager == null)
            {
                objectiveManager = FindFirstObjectByType<Level1ObjectiveManager>();
            }

            if (objectiveManager != null)
            {
                objectiveManager.OnEnemyProgressChanged += HandleProgress;
                objectiveManager.OnObjectiveFinished += HandleFinished;
                HandleProgress(0, 3);
            }
        }

        private void OnDisable()
        {
            if (objectiveManager != null)
            {
                objectiveManager.OnEnemyProgressChanged -= HandleProgress;
                objectiveManager.OnObjectiveFinished -= HandleFinished;
            }
        }

        private void HandleProgress(int killed, int required)
        {
            if (objectiveText == null) return;
            objectiveText.text = killed >= required
                ? "exit unlocked"
                : $"enemies: {killed} / {required}";
            objectiveText.color = killed >= required
                ? new Color(0.28f, 0.85f, 0.56f)
                : new Color(0.95f, 0.96f, 0.98f);
        }

        private void HandleFinished()
        {
            HandleProgress(3, 3);
        }
    }
}