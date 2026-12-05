using System;
using System.Collections;
using System.Collections.Generic;
using RpgProject.Battle.Data;
using RpgProject.Battle.Logic;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Visual representation of a single BattleUnit inside the 2D battle arena.
    /// Decoupled from combat rules: reacts to controller events and plays animations.
    /// </summary>
    public sealed class BattleUnitView : MonoBehaviour
    {
        private static readonly Color DefeatedTint = new(0.35f, 0.35f, 0.42f, 0.6f);
        private static readonly Color HitFlashTint = new(1f, 0.45f, 0.45f, 1f);
        private static readonly int OutlineEnabledProp = Shader.PropertyToID("_OutlineEnabled");
        private static readonly int OutlineColorProp = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineThicknessProp = Shader.PropertyToID("_OutlineThickness");

        private BattleUnit _unit;
        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _shadowRenderer;
        private SpriteSheetAnimator _animator;
        private Transform _visualTransform;
        private Transform _overheadAnchor;
        private WorldHealthBar _worldHealthBar;
        private GameObject _activeTurnMarker;
        private GameObject _targetMarker;
        private MaterialPropertyBlock _mpb;

        private Vector3 _baseVisualLocalPosition;
        private float _appliedScale = 1f;
        private bool _isActiveTurn;
        private bool _isTargetHighlighted;
        private Coroutine _hitFlashRoutine;

        public BattleUnit Unit => _unit;
        public SpriteRenderer SpriteRenderer => _spriteRenderer;
        public Transform OverheadAnchor => _overheadAnchor;
        public float AppliedScale => _appliedScale;

        public void Initialize(
            BattleUnit unit,
            Sprite shadowSprite,
            Sprite markerSprite,
            float scaleMultiplier = 1f,
            Material outlineMaterial = null,
            Sprite solidWhiteSprite = null)
        {
            _unit = unit;
            _mpb = new MaterialPropertyBlock();
            UnitDataSO data = unit.Data;

            float finalScale = Mathf.Max(0.25f, data.VisualScale * scaleMultiplier);
            _appliedScale = finalScale;

            if (shadowSprite != null)
            {
                GameObject shadowGo = new("ContactShadow");
                shadowGo.transform.SetParent(transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, data.ShadowOffsetY, 0f);
                shadowGo.transform.localScale = new Vector3(
                    data.ShadowScale.x * finalScale,
                    data.ShadowScale.y * finalScale,
                    1f);

                _shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
                _shadowRenderer.sprite = shadowSprite;
                _shadowRenderer.sortingOrder = -10;
            }

            GameObject visualGo = new("Visual");
            visualGo.transform.SetParent(transform, false);
            _baseVisualLocalPosition = new Vector3(0f, data.SpriteOffsetY, 0f);
            visualGo.transform.localPosition = _baseVisualLocalPosition;
            visualGo.transform.localScale = Vector3.one * finalScale;
            _visualTransform = visualGo.transform;

            _spriteRenderer = visualGo.AddComponent<SpriteRenderer>();
            if (outlineMaterial != null)
            {
                _spriteRenderer.sharedMaterial = outlineMaterial;
            }

            if (data.AnimationClips != null && data.AnimationClips.Count > 0 &&
                data.AnimationClips[0].Frames != null && data.AnimationClips[0].Frames.Length > 0)
            {
                _spriteRenderer.sprite = data.AnimationClips[0].Frames[0];
            }

            YSortSpriteOrder ySort = visualGo.AddComponent<YSortSpriteOrder>();
            // Always sort by the unit's ground root position so flying units sort properly by ground depth
            ySort.Configure(baseOrder: 100, offset: 0, reference: transform);

            _animator = visualGo.AddComponent<SpriteSheetAnimator>();
            var clipCopy = new List<SpriteSheetAnimator.SpriteAnimationClip>(data.AnimationClips);
            _animator.SetClips(clipCopy, "Idle");

            // Draggable OverheadAnchor child so markers and HP bars can be fine-tuned visually in the Scene View
            GameObject anchorGo = new("OverheadAnchor");
            anchorGo.transform.SetParent(transform, false);
            Vector2 offset = data.OverheadAnchorOffset;
            anchorGo.transform.localPosition = new Vector3(offset.x * finalScale, offset.y * finalScale, 0f);
            _overheadAnchor = anchorGo.transform;

            // Mockup-style floating HP bar directly at OverheadAnchor
            if (solidWhiteSprite != null)
            {
                GameObject hpBarGo = new("WorldHealthBar");
                hpBarGo.transform.SetParent(_overheadAnchor, false);
                hpBarGo.transform.localPosition = Vector3.zero;
                _worldHealthBar = hpBarGo.AddComponent<WorldHealthBar>();
                float barWidth = data.MaxHp >= 240 ? 1.85f : 1.15f;
                _worldHealthBar.Initialize(solidWhiteSprite, barWidth, 0.14f);
                _worldHealthBar.SetNormalizedHpImmediate(unit.NormalizedHp);
            }

            if (markerSprite != null)
            {
                _activeTurnMarker = new GameObject("ActiveTurnMarker");
                _activeTurnMarker.transform.SetParent(_overheadAnchor, false);
                _activeTurnMarker.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                _activeTurnMarker.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

                SpriteRenderer markerSr = _activeTurnMarker.AddComponent<SpriteRenderer>();
                markerSr.sprite = markerSprite;
                markerSr.color = new Color(1f, 0.92f, 0.25f, 1f);
                markerSr.sortingOrder = 300;
                _activeTurnMarker.SetActive(false);

                _targetMarker = new GameObject("TargetSelectionMarker");
                _targetMarker.transform.SetParent(_overheadAnchor, false);
                _targetMarker.transform.localPosition = new Vector3(0f, 0.44f, 0f);
                _targetMarker.transform.localScale = new Vector3(1.85f, 1.85f, 1f);

                SpriteRenderer targetSr = _targetMarker.AddComponent<SpriteRenderer>();
                targetSr.sprite = markerSprite;
                targetSr.color = Color.white;
                targetSr.sortingOrder = 320;
                _targetMarker.SetActive(false);
            }
        }

        private void Update()
        {
            if (_activeTurnMarker != null && _isActiveTurn)
            {
                float bob = Mathf.Sin(Time.time * 7f) * 0.08f;
                _activeTurnMarker.transform.localPosition = new Vector3(0f, 0.34f + bob, 0f);
            }

            if (_targetMarker != null && _isTargetHighlighted)
            {
                float bob = Mathf.Sin(Time.time * 10f) * 0.10f;
                _targetMarker.transform.localPosition = new Vector3(0f, 0.44f + bob, 0f);
            }
        }

        public void SyncHealthBar()
        {
            if (_worldHealthBar != null && _unit != null)
            {
                _worldHealthBar.UpdateNormalizedHp(_unit.NormalizedHp);
            }
        }

        public Vector3 GetBodyCenterWorldPosition()
        {
            if (_overheadAnchor != null)
            {
                return Vector3.Lerp(transform.position, _overheadAnchor.position, 0.52f);
            }

            return transform.position + Vector3.up * 0.9f;
        }

        public Vector3 GetPopupSpawnWorldPosition()
        {
            if (_overheadAnchor != null)
            {
                return _overheadAnchor.position + new Vector3(0f, 0.36f, 0f);
            }

            return transform.position + Vector3.up * 2.0f;
        }

        private void OnDrawGizmos()
        {
            if (_overheadAnchor == null)
            {
                return;
            }

            Vector3 anchorPos = _overheadAnchor.position;
            Gizmos.color = new Color(1f, 0.92f, 0.25f, 0.85f);
            Gizmos.DrawWireSphere(anchorPos, 0.14f);
            Gizmos.DrawLine(anchorPos + Vector3.left * 0.24f, anchorPos + Vector3.right * 0.24f);
            Gizmos.DrawLine(anchorPos + Vector3.down * 0.24f, anchorPos + Vector3.up * 0.24f);

            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.45f);
            Gizmos.DrawLine(transform.position, anchorPos);
        }

        public void SetTargetHighlighted(bool highlighted, Color? outlineColor = null)
        {
            _isTargetHighlighted = highlighted && _unit != null && _unit.IsAlive;

            if (_spriteRenderer != null)
            {
                _spriteRenderer.GetPropertyBlock(_mpb);
                _mpb.SetFloat(OutlineEnabledProp, _isTargetHighlighted ? 1f : 0f);
                _mpb.SetColor(OutlineColorProp, outlineColor ?? Color.white);
                _mpb.SetFloat(OutlineThicknessProp, 2.5f);
                _spriteRenderer.SetPropertyBlock(_mpb);
            }

            if (_targetMarker != null)
            {
                _targetMarker.SetActive(_isTargetHighlighted);
            }
        }

        public Bounds GetInteractionBounds()
        {
            if (_spriteRenderer != null)
            {
                Bounds b = _spriteRenderer.bounds;
                // Slightly pad bounds for comfortable mouse clicking
                b.Expand(new Vector3(0.25f, 0.25f, 1f));
                return b;
            }

            return new Bounds(transform.position + Vector3.up * 0.8f, new Vector3(1.5f, 1.5f, 1f));
        }

        public void SetActiveTurn(bool isActive)
        {
            _isActiveTurn = isActive && _unit != null && _unit.IsAlive;
            if (_activeTurnMarker != null)
            {
                _activeTurnMarker.SetActive(_isActiveTurn);
            }
        }

        public void PlayActionAnimation(string clipName, Action onCompleted = null)
        {
            if (_animator == null || string.IsNullOrEmpty(clipName) || !_animator.HasClip(clipName))
            {
                onCompleted?.Invoke();
                return;
            }

            _animator.Play(clipName, () =>
            {
                if (_unit != null && _unit.IsAlive)
                {
                    _animator.PlayIdle();
                }

                onCompleted?.Invoke();
            });
        }

        public void PlayHitFeedback()
        {
            if (_animator != null && _animator.HasClip("Hit"))
            {
                _animator.Play("Hit", () =>
                {
                    if (_unit != null && _unit.IsAlive)
                    {
                        _animator.PlayIdle();
                    }
                });
            }

            if (_hitFlashRoutine != null)
            {
                StopCoroutine(_hitFlashRoutine);
            }

            _hitFlashRoutine = StartCoroutine(HitFlashCoroutine());
        }

        public void SetDefeatedState()
        {
            SetActiveTurn(false);
            if (_hitFlashRoutine != null)
            {
                StopCoroutine(_hitFlashRoutine);
                _hitFlashRoutine = null;
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = DefeatedTint;
            }

            if (_shadowRenderer != null)
            {
                _shadowRenderer.color = new Color(1f, 1f, 1f, 0.25f);
            }
        }

        private IEnumerator HitFlashCoroutine()
        {
            if (_spriteRenderer == null)
            {
                yield break;
            }

            _spriteRenderer.color = HitFlashTint;
            if (_visualTransform != null)
            {
                _visualTransform.localPosition = _baseVisualLocalPosition + new Vector3(0.08f, 0f, 0f);
            }

            yield return new WaitForSeconds(0.14f);

            if (_visualTransform != null)
            {
                _visualTransform.localPosition = _baseVisualLocalPosition;
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = (_unit != null && !_unit.IsAlive) ? DefeatedTint : Color.white;
            }

            _hitFlashRoutine = null;
        }
    }
}
