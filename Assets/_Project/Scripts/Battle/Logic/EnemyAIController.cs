using System.Collections;
using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Logic
{
    /// <summary>
    /// Tactical enemy AI controller that evaluates MP, special AoE/elemental skills,
    /// low-HP hero finishers, elemental weaknesses, and defensive MP recovery.
    /// </summary>
    public sealed class EnemyAIController : MonoBehaviour
    {
        [Tooltip("Referência ao BattleController da cena.")]
        [SerializeField] private BattleController battleController;

        [Tooltip("Tempo de pausa antes do inimigo agir para dar ritmo legível ao combate.")]
        [Min(0.1f)]
        [SerializeField] private float thinkDelaySeconds = 0.65f;

        [Tooltip("Chance base de usar uma habilidade especial quando tiver MP disponível.")]
        [Range(0f, 1f)]
        [SerializeField] private float specialSkillChance = 0.42f;

        [Tooltip("Chance de usar habilidade especial quando o inimigo está abaixo de 50% de HP (modo furioso).")]
        [Range(0f, 1f)]
        [SerializeField] private float enragedSkillChance = 0.68f;

        private Coroutine _thinkRoutine;

        public void Configure(BattleController controller)
        {
            battleController = controller;
        }

        private void OnEnable()
        {
            if (battleController != null)
            {
                battleController.OnStateChanged += HandleStateChanged;
                battleController.OnBattleStarted += HandleBattleStarted;
            }
        }

        private void OnDisable()
        {
            if (battleController != null)
            {
                battleController.OnStateChanged -= HandleStateChanged;
                battleController.OnBattleStarted -= HandleBattleStarted;
            }

            StopThinking();
        }

        private void HandleBattleStarted(BattleEncounterSO _)
        {
            StopThinking();
        }

        private void HandleStateChanged(BattleState state)
        {
            if (state != BattleState.WaitingForTurn)
            {
                StopThinking();
                return;
            }

            StopThinking();
            _thinkRoutine = StartCoroutine(ThinkAndActRoutine());
        }

        private void StopThinking()
        {
            if (_thinkRoutine != null)
            {
                StopCoroutine(_thinkRoutine);
                _thinkRoutine = null;
            }
        }

        private IEnumerator ThinkAndActRoutine()
        {
            yield return new WaitForSeconds(thinkDelaySeconds);

            BattleUnit enemy = battleController != null ? battleController.ActiveUnit : null;
            if (enemy == null || !enemy.IsAlive || enemy.Side != TeamSide.Enemies)
            {
                _thinkRoutine = null;
                yield break;
            }

            BattleCommand decision = DecideCommand(enemy);
            _thinkRoutine = null;

            if (decision != null)
            {
                battleController.SubmitCommand(decision);
            }
        }

        private BattleCommand DecideCommand(BattleUnit enemy)
        {
            List<BattleUnit> aliveHeroes = battleController.GetAliveUnits(TeamSide.Heroes);
            if (aliveHeroes.Count == 0)
            {
                return null;
            }

            // Collect affordable special skills
            var affordableSpecials = new List<SkillDataSO>();
            IReadOnlyList<SkillDataSO> skills = enemy.Data.Skills;
            if (skills != null)
            {
                for (int i = 0; i < skills.Count; i++)
                {
                    SkillDataSO skill = skills[i];
                    if (skill != null && enemy.CanAfford(skill))
                    {
                        affordableSpecials.Add(skill);
                    }
                }
            }

            // Low-HP defensive recovery when out of MP for specials
            bool hasSpecialsInKit = skills != null && skills.Count > 0;
            if (hasSpecialsInKit && affordableSpecials.Count == 0 && enemy.NormalizedHp <= 0.45f && Random.value < 0.22f)
            {
                return BattleCommand.Defend(enemy);
            }

            // Decide between special skill and basic attack
            SkillDataSO chosenSkill = enemy.Data.BasicAttack;
            if (affordableSpecials.Count > 0)
            {
                float chance = enemy.NormalizedHp <= 0.5f ? enragedSkillChance : specialSkillChance;
                if (Random.value <= chance)
                {
                    chosenSkill = affordableSpecials[Random.Range(0, affordableSpecials.Count)];
                }
            }

            if (chosenSkill == null)
            {
                return BattleCommand.Defend(enemy);
            }

            List<BattleUnit> targets = ChooseTargetsForSkill(enemy, chosenSkill, aliveHeroes);
            return BattleCommand.UseSkill(enemy, chosenSkill, targets);
        }

        private List<BattleUnit> ChooseTargetsForSkill(
            BattleUnit enemy,
            SkillDataSO skill,
            List<BattleUnit> aliveHeroes)
        {
            switch (skill.TargetScope)
            {
                case TargetScope.AllEnemies:
                    return new List<BattleUnit>(aliveHeroes);

                case TargetScope.AllAllies:
                    return battleController.GetAliveUnits(TeamSide.Enemies);

                case TargetScope.Self:
                    return new List<BattleUnit> { enemy };

                case TargetScope.SingleAlly:
                {
                    List<BattleUnit> allies = battleController.GetAliveUnits(TeamSide.Enemies);
                    BattleUnit lowestAlly = FindLowestHpUnit(allies);
                    return new List<BattleUnit> { lowestAlly ?? enemy };
                }

                default:
                    return new List<BattleUnit> { PickTacticalHeroTarget(skill, aliveHeroes) };
            }
        }

        private static BattleUnit PickTacticalHeroTarget(SkillDataSO skill, List<BattleUnit> aliveHeroes)
        {
            if (aliveHeroes.Count == 1)
            {
                return aliveHeroes[0];
            }

            // 1. High chance to pressure a critically low-HP hero
            BattleUnit lowest = FindLowestHpUnit(aliveHeroes);
            if (lowest != null && lowest.NormalizedHp <= 0.32f && Random.value < 0.65f)
            {
                return lowest;
            }

            // 2. Exploit elemental weakness if one of the heroes is weak to this skill
            var weakHeroes = new List<BattleUnit>();
            for (int i = 0; i < aliveHeroes.Count; i++)
            {
                if (aliveHeroes[i].Data.GetAffinity(skill.Element) == ElementAffinity.Weak)
                {
                    weakHeroes.Add(aliveHeroes[i]);
                }
            }

            if (weakHeroes.Count > 0 && Random.value < 0.70f)
            {
                return weakHeroes[Random.Range(0, weakHeroes.Count)];
            }

            // 3. Otherwise pick a weighted random hero (slightly favoring non-defending targets)
            var nonDefending = new List<BattleUnit>();
            for (int i = 0; i < aliveHeroes.Count; i++)
            {
                if (!aliveHeroes[i].IsDefending)
                {
                    nonDefending.Add(aliveHeroes[i]);
                }
            }

            if (nonDefending.Count > 0 && Random.value < 0.65f)
            {
                return nonDefending[Random.Range(0, nonDefending.Count)];
            }

            return aliveHeroes[Random.Range(0, aliveHeroes.Count)];
        }

        private static BattleUnit FindLowestHpUnit(List<BattleUnit> units)
        {
            BattleUnit lowest = null;
            float lowestRatio = float.MaxValue;

            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit u = units[i];
                if (u.IsAlive && u.NormalizedHp < lowestRatio)
                {
                    lowestRatio = u.NormalizedHp;
                    lowest = u;
                }
            }

            return lowest;
        }
    }
}
