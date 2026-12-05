using TMPro;
using UnityEngine;

namespace RpgProject.Battle.Visuals
{
    /// <summary>
    /// Floating world-space combat number popup (e.g. "-20", "+65", "WEAK!"),
    /// with crisp pop-in scale, upward arc, and smooth fade-out.
    /// </summary>
    public sealed class DamagePopup : MonoBehaviour
    {
        private TextMeshPro _mainText;
        private TextMeshPro _tagText;
        private Vector3 _velocity;
        private float _elapsed;
        private float _lifetime = 0.95f;
        private Color _baseColor;
        private float _baseScale = 1f;

        public static DamagePopup Spawn(
            Vector3 worldPos,
            string mainTextValue,
            Color color,
            string subtitleTag = null,
            float scale = 1f)
        {
            GameObject root = new("DamagePopup");
            root.transform.position = worldPos + new Vector3(Random.Range(-0.18f, 0.18f), 0f, 0f);

            DamagePopup popup = root.AddComponent<DamagePopup>();
            popup.Initialize(mainTextValue, color, subtitleTag, scale);
            return popup;
        }

        private void Initialize(string mainTextValue, Color color, string subtitleTag, float scale)
        {
            _baseColor = color;
            _baseScale = scale;
            _velocity = new Vector3(Random.Range(-0.22f, 0.22f), 1.45f, 0f);

            _mainText = gameObject.AddComponent<TextMeshPro>();
            _mainText.rectTransform.sizeDelta = new Vector2(4f, 1.2f);
            _mainText.text = mainTextValue;
            _mainText.fontSize = 4.6f;
            _mainText.fontStyle = FontStyles.Bold;
            _mainText.alignment = TextAlignmentOptions.Center;
            _mainText.color = color;
            _mainText.outlineWidth = 0.28f;
            _mainText.outlineColor = new Color32(10, 10, 14, 255);
            _mainText.sortingOrder = 410;
            _mainText.textWrappingMode = TextWrappingModes.NoWrap;
            _mainText.overflowMode = TextOverflowModes.Overflow;

            if (!string.IsNullOrEmpty(subtitleTag))
            {
                GameObject tagGo = new("Tag");
                tagGo.transform.SetParent(transform, false);
                tagGo.transform.localPosition = new Vector3(0f, 0.42f, 0f);

                _tagText = tagGo.AddComponent<TextMeshPro>();
                _tagText.text = subtitleTag;
                _tagText.fontSize = 2.6f;
                _tagText.fontStyle = FontStyles.Bold;
                _tagText.alignment = TextAlignmentOptions.Center;
                _tagText.color = color;
                _tagText.outlineWidth = 0.25f;
                _tagText.outlineColor = new Color32(10, 10, 14, 255);
                _tagText.sortingOrder = 411;
                _tagText.textWrappingMode = TextWrappingModes.NoWrap;
                _tagText.overflowMode = TextOverflowModes.Overflow;
            }

            transform.localScale = Vector3.one * (_baseScale * 0.6f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = _elapsed / _lifetime;

            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            // Snappy pop-in during first 15% of lifetime
            float scaleFactor = t < 0.15f
                ? Mathf.Lerp(0.6f, 1.22f, t / 0.15f)
                : Mathf.Lerp(1.22f, 1f, Mathf.Clamp01((t - 0.15f) / 0.2f));
            transform.localScale = Vector3.one * (_baseScale * scaleFactor);

            // Smooth upward float with gentle gravity deceleration
            transform.position += _velocity * Time.deltaTime;
            _velocity.y = Mathf.Max(0.15f, _velocity.y - 2.1f * Time.deltaTime);

            // Fade out cleanly during last 30%
            if (t > 0.7f)
            {
                float alpha = Mathf.Clamp01(1f - (t - 0.7f) / 0.3f);
                Color c = _baseColor;
                c.a = alpha;
                if (_mainText != null) _mainText.color = c;
                if (_tagText != null) _tagText.color = c;
            }
        }
    }
}
