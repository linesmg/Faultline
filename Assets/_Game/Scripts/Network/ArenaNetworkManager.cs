using System.Collections.Generic;
using Faultline.Core;
using Faultline.Inventory;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Faultline.Network
{
    public class ArenaNetworkManager : NetworkManager
    {
        [Header("Dedicated Server")]
        [SerializeField] private bool autoStartDedicatedServer = true;
        [SerializeField] private int serverTargetFrameRate = 60;
        [SerializeField, Range(1, 16)] private int maxRaidPlayers = 16;

        [Header("Raid Scene")]
        [SerializeField] private string raidSceneName = "TestRange";
        [SerializeField] private bool autoLoadRaidSceneOnServerStart = false;

        [Header("Raid Spawn Points")]
        [SerializeField] private Transform[] raidSpawnPoints;
        [SerializeField] private string spawnPointTag = "SpawnPoint";
        [SerializeField] private float minEnemySpawnDistance = 20f;
        [SerializeField] private float spawnReuseCooldown = 10f;

        [Header("FFA Team")]
        [SerializeField] private TeamSide defaultRaidTeam = TeamSide.Red;

        private readonly List<Transform> cachedSpawnPoints = new List<Transform>(32);
        private readonly Dictionary<Transform, float> spawnLastUsedTime = new Dictionary<Transform, float>(32);
        private readonly List<Vector3> activePlayerPositions = new List<Vector3>(16);
        private readonly List<Transform> preferredCandidates = new List<Transform>(32);
        private readonly List<Transform> distanceCandidates = new List<Transform>(32);

        private static bool IsDedicatedServer
        {
            get
            {
#if UNITY_SERVER
                return true;
#else
                return Application.isBatchMode;
#endif
            }
        }

        public override void Awake()
        {
            Application.runInBackground = true;
            maxConnections = Mathf.Clamp(maxRaidPlayers, 1, 16);

            if (autoLoadRaidSceneOnServerStart &&
                !string.IsNullOrEmpty(raidSceneName) &&
                string.IsNullOrEmpty(onlineScene) &&
                Application.CanStreamedLevelBeLoaded(raidSceneName))
            {
                onlineScene = raidSceneName;
            }

            if (IsDedicatedServer)
            {
                ApplyServerFrameRate();
            }

            base.Awake();
        }

        public override void Start()
        {
            base.Start();

            Application.runInBackground = true;

            if (autoStartDedicatedServer && IsDedicatedServer && !NetworkServer.active && !NetworkClient.active)
            {
                Debug.Log($"[ArenaNetworkManager] Dedicated server mode detected. Starting server (maxPlayers={maxConnections}, targetFPS={serverTargetFrameRate})...");
                StartServer();
            }
        }

        public void StartOrJoinRaid()
        {
            if (!string.IsNullOrEmpty(raidSceneName) && Application.CanStreamedLevelBeLoaded(raidSceneName))
            {
                onlineScene = raidSceneName;
            }

            if (!NetworkServer.active && !NetworkClient.active)
            {
                Debug.Log($"[ArenaNetworkManager] Starting Host for raid scene: {onlineScene}");
                StartHost();
            }
            else if (NetworkServer.active && !NetworkClient.active)
            {
                Debug.Log("[ArenaNetworkManager] Server already active, starting Client...");
                StartClient();
            }
            else if (NetworkServer.active && NetworkClient.isConnected && !string.IsNullOrEmpty(raidSceneName))
            {
                if (SceneManager.GetActiveScene().name != raidSceneName)
                {
                    ServerChangeScene(raidSceneName);
                }
            }
        }

        public override void ConfigureHeadlessFrameRate()
        {
            ApplyServerFrameRate();
        }

        private void ApplyServerFrameRate()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Mathf.Max(15, serverTargetFrameRate);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();

            spawnLastUsedTime.Clear();
            NetworkInventory.ClearRaidClaimedGuids();
            RefreshSpawnPoints();

            if (autoLoadRaidSceneOnServerStart &&
                !string.IsNullOrEmpty(raidSceneName) &&
                !NetworkServer.isLoadingScene &&
                SceneManager.GetActiveScene().name != raidSceneName &&
                Application.CanStreamedLevelBeLoaded(raidSceneName))
            {
                Debug.Log($"[ArenaNetworkManager] Loading raid scene: {raidSceneName}");
                ServerChangeScene(raidSceneName);
            }
        }

        public override void OnServerSceneChanged(string sceneName)
        {
            base.OnServerSceneChanged(sceneName);

            spawnLastUsedTime.Clear();
            NetworkInventory.ClearRaidClaimedGuids();
            RefreshSpawnPoints();
            Debug.Log($"[ArenaNetworkManager] Server scene ready: {sceneName}. Cached spawn points: {cachedSpawnPoints.Count}");
        }

        public override void OnServerAddPlayer(NetworkConnectionToClient conn)
        {
            if (playerPrefab == null)
            {
                Debug.LogError("[ArenaNetworkManager] Player prefab is not assigned.");
                return;
            }

            if (NeedsSpawnRefresh())
            {
                RefreshSpawnPoints();
            }

            GetBestRaidSpawn(out Vector3 spawnPos, out Quaternion spawnRot);

            GameObject playerObj = Instantiate(playerPrefab, spawnPos, spawnRot);
            if (playerObj.TryGetComponent(out NetworkPlayerSetup setup))
            {
                setup.ServerSetTeam(defaultRaidTeam);
            }

            NetworkServer.AddPlayerForConnection(conn, playerObj);
            Debug.Log($"[ArenaNetworkManager] Player spawned (connId={conn.connectionId}) at {spawnPos}. Active players: {numPlayers}/{maxConnections}");
        }

        public override void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            int connId = conn != null ? conn.connectionId : -1;
            string addr = conn != null ? conn.address : "unknown";

            base.OnServerDisconnect(conn);

            Debug.Log($"[ArenaNetworkManager] Client disconnected (connId={connId}, addr={addr}). Remaining players: {numPlayers}/{maxConnections}");
        }

        [Server]
        public void RefreshSpawnPoints()
        {
            cachedSpawnPoints.Clear();

            if (raidSpawnPoints != null && raidSpawnPoints.Length > 0)
            {
                for (int i = 0; i < raidSpawnPoints.Length; i++)
                {
                    if (raidSpawnPoints[i] != null && !cachedSpawnPoints.Contains(raidSpawnPoints[i]))
                    {
                        cachedSpawnPoints.Add(raidSpawnPoints[i]);
                    }
                }
            }

            if (cachedSpawnPoints.Count > 0 || string.IsNullOrEmpty(spawnPointTag))
            {
                return;
            }

            try
            {
                GameObject[] taggedPoints = GameObject.FindGameObjectsWithTag(spawnPointTag);
                for (int i = 0; i < taggedPoints.Length; i++)
                {
                    if (taggedPoints[i] != null)
                    {
                        cachedSpawnPoints.Add(taggedPoints[i].transform);
                    }
                }
            }
            catch (UnityException ex)
            {
                Debug.LogWarning($"[ArenaNetworkManager] Spawn point tag '{spawnPointTag}' not found in Tag Manager: {ex.Message}");
            }
        }

        [Server]
        private bool NeedsSpawnRefresh()
        {
            if (cachedSpawnPoints.Count == 0)
            {
                return true;
            }

            for (int i = 0; i < cachedSpawnPoints.Count; i++)
            {
                if (cachedSpawnPoints[i] == null)
                {
                    return true;
                }
            }

            return false;
        }

        [Server]
        private void GetBestRaidSpawn(out Vector3 position, out Quaternion rotation)
        {
            if (cachedSpawnPoints.Count == 0)
            {
                Transform fallback = GetStartPosition();
                if (fallback != null)
                {
                    position = fallback.position;
                    rotation = fallback.rotation;
                    return;
                }

                Debug.LogWarning("[ArenaNetworkManager] No raid spawn points found. Using fallback origin.");
                position = new Vector3(0f, 1.1f, 0f);
                rotation = Quaternion.identity;
                return;
            }

            CollectActivePlayerPositions();

            preferredCandidates.Clear();
            distanceCandidates.Clear();

            float minDistSqr = minEnemySpawnDistance * minEnemySpawnDistance;
            float now = Time.time;

            Transform farthestPoint = null;
            float bestMinPlayerDistSqr = -1f;

            for (int i = 0; i < cachedSpawnPoints.Count; i++)
            {
                Transform point = cachedSpawnPoints[i];
                if (point == null) continue;

                float nearestPlayerDistSqr = GetNearestPlayerDistanceSqr(point.position);
                bool isFree = activePlayerPositions.Count == 0 || nearestPlayerDistSqr >= minDistSqr;
                bool isOffCooldown = !spawnLastUsedTime.TryGetValue(point, out float lastUsed) || (now - lastUsed) >= spawnReuseCooldown;

                if (isFree)
                {
                    distanceCandidates.Add(point);
                    if (isOffCooldown)
                    {
                        preferredCandidates.Add(point);
                    }
                }

                if (nearestPlayerDistSqr > bestMinPlayerDistSqr)
                {
                    bestMinPlayerDistSqr = nearestPlayerDistSqr;
                    farthestPoint = point;
                }
            }

            Transform chosen;
            if (preferredCandidates.Count > 0)
            {
                chosen = preferredCandidates[Random.Range(0, preferredCandidates.Count)];
            }
            else if (distanceCandidates.Count > 0)
            {
                chosen = distanceCandidates[Random.Range(0, distanceCandidates.Count)];
            }
            else
            {
                chosen = farthestPoint != null
                    ? farthestPoint
                    : cachedSpawnPoints[Random.Range(0, cachedSpawnPoints.Count)];
            }

            spawnLastUsedTime[chosen] = now;
            position = chosen.position;
            rotation = chosen.rotation;
        }

        [Server]
        private void CollectActivePlayerPositions()
        {
            activePlayerPositions.Clear();

            foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
            {
                if (conn == null || conn.identity == null) continue;

                if (conn.identity.TryGetComponent(out IDamageable damageable) && !damageable.IsAlive)
                {
                    continue;
                }

                activePlayerPositions.Add(conn.identity.transform.position);
            }
        }

        private float GetNearestPlayerDistanceSqr(Vector3 spawnPos)
        {
            if (activePlayerPositions.Count == 0)
            {
                return float.MaxValue;
            }

            float nearest = float.MaxValue;
            for (int i = 0; i < activePlayerPositions.Count; i++)
            {
                float dSqr = (activePlayerPositions[i] - spawnPos).sqrMagnitude;
                if (dSqr < nearest)
                {
                    nearest = dSqr;
                }
            }

            return nearest;
        }
    }
}