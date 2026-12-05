using System;
using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Battle.Visuals;
using RpgProject.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RpgProject.Battle.UI
{
    /// <summary>
    /// Handles hybrid (Keyboard/Gamepad + Mouse) target selection directly on the 2D arena,
    /// applying the white pixel outline highlight to the focused target(s).
    /// </summary>
    public sealed class TargetSelectionController : MonoBehaviour
    {
        [SerializeField] private BattleController battleController;
        [SerializeField] private BattleArenaView arenaView;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private GameObject promptBannerRoot;
        [SerializeField] private TextMeshProUGUI promptBannerText;

        private readonly List<BattleUnit> _candidates = new();
        private bool _isSelecting;
        private bool _isMultiTarget;
        private int _selectedIndex;
        private int _ignoreInputFrames;
        private SkillDataSO _previewSkill;
        private Action<List<BattleUnit>> _onConfirmed;
        private Action _onCancelled;

        public bool IsSelecting => _isSelecting;

        public void ConfigureReferences(
            BattleController controller,
            BattleArenaView arena,
            Camera cam,
            GameObject bannerRoot,
            TextMeshProUGUI bannerText)
        {
            battleController = controller;
            arenaView = arena;
            mainCamera = cam;
            promptBannerRoot = bannerRoot;
            promptBannerText = bannerText;
        }

        private void Awake()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (promptBannerRoot != null)
            {
                promptBannerRoot.SetActive(false);
            }
        }

        public void BeginSelection(
            TargetScope scope,
            BattleUnit actor,
            Action<List<BattleUnit>> onConfirmed,
            Action onCancelled,
            SkillDataSO previewSkill = null)
        {
            if (battleController == null || actor == null)
            {
                onCancelled?.Invoke();
                return;
            }

            _candidates.Clear();
            _previewSkill = previewSkill;
            _isMultiTarget = scope == TargetScope.AllEnemies || scope == TargetScope.AllAllies;

            switch (scope)
            {
                case TargetScope.SingleEnemy:
                case TargetScope.AllEnemies:
                    _candidates.AddRange(battleController.GetAliveUnits(TeamSide.Enemies));
                    break;
                case TargetScope.SingleAlly:
                case TargetScope.AllAllies:
                    _candidates.AddRange(battleController.GetAliveUnits(TeamSide.Heroes));
                    break;
                case TargetScope.Self:
                    if (actor.IsAlive)
                    {
                        _candidates.Add(actor);
                    }
                    break;
            }

            if (_candidates.Count == 0)
            {
                onCancelled?.Invoke();
                return;
            }

            _isSelecting = true;
            _selectedIndex = 0;
            // Skip the activation frame so Enter/Click that opened selection does not confirm immediately
            _ignoreInputFrames = 1;
            _onConfirmed = onConfirmed;
            _onCancelled = onCancelled;

            battleController.SetTargetSelectionMode(true);
            if (promptBannerRoot != null)
            {
                promptBannerRoot.SetActive(true);
            }

            RefreshHighlights();
        }

        public void CancelSelection()
        {
            if (!_isSelecting)
            {
                return;
            }

            Action cancelCallback = _onCancelled;
            EndSelectionInternal();
            battleController?.SetTargetSelectionMode(false);
            cancelCallback?.Invoke();
        }

        public void ForceClose()
        {
            if (!_isSelecting)
            {
                return;
            }

            EndSelectionInternal();
        }

        private void Update()
        {
            if (!_isSelecting)
            {
                return;
            }

            if (_ignoreInputFrames > 0)
            {
                _ignoreInputFrames--;
                return;
            }

            HandleKeyboardAndGamepadInput();
            if (!_isSelecting)
            {
                return;
            }

            HandleMouseInput();
        }

        private void HandleKeyboardAndGamepadInput()
        {
            Keyboard kb = Keyboard.current;
            Gamepad gp = Gamepad.current;

            bool cancelPressed =
                (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame || kb.xKey.wasPressedThisFrame)) ||
                (gp != null && gp.buttonEast.wasPressedThisFrame);

            if (cancelPressed)
            {
                CancelSelection();
                return;
            }

            bool confirmPressed =
                (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame)) ||
                (gp != null && gp.buttonSouth.wasPressedThisFrame);

            if (confirmPressed)
            {
                ConfirmCurrentSelection();
                return;
            }

            if (_isMultiTarget || _candidates.Count <= 1)
            {
                return;
            }

            int delta = 0;
            if ((kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)) ||
                (gp != null && (gp.dpad.right.wasPressedThisFrame || gp.dpad.down.wasPressedThisFrame)))
            {
                delta = 1;
            }
            else if ((kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)) ||
                     (gp != null && (gp.dpad.left.wasPressedThisFrame || gp.dpad.up.wasPressedThisFrame)))
            {
                delta = -1;
            }

            if (delta != 0)
            {
                _selectedIndex = (_selectedIndex + delta + _candidates.Count) % _candidates.Count;
                RefreshHighlights();
            }
        }

        private void HandleMouseInput()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || mainCamera == null || arenaView == null)
            {
                return;
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                CancelSelection();
                return;
            }

            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCamera.transform.position.z));
            worldPos.z = 0f;

            int hoveredIndex = FindHoveredCandidateIndex(worldPos);
            if (hoveredIndex >= 0 && !_isMultiTarget && hoveredIndex != _selectedIndex)
            {
                _selectedIndex = hoveredIndex;
                RefreshHighlights();
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (_isMultiTarget)
                {
                    if (hoveredIndex >= 0 || screenPos.y > Screen.height * 0.28f)
                    {
                        ConfirmCurrentSelection();
                    }
                }
                else if (hoveredIndex >= 0)
                {
                    _selectedIndex = hoveredIndex;
                    ConfirmCurrentSelection();
                }
            }
        }

        private int FindHoveredCandidateIndex(Vector3 worldPos)
        {
            int bestIndex = -1;
            float bestDist = float.MaxValue;

            for (int i = 0; i < _candidates.Count; i++)
            {
                BattleUnitView view = arenaView.GetView(_candidates[i]);
                if (view == null)
                {
                    continue;
                }

                Bounds bounds = view.GetInteractionBounds();
                if (bounds.Contains(worldPos))
                {
                    float dist = Vector2.SqrMagnitude((Vector2)bounds.center - (Vector2)worldPos);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestIndex = i;
                    }
                }
            }

            return bestIndex;
        }

        private void ConfirmCurrentSelection()
        {
            List<BattleUnit> chosen = _isMultiTarget
                ? new List<BattleUnit>(_candidates)
                : new List<BattleUnit> { _candidates[_selectedIndex] };

            Action<List<BattleUnit>> confirmCallback = _onConfirmed;
            EndSelectionInternal();
            confirmCallback?.Invoke(chosen);
        }

        private void EndSelectionInternal()
        {
            _isSelecting = false;
            _previewSkill = null;
            _onConfirmed = null;
            _onCancelled = null;
            arenaView?.ClearAllTargetHighlights();

            if (promptBannerRoot != null)
            {
                promptBannerRoot.SetActive(false);
            }
        }

        private void RefreshHighlights()
        {
            if (arenaView == null)
            {
                return;
            }

            arenaView.ClearAllTargetHighlights();

            Color outlineColor = _candidates[0].Side == TeamSide.Heroes
                ? new Color(0.45f, 1f, 0.72f, 1f)
                : Color.white;

            if (_isMultiTarget)
            {
                int weakCount = 0;
                for (int i = 0; i < _candidates.Count; i++)
                {
                    arenaView.GetView(_candidates[i])?.SetTargetHighlighted(true, outlineColor);
                    if (_previewSkill != null && _previewSkill.Category != SkillCategory.Heal &&
                        _candidates[i].Data.GetAffinity(_previewSkill.Element) == ElementAffinity.Weak)
                    {
                        weakCount++;
                    }
                }

                if (promptBannerText != null)
                {
                    string groupLabel = _candidates[0].Side == TeamSide.Enemies ? "TODOS OS INIMIGOS (AoE)" : "TODOS OS ALIADOS";
                    string weakTag = weakCount > 0 ? $"  <color=#FFE64D>[{weakCount} FRAQUEZA!]</color>" : string.Empty;
                    promptBannerText.SetText($"ALVO: {groupLabel}{weakTag}   |   [Enter / Clique] Confirmar   [Esc] Voltar");
                }
            }
            else
            {
                BattleUnit focused = _candidates[_selectedIndex];
                arenaView.GetView(focused)?.SetTargetHighlighted(true, outlineColor);

                if (promptBannerText != null)
                {
                    string affinityTag = GetAffinityHintTag(focused);
                    promptBannerText.SetText($"ALVO: {focused.DisplayName} (HP {focused.CurrentHp}/{focused.MaxHp}){affinityTag}   |   [Enter / Clique] Confirmar   [Esc] Voltar");
                }
            }
        }

        private string GetAffinityHintTag(BattleUnit target)
        {
            if (_previewSkill == null || target == null || _previewSkill.Category == SkillCategory.Heal)
            {
                return string.Empty;
            }

            ElementAffinity affinity = target.Data.GetAffinity(_previewSkill.Element);
            return affinity switch
            {
                ElementAffinity.Weak => "  <color=#FFE64D>[FRAQUEZA x1.5!]</color>",
                ElementAffinity.Resistant => "  <color=#8FA3B8>[RESISTENTE]</color>",
                _ => string.Empty
            };
        }
    }
}
