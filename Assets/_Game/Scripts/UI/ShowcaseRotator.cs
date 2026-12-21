using UnityEngine;

namespace Faultline.UI
{
    public class ShowcaseRotator : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 28f;
        [SerializeField] private float hoverAmplitude = 0.08f;
        [SerializeField] private float hoverFrequency = 1.6f;

        private Vector3 startPosition;

        private void Start()
        {
            startPosition = transform.position;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);

            float newY = startPosition.y + Mathf.Sin(Time.time * hoverFrequency) * hoverAmplitude;
            transform.position = new Vector3(startPosition.x, newY, startPosition.z);
        }
    }
}
