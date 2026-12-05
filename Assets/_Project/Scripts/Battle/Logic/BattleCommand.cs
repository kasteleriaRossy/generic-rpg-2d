using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Core;

namespace RpgProject.Battle.Logic
{
    /// <summary>
    /// Immutable payload describing a chosen combat action for a unit's turn.
    /// </summary>
    public sealed class BattleCommand
    {
        public BattleActionType ActionType { get; }
        public BattleUnit Actor { get; }
        public SkillDataSO Skill { get; }
        public ItemDataSO Item { get; }
        public IReadOnlyList<BattleUnit> Targets { get; }

        private BattleCommand(
            BattleActionType actionType,
            BattleUnit actor,
            SkillDataSO skill,
            ItemDataSO item,
            List<BattleUnit> targets)
        {
            ActionType = actionType;
            Actor = actor;
            Skill = skill;
            Item = item;
            Targets = targets ?? new List<BattleUnit>();
        }

        public static BattleCommand UseSkill(BattleUnit actor, SkillDataSO skill, List<BattleUnit> targets)
        {
            return new BattleCommand(BattleActionType.Skill, actor, skill, null, targets);
        }

        public static BattleCommand Defend(BattleUnit actor)
        {
            return new BattleCommand(BattleActionType.Defend, actor, null, null, new List<BattleUnit> { actor });
        }

        public static BattleCommand UseItem(BattleUnit actor, ItemDataSO item, List<BattleUnit> targets)
        {
            return new BattleCommand(BattleActionType.Item, actor, null, item, targets);
        }

        public static BattleCommand Flee(BattleUnit actor)
        {
            return new BattleCommand(BattleActionType.Flee, actor, null, null, null);
        }
    }
}
