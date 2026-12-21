using Faultline.Network;
using TMPro;
using UnityEngine;

namespace Faultline.UI
{
    public class Match1v1HUD : MonoBehaviour
    {
        [SerializeField] private Match1v1Manager matchManager;
        [SerializeField] private TMP_Text redScoreText;
        [SerializeField] private TMP_Text blueScoreText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text statusText;

        private void Update()
        {
            if (matchManager == null)
            {
                matchManager = (Match1v1Manager)FindFirstObjectByType(typeof(Match1v1Manager));
                if (matchManager == null) return;
            }

            if (redScoreText != null) redScoreText.text = matchManager.RedScore.ToString();
            if (blueScoreText != null) blueScoreText.text = matchManager.BlueScore.ToString();

            if (timerText != null)
            {
                int totalSec = Mathf.Max(0, Mathf.CeilToInt(matchManager.PhaseTimer));
                timerText.text = $"{totalSec / 60:00}:{totalSec % 60:00}";
            }

            if (statusText != null)
            {
                string msg = matchManager.StatusMessage;
                statusText.enabled = !string.IsNullOrEmpty(msg);
                statusText.text = msg;
            }
        }
    }
}
