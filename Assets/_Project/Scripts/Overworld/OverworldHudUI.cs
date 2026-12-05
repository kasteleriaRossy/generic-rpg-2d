using System.Collections.Generic;
using RpgProject.Core;
using TMPro;
using UnityEngine;

namespace RpgProject.Overworld
{
    /// <summary>
    /// Compact top-left Overworld HUD displaying live persistent party HP/MP and defeated encounter count.
    /// </summary>
    public sealed class OverworldHudUI : MonoBehaviour
    {
        [System.Serializable]
        public struct PartyMiniRow
        {
            public GameObject Root;
            public UnityEngine.UI.Image Portrait;
            public TextMeshProUGUI NameAndStatsText;
            public UnityEngine.UI.Image HpFill;
            public UnityEngine.UI.Image MpFill;
        }

        [SerializeField] private List<PartyMiniRow> partyRows = new();
        [SerializeField] private TextMeshProUGUI encounterCounterText;
        [SerializeField] private int totalEncountersInMap = 3;

        private GameSessionManager _session;

        public void ConfigureReferences(List<PartyMiniRow> rows, TextMeshProUGUI counterText, int totalEncounters)
        {
            partyRows = rows ?? new List<PartyMiniRow>();
            encounterCounterText = counterText;
            totalEncountersInMap = totalEncounters;
        }

        public void Bind(GameSessionManager session)
        {
            if (_session != null)
            {
                _session.OnSessionStateChanged -= Refresh;
            }

            _session = session;
            if (_session != null)
            {
                _session.OnSessionStateChanged += Refresh;
                Refresh();
            }
        }

        private void OnDestroy()
        {
            if (_session != null)
            {
                _session.OnSessionStateChanged -= Refresh;
            }
        }

        public void Refresh()
        {
            if (_session == null)
            {
                return;
            }

            IReadOnlyList<PartyMemberState> states = _session.PartyStates;
            for (int i = 0; i < partyRows.Count; i++)
            {
                PartyMiniRow row = partyRows[i];
                if (i < states.Count && states[i]?.UnitData != null)
                {
                    PartyMemberState m = states[i];
                    if (row.Root != null) row.Root.SetActive(true);
                    if (row.Portrait != null) row.Portrait.sprite = m.UnitData.Portrait;
                    if (row.NameAndStatsText != null)
                    {
                        row.NameAndStatsText.SetText($"{m.UnitData.DisplayName}   HP {m.CurrentHp}/{m.UnitData.MaxHp}  MP {m.CurrentMp}/{m.UnitData.MaxMp}");
                    }

                    if (row.HpFill != null) row.HpFill.fillAmount = m.UnitData.MaxHp > 0 ? (float)m.CurrentHp / m.UnitData.MaxHp : 0f;
                    if (row.MpFill != null) row.MpFill.fillAmount = m.UnitData.MaxMp > 0 ? (float)m.CurrentMp / m.UnitData.MaxMp : 0f;
                }
                else if (row.Root != null)
                {
                    row.Root.SetActive(false);
                }
            }

            if (encounterCounterText != null)
            {
                int defeated = _session.DefeatedEnemyCount;
                string suffix = defeated >= totalEncountersInMap ? "  —  MAPA LIMPO!" : string.Empty;
                encounterCounterText.SetText($"ENCONTROS VENCIDOS: {defeated}/{totalEncountersInMap}{suffix}");
            }
        }
    }
}
