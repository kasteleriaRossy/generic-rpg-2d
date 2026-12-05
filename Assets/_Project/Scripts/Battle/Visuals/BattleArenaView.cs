using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Manages the battle arena visuals: swaps encounter backgrounds and dynamically spawns BattleUnitViews.
    /// </summary>
    public sealed class BattleArenaView : MonoBehaviour
    {
        [Header("Scene References")]
        [Tooltip("SpriteRenderer do cenário de fundo da arena.")]
        [SerializeField] private SpriteRenderer backgroundRenderer;

        [Tooltip("Container pai onde as unidades instanciadas ficarão organizadas na Hierarchy.")]
        [SerializeField] private Transform unitsContainer;

        [Header("Shared Visual Assets")]
        [Tooltip("Sprite da sombra elíptica sob cada combatente.")]
        [SerializeField] private Sprite contactShadowSprite;

        [Tooltip("Seta ou marcador exibido sob o combatente que está agindo no turno atual.")]
        [SerializeField] private Sprite activeTurnMarkerSprite;

        [Tooltip("Material URP 2D com shader de outline branco para seleção de alvo.")]
        [SerializeField] private Material unitOutlineMaterial;

        [Tooltip("Sprite branco sólido usado pelas barras de HP em World Space.")]
        [SerializeField] private Sprite solidWhiteSprite;

        private readonly Dictionary<BattleUnit, BattleUnitView> _unitViews = new();
        private BattleController _controller;

        public void ConfigureReferences(
            SpriteRenderer bgRenderer,
            Transform container,
            Sprite shadowSprite,
            Sprite turnMarkerSprite,
            Material outlineMaterial = null,
            Sprite whiteSprite = null)
        {
            backgroundRenderer = bgRenderer;
            unitsContainer = container;
            contactShadowSprite = shadowSprite;
            activeTurnMarkerSprite = turnMarkerSprite;
            if (outlineMaterial != null)
            {
                unitOutlineMaterial = outlineMaterial;
            }
            if (whiteSprite != null)
            {
                solidWhiteSprite = whiteSprite;
            }
        }

        public void SetSolidWhiteSprite(Sprite whiteSprite)
        {
            solidWhiteSprite = whiteSprite;
        }

        public void SetOutlineMaterial(Material outlineMaterial)
        {
            unitOutlineMaterial = outlineMaterial;
        }

        public void ClearAllTargetHighlights()
        {
            foreach (BattleUnitView view in _unitViews.Values)
            {
                if (view != null)
                {
                    view.SetTargetHighlighted(false);
                }
            }
        }

        public void Bind(BattleController controller)
        {
            if (_controller != null)
            {
                Unbind(_controller);
            }

            _controller = controller;
            if (_controller == null)
            {
                return;
            }

            _controller.OnBattleStarted += HandleBattleStarted;
            _controller.OnActiveUnitChanged += HandleActiveUnitChanged;
            _controller.OnActionStarted += HandleActionStarted;
            _controller.OnUnitDamaged += HandleUnitDamaged;
            _controller.OnUnitHealed += HandleUnitHealed;
            _controller.OnUnitDefeated += HandleUnitDefeated;
        }

        private void OnDestroy()
        {
            if (_controller != null)
            {
                Unbind(_controller);
            }
        }

        public BattleUnitView GetView(BattleUnit unit)
        {
            return unit != null && _unitViews.TryGetValue(unit, out BattleUnitView view) ? view : null;
        }

        private void Unbind(BattleController controller)
        {
            controller.OnBattleStarted -= HandleBattleStarted;
            controller.OnActiveUnitChanged -= HandleActiveUnitChanged;
            controller.OnActionStarted -= HandleActionStarted;
            controller.OnUnitDamaged -= HandleUnitDamaged;
            controller.OnUnitHealed -= HandleUnitHealed;
            controller.OnUnitDefeated -= HandleUnitDefeated;
        }

        private void HandleBattleStarted(BattleEncounterSO encounter)
        {
            ApplyBackground(encounter);
            SpawnAllUnits(encounter);
        }

        private void ApplyBackground(BattleEncounterSO encounter)
        {
            if (backgroundRenderer == null || encounter == null)
            {
                return;
            }

            if (encounter.BattleBackground != null)
            {
                backgroundRenderer.sprite = encounter.BattleBackground;
            }

            Vector2 scale = encounter.BackgroundScale;
            if (scale.x > 0.01f && scale.y > 0.01f)
            {
                backgroundRenderer.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            }
        }

        private void SpawnAllUnits(BattleEncounterSO encounter)
        {
            ClearExistingUnits();

            if (unitsContainer == null)
            {
                GameObject containerGo = new("SpawnedUnits");
                containerGo.transform.SetParent(transform, false);
                unitsContainer = containerGo.transform;
            }

            IReadOnlyList<BattleUnit> heroes = _controller.Heroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                BattleUnit hero = heroes[i];
                Vector3 pos = BattleFormationLayout.GetHeroPosition(i, heroes.Count);
                SpawnUnitView(hero, pos, scaleMultiplier: 1f);
            }

            IReadOnlyList<BattleUnit> enemies = _controller.Enemies;
            IReadOnlyList<BattleEncounterSO.EnemySpawnEntry> entries = encounter != null ? encounter.Enemies : null;
            for (int i = 0; i < enemies.Count; i++)
            {
                BattleUnit enemy = enemies[i];
                Vector3 pos = BattleFormationLayout.GetEnemyPosition(i, entries);
                float scaleMult = (entries != null && i < entries.Count && entries[i].ScaleMultiplier > 0.01f)
                    ? entries[i].ScaleMultiplier
                    : 1f;
                SpawnUnitView(enemy, pos, scaleMult);
            }
        }

        private void SpawnUnitView(BattleUnit unit, Vector3 worldPos, float scaleMultiplier)
        {
            GameObject unitGo = new($"{unit.Side}_{unit.DisplayName}");
            unitGo.transform.SetParent(unitsContainer, false);
            unitGo.transform.position = worldPos;

            BattleUnitView view = unitGo.AddComponent<BattleUnitView>();
            view.Initialize(unit, contactShadowSprite, activeTurnMarkerSprite, scaleMultiplier, unitOutlineMaterial, solidWhiteSprite);
            _unitViews[unit] = view;
        }

        private void ClearExistingUnits()
        {
            foreach (BattleUnitView view in _unitViews.Values)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            _unitViews.Clear();
        }

        private void HandleActiveUnitChanged(BattleUnit activeUnit)
        {
            foreach (KeyValuePair<BattleUnit, BattleUnitView> pair in _unitViews)
            {
                if (pair.Value != null)
                {
                    pair.Value.SetActiveTurn(pair.Key == activeUnit);
                }
            }
        }

        private void HandleActionStarted(BattleCommand command)
        {
            if (command?.Actor == null)
            {
                return;
            }

            BattleUnitView actorView = GetView(command.Actor);
            if (actorView == null)
            {
                return;
            }

            string clipName = command.ActionType switch
            {
                BattleActionType.Skill => command.Skill != null ? command.Skill.AnimationClipName : "Attack",
                BattleActionType.Defend => "Guard",
                BattleActionType.Item => "Cast",
                _ => null
            };

            if (!string.IsNullOrEmpty(clipName))
            {
                actorView.PlayActionAnimation(clipName);
            }
        }

        private void HandleUnitDamaged(BattleUnit target, CombatResult result)
        {
            BattleUnitView view = GetView(target);
            if (view != null)
            {
                view.PlayHitFeedback();
                view.SyncHealthBar();
            }
        }

        private void HandleUnitHealed(BattleUnit target, int amount)
        {
            if (amount > 0)
            {
                GetView(target)?.SyncHealthBar();
            }
        }

        private void HandleUnitDefeated(BattleUnit target)
        {
            BattleUnitView view = GetView(target);
            if (view != null)
            {
                view.SyncHealthBar();
                view.SetDefeatedState();
            }
        }
    }
}
