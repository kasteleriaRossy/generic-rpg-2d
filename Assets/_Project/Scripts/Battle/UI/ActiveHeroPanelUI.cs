using RpgProject.Battle.Logic;
using TMPro;
using UnityEngine;

namespace RpgProject.Battle.UI
{
    /// <summary>
    /// Controls the bottom-right active hero panel (HP/MP numbers, red/purple bars, and large portrait).
    /// </summary>
    public sealed class ActiveHeroPanelUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI unitNameText;
        [SerializeField] private TextMeshProUGUI hpValueText;
        [SerializeField] private TextMeshProUGUI mpValueText;
        [SerializeField] private UnityEngine.UI.Image hpFillImage;
        [SerializeField] private UnityEngine.UI.Image mpFillImage;
        [SerializeField] private UnityEngine.UI.Image largePortraitImage;

        private BattleUnit _displayedUnit;

        public void ConfigureReferences(
            TextMeshProUGUI nameText,
            TextMeshProUGUI hpText,
            TextMeshProUGUI mpText,
            UnityEngine.UI.Image hpFill,
            UnityEngine.UI.Image mpFill,
            UnityEngine.UI.Image portrait)
        {
            unitNameText = nameText;
            hpValueText = hpText;
            mpValueText = mpText;
            hpFillImage = hpFill;
            mpFillImage = mpFill;
            largePortraitImage = portrait;
        }

        public void DisplayUnit(BattleUnit unit)
        {
            _displayedUnit = unit;
            Refresh();
        }

        public void Refresh()
        {
            if (_displayedUnit == null)
            {
                return;
            }

            if (unitNameText != null)
            {
                string guardTag = _displayedUnit.IsDefending ? "  [DEF]" : string.Empty;
                unitNameText.SetText($"{_displayedUnit.DisplayName.ToUpperInvariant()}{guardTag}");
            }

            if (hpValueText != null)
            {
                hpValueText.SetText($"{_displayedUnit.CurrentHp}");
            }

            if (mpValueText != null)
            {
                mpValueText.SetText($"{_displayedUnit.CurrentMp}");
            }

            if (hpFillImage != null)
            {
                hpFillImage.fillAmount = _displayedUnit.NormalizedHp;
            }

            if (mpFillImage != null)
            {
                mpFillImage.fillAmount = _displayedUnit.MaxMp > 0 ? _displayedUnit.NormalizedMp : 0f;
            }

            if (largePortraitImage != null)
            {
                largePortraitImage.sprite = _displayedUnit.Data.Portrait;
                largePortraitImage.color = _displayedUnit.IsAlive ? Color.white : new Color(0.45f, 0.45f, 0.5f, 1f);
            }
        }
    }
}
