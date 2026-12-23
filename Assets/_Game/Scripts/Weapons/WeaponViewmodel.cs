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
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Destroy(parent.GetChild(i).gameObject);
            }

            WeaponData data = subscribedWeapon != null ? subscribedWeapon.Data : null;
            if (data != null && data.WeaponPrefab != null)
            {
                Instantiate(data.WeaponPrefab, parent, false);
                return;
            }

            string key = data != null ? (data.WeaponKey ?? string.Empty).ToUpperInvariant() : string.Empty;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Color bodyColor = new Color(0.14f, 0.15f, 0.18f);
            Color accentColor = new Color(0.88f, 0.35f, 0.15f);
            Vector3 receiverScale = new Vector3(0.055f, 0.075f, 0.36f);
            Vector3 barrelScale = new Vector3(0.022f, 0.022f, 0.22f);
            Vector3 barrelPos = new Vector3(0f, 0.012f, 0.31f);
            Vector3 magScale = new Vector3(0.042f, 0.12f, 0.07f);
            bool hasScope = false;

            if (key.Contains("SMG"))
            {
                bodyColor = new Color(0.13f, 0.16f, 0.19f);
                accentColor = new Color(0.18f, 0.78f, 0.92f);
                receiverScale = new Vector3(0.052f, 0.072f, 0.26f);
                barrelScale = new Vector3(0.020f, 0.020f, 0.12f);
                barrelPos = new Vector3(0f, 0.010f, 0.20f);
                magScale = new Vector3(0.034f, 0.135f, 0.045f);
            }
            else if (key.Contains("SHOTGUN"))
            {
                bodyColor = new Color(0.20f, 0.17f, 0.15f);
                accentColor = new Color(0.86f, 0.26f, 0.20f);
                receiverScale = new Vector3(0.068f, 0.082f, 0.34f);
                barrelScale = new Vector3(0.036f, 0.036f, 0.30f);
                barrelPos = new Vector3(0f, 0.016f, 0.33f);
                magScale = new Vector3(0.058f, 0.042f, 0.20f);
            }
            else if (key.Contains("SNIPER"))
            {
                bodyColor = new Color(0.16f, 0.18f, 0.15f);
                accentColor = new Color(0.92f, 0.72f, 0.22f);
                receiverScale = new Vector3(0.052f, 0.076f, 0.44f);
                barrelScale = new Vector3(0.020f, 0.020f, 0.46f);
                barrelPos = new Vector3(0f, 0.014f, 0.46f);
                magScale = new Vector3(0.038f, 0.095f, 0.085f);
                hasScope = true;
            }

            Material bodyMat = new Material(shader) { color = bodyColor };
            Material accentMat = new Material(shader) { color = accentColor };

            CreatePart("Receiver", parent, new Vector3(0f, 0f, 0.05f), receiverScale, bodyMat);
            CreatePart("Barrel", parent, barrelPos, barrelScale, bodyMat);
            CreatePart("Magazine", parent, new Vector3(0f, -0.075f, 0.08f), magScale, accentMat, Quaternion.Euler(12f, 0f, 0f));
            CreatePart("SightFrame", parent, new Vector3(0f, 0.052f, 0.02f), hasScope ? new Vector3(0.044f, 0.044f, 0.22f) : new Vector3(0.046f, 0.032f, 0.08f), hasScope ? accentMat : bodyMat);
        }

        private void OnDestroy()
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnFired -= ApplyRecoil;
            }

            if (weaponController != null)
            {
                weaponController.OnWeaponSlotChanged -= HandleWeaponSlotChanged;
            }
        }

        private void HandleWeaponSlotChanged(int slotIndex, WeaponData newData)
        {
            if (gunPivot == null) return;
            currentOffset += new Vector3(0f, -0.08f, -0.06f);
            currentPitch = 8f;
            BuildWeaponMesh(gunPivot);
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
            float kickBack = recoilKickBack;
            float pitch = recoilPitch;
            float horiz = 0.01f;

            if (subscribedWeapon != null && subscribedWeapon.Data != null)
            {
                kickBack = subscribedWeapon.Data.RecoilKickBack;
                pitch = subscribedWeapon.Data.RecoilPitch;
                horiz = Mathf.Max(0.005f, subscribedWeapon.Data.RecoilHorizontal * 0.015f);
            }

            currentOffset += new Vector3(Random.Range(-horiz, horiz), 0.015f, -kickBack);
            currentPitch = Mathf.Min(currentPitch + pitch, 18f);
        }

        private void SubscribeWeapon()
        {
            if (weaponController == null) return;
            weaponController.OnWeaponSlotChanged -= HandleWeaponSlotChanged;
            weaponController.OnWeaponSlotChanged += HandleWeaponSlotChanged;

            if (weaponController.CurrentWeapon == null) return;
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
