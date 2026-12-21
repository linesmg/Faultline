using Faultline.Core;
using Faultline.Player;
using Faultline.UI;
using Faultline.Weapons;
using Mirror;
using UnityEngine;

namespace Faultline.Network
{
    [RequireComponent(typeof(RigidController), typeof(PlayerHealth), typeof(WeaponController))]
    public class NetworkPlayerSetup : NetworkBehaviour
    {
        [SyncVar(hook = nameof(OnTeamChanged))]
        private TeamSide teamSide = TeamSide.Blue;

        [SerializeField] private Renderer[] teamRenderers;
        [SerializeField] private Material redTeamMat;
        [SerializeField] private Material blueTeamMat;

        private RigidController controller;
        private Rigidbody rb;
        private PlayerHealth health;
        private WeaponController weapons;

        public TeamSide Team => teamSide;

        private void Awake()
        {
            controller = GetComponent<RigidController>();
            rb = GetComponent<Rigidbody>();
            health = GetComponent<PlayerHealth>();
            weapons = GetComponent<WeaponController>();
        }

        public override void OnStartClient()
        {
            ApplyTeamVisuals(teamSide);

            if (!isLocalPlayer)
            {
                controller.enabled = false;
                weapons.enabled = false;
                rb.isKinematic = true;
            }
        }

        public override void OnStartLocalPlayer()
        {
            PlayerHUD hud = FindFirstObjectByType<PlayerHUD>();
            if (hud != null)
            {
                hud.BindPlayer(health, weapons);
            }
        }

        [Server]
        public void ServerSetTeam(TeamSide newTeam)
        {
                    if (TryGetComponent(out WeaponController wc))
        {
            wc.SetOwnerTeam(newTeam);
        }
            teamSide = newTeam;
            health.SetTeam(newTeam);
        }

        private void OnTeamChanged(TeamSide oldTeam, TeamSide newTeam)
        {
                    if (TryGetComponent(out WeaponController wc))
        {
            wc.SetOwnerTeam(newTeam);
        }
            health.SetTeam(newTeam);
            ApplyTeamVisuals(newTeam);
        }

        private void ApplyTeamVisuals(TeamSide side)
        {
            Material mat = side == TeamSide.Red ? redTeamMat : blueTeamMat;
            if (mat == null || teamRenderers == null) return;

            foreach (Renderer rend in teamRenderers)
            {
                if (rend != null) rend.sharedMaterial = mat;
            }
        }
    }
}
