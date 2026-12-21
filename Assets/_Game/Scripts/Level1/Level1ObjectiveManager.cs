using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Faultline.Level1
{
    public class Level1ObjectiveManager : MonoBehaviour
    {
        [Header("Objective Settings")]
        [SerializeField] private int requiredEnemyKills = 3;
        [SerializeField] private int punishmentPerFriendlyKill = 100;
        [SerializeField] private bool failLevelIfFriendlyKilled = false;

        [Header("Level References")]
        [SerializeField] private LevelDoor exitDoor;
        [SerializeField] private bool autoOpenExitDoorOnUnlock = false;
        [SerializeField] private List<LevelActorMarker> trackedActors = new List<LevelActorMarker>();

        [Header("Unity Events")]
        public UnityEvent onObjectiveCompleted;
        public UnityEvent onFriendlyPunishment;
        public UnityEvent onLevelFailed;

        public event Action<int, int> OnEnemyProgressChanged; // (killed, required)
        public event Action<int, int> OnFriendlyKilled;       // (friendlyKills, totalPunishment)
        public event Action OnObjectiveFinished;

        public int EnemiesKilled { get; private set; }
        public int RequiredEnemyKills => requiredEnemyKills;
        public int FriendlyKills { get; private set; }
        public int TotalPunishment { get; private set; }
        public bool IsObjectiveCompleted { get; private set; }
        public bool IsLevelFailed { get; private set; }

        private void Start()
        {
            if (trackedActors == null || trackedActors.Count == 0)
                trackedActors = new List<LevelActorMarker>(GetComponentsInChildren<LevelActorMarker>(true));

            foreach (LevelActorMarker actor in trackedActors)
            {
                if (actor != null)
                    actor.OnDied += HandleActorDied;
            }

            OnEnemyProgressChanged?.Invoke(EnemiesKilled, requiredEnemyKills);
        }

        private void OnDestroy()
        {
            foreach (LevelActorMarker actor in trackedActors)
            {
                if (actor != null)
                    actor.OnDied -= HandleActorDied;
            }
        }

        public void Configure(LevelDoor exit, List<LevelActorMarker> actors, int requiredKills = 3)
        {
            exitDoor = exit;
            trackedActors = actors ?? new List<LevelActorMarker>();
            requiredEnemyKills = requiredKills;
        }

        private void HandleActorDied(LevelActorMarker actor)
        {
            if (IsLevelFailed) return;

            switch (actor.Alignment)
            {
                case ActorAlignment.Enemy:
                    EnemiesKilled++;
                    OnEnemyProgressChanged?.Invoke(EnemiesKilled, requiredEnemyKills);

                    if (!IsObjectiveCompleted && EnemiesKilled >= requiredEnemyKills)
                        CompleteObjective();
                    break;

                case ActorAlignment.Friendly:
                    FriendlyKills++;
                    TotalPunishment += punishmentPerFriendlyKill;
                    OnFriendlyKilled?.Invoke(FriendlyKills, TotalPunishment);
                    onFriendlyPunishment?.Invoke();

                    if (failLevelIfFriendlyKilled)
                    {
                        IsLevelFailed = true;
                        onLevelFailed?.Invoke();
                    }
                    break;

                case ActorAlignment.SemiFriendly:
                    // Логика для полу-дружественных при желании расширяется здесь
                    break;
            }
        }

        [ContextMenu("Force Complete Objective")]
        public void CompleteObjective()
        {
            if (IsObjectiveCompleted) return;

            IsObjectiveCompleted = true;

            if (exitDoor != null)
                exitDoor.Unlock(autoOpenExitDoorOnUnlock);

            OnObjectiveFinished?.Invoke();
            onObjectiveCompleted?.Invoke();
        }
    }
}