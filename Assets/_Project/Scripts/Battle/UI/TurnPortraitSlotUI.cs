using RpgProject.Battle.Logic;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.UI
{
    /// <summary>
    /// Displays a single combatant portrait slot in the bottom-left turn order timeline.
    /// </summary>
    public sealed class TurnPortraitSlotUI : MonoBehaviour
    {
        private static readonly Color ActiveFrameColor = Color.white;
        private static readonly Color HeroFrameColor = new(0.28f, 0.72f, 0.92f, 0.9f);
        private static readonly Color EnemyFrameColor = new(0.86f, 0.25f, 0.32f, 0.9f);
        private static readonly Color DefeatedPortraitColor = new(0.35f, 0.35f, 0.40f, 0.85f);

        [SerializeField] private UnityEngine.UI.Image frameImage;
        [SerializeField] private UnityEngine.UI.Image portraitImage;
        [SerializeField] private UnityEngine.UI.Image hpFillImage;
        [SerializeField] private UnityEngine.UI.Image mpFillImage;
        [SerializeField] private UnityEngine.UI.Image activeArrowImage;
        [SerializeField] private UnityEngine.UI.Image skullOverlayImage;
        [SerializeField] private UnityEngine.UI.LayoutElement layoutElement;

        public void ConfigureReferences(
            UnityEngine.UI.Image frame,
            UnityEngine.UI.Image portrait,
            UnityEngine.UI.Image hpFill,
            UnityEngine.UI.Image mpFill,
            UnityEngine.UI.Image activeArrow,
            UnityEngine.UI.Image skullOverlay,
            UnityEngine.UI.LayoutElement layout)
        {
            frameImage = frame;
            portraitImage = portrait;
            hpFillImage = hpFill;
            mpFillImage = mpFill;
            activeArrowImage = activeArrow;
            skullOverlayImage = skullOverlay;
            layoutElement = layout;
        }

        public void Bind(BattleUnit unit, bool isCurrentActive)
        {
            if (unit == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            if (portraitImage != null)
            {
                portraitImage.sprite = unit.Data.Portrait;
                portraitImage.color = unit.IsAlive ? Color.white : DefeatedPortraitColor;
            }

            if (frameImage != null)
            {
                frameImage.color = isCurrentActive
                    ? ActiveFrameColor
                    : (unit.Side == TeamSide.Heroes ? HeroFrameColor : EnemyFrameColor);
            }

            if (hpFillImage != null)
            {
                hpFillImage.fillAmount = unit.NormalizedHp;
            }

            if (mpFillImage != null)
            {
                mpFillImage.fillAmount = unit.MaxMp > 0 ? unit.NormalizedMp : 0f;
            }

            if (activeArrowImage != null)
            {
                activeArrowImage.gameObject.SetActive(isCurrentActive && unit.IsAlive);
            }

            if (skullOverlayImage != null)
            {
                skullOverlayImage.gameObject.SetActive(!unit.IsAlive);
            }

            if (layoutElement != null)
            {
                float size = isCurrentActive ? 114f : 86f;
                layoutElement.preferredWidth = size;
                layoutElement.preferredHeight = isCurrentActive ? 156f : 122f;
            }
        }
    }
}
