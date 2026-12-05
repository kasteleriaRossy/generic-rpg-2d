using RpgProject.Battle.Logic;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Listens to BattleController events and spawns world-space DamagePopups and elemental sprite VFX.
    /// Completely decoupled from combat calculations.
    /// </summary>
    public sealed class BattleFeedbackController : MonoBehaviour
    {
        private static readonly Color NormalDamageColor = new(1f, 0.34f, 0.36f, 1f);
        private static readonly Color WeakDamageColor = new(1f, 0.90f, 0.24f, 1f);
        private static readonly Color ResistDamageColor = new(0.66f, 0.78f, 0.92f, 1f);
        private static readonly Color HealColor = new(0.32f, 0.95f, 0.56f, 1f);
        private static readonly Color MpGainColor = new(0.76f, 0.52f, 1f, 1f);

        [Header("Scene Links")]
        [SerializeField] private BattleController battleController;
        [SerializeField] private BattleArenaView arenaView;

        [Header("VFX Frame Sequences")]
        [Tooltip("Sequência de frames de corte físico (ex: fx/5.png).")]
        [SerializeField] private Sprite[] physicalSlashFrames;

        [Tooltip("Sequência de frames de explosão de fogo (ex: fx/1.png).")]
        [SerializeField] private Sprite[] fireExplosionFrames;

        [Tooltip("Sequência de frames de raio/gelo (ex: fx/2.png).")]
        [SerializeField] private Sprite[] lightningBoltFrames;

        [Tooltip("Sequência de frames sagrados (ex: fx/12.png).")]
        [SerializeField] private Sprite[] holyLightFrames;

        [Tooltip("Sequência de frames de cura/poção (ex: fx/7.png).")]
        [SerializeField] private Sprite[] healSparkleFrames;

        public void ConfigureReferences(
            BattleController controller,
            BattleArenaView arena,
            Sprite[] slash,
            Sprite[] fire,
            Sprite[] lightning,
            Sprite[] holy,
            Sprite[] heal)
        {
            battleController = controller;
            arenaView = arena;
            physicalSlashFrames = slash;
            fireExplosionFrames = fire;
            lightningBoltFrames = lightning;
            holyLightFrames = holy;
            healSparkleFrames = heal;
        }

        private void OnEnable()
        {
            if (battleController == null)
            {
                return;
            }

            battleController.OnUnitDamaged += HandleUnitDamaged;
            battleController.OnUnitHealed += HandleUnitHealed;
            battleController.OnUnitMpChanged += HandleUnitMpChanged;
        }

        private void OnDisable()
        {
            if (battleController == null)
            {
                return;
            }

            battleController.OnUnitDamaged -= HandleUnitDamaged;
            battleController.OnUnitHealed -= HandleUnitHealed;
            battleController.OnUnitMpChanged -= HandleUnitMpChanged;
        }

        private void HandleUnitDamaged(BattleUnit target, CombatResult result)
        {
            BattleUnitView view = arenaView != null ? arenaView.GetView(target) : null;
            if (view == null)
            {
                return;
            }

            // Spawn elemental impact VFX centered on the unit's body
            Vector3 impactPos = view.GetBodyCenterWorldPosition();
            SpawnElementalVfx(impactPos, result.Element, result.Affinity == ElementAffinity.Weak ? 1.45f : 1.18f);

            // Spawn mockup-style floating number above the HP bar
            Vector3 popupPos = view.GetPopupSpawnWorldPosition();
            Color numColor = result.Affinity switch
            {
                ElementAffinity.Weak => WeakDamageColor,
                ElementAffinity.Resistant => ResistDamageColor,
                _ => NormalDamageColor
            };

            string tag = result.Affinity switch
            {
                ElementAffinity.Weak => "WEAK!",
                ElementAffinity.Resistant => "RESIST",
                _ => result.ReducedByGuard ? "GUARD" : null
            };

            float popupScale = result.Affinity == ElementAffinity.Weak ? 1.25f : 1f;
            DamagePopup.Spawn(popupPos, $"-{result.Amount}", numColor, tag, popupScale);
        }

        private void HandleUnitHealed(BattleUnit target, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            BattleUnitView view = arenaView != null ? arenaView.GetView(target) : null;
            if (view == null)
            {
                return;
            }

            OneShotSpriteVfx.Spawn(
                view.GetBodyCenterWorldPosition(),
                healSparkleFrames,
                new Color(0.45f, 1f, 0.65f, 1f),
                fps: 14f,
                scale: 1.35f);

            DamagePopup.Spawn(view.GetPopupSpawnWorldPosition(), $"+{amount}", HealColor, "HEAL", 1.05f);
        }

        private void HandleUnitMpChanged(BattleUnit target, int delta)
        {
            // Only show popup on positive MP gains (Guard recovery / Mana Potion)
            if (delta <= 0)
            {
                return;
            }

            BattleUnitView view = arenaView != null ? arenaView.GetView(target) : null;
            if (view == null)
            {
                return;
            }

            OneShotSpriteVfx.Spawn(
                view.GetBodyCenterWorldPosition(),
                healSparkleFrames,
                new Color(0.75f, 0.55f, 1f, 1f),
                fps: 14f,
                scale: 1.15f);

            DamagePopup.Spawn(view.GetPopupSpawnWorldPosition() + Vector3.up * 0.15f, $"+{delta} MP", MpGainColor, null, 0.9f);
        }

        private void SpawnElementalVfx(Vector3 pos, ElementType element, float scale)
        {
            switch (element)
            {
                case ElementType.Fire:
                    OneShotSpriteVfx.Spawn(pos, fireExplosionFrames, Color.white, 15f, scale * 1.25f);
                    break;
                case ElementType.Ice:
                    OneShotSpriteVfx.Spawn(pos, lightningBoltFrames, new Color(0.55f, 0.92f, 1f, 1f), 16f, scale * 1.15f);
                    break;
                case ElementType.Lightning:
                    OneShotSpriteVfx.Spawn(pos, lightningBoltFrames, new Color(1f, 0.96f, 0.55f, 1f), 17f, scale * 1.25f);
                    break;
                case ElementType.Holy:
                    OneShotSpriteVfx.Spawn(pos, holyLightFrames, Color.white, 14f, scale * 1.2f);
                    break;
                default:
                    OneShotSpriteVfx.Spawn(pos, physicalSlashFrames, Color.white, 18f, scale * 1.15f);
                    break;
            }
        }
    }
}
