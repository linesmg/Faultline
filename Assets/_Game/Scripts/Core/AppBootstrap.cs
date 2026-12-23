using Faultline.Network;
using kcp2k;
using Mirror;
using UnityEngine;

namespace Faultline.Core
{
    public class AppBootstrap : MonoBehaviour
    {
        private static AppBootstrap instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            if (instance != null) return;

            GameObject root = null;
            GameObject[] allResources = Resources.LoadAll<GameObject>("");
            foreach (GameObject res in allResources)
            {
                if (res.GetComponent<NetworkManager>() != null)
                {
                    root = Instantiate(res);
                    break;
                }
            }

            if (root == null)
            {
                root = new GameObject("[Bootstrap]");
                root.AddComponent<AppBootstrap>();
                KcpTransport transport = root.AddComponent<KcpTransport>();
                ArenaNetworkManager netManager = root.AddComponent<ArenaNetworkManager>();
                netManager.transport = transport;
            }

            root.name = "[Bootstrap]";
            if (root.GetComponent<InputReader>() == null)
            {
                root.AddComponent<InputReader>();
            }

            DontDestroyOnLoad(root);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            AudioListener.pause = pauseStatus;
        }
    }
}
