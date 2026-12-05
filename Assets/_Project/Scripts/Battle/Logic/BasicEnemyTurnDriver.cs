using System.Collections;
using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RpgProject.Battle.Logic
{
    /// <summary>
    /// Simple enemy auto-turn driver and sandbox hotkeys (R = restart, Tab = cycle test encounter)
    /// used in Milestone 3 so enemy turns flow naturally while testing the Battle HUD.
    /// Will be upgraded into full smart EnemyAIController in Milestone 4.
    /// </summary>
    public sealed class BasicEnemyTurnDriver : MonoBehaviour
    {
        [SerializeField] private BattleController battleController;
        [SerializeField] private float enemyThinkDelay = 0.55f;

        [Header("Sandbox Hotkeys (R / Tab)")]
        [SerializeField] private List<UnitDataSO> sandboxParty = new();
        [SerializeField] private List<BattleEncounterSO> sandboxEncounters = new();
        [SerializeField] private List<ItemStack> sandboxItems = new();

        private Coroutine _enemyTurnRoutine;
        private int _encounterIndex;

        public void Configure(
            BattleController controller,
            List<UnitDataSO> party,
            List<BattleEncounterSO> encounters,
            List<ItemStack> items)
        {
            battleController = controller;
            sandboxParty = party ?? new List<UnitDataSO>();
            sandboxEncounters = encounters ?? new List<BattleEncounterSO>();
            sandboxItems = items ?? new List<ItemStack>();
        }

        private void OnEnable()
        {
            if (battleController != null)
            {
                battleController.OnStateChanged += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            if (battleController != null)
            {
                battleController.OnStateChanged -= HandleStateChanged;
            }

            if (_enemyTurnRoutine != null)
            {
                StopCoroutine(_enemyTurnRoutine);
                _enemyTurnRoutine = null;
            }
        }

        private void Update()
        {
            if (battleController == null || Keyboard.current == null || sandboxEncounters.Count == 0)
            {
                return;
            }

            if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                _encounterIndex = (_encounterIndex + 1) % sandboxEncounters.Count;
                RestartWithEncounter(sandboxEncounters[_encounterIndex]);
            }
            else if (Keyboard.current.rKey.wasPressedThisFrame &&
                     (battleController.CurrentState == BattleState.Victory ||
                      battleController.CurrentState == BattleState.Defeat ||
                      battleController.CurrentState == BattleState.Fled))
            {
                RestartWithEncounter(sandboxEncounters[_encounterIndex]);
            }
        }

        private void RestartWithEncounter(BattleEncounterSO encounter)
        {
            if (_enemyTurnRoutine != null)
            {
                StopCoroutine(_enemyTurnRoutine);
                _enemyTurnRoutine = null;
            }

            battleController.StartBattle(sandboxParty, encounter, sandboxItems);
        }

        private void HandleStateChanged(BattleState state)
        {
            if (state != BattleState.WaitingForTurn)
            {
                return;
            }

            if (_enemyTurnRoutine != null)
            {
                StopCoroutine(_enemyTurnRoutine);
            }

            _enemyTurnRoutine = StartCoroutine(ExecuteEnemyBasicAttackRoutine());
        }

        private IEnumerator ExecuteEnemyBasicAttackRoutine()
        {
            yield return new WaitForSeconds(enemyThinkDelay);

            BattleUnit enemy = battleController != null ? battleController.ActiveUnit : null;
            if (enemy == null || !enemy.IsAlive || enemy.Side != TeamSide.Enemies)
            {
                _enemyTurnRoutine = null;
                yield break;
            }

            List<BattleUnit> aliveHeroes = battleController.GetAliveUnits(TeamSide.Heroes);
            if (aliveHeroes.Count == 0)
            {
                _enemyTurnRoutine = null;
                yield break;
            }

            BattleUnit randomTarget = aliveHeroes[Random.Range(0, aliveHeroes.Count)];
            SkillDataSO skill = enemy.Data.BasicAttack;
            battleController.SubmitCommand(BattleCommand.UseSkill(enemy, skill, new List<BattleUnit> { randomTarget }));
            _enemyTurnRoutine = null;
        }
    }
}
