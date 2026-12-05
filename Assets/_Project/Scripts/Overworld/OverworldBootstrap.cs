using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Overworld
{
    /// <summary>
    /// Bootstraps the Overworld scene: ensures GameSessionManager exists, restores player
    /// return position after combat, and starts Overworld exploration music.
    /// </summary>
    public sealed class OverworldBootstrap : MonoBehaviour
    {
        [Header("Party & Starting Items")]
        [SerializeField] private List<UnitDataSO> startingParty = new();
        [SerializeField] private List<ItemStack> startingItems = new();

        [Header("Scene References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private OverworldCameraFollow cameraFollow;
        [SerializeField] private OverworldHudUI overworldHud;
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioClip overworldBgm;

        public void ConfigureReferences(
            List<UnitDataSO> party,
            List<ItemStack> items,
            Transform player,
            OverworldCameraFollow camFollow,
            OverworldHudUI hud,
            AudioSource musicSource,
            AudioClip bgmClip)
        {
            startingParty = party ?? new List<UnitDataSO>();
            startingItems = items ?? new List<ItemStack>();
            playerTransform = player;
            cameraFollow = camFollow;
            overworldHud = hud;
            bgmSource = musicSource;
            overworldBgm = bgmClip;
        }

        private void Start()
        {
            Vector3 initialPos = playerTransform != null ? playerTransform.position : Vector3.zero;
            GameSessionManager session = GameSessionManager.GetOrCreate();
            session.InitializeIfNeeded(startingParty, startingItems, initialPos);

            if (playerTransform != null && session.TryGetReturnPosition(out Vector3 returnPos))
            {
                playerTransform.position = returnPos;
            }

            cameraFollow?.SnapToTarget();
            overworldHud?.Bind(session);

            if (bgmSource != null && overworldBgm != null)
            {
                bgmSource.clip = overworldBgm;
                bgmSource.loop = true;
                bgmSource.volume = 0.30f;
                bgmSource.Play();
            }
        }
    }
}
