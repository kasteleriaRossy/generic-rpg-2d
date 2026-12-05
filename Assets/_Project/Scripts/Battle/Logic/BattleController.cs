using System;
using System.Collections;
using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Battle.Visuals;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Logic
{
    /// <summary>
    /// Core turn-based battle state machine and event hub.
    /// Completely decoupled from HUD and visuals via C# events.
    /// </summary>
    public sealed class BattleController : MonoBehaviour
    {
        [Header("Default Sandbox Setup")]
        [Tooltip("Heróis que entram na batalha (teste 1, 2, 3 ou 4 heróis livremente!).")]
        [SerializeField] private List<UnitDataSO> defaultParty = new();

        [Tooltip("Encontro de inimigos e cenário a carregar (ex: MockupDuo, BatSwarm6, GiantBoss).")]
        [SerializeField] private BattleEncounterSO defaultEncounter;

        [Tooltip("Itens consumíveis disponíveis no início da batalha.")]
        [SerializeField] private List<ItemStack> defaultItems = new();

        [Tooltip("Iniciar a batalha automaticamente no Start (útil na cena BattleSandbox).")]
        [SerializeField] private bool autoStartOnPlay = true;

        [Header("Scene Links")]
        [Tooltip("Componente que renderiza o cenário e instancia os visuais dos combatentes.")]
        [SerializeField] private BattleArenaView arenaView;

        [Header("Pacing")]
        [Tooltip("Quantos turnos futuros são calculados para a barra de iniciativa.")]
        [Min(3)]
        [SerializeField] private int turnPreviewLength = 7;

        [Tooltip("Duração base da janela de execução de cada ação antes de avançar o turno.")]
        [SerializeField] private float actionDurationSeconds = 0.65f;

        private readonly List<BattleUnit> _heroes = new();
        private readonly List<BattleUnit> _enemies = new();
        private readonly List<BattleUnit> _allUnits = new();
        private readonly TurnOrderSystem _turnOrderSystem = new();
        private readonly BattleInventory _inventory = new();

        private BattleEncounterSO _currentEncounter;
        private BattleState _currentState = BattleState.Setup;
        private BattleUnit _activeUnit;
        private Coroutine _executionRoutine;

        public BattleState CurrentState => _currentState;
        public BattleUnit ActiveUnit => _activeUnit;
        public BattleEncounterSO CurrentEncounter => _currentEncounter;
        public IReadOnlyList<BattleUnit> Heroes => _heroes;
        public IReadOnlyList<BattleUnit> Enemies => _enemies;
        public IReadOnlyList<BattleUnit> AllUnits => _allUnits;
        public BattleInventory Inventory => _inventory;

        public event Action<BattleEncounterSO> OnBattleStarted;
        public event Action<BattleState> OnStateChanged;
        public event Action<BattleUnit> OnActiveUnitChanged;
        public event Action<IReadOnlyList<BattleUnit>> OnTurnOrderUpdated;
        public event Action<BattleCommand> OnActionStarted;
        public event Action<BattleUnit, CombatResult> OnUnitDamaged;
        public event Action<BattleUnit, int> OnUnitHealed;
        public event Action<BattleUnit, int> OnUnitMpChanged;
        public event Action<BattleUnit> OnUnitDefeated;
        public event Action<BattleState> OnBattleEnded;

        private void Awake()
        {
            if (arenaView != null)
            {
                arenaView.Bind(this);
            }
        }

        private void Start()
        {
            if (GameSessionManager.Instance != null && GameSessionManager.Instance.HasPendingEncounter)
            {
                StartBattleFromSession(GameSessionManager.Instance);
                return;
            }

            if (autoStartOnPlay && defaultEncounter != null && defaultParty.Count > 0)
            {
                StartBattle(defaultParty, defaultEncounter, defaultItems);
            }
        }

        private void StartBattleFromSession(GameSessionManager session)
        {
            var partyData = new List<UnitDataSO>(session.PartyStates.Count);
            for (int i = 0; i < session.PartyStates.Count; i++)
            {
                if (session.PartyStates[i]?.UnitData != null)
                {
                    partyData.Add(session.PartyStates[i].UnitData);
                }
            }

            StartBattle(partyData, session.PendingEncounter, session.InventoryStacks, session.PartyStates);
        }

        public void ConfigureSandbox(
            List<UnitDataSO> party,
            BattleEncounterSO encounter,
            List<ItemStack> items,
            BattleArenaView arena)
        {
            defaultParty = party ?? new List<UnitDataSO>();
            defaultEncounter = encounter;
            defaultItems = items ?? new List<ItemStack>();
            arenaView = arena;
        }

        public void StartBattle(
            IReadOnlyList<UnitDataSO> partyData,
            BattleEncounterSO encounter,
            IReadOnlyList<ItemStack> startingItems,
            IReadOnlyList<PartyMemberState> savedPartyStates = null)
        {
            if (_executionRoutine != null)
            {
                StopCoroutine(_executionRoutine);
                _executionRoutine = null;
            }

            _currentEncounter = encounter;
            _heroes.Clear();
            _enemies.Clear();
            _allUnits.Clear();
            _activeUnit = null;

            SetState(BattleState.Setup);

            if (partyData != null)
            {
                for (int i = 0; i < partyData.Count; i++)
                {
                    if (partyData[i] == null)
                    {
                        continue;
                    }

                    BattleUnit hero = new(partyData[i], TeamSide.Heroes, i);
                    if (savedPartyStates != null && i < savedPartyStates.Count && savedPartyStates[i] != null)
                    {
                        hero.SetInitialResources(savedPartyStates[i].CurrentHp, savedPartyStates[i].CurrentMp);
                    }

                    _heroes.Add(hero);
                    _allUnits.Add(hero);
                }
            }

            if (encounter != null && encounter.Enemies != null)
            {
                // Count duplicates so multiple bats get clean suffixes (Morcego A, Morcego B...)
                var duplicateCounts = new Dictionary<UnitDataSO, int>();
                for (int i = 0; i < encounter.Enemies.Count; i++)
                {
                    UnitDataSO enemyData = encounter.Enemies[i].UnitData;
                    if (enemyData == null)
                    {
                        continue;
                    }

                    duplicateCounts.TryGetValue(enemyData, out int count);
                    duplicateCounts[enemyData] = count + 1;
                }

                var seenCounts = new Dictionary<UnitDataSO, int>();
                for (int i = 0; i < encounter.Enemies.Count; i++)
                {
                    UnitDataSO enemyData = encounter.Enemies[i].UnitData;
                    if (enemyData == null)
                    {
                        continue;
                    }

                    seenCounts.TryGetValue(enemyData, out int indexForType);
                    seenCounts[enemyData] = indexForType + 1;

                    string displayName = duplicateCounts[enemyData] > 1
                        ? $"{enemyData.DisplayName} {(char)('A' + indexForType)}"
                        : enemyData.DisplayName;

                    BattleUnit enemy = new(enemyData, TeamSide.Enemies, i, displayName);
                    _enemies.Add(enemy);
                    _allUnits.Add(enemy);
                }
            }

            _inventory.Initialize(startingItems);
            _turnOrderSystem.Initialize(_allUnits);

            OnBattleStarted?.Invoke(_currentEncounter);
            AdvanceToNextTurn();
        }

        public IReadOnlyList<BattleUnit> GetTurnOrderPreview()
        {
            return _turnOrderSystem.GetUpcomingTurnPreview(_activeUnit, turnPreviewLength);
        }

        public List<BattleUnit> GetAliveUnits(TeamSide side)
        {
            List<BattleUnit> source = side == TeamSide.Heroes ? _heroes : _enemies;
            var alive = new List<BattleUnit>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i].IsAlive)
                {
                    alive.Add(source[i]);
                }
            }

            return alive;
        }

        public void SetTargetSelectionMode(bool selectingTarget)
        {
            if (_currentState != BattleState.PlayerCommand && _currentState != BattleState.TargetSelection)
            {
                return;
            }

            SetState(selectingTarget ? BattleState.TargetSelection : BattleState.PlayerCommand);
        }

        public bool SubmitCommand(BattleCommand command)
        {
            if (command == null || command.Actor != _activeUnit)
            {
                return false;
            }

            if (_currentState != BattleState.PlayerCommand &&
                _currentState != BattleState.TargetSelection &&
                _currentState != BattleState.WaitingForTurn)
            {
                return false;
            }

            if (_executionRoutine != null)
            {
                return false;
            }

            _executionRoutine = StartCoroutine(ExecuteCommandRoutine(command));
            return true;
        }

        private void AdvanceToNextTurn()
        {
            if (CheckAndHandleBattleEnd())
            {
                return;
            }

            _activeUnit = _turnOrderSystem.AdvanceNextTurn();
            if (_activeUnit == null)
            {
                return;
            }

            // Defending lasts until the unit's next turn starts
            _activeUnit.SetDefending(false);

            OnActiveUnitChanged?.Invoke(_activeUnit);
            OnTurnOrderUpdated?.Invoke(GetTurnOrderPreview());

            SetState(_activeUnit.Side == TeamSide.Heroes
                ? BattleState.PlayerCommand
                : BattleState.WaitingForTurn);
        }

        private IEnumerator ExecuteCommandRoutine(BattleCommand command)
        {
            SetState(BattleState.ExecutingAction);
            OnActionStarted?.Invoke(command);

            yield return new WaitForSeconds(actionDurationSeconds * 0.45f);

            switch (command.ActionType)
            {
                case BattleActionType.Skill:
                    ResolveSkill(command);
                    break;
                case BattleActionType.Defend:
                    ResolveDefend(command.Actor);
                    break;
                case BattleActionType.Item:
                    ResolveItem(command);
                    break;
                case BattleActionType.Flee:
                    if (ResolveFlee())
                    {
                        _executionRoutine = null;
                        yield break;
                    }
                    break;
            }

            yield return new WaitForSeconds(actionDurationSeconds * 0.55f);

            _executionRoutine = null;
            AdvanceToNextTurn();
        }

        private void ResolveSkill(BattleCommand command)
        {
            SkillDataSO skill = command.Skill;
            if (skill == null || !command.Actor.SpendMp(skill.MpCost))
            {
                return;
            }

            if (skill.MpCost > 0)
            {
                OnUnitMpChanged?.Invoke(command.Actor, -skill.MpCost);
            }

            for (int i = 0; i < command.Targets.Count; i++)
            {
                BattleUnit target = command.Targets[i];
                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                CombatResult result = CombatCalculator.CalculateSkillEffect(command.Actor, target, skill);
                if (result.IsHeal)
                {
                    int healed = target.ApplyHeal(result.Amount);
                    OnUnitHealed?.Invoke(target, healed);
                }
                else
                {
                    target.ApplyDamage(result.Amount);
                    OnUnitDamaged?.Invoke(target, result);

                    if (!target.IsAlive)
                    {
                        OnUnitDefeated?.Invoke(target);
                        OnTurnOrderUpdated?.Invoke(GetTurnOrderPreview());
                    }
                }
            }
        }

        private void ResolveDefend(BattleUnit actor)
        {
            actor.SetDefending(true);
            int mpGain = CombatCalculator.CalculateGuardMpRecovery(actor);
            int restored = actor.RestoreMp(mpGain);
            if (restored > 0)
            {
                OnUnitMpChanged?.Invoke(actor, restored);
            }
        }

        private void ResolveItem(BattleCommand command)
        {
            ItemDataSO item = command.Item;
            if (item == null || !_inventory.TryConsume(item))
            {
                return;
            }

            for (int i = 0; i < command.Targets.Count; i++)
            {
                BattleUnit target = command.Targets[i];
                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                if (item.HpRestore > 0)
                {
                    int healed = target.ApplyHeal(item.HpRestore);
                    OnUnitHealed?.Invoke(target, healed);
                }

                if (item.MpRestore > 0)
                {
                    int restored = target.RestoreMp(item.MpRestore);
                    if (restored > 0)
                    {
                        OnUnitMpChanged?.Invoke(target, restored);
                    }
                }
            }
        }

        private bool ResolveFlee()
        {
            if (_currentEncounter != null && !_currentEncounter.CanFlee)
            {
                return false;
            }

            GameSessionManager.Instance?.SyncPostBattleState(BattleState.Fled, _heroes, _inventory.Stacks);
            SetState(BattleState.Fled);
            OnBattleEnded?.Invoke(BattleState.Fled);
            return true;
        }

        private bool CheckAndHandleBattleEnd()
        {
            bool anyHeroAlive = HasAliveUnit(_heroes);
            bool anyEnemyAlive = HasAliveUnit(_enemies);

            if (!anyEnemyAlive)
            {
                GameSessionManager.Instance?.SyncPostBattleState(BattleState.Victory, _heroes, _inventory.Stacks);
                SetState(BattleState.Victory);
                OnBattleEnded?.Invoke(BattleState.Victory);
                return true;
            }

            if (!anyHeroAlive)
            {
                GameSessionManager.Instance?.SyncPostBattleState(BattleState.Defeat, _heroes, _inventory.Stacks);
                SetState(BattleState.Defeat);
                OnBattleEnded?.Invoke(BattleState.Defeat);
                return true;
            }

            return false;
        }

        private static bool HasAliveUnit(List<BattleUnit> units)
        {
            for (int i = 0; i < units.Count; i++)
            {
                if (units[i].IsAlive)
                {
                    return true;
                }
            }

            return false;
        }

        private void SetState(BattleState nextState)
        {
            if (_currentState == nextState)
            {
                return;
            }

            _currentState = nextState;
            OnStateChanged?.Invoke(_currentState);
        }
    }
}
