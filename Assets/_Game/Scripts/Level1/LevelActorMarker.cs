using System;
using UnityEngine;
using UnityEngine.Events;

namespace Faultline.Level1
{
    public enum ActorAlignment
    {
        Enemy,       // Red X: Free to kill, counts toward objective
        Friendly,    // Green X: Punishment if killed
        SemiFriendly // Yellow X: Neutral unless provoked
    }

    public class LevelActorMarker : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private ActorAlignment alignment = ActorAlignment.Enemy;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool hideVisualOnDeath = true;

        [Header("Events")]
        public UnityEvent onDiedUnityEvent;
        public UnityEvent onProvokedUnityEvent;

        public event Action<LevelActorMarker> OnDied;
        public event Action<LevelActorMarker> OnProvoked;

        public ActorAlignment Alignment => alignment;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsAlive => isAlive;
        public bool IsProvoked => isProvoked;

        private float currentHealth;
        private bool isAlive = true;
        private bool isProvoked;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        public void Configure(ActorAlignment actorAlignment, float health = 100f)
        {
            alignment = actorAlignment;
            maxHealth = health;
            currentHealth = health;
            isAlive = true;
        }

        public void TakeDamage(float amount)
        {
            if (!isAlive || amount <= 0f) return;

            if (alignment == ActorAlignment.SemiFriendly && !isProvoked)
                Provoke();

            currentHealth -= amount;
            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                Die();
            }
        }

        [ContextMenu("Test Kill Actor")]
        public void Kill()
        {
            if (!isAlive) return;
            currentHealth = 0f;
            Die();
        }

        public void Provoke()
        {
            if (!isAlive || isProvoked) return;
            isProvoked = true;
            OnProvoked?.Invoke(this);
            onProvokedUnityEvent?.Invoke();
        }

        private void Die()
        {
            isAlive = false;
            OnDied?.Invoke(this);
            onDiedUnityEvent?.Invoke();

            if (hideVisualOnDeath)
                gameObject.SetActive(false);
        }
    }
}