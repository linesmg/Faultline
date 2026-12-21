using Faultline.Core;
using UnityEngine;

namespace Faultline.Weapons
{
    public class WeaponViewmodel : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private Vector3 hipPosition = new Vector3(0.24f, -0.22f, 0.45f);
        [SerializeField] private float recoilKickBack = 0.08f;
        [SerializeField] private float recoilPitch = 3.5f;
        [SerializeField] private float returnSpeed = 14f;
        [SerializeField] private float swayAmount = 0.015f;
        [SerializeField] private float bobSpeed = 10f;
        [SerializeField] private float bobAmount = 0.012f;

        private Transform gunPivot;
        private Vector3 currentOffset;
        private float currentPitch;
        private float bobTimer;
        private WeaponBase subscribedWeapon;

        public void AttachToCamera(Transform cameraTransform, WeaponController controller)
        {
            weaponController = controller;

            GameObject pivotObj = new GameObject("WeaponViewmodel_Pivot");
            gunPivot = pivotObj.transform;
            gunPivot.SetParent(cameraTransform, false);
            gunPivot.localPosition = hipPosition;

            SubscribeWeapon();
            BuildWeaponMesh(gunPivot);
        }

        private void BuildWeaponMesh(Transform parent)
        {
            if (subscribedWeapon != null && subscribedWeapon.Data != null && subscribedWeapon.Data.WeaponPrefab != null)
            {
                Instantiate(subscribedWeapon.Data.WeaponPrefab, parent, false);
                return;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material bodyMat = new Material(shader) { color = new Color(0.14f, 0.15f, 0.18f) };
            Material accentMat = new Material(shader) { color = new Color(0.88f, 0.35f, 0.15f) };

            CreatePart("Receiver", parent, new Vector3(0f, 0f, 0.05f), new Vector3(0.055f, 0.075f, 0.36f), bodyMat);
            CreatePart("Barrel", parent, new Vector3(0f, 0.012f, 0.31f), new Vector3(0.022f, 0.022f, 0.22f), bodyMat);
            CreatePart("Magazine", parent, new Vector3(0f, -0.075f, 0.08f), new Vector3(0.042f, 0.12f, 0.07f), accentMat, Quaternion.Euler(12f, 0f, 0f));
            CreatePart("SightFrame", parent, new Vector3(0f, 0.052f, 0.02f), new Vector3(0.046f, 0.032f, 0.08f), bodyMat);
        }

        private void OnDestroy()
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnFired -= ApplyRecoil;
            }
        }

        private void Update()
        {
            if (gunPivot == null) return;

            currentOffset = Vector3.Lerp(currentOffset, Vector3.zero, Time.deltaTime * returnSpeed);
            currentPitch = Mathf.Lerp(currentPitch, 0f, Time.deltaTime * returnSpeed);

            Vector3 sway = Vector3.zero;
            Vector3 bob = Vector3.zero;

            if (InputReader.Instance != null)
            {
                Vector2 look = InputReader.Instance.LookDelta;
                sway = new Vector3(-look.x, -look.y, 0f) * swayAmount;
                sway = Vector3.ClampMagnitude(sway, 0.03f);

                Vector2 move = InputReader.Instance.MoveInput;
                if (move.sqrMagnitude > 0.05f)
                {
                    float speedMult = InputReader.Instance.IsSprinting ? 1.45f : 1f;
                    bobTimer += Time.deltaTime * bobSpeed * speedMult;
                    bob.x = Mathf.Cos(bobTimer * 0.5f) * bobAmount;
                    bob.y = Mathf.Abs(Mathf.Sin(bobTimer)) * bobAmount;
                }
                else
                {
                    bobTimer = 0f;
                }
            }

            gunPivot.localPosition = Vector3.Lerp(gunPivot.localPosition, hipPosition + currentOffset + sway + bob, Time.deltaTime * 18f);

            float reloadTilt = (subscribedWeapon != null && subscribedWeapon.IsReloading) ? -32f : 0f;
            Quaternion targetRot = Quaternion.Euler(-currentPitch + reloadTilt, 0f, reloadTilt * 0.5f);
            gunPivot.localRotation = Quaternion.Slerp(gunPivot.localRotation, targetRot, Time.deltaTime * 16f);
        }

        private void ApplyRecoil()
        {
            currentOffset += new Vector3(Random.Range(-0.01f, 0.01f), 0.015f, -recoilKickBack);
            currentPitch = Mathf.Min(currentPitch + recoilPitch, 14f);
        }

        private void SubscribeWeapon()
        {
            if (weaponController == null || weaponController.CurrentWeapon == null) return;
            subscribedWeapon = weaponController.CurrentWeapon;
            subscribedWeapon.OnFired += ApplyRecoil;
        }

        private void CreatePart(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;
            if (rot.HasValue) part.transform.localRotation = rot.Value;
            part.GetComponent<Renderer>().sharedMaterial = mat;
        }
                public void SetWeaponVisible(bool visible)
        {
            if (gunPivot != null)
            {
                gunPivot.gameObject.SetActive(visible);
            }
        }
        }
    }
