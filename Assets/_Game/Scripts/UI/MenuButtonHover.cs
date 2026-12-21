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
    [SerializeField] private float hoverOffsetX = 14f;
    [SerializeField] private float textSpeed = 14f;
    [SerializeField] private float markerSmoothTime = 0.08f;

    private RectTransform _labelRect;
    private Vector2 _startPos;
    private Vector2 _targetPos;
    private Color _targetColor;
    private bool _initialized;

    private static MenuButtonHover _driverButton;
    private static float _targetMarkerY;
    private static float _markerVelocityY;

    private void Awake()
    {
        if (label == null)
            label = GetComponentInChildren<TMP_Text>();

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

    private void Start()
    {
        if (isDefaultButton && hoverMarker != null)
        {
            _driverButton = this;
            _targetMarkerY = transform.position.y;

            Vector3 startMarkerPos = hoverMarker.position;
            startMarkerPos.y = _targetMarkerY;
            hoverMarker.position = startMarkerPos;
        }
    }

    private void Update()
    {
        if (!_initialized) return;

        float dt = Time.unscaledDeltaTime * textSpeed;
        _labelRect.anchoredPosition = Vector2.Lerp(_labelRect.anchoredPosition, _targetPos, dt);
        label.color = Color.Lerp(label.color, _targetColor, dt);

        if (_driverButton == this && hoverMarker != null)
        {
            Vector3 pos = hoverMarker.position;
            pos.y = Mathf.SmoothDamp(pos.y, _targetMarkerY, ref _markerVelocityY, markerSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            hoverMarker.position = pos;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_initialized) return;

        _targetPos = _startPos + new Vector2(hoverOffsetX, 0f);
        _targetColor = hoverColor;
        _targetMarkerY = transform.position.y;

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

    private void OnDestroy()
    {
        if (_driverButton == this)
            _driverButton = null;
    }
}
