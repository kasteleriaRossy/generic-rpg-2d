using System;
using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RpgProject.Core
{
    [Serializable]
    public sealed class PartyMemberState
    {
        public UnitDataSO UnitData;
        public int CurrentHp;
        public int CurrentMp;

        public PartyMemberState(UnitDataSO data)
        {
            UnitData = data;
            CurrentHp = data != null ? data.MaxHp : 1;
            CurrentMp = data != null ? data.MaxMp : 0;
        }
    }

    /// <summary>
    /// Persistent session bridge connecting the Overworld and Battle scenes.
    /// Preserves party HP/MP, consumable inventory, player return position, and defeated map enemies.
    /// </summary>
    public sealed class GameSessionManager : MonoBehaviour
    {
        public const string OverworldSceneName = "Overworld";
        public const string BattleSceneName = "BattleSandbox";

        public static GameSessionManager Instance { get; private set; }

        [Header("Default Session Config")]
        [SerializeField] private List<UnitDataSO> defaultPartyData = new();
        [SerializeField] private List<ItemStack> defaultStartingItems = new();

        private readonly List<PartyMemberState> _partyStates = new();
        private readonly List<ItemStack> _inventoryStacks = new();
        private readonly HashSet<string> _defeatedEnemyIds = new();

        private bool _isInitialized;
        private bool _hasPendingEncounter;
        private BattleEncounterSO _pendingEncounter;
        private string _pendingEnemyInstanceId;
        private Vector3 _overworldReturnPosition;
        private Vector3 _overworldSpawnPosition;
        private bool _hasSavedReturnPosition;
        private float _encounterImmunityUntil;
        private bool _isTransitioning;

        public bool HasPendingEncounter => _hasPendingEncounter && _pendingEncounter != null;
        public BattleEncounterSO PendingEncounter => _pendingEncounter;
        public IReadOnlyList<PartyMemberState> PartyStates => _partyStates;
        public IReadOnlyList<ItemStack> InventoryStacks => _inventoryStacks;
        public int DefeatedEnemyCount => _defeatedEnemyIds.Count;
        public bool IsTransitioning => _isTransitioning;
        public bool IsEncounterImmune => Time.unscaledTime < _encounterImmunityUntil;

        public event Action OnSessionStateChanged;

        public static GameSessionManager GetOrCreate()
        {
            if (Instance != null)
            {
                return Instance;
            }

            GameObject go = new("GameSessionManager");
            return go.AddComponent<GameSessionManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void InitializeIfNeeded(
            IReadOnlyList<UnitDataSO> partyData,
            IReadOnlyList<ItemStack> startingItems,
            Vector3 initialSpawnPosition)
        {
            if (_isInitialized)
            {
                return;
            }

            _overworldSpawnPosition = initialSpawnPosition;
            _overworldReturnPosition = initialSpawnPosition;

            _partyStates.Clear();
            IReadOnlyList<UnitDataSO> sourceParty = (partyData != null && partyData.Count > 0) ? partyData : defaultPartyData;
            if (sourceParty != null)
            {
                for (int i = 0; i < sourceParty.Count; i++)
                {
                    if (sourceParty[i] != null)
                    {
                        _partyStates.Add(new PartyMemberState(sourceParty[i]));
                    }
                }
            }

            _inventoryStacks.Clear();
            IReadOnlyList<ItemStack> sourceItems = (startingItems != null && startingItems.Count > 0) ? startingItems : defaultStartingItems;
            if (sourceItems != null)
            {
                for (int i = 0; i < sourceItems.Count; i++)
                {
                    if (sourceItems[i].Item != null && sourceItems[i].Quantity > 0)
                    {
                        _inventoryStacks.Add(sourceItems[i]);
                    }
                }
            }

            _isInitialized = true;
            OnSessionStateChanged?.Invoke();
        }

        public bool IsEnemyDefeated(string enemyInstanceId)
        {
            return !string.IsNullOrEmpty(enemyInstanceId) && _defeatedEnemyIds.Contains(enemyInstanceId);
        }

        public bool TryGetReturnPosition(out Vector3 position)
        {
            if (_hasSavedReturnPosition)
            {
                position = _overworldReturnPosition;
                return true;
            }

            position = _overworldSpawnPosition;
            return false;
        }

        public void RestoreFullParty()
        {
            for (int i = 0; i < _partyStates.Count; i++)
            {
                PartyMemberState member = _partyStates[i];
                if (member?.UnitData != null)
                {
                    member.CurrentHp = member.UnitData.MaxHp;
                    member.CurrentMp = member.UnitData.MaxMp;
                }
            }

            OnSessionStateChanged?.Invoke();
        }

        public void StartBattleFromOverworld(
            string enemyInstanceId,
            BattleEncounterSO encounter,
            Vector3 playerWorldPosition)
        {
            if (_isTransitioning || encounter == null)
            {
                return;
            }

            _pendingEnemyInstanceId = enemyInstanceId;
            _pendingEncounter = encounter;
            _hasPendingEncounter = true;
            _overworldReturnPosition = playerWorldPosition;
            _hasSavedReturnPosition = true;

            LoadSceneWithFade(BattleSceneName);
        }

        public void SyncPostBattleState(
            BattleState resultState,
            IReadOnlyList<BattleUnit> heroes,
            IReadOnlyList<ItemStack> remainingItems)
        {
            if (!_hasPendingEncounter)
            {
                return;
            }

            if (resultState == BattleState.Victory && !string.IsNullOrEmpty(_pendingEnemyInstanceId))
            {
                _defeatedEnemyIds.Add(_pendingEnemyInstanceId);
            }

            if (heroes != null && heroes.Count > 0)
            {
                for (int i = 0; i < heroes.Count && i < _partyStates.Count; i++)
                {
                    BattleUnit hero = heroes[i];
                    // Keep surviving HP (if hero fell during a won battle, revive with 1 HP for next fight)
                    int savedHp = resultState == BattleState.Defeat
                        ? hero.MaxHp
                        : Mathf.Max(1, hero.CurrentHp);
                    int savedMp = resultState == BattleState.Defeat
                        ? hero.MaxMp
                        : hero.CurrentMp;

                    _partyStates[i].CurrentHp = savedHp;
                    _partyStates[i].CurrentMp = savedMp;
                }
            }

            if (remainingItems != null)
            {
                _inventoryStacks.Clear();
                for (int i = 0; i < remainingItems.Count; i++)
                {
                    if (remainingItems[i].Item != null && remainingItems[i].Quantity > 0)
                    {
                        _inventoryStacks.Add(remainingItems[i]);
                    }
                }
            }

            OnSessionStateChanged?.Invoke();
        }

        public void ReturnToOverworld(bool grantImmunity, bool resetToCamp = false)
        {
            if (_isTransitioning)
            {
                return;
            }

            if (resetToCamp)
            {
                RestoreFullParty();
                _overworldReturnPosition = _overworldSpawnPosition;
                _hasSavedReturnPosition = true;
            }

            if (grantImmunity)
            {
                _encounterImmunityUntil = Time.unscaledTime + 2.5f;
            }

            _hasPendingEncounter = false;
            _pendingEncounter = null;
            _pendingEnemyInstanceId = null;

            LoadSceneWithFade(OverworldSceneName);
        }

        public void RetryPendingEncounter()
        {
            if (_isTransitioning || _pendingEncounter == null)
            {
                return;
            }

            RestoreFullParty();
            LoadSceneWithFade(BattleSceneName);
        }

        private void LoadSceneWithFade(string sceneName)
        {
            _isTransitioning = true;
            SceneTransitionFader fader = SceneTransitionFader.GetOrCreate();
            fader.TransitionToScene(sceneName, () => _isTransitioning = false);
        }
    }
}
