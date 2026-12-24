using System.Collections;
using Faultline.Player;
using Mirror;
using UnityEngine;

namespace Faultline.AI
{
    public class RaidBotSpawner : NetworkBehaviour
    {
        [SerializeField] private GameObject botPrefab;
        [SerializeField] private float respawnDelay = 0f;

        private RaidBotAI spawnedBotAI;
        private PlayerHealth spawnedBotHealth;
        private Coroutine respawnCoroutine;

        public override void OnStartServer()
        {
            base.OnStartServer();
            SpawnBot();
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            CleanupSubscriptions();

            if (respawnCoroutine != null)
            {
                StopCoroutine(respawnCoroutine);
                respawnCoroutine = null;
            }
        }

        [Server]
        private void SpawnBot()
        {
            if (botPrefab == null)
            {
                Debug.LogWarning($"[RaidBotSpawner] botPrefab is not assigned on '{name}'.");
                return;
            }

            CleanupSubscriptions();

            GameObject botObj = Instantiate(botPrefab, transform.position, transform.rotation);
            NetworkServer.Spawn(botObj);

            if (botObj.TryGetComponent(out RaidBotAI ai))
            {
                spawnedBotAI = ai;
                spawnedBotAI.OnBotDied += HandleBotDied;
            }
            else if (botObj.TryGetComponent(out PlayerHealth health))
            {
                spawnedBotHealth = health;
                spawnedBotHealth.OnDied += HandleBotHealthDied;
            }
        }

        private void HandleBotDied(RaidBotAI bot)
        {
            if (!isServer || bot != spawnedBotAI) return;
            ScheduleRespawn();
        }

        private void HandleBotHealthDied()
        {
            if (!isServer) return;
            ScheduleRespawn();
        }

        private void ScheduleRespawn()
        {
            CleanupSubscriptions();

            if (respawnDelay <= 0f || respawnCoroutine != null) return;
            respawnCoroutine = StartCoroutine(RespawnAfterDelay());
        }

        private IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSeconds(respawnDelay);
            respawnCoroutine = null;

            if (isServer)
            {
                SpawnBot();
            }
        }

        private void CleanupSubscriptions()
        {
            if (spawnedBotAI != null)
            {
                spawnedBotAI.OnBotDied -= HandleBotDied;
                spawnedBotAI = null;
            }

            if (spawnedBotHealth != null)
            {
                spawnedBotHealth.OnDied -= HandleBotHealthDied;
                spawnedBotHealth = null;
            }
        }
    }
}