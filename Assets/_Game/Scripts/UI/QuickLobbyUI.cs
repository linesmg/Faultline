using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Faultline.UI
{
    public class QuickLobbyUI : MonoBehaviour
    {
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;

        private void OnEnable()
        {
            if (hostButton != null) hostButton.onClick.AddListener(StartHostGame);
            if (joinButton != null) joinButton.onClick.AddListener(JoinLocalGame);
        }

        private void OnDisable()
        {
            if (hostButton != null) hostButton.onClick.RemoveListener(StartHostGame);
            if (joinButton != null) joinButton.onClick.RemoveListener(JoinLocalGame);
        }

        private void Update()
        {
            if (NetworkClient.active || NetworkServer.active)
            {
                gameObject.SetActive(false);
                return;
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.hKey.wasPressedThisFrame) StartHostGame();
                if (Keyboard.current.jKey.wasPressedThisFrame) JoinLocalGame();
            }
        }

        private void StartHostGame()
        {
            NetworkManager manager = NetworkManager.singleton != null
                ? NetworkManager.singleton
                : FindFirstObjectByType<NetworkManager>();

            if (manager != null)
            {
                manager.StartHost();
            }
            else
            {
                Debug.LogError("NetworkManager не найден на сцене!");
            }
        }

        private void JoinLocalGame()
        {
            NetworkManager manager = NetworkManager.singleton != null
                ? NetworkManager.singleton
                : FindFirstObjectByType<NetworkManager>();

            if (manager != null)
            {
                manager.networkAddress = "localhost";
                manager.StartClient();
            }
        }
    }
}
