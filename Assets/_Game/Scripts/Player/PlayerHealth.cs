using System;
using Faultline.Core;
using Mirror;
using UnityEngine;

namespace Faultline.Player
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private TeamSide team = TeamSide.Blue;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool autoRespawnForTesting = true;
        [SerializeField] private float respawnDelay = 2f;

        private float currentHealth;

        public TeamSide Team => team;
        public bool IsAlive => currentHealth > 0f;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;

        public event Action<float, float> OnHealthChanged;
        public event Action<DamageInfo> OnDamaged;
        public event Action OnDied;
        public event Action OnRespawned;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        public void SetTeam(TeamSide newTeam)
        {
            team = newTeam;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive || info.Amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - info.Amount);
            OnDamaged?.Invoke(info);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        public void ResetHealth()
        {
            currentHealth = maxHealth;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnRespawned?.Invoke();
        }


        private void FixedUpdate()
        {
            if (!NetworkServer.active || !IsAlive) return;

            if (transform.position.y < -20f)
            {
                currentHealth = 0f;
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
                Die();
            }
        }

        private void Die()
        {
            OnDied?.Invoke();

            if (NetworkServer.active && TryGetComponent(out Faultline.Inventory.NetworkInventory inventory))
            {
                inventory.ServerHandleDeath();
                return;
            }

            if (autoRespawnForTesting)
            {
                Invoke(nameof(ResetHealth), respawnDelay);
            }
        }
    }
}
