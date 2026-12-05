using System.Collections.Generic;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Logic
{
    /// <summary>
    /// Speed-based Conditional Turn-Based (CTB) initiative system (FFX / Octopath style).
    /// Supports dynamic turn progression and accurate lookahead previews for the HUD timeline.
    /// </summary>
    public sealed class TurnOrderSystem
    {
        private const float BaseTickCost = 1000f;

        private readonly List<BattleUnit> _units = new();
        private readonly Dictionary<BattleUnit, float> _nextTurnTick = new();

        public void Initialize(IReadOnlyList<BattleUnit> allUnits)
        {
            _units.Clear();
            _nextTurnTick.Clear();

            if (allUnits == null)
            {
                return;
            }

            for (int i = 0; i < allUnits.Count; i++)
            {
                BattleUnit unit = allUnits[i];
                if (unit == null)
                {
                    continue;
                }

                _units.Add(unit);
                // Small deterministic tie-breaker favoring heroes slightly and lower formation index
                float tieBreaker = (unit.Side == TeamSide.Heroes ? 0f : 0.1f) + unit.FormationIndex * 0.01f;
                _nextTurnTick[unit] = GetTurnCost(unit) + tieBreaker;
            }
        }

        /// <summary>
        /// Advances the initiative clock to the next alive unit and schedules its subsequent turn.
        /// </summary>
        public BattleUnit AdvanceNextTurn()
        {
            BattleUnit nextUnit = FindEarliestAliveUnit(_nextTurnTick);
            if (nextUnit == null)
            {
                return null;
            }

            float elapsed = _nextTurnTick[nextUnit];
            for (int i = 0; i < _units.Count; i++)
            {
                BattleUnit unit = _units[i];
                if (_nextTurnTick.TryGetValue(unit, out float tick))
                {
                    _nextTurnTick[unit] = Mathf.Max(0f, tick - elapsed);
                }
            }

            _nextTurnTick[nextUnit] = GetTurnCost(nextUnit);
            return nextUnit;
        }

        /// <summary>
        /// Projects the next N upcoming turns (including activeUnit first if provided) without mutating state.
        /// </summary>
        public List<BattleUnit> GetUpcomingTurnPreview(BattleUnit activeUnit, int totalSlots)
        {
            var preview = new List<BattleUnit>(totalSlots);
            if (totalSlots <= 0)
            {
                return preview;
            }

            if (activeUnit != null && activeUnit.IsAlive)
            {
                preview.Add(activeUnit);
            }

            var simulatedTicks = new Dictionary<BattleUnit, float>(_nextTurnTick.Count);
            foreach (KeyValuePair<BattleUnit, float> pair in _nextTurnTick)
            {
                if (pair.Key.IsAlive)
                {
                    simulatedTicks[pair.Key] = pair.Value;
                }
            }

            if (simulatedTicks.Count == 0)
            {
                return preview;
            }

            while (preview.Count < totalSlots)
            {
                BattleUnit next = FindEarliestAliveUnit(simulatedTicks);
                if (next == null)
                {
                    break;
                }

                preview.Add(next);
                simulatedTicks[next] += GetTurnCost(next);
            }

            return preview;
        }

        private static float GetTurnCost(BattleUnit unit)
        {
            return BaseTickCost / Mathf.Max(1, unit.Speed);
        }

        private BattleUnit FindEarliestAliveUnit(Dictionary<BattleUnit, float> tickMap)
        {
            BattleUnit bestUnit = null;
            float bestTick = float.MaxValue;

            for (int i = 0; i < _units.Count; i++)
            {
                BattleUnit unit = _units[i];
                if (!unit.IsAlive)
                {
                    continue;
                }

                if (!tickMap.TryGetValue(unit, out float tick))
                {
                    continue;
                }

                if (tick < bestTick)
                {
                    bestTick = tick;
                    bestUnit = unit;
                }
            }

            return bestUnit;
        }
    }
}
