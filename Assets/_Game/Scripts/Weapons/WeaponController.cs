using System;
using Faultline.Core;
using Faultline.Network;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faultline.Weapons
{
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private WeaponBase currentWeapon;
        [SerializeField] private Transform fireOrigin;
        [SerializeField] private SimpleObjectPool impactPool;
        [SerializeField] private TeamSide ownerTeam = TeamSide.Red;

        [Header("Weapon Slots (Keys 1-4)")]
        [SerializeField] private WeaponData[] weaponSlots = new WeaponData[4];
        [SerializeField] private int activeSlotIndex = 0;

        private readonly int[] currentAmmoPerSlot = new int[4];
        private readonly bool[] slotAmmoInitialized = new bool[4];

        private NetworkCombat networkCombat;
        private InputReader subscribedInput;

        public WeaponBase CurrentWeapon => currentWeapon;
        public WeaponData[] WeaponSlots => weaponSlots;
        public int ActiveSlotIndex => activeSlotIndex;
        public event Action<int, WeaponData> OnWeaponSlotChanged;

        private void Awake()
        {
            networkCombat = GetComponent<NetworkCombat>();
        }

        private void OnEnable()
        {
            if (currentWeapon == null)
            {
                currentWeapon = GetComponent<WeaponBase>();
            }

            if (networkCombat == null)
            {
                networkCombat = GetComponent<NetworkCombat>();
            }

            if (fireOrigin == null && Camera.main != null)
            {
                fireOrigin = Camera.main.transform;
            }

            if (currentWeapon != null)
            {
                currentWeapon.enabled = true;
                WeaponData slotData = GetValidSlotData(ref activeSlotIndex);
                currentWeapon.Initialize(fireOrigin, ownerTeam, impactPool);
                if (slotData != null)
                {
                    int restoredAmmo = GetOrInitSlotAmmo(activeSlotIndex, slotData);
                    currentWeapon.SetWeaponData(slotData, false);
                    currentWeapon.SetCurrentAmmo(restoredAmmo);
                }
            }

            EnsureInputSubscription();
        }

        private void OnDisable()
        {
            UnsubscribeInput();
        }

        private void EnsureInputSubscription()
        {
            InputReader current = InputReader.Instance;
            if (current == subscribedInput) return;

            UnsubscribeInput();
            if (current == null) return;

            subscribedInput = current;
            subscribedInput.OnReloadPressed += HandleReload;
            subscribedInput.OnWeaponSlotPressed += HandleWeaponSlotPressed;
        }

        private void UnsubscribeInput()
        {
            if (subscribedInput == null) return;

            subscribedInput.OnReloadPressed -= HandleReload;
            subscribedInput.OnWeaponSlotPressed -= HandleWeaponSlotPressed;
            subscribedInput = null;
        }

        private void HandleWeaponSlotPressed(int slotIndex)
        {
            EquipSlot(slotIndex);
        }

        private void Update()
        {
            if (currentWeapon == null) return;
            if (networkCombat != null && networkCombat.isClient && !networkCombat.isLocalPlayer) return;

            EnsureInputSubscription();

            // Резервное чтение клавиш 1-4, если InputReader ещё не создан
            if (subscribedInput == null)
            {
                HandleFallbackSlotSwitchInput();
            }

            if (InputReader.Instance == null || currentWeapon.Data == null) return;

            // Не стреляем, когда курсор разблокирован (открыто меню / инвентарь / экран эвакуации)
            if (Cursor.lockState != CursorLockMode.Locked && !Application.isMobilePlatform) return;

            bool fireInput = currentWeapon.Data.IsAutomatic
                ? InputReader.Instance.IsFiring
                : InputReader.Instance.FirePressedThisFrame;

            if (fireInput)
            {
                currentWeapon.TryFire();
            }
        }

        private void HandleFallbackSlotSwitchInput()
        {
            if (Keyboard.current == null || weaponSlots == null || weaponSlots.Length == 0) return;

            if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame) EquipSlot(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame) EquipSlot(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame) EquipSlot(2);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame) EquipSlot(3);
        }

        public void ServerSyncActiveSlotIndex(int slotIndex)
        {
            if (weaponSlots == null || slotIndex < 0 || slotIndex >= weaponSlots.Length) return;
            activeSlotIndex = slotIndex;
        }

        private int GetOrInitSlotAmmo(int slotIndex, WeaponData data)
        {
            if (data == null || slotIndex < 0 || slotIndex >= currentAmmoPerSlot.Length)
            {
                return data != null ? data.MagazineSize : 0;
            }

            if (!slotAmmoInitialized[slotIndex])
            {
                currentAmmoPerSlot[slotIndex] = data.MagazineSize;
                slotAmmoInitialized[slotIndex] = true;
            }

            return Mathf.Clamp(currentAmmoPerSlot[slotIndex], 0, data.MagazineSize);
        }

        private void SaveCurrentSlotAmmo()
        {
            if (currentWeapon == null || currentWeapon.Data == null) return;
            if (activeSlotIndex < 0 || activeSlotIndex >= currentAmmoPerSlot.Length) return;

            currentAmmoPerSlot[activeSlotIndex] = Mathf.Clamp(currentWeapon.CurrentAmmo, 0, currentWeapon.Data.MagazineSize);
            slotAmmoInitialized[activeSlotIndex] = true;
        }

        public void EquipSlot(int slotIndex)
        {
            if (currentWeapon == null || weaponSlots == null) return;
            if (slotIndex < 0 || slotIndex >= weaponSlots.Length) return;
            if (networkCombat != null && networkCombat.isClient && !networkCombat.isLocalPlayer) return;

            WeaponData nextData = weaponSlots[slotIndex];
            if (nextData == null) return;

            if (slotIndex == activeSlotIndex && currentWeapon.Data == nextData) return;

            SaveCurrentSlotAmmo();

            activeSlotIndex = slotIndex;
            int nextAmmo = GetOrInitSlotAmmo(activeSlotIndex, nextData);
            currentWeapon.SetWeaponData(nextData, false);
            currentWeapon.SetCurrentAmmo(nextAmmo);

            if (networkCombat != null)
            {
                if (networkCombat.isLocalPlayer && networkCombat.isClient)
                {
                    networkCombat.CmdSelectWeaponSlot(slotIndex);
                }
                else if (networkCombat.isServer)
                {
                    networkCombat.ServerSetWeaponData(nextData);
                }
            }

            OnWeaponSlotChanged?.Invoke(activeSlotIndex, nextData);
        }

        public WeaponData GetSlotData(int slotIndex)
        {
            if (weaponSlots == null || slotIndex < 0 || slotIndex >= weaponSlots.Length) return null;
            return weaponSlots[slotIndex];
        }

        private WeaponData GetValidSlotData(ref int index)
        {
            if (weaponSlots == null || weaponSlots.Length == 0) return null;

            if (index >= 0 && index < weaponSlots.Length && weaponSlots[index] != null)
            {
                return weaponSlots[index];
            }

            for (int i = 0; i < weaponSlots.Length; i++)
            {
                if (weaponSlots[i] != null)
                {
                    index = i;
                    return weaponSlots[i];
                }
            }

            return null;
        }

        public void SetFireOrigin(Transform origin)
        {
            fireOrigin = origin;
            if (currentWeapon != null)
            {
                currentWeapon.Initialize(fireOrigin, ownerTeam, impactPool);
            }
        }

        public void SetOwnerTeam(TeamSide team)
        {
            ownerTeam = team;
            if (currentWeapon != null)
            {
                currentWeapon.Initialize(fireOrigin, ownerTeam, impactPool);
            }
        }

        private void HandleReload()
        {
            if (currentWeapon != null)
            {
                currentWeapon.StartReload();
            }
        }
    }
}
