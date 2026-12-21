using UnityEngine;
using UnityEngine.Events;

namespace Faultline.Level1
{
    [RequireComponent(typeof(BoxCollider))]
    public class LevelDoor : MonoBehaviour
    {
        [Header("Door Settings")]
        [SerializeField] private Transform doorPanel;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 2.55f, 0f);
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private bool startLocked = false;
        [SerializeField] private bool openOnPlayerTrigger = true;
        [SerializeField] private bool closeOnPlayerExit = true;
        [SerializeField] private string playerTag = "Player";

        [Header("Materials (Optional)")]
        [SerializeField] private Renderer panelRenderer;
        [SerializeField] private Material unlockedMaterial;
        [SerializeField] private Material lockedMaterial;

        [Header("Events")]
        public UnityEvent onOpened;
        public UnityEvent onClosed;
        public UnityEvent onUnlocked;
        public UnityEvent onLockedAttempt;

        public bool IsLocked => isLocked;
        public bool IsOpen => isOpen;

        private bool isLocked;
        private bool isOpen;
        private int playersInsideCount;
        private Vector3 closedLocalPos;
        private Vector3 openLocalPos;

        private void Awake()
        {
            isLocked = startLocked;

            BoxCollider trigger = GetComponent<BoxCollider>();
            trigger.isTrigger = true;

            if (doorPanel != null)
            {
                closedLocalPos = doorPanel.localPosition;
                openLocalPos = closedLocalPos + openOffset;

                if (panelRenderer == null)
                    panelRenderer = doorPanel.GetComponent<Renderer>();
            }

            RefreshMaterial();
        }

        private void Update()
        {
            if (doorPanel == null) return;

            Vector3 target = isOpen ? openLocalPos : closedLocalPos;
            doorPanel.localPosition = Vector3.MoveTowards(
                doorPanel.localPosition,
                target,
                moveSpeed * Time.deltaTime
            );
        }

        public void Configure(Transform panel, Material unlockedMat, Material lockedMat, bool lockedByDefault)
        {
            doorPanel = panel;
            unlockedMaterial = unlockedMat;
            lockedMaterial = lockedMat;
            startLocked = lockedByDefault;
            isLocked = lockedByDefault;

            if (doorPanel != null)
            {
                closedLocalPos = doorPanel.localPosition;
                openLocalPos = closedLocalPos + openOffset;
                panelRenderer = doorPanel.GetComponent<Renderer>();
            }

            RefreshMaterial();
        }

        public void Unlock(bool openImmediately = false)
        {
            if (!isLocked) return;

            isLocked = false;
            RefreshMaterial();
            onUnlocked?.Invoke();

            if (openImmediately || playersInsideCount > 0)
                Open();
        }

        public void Lock()
        {
            isLocked = true;
            Close();
            RefreshMaterial();
        }

        public void Open()
        {
            if (isLocked)
            {
                onLockedAttempt?.Invoke();
                return;
            }

            if (isOpen) return;
            isOpen = true;
            onOpened?.Invoke();
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;
            onClosed?.Invoke();
        }

        public void Interact()
        {
            if (isLocked)
            {
                onLockedAttempt?.Invoke();
                return;
            }

            if (isOpen) Close();
            else Open();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(playerTag)) return;

            playersInsideCount++;
            if (openOnPlayerTrigger)
                Open();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(playerTag)) return;

            playersInsideCount = Mathf.Max(0, playersInsideCount - 1);
            if (closeOnPlayerExit && playersInsideCount == 0)
                Close();
        }

        private void RefreshMaterial()
        {
            if (panelRenderer == null) return;
            Material targetMat = isLocked ? lockedMaterial : unlockedMaterial;
            if (targetMat != null)
                panelRenderer.sharedMaterial = targetMat;
        }
    }
}