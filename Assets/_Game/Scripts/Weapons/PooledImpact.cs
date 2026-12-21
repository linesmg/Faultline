using Faultline.Core;
using UnityEngine;

namespace Faultline.Weapons
{
    public class PooledImpact : MonoBehaviour
    {
        [SerializeField] private float lifeTime = 1.5f;

        private SimpleObjectPool ownerPool;
        private float timer;

        public void Initialize(SimpleObjectPool pool)
        {
            ownerPool = pool;
        }

        private void OnEnable()
        {
            timer = lifeTime;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                if (ownerPool != null)
                    ownerPool.Return(gameObject);
                else
                    gameObject.SetActive(false);
            }
        }
    }
}
