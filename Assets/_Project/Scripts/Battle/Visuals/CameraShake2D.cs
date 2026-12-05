using System.Collections;
using RpgProject.Battle.Logic;
using RpgProject.Core;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Subtle 2D camera impact shake and brief hitstop on heavy/weakness hits.
    /// Always restores exact camera position and Time.timeScale safely.
    /// </summary>
    public sealed class CameraShake2D : MonoBehaviour
    {
        [SerializeField] private BattleController battleController;

        private Vector3 _originPosition;
        private Coroutine _shakeRoutine;
        private Coroutine _hitstopRoutine;

        public void Configure(BattleController controller)
        {
            battleController = controller;
        }

        private void Awake()
        {
            _originPosition = transform.localPosition;
        }

        private void OnEnable()
        {
            if (battleController != null)
            {
                battleController.OnUnitDamaged += HandleUnitDamaged;
            }
        }

        private void OnDisable()
        {
            if (battleController != null)
            {
                battleController.OnUnitDamaged -= HandleUnitDamaged;
            }

            transform.localPosition = _originPosition;
            Time.timeScale = 1f;
        }

        public void TriggerShake(float intensity, float duration)
        {
            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                transform.localPosition = _originPosition;
            }

            _shakeRoutine = StartCoroutine(ShakeRoutine(intensity, duration));
        }

        private void HandleUnitDamaged(BattleUnit target, CombatResult result)
        {
            bool heavyHit = result.Affinity == ElementAffinity.Weak || result.Amount >= 45;
            TriggerShake(heavyHit ? 0.20f : 0.09f, heavyHit ? 0.20f : 0.13f);

            if (heavyHit && _hitstopRoutine == null)
            {
                _hitstopRoutine = StartCoroutine(HitstopRoutine(0.045f));
            }
        }

        private IEnumerator ShakeRoutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damper = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 offset = Random.insideUnitCircle * (intensity * damper);
                transform.localPosition = _originPosition + new Vector3(offset.x, offset.y, 0f);
                yield return null;
            }

            transform.localPosition = _originPosition;
            _shakeRoutine = null;
        }

        private IEnumerator HitstopRoutine(float realSeconds)
        {
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(realSeconds);
            Time.timeScale = 1f;
            _hitstopRoutine = null;
        }
    }
}
