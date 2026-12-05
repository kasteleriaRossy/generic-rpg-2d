using System.Collections.Generic;
using RpgProject.Battle.Logic;
using UnityEngine;

namespace RpgProject.Battle.UI
{
    /// <summary>
    /// Controls the bottom-left initiative timeline strip (mockup style),
    /// highlighting the current turn unit and projecting upcoming turns.
    /// </summary>
    public sealed class TurnTimelineUI : MonoBehaviour
    {
        [Tooltip("Slots de retrato em ordem de iniciativa (slot 0 = turno atual).")]
        [SerializeField] private List<TurnPortraitSlotUI> slots = new();

        public void SetSlots(List<TurnPortraitSlotUI> slotList)
        {
            slots = slotList ?? new List<TurnPortraitSlotUI>();
        }

        public void Refresh(IReadOnlyList<BattleUnit> turnOrderPreview, IReadOnlyList<BattleUnit> allUnits = null)
        {
            if (slots == null || slots.Count == 0)
            {
                return;
            }

            int used = 0;
            if (turnOrderPreview != null)
            {
                int previewCount = Mathf.Min(slots.Count, turnOrderPreview.Count);
                for (int i = 0; i < previewCount; i++)
                {
                    slots[i].Bind(turnOrderPreview[i], isCurrentActive: i == 0);
                    used++;
                }
            }

            // Fill remaining trailing slots with defeated units (skull badge) if any
            if (allUnits != null && used < slots.Count)
            {
                for (int i = 0; i < allUnits.Count && used < slots.Count; i++)
                {
                    if (!allUnits[i].IsAlive)
                    {
                        slots[used].Bind(allUnits[i], isCurrentActive: false);
                        used++;
                    }
                }
            }

            for (int i = used; i < slots.Count; i++)
            {
                slots[i].Bind(null, isCurrentActive: false);
            }
        }
    }
}
