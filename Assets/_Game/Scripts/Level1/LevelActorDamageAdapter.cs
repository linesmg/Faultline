using Faultline.Core;
using Faultline.Player;
using UnityEngine;

namespace Faultline.Level1
{
    [RequireComponent(typeof(LevelActorMarker))]
    public class LevelActorDamageAdapter : MonoBehaviour, IDamageable
    {
        private LevelActorMarker marker;
        private LevelEnemyAI enemyAI;

        public TeamSide Team => marker != null && marker.Alignment == ActorAlignment.Enemy
            ? TeamSide.Blue
            : TeamSide.None;

        public bool IsAlive => marker != null && marker.IsAlive;

        private void Awake()
        {
            marker = GetComponent<LevelActorMarker>();
            enemyAI = GetComponent<LevelEnemyAI>();
        }

        public void TakeDamage(DamageInfo info)
        {
            if (marker == null || !marker.IsAlive) return;

            marker.TakeDamage(info.Amount);

            if (enemyAI != null && marker.IsAlive)
            {
                RigidController player = FindFirstObjectByType<RigidController>();
                Vector3 attackerPos = player != null ? player.transform.position : info.HitPoint;
                enemyAI.AlertFromAlly(attackerPos);
            }
        }
    }
}
