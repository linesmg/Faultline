using System.Collections.Generic;
using UnityEngine;

namespace Faultline.Core
{
    public class SimpleObjectPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private int initialSize = 30;

        private readonly Queue<GameObject> pool = new Queue<GameObject>();

        private void Awake()
        {
            if (prefab == null) return;

            for (int i = 0; i < initialSize; i++)
            {
                GameObject obj = Instantiate(prefab, transform);
                obj.SetActive(false);
                pool.Enqueue(obj);
            }
        }

        public GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;

            GameObject obj = pool.Count > 0 ? pool.Dequeue() : Instantiate(prefab, transform);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        public void Return(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            pool.Enqueue(obj);
        }
    }
}
