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

        private BattleUnit _unit;
        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _shadowRenderer;
        private SpriteSheetAnimator _animator;
        private Transform _visualTransform;
        private GameObject _activeTurnMarker;

        private Vector3 _baseVisualLocalPosition;
        private float _markerBaseY;
        private bool _isActiveTurn;
        private Coroutine _hitFlashRoutine;

        public BattleUnit Unit => _unit;
        public SpriteRenderer SpriteRenderer => _spriteRenderer;
        public float HeadHeightOffset => _markerBaseY;

        public void Initialize(BattleUnit unit, Sprite shadowSprite, Sprite markerSprite, float scaleMultiplier = 1f)
        {
            _unit = unit;
            UnitDataSO data = unit.Data;

            float finalScale = Mathf.Max(0.25f, data.VisualScale * scaleMultiplier);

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

            float spriteTopY = _spriteRenderer.sprite != null
                ? _spriteRenderer.sprite.bounds.max.y * finalScale
                : 1.5f * finalScale;
            _markerBaseY = data.SpriteOffsetY + spriteTopY + 0.25f;

            if (markerSprite != null)
            {
                _activeTurnMarker = new GameObject("ActiveTurnMarker");
                _activeTurnMarker.transform.SetParent(transform, false);
                _activeTurnMarker.transform.localPosition = new Vector3(0f, _markerBaseY, 0f);
                _activeTurnMarker.transform.localScale = new Vector3(1.5f, 1.5f, 1f);

                SpriteRenderer markerSr = _activeTurnMarker.AddComponent<SpriteRenderer>();
                markerSr.sprite = markerSprite;
                markerSr.color = new Color(1f, 0.92f, 0.25f, 1f);
                markerSr.sortingOrder = 300;
                _activeTurnMarker.SetActive(false);
            }
        }

        private void Update()
        {
            if (_activeTurnMarker != null && _isActiveTurn)
            {
                float bob = Mathf.Sin(Time.time * 7f) * 0.08f;
                _activeTurnMarker.transform.localPosition = new Vector3(0f, _markerBaseY + bob, 0f);
            }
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
