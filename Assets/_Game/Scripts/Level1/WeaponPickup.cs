using Faultline.Weapons;
using UnityEngine;

namespace Faultline.Level1
{
    [RequireComponent(typeof(BoxCollider))]
    public class WeaponPickup : MonoBehaviour
    {
        [SerializeField] private Transform visualModel;
        [SerializeField] private float rotateSpeed = 60f;

        private bool isPickedUp;

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void Update()
        {
            if (!isPickedUp && visualModel != null)
            {
                visualModel.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isPickedUp || !other.CompareTag("Player")) return;

            if (other.TryGetComponent(out WeaponController wc))
            {
                wc.enabled = true;
                if (other.TryGetComponent(out WeaponViewmodel vm))
                {
                    vm.SetWeaponVisible(true);
                }

                isPickedUp = true;
                if (visualModel != null) visualModel.gameObject.SetActive(false);
            }
        }
    }
}
