using Faultline.Core;
using TMPro;
using UnityEngine;

namespace Faultline.UI
{
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedTMPText : MonoBehaviour
    {
        [SerializeField] private string localizationKey;

        private TMP_Text label;

        private void Awake()
        {
            label = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= Refresh;
        }

        public void SetKey(string key)
        {
            localizationKey = key;
            Refresh();
        }

        public void Refresh()
        {
            if (label != null && !string.IsNullOrEmpty(localizationKey))
            {
                label.text = LocalizationManager.Get(localizationKey);
            }
        }
    }
}
