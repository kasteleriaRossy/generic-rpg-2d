using RpgProject.Battle.Data;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Logic
{
    public readonly struct CombatResult
    {
        public readonly int Amount;
        public readonly bool IsHeal;
        public readonly ElementType Element;
        public readonly ElementAffinity Affinity;
        public readonly bool ReducedByGuard;

        public CombatResult(
            int amount,
            bool isHeal,
            ElementAffinity affinity,
            bool reducedByGuard,
            ElementType element = ElementType.Physical)
        {
            Amount = amount;
            IsHeal = isHeal;
            Element = element;
            Affinity = affinity;
            ReducedByGuard = reducedByGuard;
        }
    }

    /// <summary>
    /// Pure, deterministic-friendly combat formulas for damage, healing, affinities, and guard recovery.
    /// </summary>
    public static class CombatCalculator
    {
        private const float WeakMultiplier = 1.5f;
        private const float ResistantMultiplier = 0.6f;
        private const float GuardDamageMultiplier = 0.5f;
        private const float GuardMpRecoveryRatio = 0.2f;
        private const int MinGuardMpRecovery = 5;

        public static CombatResult CalculateSkillEffect(BattleUnit attacker, BattleUnit target, SkillDataSO skill)
        {
            if (attacker == null || target == null || skill == null)
            {
                return default;
            }

            if (skill.Category == SkillCategory.Heal)
            {
                float healRaw = skill.Power + attacker.MagicAttack * 1.15f;
                int healAmount = Mathf.Max(1, Mathf.RoundToInt(healRaw * Random.Range(0.95f, 1.05f)));
                return new CombatResult(healAmount, isHeal: true, ElementAffinity.Neutral, reducedByGuard: false, skill.Element);
            }

            bool isMagical = skill.Category == SkillCategory.Magical;
            float offensiveStat = isMagical ? attacker.MagicAttack : attacker.Attack;
            float defensiveStat = isMagical ? target.MagicDefense : target.Defense;

            float baseDamage = Mathf.Max(4f, offensiveStat * skill.Power - defensiveStat * 0.45f);
            ElementAffinity affinity = target.Data.GetAffinity(skill.Element);

            float affinityMultiplier = affinity switch
            {
                ElementAffinity.Weak => WeakMultiplier,
                ElementAffinity.Resistant => ResistantMultiplier,
                _ => 1f
            };

            float finalDamage = baseDamage * affinityMultiplier * Random.Range(0.94f, 1.06f);
            bool guarded = target.IsDefending;
            if (guarded)
            {
                finalDamage *= GuardDamageMultiplier;
            }

            int roundedDamage = Mathf.Max(1, Mathf.RoundToInt(finalDamage));
            return new CombatResult(roundedDamage, isHeal: false, affinity, guarded, skill.Element);
        }

        public static int CalculateGuardMpRecovery(BattleUnit unit)
        {
            if (unit == null || unit.MaxMp <= 0)
            {
                return 0;
            }

            int amount = Mathf.RoundToInt(unit.MaxMp * GuardMpRecoveryRatio);
            return Mathf.Max(MinGuardMpRecovery, amount);
        }
    }
}
