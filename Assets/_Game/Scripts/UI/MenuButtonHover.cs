using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Links")]
    [SerializeField] private TMP_Text label;
    [SerializeField] private RectTransform hoverMarker;
    [SerializeField] private bool isDefaultButton;

    [Header("Audio")]
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip hoverClip;
    [SerializeField] private AudioClip clickClip;
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 0.25f;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.5f;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color32(148, 163, 184, 255); // #94A3B8
    [SerializeField] private Color hoverColor = new Color32(56, 189, 248, 255);   // #38BDF8

    [Header("Animation")]
    [SerializeField] private float hoverOffsetX = 10f;
    [SerializeField] private float textSpeed = 14f;

    private RectTransform _labelRect;
    private Vector2 _startPos;
    private Vector2 _targetPos;
    private Color _targetColor;
    private bool _initialized;

    private IEnumerator Start()
    {
        if (label == null)
            label = GetComponentInChildren<TMP_Text>();

        // Ждём 1 кадр, чтобы HorizontalLayoutGroup и CanvasScaler точно расставили кнопки
        yield return null;

        if (label != null)
        {
            _labelRect = label.rectTransform;
            _startPos = _labelRect.anchoredPosition;
            _targetPos = _startPos;
            _targetColor = normalColor;
            label.color = normalColor;
            _initialized = true;
        }
    }

    private void Update()
    {
        if (!_initialized) return;

        float dt = Time.unscaledDeltaTime * textSpeed;
        _labelRect.anchoredPosition = Vector2.Lerp(_labelRect.anchoredPosition, _targetPos, dt);
        label.color = Color.Lerp(label.color, _targetColor, dt);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_initialized) return;

        _targetPos = _startPos + new Vector2(hoverOffsetX, 0f);
        _targetColor = hoverColor;

        if (uiAudioSource != null && hoverClip != null)
            uiAudioSource.PlayOneShot(hoverClip, hoverVolume);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (uiAudioSource != null && clickClip != null)
            uiAudioSource.PlayOneShot(clickClip, clickVolume);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!_initialized) return;

        _targetPos = _startPos;
        _targetColor = normalColor;
    }

    private void OnDisable()
    {
        if (!_initialized) return;

        _labelRect.anchoredPosition = _startPos;
        label.color = normalColor;
        _targetPos = _startPos;
        _targetColor = normalColor;
    }
}
