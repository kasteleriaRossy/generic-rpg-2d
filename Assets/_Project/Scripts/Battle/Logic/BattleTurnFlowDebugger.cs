using System.Collections.Generic;
using System.Text;
using RpgProject.Battle.Data;
using RpgProject.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RpgProject.Battle.Logic
{
    /// <summary>
    /// Temporary Milestone 2 sandbox tester that lets you step through initiative turns
    /// using the keyboard before the Battle HUD is built in Milestone 3.
    /// </summary>
    public sealed class BattleTurnFlowDebugger : MonoBehaviour
    {
        [Tooltip("Referência ao BattleController da cena.")]
        [SerializeField] private BattleController battleController;

        [Tooltip("Lista de encontros alternáveis com a tecla Tab (ex: MockupDuo, BatSwarm6, GiantBoss).")]
        [SerializeField] private List<BattleEncounterSO> testEncounters = new();

        [Tooltip("Party usada ao reiniciar ou alternar encontros.")]
        [SerializeField] private List<UnitDataSO> testParty = new();

        [Tooltip("Itens iniciais para teste.")]
        [SerializeField] private List<ItemStack> testItems = new();

        private int _currentEncounterIndex;

        public void Configure(
            BattleController controller,
            List<UnitDataSO> party,
            List<BattleEncounterSO> encounters,
            List<ItemStack> items)
        {
            battleController = controller;
            testParty = party ?? new List<UnitDataSO>();
            testEncounters = encounters ?? new List<BattleEncounterSO>();
            testItems = items ?? new List<ItemStack>();
        }

        private void OnEnable()
        {
            if (battleController == null)
            {
                return;
            }

            battleController.OnActiveUnitChanged += HandleActiveUnitChanged;
            battleController.OnUnitDamaged += HandleUnitDamaged;
            battleController.OnUnitDefeated += HandleUnitDefeated;
            battleController.OnBattleEnded += HandleBattleEnded;
        }

        private void OnDisable()
        {
            if (battleController == null)
            {
                return;
            }

            battleController.OnActiveUnitChanged -= HandleActiveUnitChanged;
            battleController.OnUnitDamaged -= HandleUnitDamaged;
            battleController.OnUnitDefeated -= HandleUnitDefeated;
            battleController.OnBattleEnded -= HandleBattleEnded;
        }

        private void Update()
        {
            if (battleController == null || Keyboard.current == null)
            {
                return;
            }

            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                TriggerBasicTurnAction();
            }
            else if (Keyboard.current.gKey.wasPressedThisFrame &&
                     battleController.CurrentState == BattleState.PlayerCommand &&
                     battleController.ActiveUnit != null)
            {
                battleController.SubmitCommand(BattleCommand.Defend(battleController.ActiveUnit));
            }
            else if (Keyboard.current.tabKey.wasPressedThisFrame && testEncounters.Count > 0)
            {
                _currentEncounterIndex = (_currentEncounterIndex + 1) % testEncounters.Count;
                BattleEncounterSO nextEncounter = testEncounters[_currentEncounterIndex];
                Debug.Log($"[M2 Test] Switching encounter -> {nextEncounter.EncounterName}");
                battleController.StartBattle(testParty, nextEncounter, testItems);
            }
        }

        private void TriggerBasicTurnAction()
        {
            BattleState state = battleController.CurrentState;
            if (state != BattleState.PlayerCommand && state != BattleState.WaitingForTurn)
            {
                return;
            }

            BattleUnit actor = battleController.ActiveUnit;
            if (actor == null)
            {
                return;
            }

            TeamSide targetSide = actor.Side == TeamSide.Heroes ? TeamSide.Enemies : TeamSide.Heroes;
            List<BattleUnit> candidates = battleController.GetAliveUnits(targetSide);
            if (candidates.Count == 0)
            {
                return;
            }

            SkillDataSO skill = actor.Data.BasicAttack;
            var targets = new List<BattleUnit> { candidates[0] };
            battleController.SubmitCommand(BattleCommand.UseSkill(actor, skill, targets));
        }

        private void HandleActiveUnitChanged(BattleUnit activeUnit)
        {
            IReadOnlyList<BattleUnit> preview = battleController.GetTurnOrderPreview();
            var sb = new StringBuilder();
            sb.Append($"[Turn] Active: {activeUnit.DisplayName} (SPD {activeUnit.Speed}, HP {activeUnit.CurrentHp}/{activeUnit.MaxHp}, MP {activeUnit.CurrentMp}/{activeUnit.MaxMp}) | Queue: ");
            for (int i = 0; i < preview.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(" -> ");
                }

                sb.Append(preview[i].DisplayName);
            }

            Debug.Log(sb.ToString());
        }

        private void HandleUnitDamaged(BattleUnit target, CombatResult result)
        {
            string tag = result.Affinity == ElementAffinity.Weak ? " [WEAK!]" :
                result.Affinity == ElementAffinity.Resistant ? " [RESIST]" : "";
            string guardTag = result.ReducedByGuard ? " [GUARDED]" : "";
            Debug.Log($"[Combat] {target.DisplayName} took -{result.Amount} HP{tag}{guardTag} (Remaining: {target.CurrentHp}/{target.MaxHp})");
        }

        private void HandleUnitDefeated(BattleUnit unit)
        {
            Debug.Log($"[Combat] {unit.DisplayName} was defeated!");
        }

        private void HandleBattleEnded(BattleState endState)
        {
            Debug.Log($"[Battle Ended] Result: {endState}. Press TAB to load the next test encounter!");
        }
    }
}
