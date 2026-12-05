using System.Collections.Generic;
using RpgProject.Battle.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RpgProject.Battle.Logic
{
    /// <summary>
    /// Manages encounter cycling and battle restarts in the BattleSandbox scene.
    /// Exposes clean methods used by both BattleEndOverlayUI buttons and optional sandbox hotkeys.
    /// </summary>
    public sealed class BattleSandboxRunner : MonoBehaviour
    {
        [SerializeField] private BattleController battleController;
        [SerializeField] private List<UnitDataSO> sandboxParty = new();
        [SerializeField] private List<BattleEncounterSO> sandboxEncounters = new();
        [SerializeField] private List<ItemStack> sandboxItems = new();

        private int _currentEncounterIndex;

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

        private void Update()
        {
            if (battleController == null || Keyboard.current == null || sandboxEncounters.Count == 0)
            {
                return;
            }

            // Quick encounter switcher for sandbox testing
            if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                LoadNextEncounter();
            }
        }

        public void RestartCurrentEncounter()
        {
            if (battleController == null || sandboxEncounters.Count == 0)
            {
                return;
            }

            BattleEncounterSO current = sandboxEncounters[Mathf.Clamp(_currentEncounterIndex, 0, sandboxEncounters.Count - 1)];
            battleController.StartBattle(sandboxParty, current, sandboxItems);
        }

        public void LoadNextEncounter()
        {
            if (battleController == null || sandboxEncounters.Count == 0)
            {
                return;
            }

            _currentEncounterIndex = (_currentEncounterIndex + 1) % sandboxEncounters.Count;
            battleController.StartBattle(sandboxParty, sandboxEncounters[_currentEncounterIndex], sandboxItems);
        }
    }
}
