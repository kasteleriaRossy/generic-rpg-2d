using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace RpgProject.Battle.UI
{
    /// <summary>
    /// Orchestrates the entire mockup-inspired Battle HUD (timeline, 2x2 command grid, submenus,
    /// active hero status panel, and target selection) strictly via BattleController events.
    /// </summary>
    public sealed class BattleHUDController : MonoBehaviour
    {
        private enum MenuLayer
        {
            Hidden = 0,
            CommandGrid = 1,
            SkillsSubmenu = 2,
            ItemsSubmenu = 3,
            TargetSelection = 4
        }

        [Header("Core Links")]
        [SerializeField] private BattleController battleController;
        [SerializeField] private TargetSelectionController targetSelector;

        [Header("HUD Zones")]
        [SerializeField] private TurnTimelineUI turnTimelineUI;
        [SerializeField] private ActiveHeroPanelUI activeHeroPanelUI;

        [Header("2x2 Command Grid")]
        [SerializeField] private CommandButtonUI attackSkillsButton;
        [SerializeField] private CommandButtonUI defendButton;
        [SerializeField] private CommandButtonUI itemsButton;
        [SerializeField] private CommandButtonUI fleeButton;
        [SerializeField] private TextMeshProUGUI commandCaptionText;

        [Header("Submenu Panel")]
        [SerializeField] private GameObject submenuRoot;
        [SerializeField] private TextMeshProUGUI submenuHeaderText;
        [SerializeField] private TextMeshProUGUI submenuDescriptionText;
        [SerializeField] private List<SubmenuEntryButtonUI> submenuButtons = new();

        [Header("Status Banner & End Overlay")]
        [SerializeField] private GameObject statusBannerRoot;
        [SerializeField] private TextMeshProUGUI statusBannerText;
        [SerializeField] private BattleEndOverlayUI endOverlayUI;
        [SerializeField] private BattleSandboxRunner sandboxRunner;

        private MenuLayer _currentLayer = MenuLayer.Hidden;
        private BattleUnit _lastDisplayedHero;
        private int _turnsPlayed;
        private int _partyDamageDealt;
        private BattleState _lastEndState = BattleState.Victory;

        public void SetEndOverlayReferences(BattleEndOverlayUI overlay, BattleSandboxRunner runner)
        {
            endOverlayUI = overlay;
            sandboxRunner = runner;
        }

        public void ConfigureReferences(
            BattleController controller,
            TargetSelectionController selector,
            TurnTimelineUI timeline,
            ActiveHeroPanelUI heroPanel,
            CommandButtonUI attackBtn,
            CommandButtonUI defBtn,
            CommandButtonUI itemBtn,
            CommandButtonUI runBtn,
            TextMeshProUGUI captionText,
            GameObject subRoot,
            TextMeshProUGUI subHeader,
            TextMeshProUGUI subDesc,
            List<SubmenuEntryButtonUI> subButtons,
            GameObject statusRoot,
            TextMeshProUGUI statusText)
        {
            battleController = controller;
            targetSelector = selector;
            turnTimelineUI = timeline;
            activeHeroPanelUI = heroPanel;
            attackSkillsButton = attackBtn;
            defendButton = defBtn;
            itemsButton = itemBtn;
            fleeButton = runBtn;
            commandCaptionText = captionText;
            submenuRoot = subRoot;
            submenuHeaderText = subHeader;
            submenuDescriptionText = subDesc;
            submenuButtons = subButtons ?? new List<SubmenuEntryButtonUI>();
            statusBannerRoot = statusRoot;
            statusBannerText = statusText;
        }

        private void Awake()
        {
            WireCommandButtons();
            if (submenuRoot != null) submenuRoot.SetActive(false);
            if (statusBannerRoot != null) statusBannerRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (battleController == null)
            {
                return;
            }

            battleController.OnBattleStarted += HandleBattleStarted;
            battleController.OnStateChanged += HandleStateChanged;
            battleController.OnActiveUnitChanged += HandleActiveUnitChanged;
            battleController.OnTurnOrderUpdated += HandleTurnOrderUpdated;
            battleController.OnActionStarted += HandleActionStarted;
            battleController.OnUnitDamaged += HandleUnitStatsChanged;
            battleController.OnUnitHealed += HandleUnitHealed;
            battleController.OnUnitMpChanged += HandleUnitMpChanged;
            battleController.OnUnitDefeated += HandleUnitDefeated;
            battleController.OnBattleEnded += HandleBattleEnded;

            if (endOverlayUI != null)
            {
                endOverlayUI.OnPrimaryClicked += HandleEndOverlayPrimary;
                endOverlayUI.OnSecondaryClicked += HandleEndOverlaySecondary;
            }
        }

        private void OnDisable()
        {
            if (battleController == null)
            {
                return;
            }

            battleController.OnBattleStarted -= HandleBattleStarted;
            battleController.OnStateChanged -= HandleStateChanged;
            battleController.OnActiveUnitChanged -= HandleActiveUnitChanged;
            battleController.OnTurnOrderUpdated -= HandleTurnOrderUpdated;
            battleController.OnActionStarted -= HandleActionStarted;
            battleController.OnUnitDamaged -= HandleUnitStatsChanged;
            battleController.OnUnitHealed -= HandleUnitHealed;
            battleController.OnUnitMpChanged -= HandleUnitMpChanged;
            battleController.OnUnitDefeated -= HandleUnitDefeated;
            battleController.OnBattleEnded -= HandleBattleEnded;

            if (endOverlayUI != null)
            {
                endOverlayUI.OnPrimaryClicked -= HandleEndOverlayPrimary;
                endOverlayUI.OnSecondaryClicked -= HandleEndOverlaySecondary;
            }
        }

        private void Update()
        {
            if (_currentLayer != MenuLayer.SkillsSubmenu && _currentLayer != MenuLayer.ItemsSubmenu)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            Gamepad gp = Gamepad.current;
            Mouse mouse = Mouse.current;

            bool backPressed =
                (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame)) ||
                (gp != null && gp.buttonEast.wasPressedThisFrame) ||
                (mouse != null && mouse.rightButton.wasPressedThisFrame);

            if (backPressed)
            {
                OpenCommandGrid();
            }
        }

        private void WireCommandButtons()
        {
            if (attackSkillsButton != null)
            {
                attackSkillsButton.Button.onClick.RemoveAllListeners();
                attackSkillsButton.Button.onClick.AddListener(OpenSkillsSubmenu);
                attackSkillsButton.OnFocused += HandleCommandFocused;
            }

            if (defendButton != null)
            {
                defendButton.Button.onClick.RemoveAllListeners();
                defendButton.Button.onClick.AddListener(HandleDefendClicked);
                defendButton.OnFocused += HandleCommandFocused;
            }

            if (itemsButton != null)
            {
                itemsButton.Button.onClick.RemoveAllListeners();
                itemsButton.Button.onClick.AddListener(OpenItemsSubmenu);
                itemsButton.OnFocused += HandleCommandFocused;
            }

            if (fleeButton != null)
            {
                fleeButton.Button.onClick.RemoveAllListeners();
                fleeButton.Button.onClick.AddListener(HandleFleeClicked);
                fleeButton.OnFocused += HandleCommandFocused;
            }
        }

        private void HandleBattleStarted(BattleEncounterSO encounter)
        {
            _turnsPlayed = 0;
            _partyDamageDealt = 0;
            _lastDisplayedHero = battleController.Heroes.Count > 0 ? battleController.Heroes[0] : null;
            if (_lastDisplayedHero != null)
            {
                activeHeroPanelUI?.DisplayUnit(_lastDisplayedHero);
            }

            if (statusBannerRoot != null)
            {
                statusBannerRoot.SetActive(false);
            }

            endOverlayUI?.Hide();
            targetSelector?.ForceClose();
        }

        private void HandleActiveUnitChanged(BattleUnit activeUnit)
        {
            if (activeUnit == null)
            {
                return;
            }

            _turnsPlayed++;

            if (activeUnit.Side == TeamSide.Heroes)
            {
                _lastDisplayedHero = activeUnit;
                activeHeroPanelUI?.DisplayUnit(activeUnit);
            }
            else if (_lastDisplayedHero != null)
            {
                activeHeroPanelUI?.Refresh();
            }

            RefreshTimeline();
        }

        private void HandleActionStarted(BattleCommand command)
        {
            if (command?.Actor == null)
            {
                return;
            }

            string announcement = command.ActionType switch
            {
                BattleActionType.Skill when command.Skill != null =>
                    $"{command.Actor.DisplayName.ToUpperInvariant()} usou {command.Skill.DisplayName.ToUpperInvariant()}!",
                BattleActionType.Defend =>
                    $"{command.Actor.DisplayName.ToUpperInvariant()} assumiu postura de DEFESA (+MP)!",
                BattleActionType.Item when command.Item != null =>
                    $"{command.Actor.DisplayName.ToUpperInvariant()} usou {command.Item.DisplayName.ToUpperInvariant()}!",
                BattleActionType.Flee =>
                    $"{command.Actor.DisplayName.ToUpperInvariant()} tentou FUGIR...",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(announcement))
            {
                ShowStatusBanner(announcement);
            }
        }

        private void HandleStateChanged(BattleState newState)
        {
            switch (newState)
            {
                case BattleState.PlayerCommand:
                    if (statusBannerRoot != null) statusBannerRoot.SetActive(false);
                    OpenCommandGrid();
                    break;

                case BattleState.WaitingForTurn:
                    CloseAllMenus();
                    if (battleController.ActiveUnit != null)
                    {
                        ShowStatusBanner($"Turno de {battleController.ActiveUnit.DisplayName}...");
                    }
                    break;

                case BattleState.ExecutingAction:
                    CloseAllMenus();
                    break;
            }
        }

        private void HandleTurnOrderUpdated(IReadOnlyList<BattleUnit> preview)
        {
            turnTimelineUI?.Refresh(preview, battleController.AllUnits);
        }

        private void HandleUnitStatsChanged(BattleUnit target, CombatResult result)
        {
            if (target != null && target.Side == TeamSide.Enemies && !result.IsHeal)
            {
                _partyDamageDealt += result.Amount;
            }

            RefreshTimeline();
            activeHeroPanelUI?.Refresh();
        }

        private void HandleUnitHealed(BattleUnit target, int _)
        {
            RefreshTimeline();
            activeHeroPanelUI?.Refresh();
        }

        private void HandleUnitMpChanged(BattleUnit target, int _)
        {
            RefreshTimeline();
            activeHeroPanelUI?.Refresh();
        }

        private void HandleUnitDefeated(BattleUnit target)
        {
            RefreshTimeline();
            activeHeroPanelUI?.Refresh();
        }

        private void HandleBattleEnded(BattleState endState)
        {
            _lastEndState = endState;
            CloseAllMenus();
            if (statusBannerRoot != null)
            {
                statusBannerRoot.SetActive(false);
            }

            if (endOverlayUI != null)
            {
                string encounterTitle = battleController.CurrentEncounter != null
                    ? battleController.CurrentEncounter.EncounterName
                    : "Batalha";
                int surviving = battleController.GetAliveUnits(TeamSide.Heroes).Count;
                int totalHeroes = battleController.Heroes.Count;

                bool fromOverworld = GameSessionManager.Instance != null && GameSessionManager.Instance.HasPendingEncounter;
                string primaryLabel = "JOGAR NOVAMENTE";
                string secondaryLabel = "PRÓXIMO ENCONTRO";

                if (fromOverworld)
                {
                    if (endState == BattleState.Defeat)
                    {
                        primaryLabel = "TENTAR NOVAMENTE";
                        secondaryLabel = "VOLTAR À VILA";
                    }
                    else
                    {
                        primaryLabel = "VOLTAR AO MAPA";
                        secondaryLabel = "REVANCHE";
                    }
                }

                endOverlayUI.Show(
                    endState,
                    encounterTitle,
                    _turnsPlayed,
                    _partyDamageDealt,
                    surviving,
                    totalHeroes,
                    primaryLabel,
                    secondaryLabel);
                return;
            }

            string fallbackMessage = endState switch
            {
                BattleState.Victory => "VITÓRIA!",
                BattleState.Defeat => "DERROTA...",
                BattleState.Fled => "VOCÊ FUGIU DA BATALHA!",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(fallbackMessage))
            {
                ShowStatusBanner(fallbackMessage);
            }
        }

        private void HandleEndOverlayPrimary()
        {
            endOverlayUI?.Hide();

            if (GameSessionManager.Instance != null && GameSessionManager.Instance.HasPendingEncounter)
            {
                if (_lastEndState == BattleState.Defeat)
                {
                    GameSessionManager.Instance.RetryPendingEncounter();
                }
                else
                {
                    bool grantImmunity = _lastEndState == BattleState.Fled;
                    GameSessionManager.Instance.ReturnToOverworld(grantImmunity, resetToCamp: false);
                }

                return;
            }

            sandboxRunner?.RestartCurrentEncounter();
        }

        private void HandleEndOverlaySecondary()
        {
            endOverlayUI?.Hide();

            if (GameSessionManager.Instance != null && GameSessionManager.Instance.HasPendingEncounter)
            {
                if (_lastEndState == BattleState.Defeat)
                {
                    GameSessionManager.Instance.ReturnToOverworld(grantImmunity: true, resetToCamp: true);
                }
                else
                {
                    GameSessionManager.Instance.RetryPendingEncounter();
                }

                return;
            }

            sandboxRunner?.LoadNextEncounter();
        }

        private void RefreshTimeline()
        {
            if (battleController == null || turnTimelineUI == null)
            {
                return;
            }

            turnTimelineUI.Refresh(battleController.GetTurnOrderPreview(), battleController.AllUnits);
        }

        private void OpenCommandGrid()
        {
            _currentLayer = MenuLayer.CommandGrid;
            if (submenuRoot != null)
            {
                submenuRoot.SetActive(false);
            }

            bool hasItems = battleController != null && battleController.Inventory.Stacks.Count > 0;
            bool canFlee = battleController == null || battleController.CurrentEncounter == null || battleController.CurrentEncounter.CanFlee;

            SetCommandGridInteractable(true, hasItems, canFlee);

            if (attackSkillsButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(attackSkillsButton.gameObject);
                attackSkillsButton.SetSelectedVisual(true);
                HandleCommandFocused(attackSkillsButton);
            }
        }

        private void CloseAllMenus()
        {
            _currentLayer = MenuLayer.Hidden;
            targetSelector?.ForceClose();

            if (submenuRoot != null)
            {
                submenuRoot.SetActive(false);
            }

            SetCommandGridInteractable(false, false, false);
            if (commandCaptionText != null)
            {
                commandCaptionText.SetText(string.Empty);
            }
        }

        private void SetCommandGridInteractable(bool enabled, bool itemsAvailable, bool fleeAvailable)
        {
            attackSkillsButton?.SetInteractable(enabled);
            defendButton?.SetInteractable(enabled);
            itemsButton?.SetInteractable(enabled && itemsAvailable);
            fleeButton?.SetInteractable(enabled && fleeAvailable);
        }

        private void HandleCommandFocused(CommandButtonUI btn)
        {
            if (commandCaptionText != null && btn != null)
            {
                commandCaptionText.SetText(btn.LabelText);
            }
        }

        private void OpenSkillsSubmenu()
        {
            BattleUnit actor = battleController?.ActiveUnit;
            if (actor == null)
            {
                return;
            }

            _currentLayer = MenuLayer.SkillsSubmenu;
            SetCommandGridInteractable(false, false, false);

            var allSkills = new List<SkillDataSO>();
            if (actor.Data.BasicAttack != null)
            {
                allSkills.Add(actor.Data.BasicAttack);
            }

            if (actor.Data.Skills != null)
            {
                for (int i = 0; i < actor.Data.Skills.Count; i++)
                {
                    if (actor.Data.Skills[i] != null)
                    {
                        allSkills.Add(actor.Data.Skills[i]);
                    }
                }
            }

            if (submenuHeaderText != null)
            {
                submenuHeaderText.SetText($"ATACAR & HABILIDADES — {actor.DisplayName.ToUpperInvariant()}  (ESC p/ voltar)");
            }

            if (submenuRoot != null)
            {
                submenuRoot.SetActive(true);
            }

            GameObject firstSelectable = null;
            for (int i = 0; i < submenuButtons.Count; i++)
            {
                SubmenuEntryButtonUI entry = submenuButtons[i];
                if (i < allSkills.Count)
                {
                    SkillDataSO skill = allSkills[i];
                    bool canAfford = actor.CanAfford(skill);
                    string mpLabel = skill.MpCost > 0 ? $"{skill.MpCost} MP" : "BÁSICO";
                    entry.gameObject.SetActive(true);
                    entry.Bind(
                        skill.DisplayName,
                        mpLabel,
                        skill.Description,
                        canAfford,
                        () => BeginSkillTargetSelection(actor, skill),
                        UpdateSubmenuDescription);

                    if (firstSelectable == null && canAfford)
                    {
                        firstSelectable = entry.gameObject;
                    }
                }
                else
                {
                    entry.gameObject.SetActive(false);
                }
            }

            SelectGameObject(firstSelectable);
        }

        private void OpenItemsSubmenu()
        {
            BattleUnit actor = battleController?.ActiveUnit;
            if (actor == null)
            {
                return;
            }

            IReadOnlyList<ItemStack> stacks = battleController.Inventory.Stacks;
            if (stacks.Count == 0)
            {
                return;
            }

            _currentLayer = MenuLayer.ItemsSubmenu;
            SetCommandGridInteractable(false, false, false);

            if (submenuHeaderText != null)
            {
                submenuHeaderText.SetText("ITENS DE COMBATE  (ESC p/ voltar)");
            }

            if (submenuRoot != null)
            {
                submenuRoot.SetActive(true);
            }

            GameObject firstSelectable = null;
            for (int i = 0; i < submenuButtons.Count; i++)
            {
                SubmenuEntryButtonUI entry = submenuButtons[i];
                if (i < stacks.Count)
                {
                    ItemStack stack = stacks[i];
                    entry.gameObject.SetActive(true);
                    entry.Bind(
                        stack.Item.DisplayName,
                        $"x{stack.Quantity}",
                        stack.Item.Description,
                        interactable: true,
                        () => BeginItemTargetSelection(actor, stack.Item),
                        UpdateSubmenuDescription);

                    if (firstSelectable == null)
                    {
                        firstSelectable = entry.gameObject;
                    }
                }
                else
                {
                    entry.gameObject.SetActive(false);
                }
            }

            SelectGameObject(firstSelectable);
        }

        private void BeginSkillTargetSelection(BattleUnit actor, SkillDataSO skill)
        {
            if (targetSelector == null)
            {
                return;
            }

            _currentLayer = MenuLayer.TargetSelection;
            if (submenuRoot != null)
            {
                submenuRoot.SetActive(false);
            }

            targetSelector.BeginSelection(
                skill.TargetScope,
                actor,
                targets => battleController.SubmitCommand(BattleCommand.UseSkill(actor, skill, targets)),
                onCancelled: OpenSkillsSubmenu,
                previewSkill: skill);
        }

        private void BeginItemTargetSelection(BattleUnit actor, ItemDataSO item)
        {
            if (targetSelector == null)
            {
                return;
            }

            _currentLayer = MenuLayer.TargetSelection;
            if (submenuRoot != null)
            {
                submenuRoot.SetActive(false);
            }

            targetSelector.BeginSelection(
                item.TargetScope,
                actor,
                targets => battleController.SubmitCommand(BattleCommand.UseItem(actor, item, targets)),
                onCancelled: OpenItemsSubmenu);
        }

        private void HandleDefendClicked()
        {
            BattleUnit actor = battleController?.ActiveUnit;
            if (actor == null)
            {
                return;
            }

            battleController.SubmitCommand(BattleCommand.Defend(actor));
        }

        private void HandleFleeClicked()
        {
            BattleUnit actor = battleController?.ActiveUnit;
            if (actor == null)
            {
                return;
            }

            battleController.SubmitCommand(BattleCommand.Flee(actor));
        }

        private void UpdateSubmenuDescription(string description)
        {
            if (submenuDescriptionText != null)
            {
                submenuDescriptionText.SetText(description ?? string.Empty);
            }
        }

        private void ShowStatusBanner(string text)
        {
            if (statusBannerRoot != null)
            {
                statusBannerRoot.SetActive(true);
            }

            if (statusBannerText != null)
            {
                statusBannerText.SetText(text);
            }
        }

        private static void SelectGameObject(GameObject target)
        {
            if (target == null || EventSystem.current == null)
            {
                return;
            }

            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
        }
    }
}
