using System.Collections;
using System.Collections.Generic;
using Faultline.Core;
using Faultline.Player;
using Faultline.Weapons;
using Mirror;
using UnityEngine;

namespace Faultline.Network
{
    public enum MatchPhase : byte
    {
        WaitingForPlayers = 0,
        FreezeTime = 1,
        InProgress = 2,
        RoundEnd = 3,
        MatchEnd = 4
    }

    public class Match1v1Manager : NetworkBehaviour
    {
        [Header("Match Rules")]
        [SerializeField] private int roundsToWin = 5;
        [SerializeField] private float freezeDuration = 3f;
        [SerializeField] private float roundDuration = 90f;
        [SerializeField] private float roundEndDelay = 3f;

        [Header("Spawn Points")]
        [SerializeField] private Transform redSpawnPoint;
        [SerializeField] private Transform blueSpawnPoint;

        [SyncVar] private int redScore;
        [SyncVar] private int blueScore;
        [SyncVar] private float phaseTimer;
        [SyncVar] private MatchPhase currentPhase = MatchPhase.WaitingForPlayers;
        [SyncVar] private string statusMessage = "waiting for opponent...";

        private readonly List<PlayerHealth> registeredPlayers = new();
        private readonly Dictionary<uint, Vector3> fallbackSpawns = new();
        private Coroutine matchFlowRoutine;

        public int RedScore => redScore;
        public int BlueScore => blueScore;
        public float PhaseTimer => phaseTimer;
        public MatchPhase CurrentPhase => currentPhase;
        public string StatusMessage => statusMessage;

        public override void OnStartServer()
        {
            base.OnStartServer();
            AutoFindSpawnPoints();
            matchFlowRoutine = StartCoroutine(ServerMatchLoop());
        }

        public override void OnStopServer()
        {
            if (matchFlowRoutine != null) StopCoroutine(matchFlowRoutine);
            registeredPlayers.Clear();
            fallbackSpawns.Clear();
            base.OnStopServer();
        }

        private void AutoFindSpawnPoints()
        {
            NetworkStartPosition[] starts = (NetworkStartPosition[])FindObjectsByType(typeof(NetworkStartPosition), FindObjectsSortMode.None);
            foreach (NetworkStartPosition sp in starts)
            {
                if (sp.name.Contains("Red") && redSpawnPoint == null) redSpawnPoint = sp.transform;
                else if (sp.name.Contains("Blue") && blueSpawnPoint == null) blueSpawnPoint = sp.transform;
            }

            if (redSpawnPoint != null && blueSpawnPoint != null) return;

            Transform[] all = (Transform[])FindObjectsByType(typeof(Transform), FindObjectsSortMode.None);
            foreach (Transform t in all)
            {
                if (t.name.Contains("Red_Spawn") && redSpawnPoint == null) redSpawnPoint = t;
                else if (t.name.Contains("Blue_Spawn") && blueSpawnPoint == null) blueSpawnPoint = t;
            }
        }

        [Server]
        private IEnumerator ServerMatchLoop()
        {
            while (true)
            {
                RefreshPlayerList();

                if (registeredPlayers.Count < 2)
                {
                    currentPhase = MatchPhase.WaitingForPlayers;
                    statusMessage = "waiting for opponent...";
                    phaseTimer = 0f;
                    yield return new WaitForSeconds(0.5f);
                    continue;
                }

                if (redScore >= roundsToWin || blueScore >= roundsToWin)
                {
                    currentPhase = MatchPhase.MatchEnd;
                    statusMessage = redScore >= roundsToWin ? "red wins the match!" : "blue wins the match!";
                    yield return new WaitForSeconds(5f);
                    redScore = 0;
                    blueScore = 0;
                }

                // 1. Freeze Time (3 секунды перед стартом раунда)
                currentPhase = MatchPhase.FreezeTime;
                ResetAndTeleportPlayers();
                SetPlayersMovementLock(true);

                phaseTimer = freezeDuration;
                while (phaseTimer > 0f)
                {
                    statusMessage = $"round starts in {Mathf.CeilToInt(phaseTimer)}...";
                    yield return null;
                    phaseTimer -= Time.deltaTime;
                }

                // 2. Active Round
                currentPhase = MatchPhase.InProgress;
                statusMessage = string.Empty;
                SetPlayersMovementLock(false);

                phaseTimer = roundDuration;
                while (phaseTimer > 0f && CountAlivePlayers() >= 2)
                {
                    yield return null;
                    phaseTimer -= Time.deltaTime;
                }

                // 3. Round End
                currentPhase = MatchPhase.RoundEnd;
                EvaluateRoundWinner();
                yield return new WaitForSeconds(roundEndDelay);
            }
        }

