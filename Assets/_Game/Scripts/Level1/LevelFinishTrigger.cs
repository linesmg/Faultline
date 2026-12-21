using UnityEngine;
using UnityEngine.SceneManagement;

namespace Faultline.Level1
{
    [RequireComponent(typeof(BoxCollider))]
    public class LevelFinishTrigger : MonoBehaviour
    {
        [SerializeField] private Level1ObjectiveManager objectiveManager;
        [SerializeField] private float restartDelay = 2.5f;

        private bool finished;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            if (objectiveManager == null)
            {
                objectiveManager = FindFirstObjectByType<Level1ObjectiveManager>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (finished || !other.CompareTag("Player")) return;

            finished = true;
            Debug.Log("LEVEL 1 COMPLETE!");
            Invoke(nameof(RestartLevel), restartDelay);
        }

        private void RestartLevel()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
