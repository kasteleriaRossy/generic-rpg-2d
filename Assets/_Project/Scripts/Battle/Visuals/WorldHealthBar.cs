using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Mockup-authentic world-space HP bar rendered with crisp SpriteRenderers:
    /// white outer border, black backing, yellow current HP, and a delayed red damage-drain trail.
    /// </summary>
    public sealed class WorldHealthBar : MonoBehaviour
    {
        private static readonly Color BorderColor = Color.white;
        private static readonly Color BackColor = Color.black;
        private static readonly Color YellowFillColor = new(1f, 0.90f, 0.24f, 1f);
        private static readonly Color RedTrailColor = new(0.95f, 0.22f, 0.28f, 1f);

        private Transform _yellowFillTransform;
        private Transform _redTrailTransform;
        private float _barWidth = 1.15f;
        private float _barHeight = 0.14f;

        private float _targetFill = 1f;
        private float _trailFill = 1f;
        private float _trailHoldTimer;

        private const float TrailHoldDuration = 0.28f;
        private const float TrailDrainSpeed = 1.45f;

        public void Initialize(Sprite solidWhiteSprite, float width = 1.15f, float height = 0.14f)
        {
            if (solidWhiteSprite == null)
            {
                return;
            }

            _barWidth = Mathf.Max(0.5f, width);
            _barHeight = Mathf.Max(0.08f, height);

            float borderPad = 0.045f;

            // White pixel frame
            CreateLayer("OuterBorder", solidWhiteSprite, BorderColor, 260,
                Vector3.zero, new Vector3(_barWidth + borderPad * 2f, _barHeight + borderPad * 2f, 1f));

            // Black inner background
            CreateLayer("InnerBack", solidWhiteSprite, BackColor, 261,
                Vector3.zero, new Vector3(_barWidth, _barHeight, 1f));

            // Red damage-drain bar (anchored on left edge via pivot container)
            _redTrailTransform = CreateFillLayer("RedDamageTrail", solidWhiteSprite, RedTrailColor, 262);

            // Yellow live HP bar
            _yellowFillTransform = CreateFillLayer("YellowHpFill", solidWhiteSprite, YellowFillColor, 263);

            SetNormalizedHpImmediate(1f);
        }

        public void SetNormalizedHpImmediate(float normalized)
        {
            _targetFill = Mathf.Clamp01(normalized);
            _trailFill = _targetFill;
            _trailHoldTimer = 0f;
            ApplyFillScales();
        }

        public void UpdateNormalizedHp(float normalized)
        {
            float clamped = Mathf.Clamp01(normalized);
            if (clamped < _targetFill)
            {
                _trailHoldTimer = TrailHoldDuration;
            }
            else if (clamped > _trailFill)
            {
                _trailFill = clamped;
            }

            _targetFill = clamped;
            ApplyFillScales();

            if (_targetFill <= 0f)
            {
                // Keep visible briefly while red trail drains, then hide
                Invoke(nameof(HideIfDead), 0.75f);
            }
            else
            {
                CancelInvoke(nameof(HideIfDead));
                gameObject.SetActive(true);
            }
        }

        private void Update()
        {
            if (_trailFill <= _targetFill)
            {
                return;
            }

            if (_trailHoldTimer > 0f)
            {
                _trailHoldTimer -= Time.deltaTime;
                return;
            }

            _trailFill = Mathf.MoveTowards(_trailFill, _targetFill, TrailDrainSpeed * Time.deltaTime);
            ApplyFillScales();
        }

        private void HideIfDead()
        {
            if (_targetFill <= 0f)
            {
                gameObject.SetActive(false);
            }
        }

        private void ApplyFillScales()
        {
            if (_yellowFillTransform != null)
            {
                _yellowFillTransform.localScale = new Vector3(_barWidth * _targetFill, _barHeight, 1f);
                _yellowFillTransform.localPosition = new Vector3(-_barWidth * 0.5f * (1f - _targetFill), 0f, 0f);
            }

            if (_redTrailTransform != null)
            {
                _redTrailTransform.localScale = new Vector3(_barWidth * _trailFill, _barHeight, 1f);
                _redTrailTransform.localPosition = new Vector3(-_barWidth * 0.5f * (1f - _trailFill), 0f, 0f);
            }
        }

        private void CreateLayer(string layerName, Sprite sprite, Color color, int sortingOrder, Vector3 localPos, Vector3 scale)
        {
            GameObject go = new(layerName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
        }

        private Transform CreateFillLayer(string layerName, Sprite sprite, Color color, int sortingOrder)
        {
            GameObject go = new(layerName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = new Vector3(_barWidth, _barHeight, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go.transform;
        }
    }
}