        [Server]
        private void RefreshPlayerList()
        {
            PlayerHealth[] all = (PlayerHealth[])FindObjectsByType(typeof(PlayerHealth), FindObjectsSortMode.None);
            foreach (PlayerHealth ph in all)
            {
                if (ph != null && !registeredPlayers.Contains(ph))
                {
                    registeredPlayers.Add(ph);
                    if (ph.TryGetComponent(out NetworkIdentity netId) && !fallbackSpawns.ContainsKey(netId.netId))
                    {
                        fallbackSpawns[netId.netId] = ph.transform.position;
                    }
                }
            }
            registeredPlayers.RemoveAll(p => p == null);
        }

        [Server]
        private int CountAlivePlayers()
        {
            int alive = 0;
            foreach (PlayerHealth ph in registeredPlayers)
            {
                if (ph != null && ph.IsAlive) alive++;
            }
            return alive;
        }

        [Server]
        private void ResetAndTeleportPlayers()
        {
            AutoFindSpawnPoints();

            for (int i = 0; i < registeredPlayers.Count; i++)
            {
                PlayerHealth ph = registeredPlayers[i];
                if (ph == null) continue;

                ph.ResetHealth();

                Vector3 spawnPos = ph.transform.position;
                Quaternion spawnRot = ph.transform.rotation;

                Transform targetSpawn = (ph.Team == TeamSide.Blue || (ph.Team == TeamSide.None && i == 1))
                    ? blueSpawnPoint
                    : redSpawnPoint;

                if (targetSpawn != null)
                {
                    spawnPos = targetSpawn.position + Vector3.up * 1.1f;
                    spawnRot = targetSpawn.rotation;
                }
                else if (ph.TryGetComponent(out NetworkIdentity nid) && fallbackSpawns.TryGetValue(nid.netId, out Vector3 savedPos))
                {
                    spawnPos = savedPos + Vector3.up * 0.5f;
                }

                ph.transform.SetPositionAndRotation(spawnPos, spawnRot);
                if (ph.TryGetComponent(out Rigidbody serverRb))
                {
                    serverRb.linearVelocity = Vector3.zero;
                    serverRb.angularVelocity = Vector3.zero;
                }

                if (ph.TryGetComponent(out NetworkTransformBase netTransform))
                {
                    netTransform.ServerTeleport(spawnPos, spawnRot);
                }

                if (ph.TryGetComponent(out NetworkIdentity netId) && netId.connectionToClient != null)
                {
                    RpcTeleportPlayer(netId.connectionToClient, ph.gameObject, spawnPos, spawnRot);
                }
            }
        }

        [Server]
        private void SetPlayersMovementLock(bool locked)
        {
            foreach (PlayerHealth ph in registeredPlayers)
            {
                if (ph != null && ph.TryGetComponent(out NetworkIdentity netId) && netId.connectionToClient != null)
                {
                    RpcSetMovementLock(netId.connectionToClient, ph.gameObject, locked);
                }
            }
        }

        [TargetRpc]
        private void RpcTeleportPlayer(NetworkConnectionToClient target, GameObject playerObj, Vector3 pos, Quaternion rot)
        {
            if (playerObj == null) return;
            playerObj.transform.SetPositionAndRotation(pos, rot);

            if (playerObj.TryGetComponent(out Rigidbody rb))
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        [TargetRpc]
        private void RpcSetMovementLock(NetworkConnectionToClient target, GameObject playerObj, bool locked)
        {
            if (playerObj == null) return;

            if (locked && playerObj.TryGetComponent(out Rigidbody rb))
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            if (playerObj.TryGetComponent(out RigidController rc)) rc.enabled = !locked;
            if (playerObj.TryGetComponent(out WeaponController wc)) wc.enabled = !locked;
        }

        [Server]
        private void EvaluateRoundWinner()
        {
            bool redAlive = false;
            bool blueAlive = false;

            foreach (PlayerHealth ph in registeredPlayers)
            {
                if (ph == null || !ph.IsAlive) continue;
                if (ph.Team == TeamSide.Red) redAlive = true;
                else if (ph.Team == TeamSide.Blue) blueAlive = true;
            }

            if (redAlive && !blueAlive)
            {
                redScore++;
                statusMessage = "red scores!";
            }
            else if (blueAlive && !redAlive)
            {
                blueScore++;
                statusMessage = "blue scores!";
            }
            else
            {
            statusMessage = "round draw";
            }
        }
    }
}