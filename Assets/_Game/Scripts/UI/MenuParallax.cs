using UnityEngine;
using UnityEngine.InputSystem;

public class MenuParallax : MonoBehaviour
{
    [SerializeField] private float offsetMultiplier = 18f;
    [SerializeField] private float smoothTime = 0.25f;

    private RectTransform _rect;
    private Vector2 _startPos;
    private Vector2 _velocity;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
        _startPos = _rect.anchoredPosition;
    }

    private void Update()
    {
        if (Mouse.current == null || Screen.width <= 0 || Screen.height <= 0) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        float normX = (mousePos.x / Screen.width) - 0.5f;
        float normY = (mousePos.y / Screen.height) - 0.5f;

        Vector2 targetPos = _startPos - new Vector2(normX * offsetMultiplier, normY * offsetMultiplier);
        _rect.anchoredPosition = Vector2.SmoothDamp(_rect.anchoredPosition, targetPos, ref _velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
    }
}
