using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RpgProject.Battle.UI
{
    /// <summary>
    /// Reusable row button inside the Skills or Items submenu panel.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class SubmenuEntryButtonUI : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        private static readonly Color NormalBg = new(0.08f, 0.09f, 0.13f, 0.96f);
        private static readonly Color SelectedBg = new(0.22f, 0.20f, 0.08f, 1f);
        private static readonly Color SelectedBorder = new(1f, 0.90f, 0.24f, 1f);
        private static readonly Color NormalBorder = new(0.30f, 0.32f, 0.40f, 0.85f);

        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private UnityEngine.UI.Image backgroundImage;
        [SerializeField] private UnityEngine.UI.Image borderImage;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI metaText;

        private string _description;
        private Action<string> _onFocused;
        private bool _isSelected;

        public UnityEngine.UI.Button Button => button;

        public void ConfigureReferences(
            UnityEngine.UI.Button btn,
            UnityEngine.UI.Image bg,
            UnityEngine.UI.Image border,
            TextMeshProUGUI title,
            TextMeshProUGUI meta)
        {
            button = btn;
            backgroundImage = bg;
            borderImage = border;
            titleText = title;
            metaText = meta;
        }

        public void Bind(
            string title,
            string meta,
            string description,
            bool interactable,
            Action onClick,
            Action<string> onFocusDescription)
        {
            if (button == null)
            {
                button = GetComponent<UnityEngine.UI.Button>();
            }

            _description = description;
            _onFocused = onFocusDescription;
            _isSelected = false;

            button.onClick.RemoveAllListeners();
            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            button.interactable = interactable;

            if (titleText != null)
            {
                titleText.SetText(title);
                titleText.color = interactable ? Color.white : new Color(0.5f, 0.5f, 0.55f, 1f);
            }

            if (metaText != null)
            {
                metaText.SetText(meta);
                metaText.color = interactable
                    ? new Color(0.75f, 0.62f, 1f, 1f)
                    : new Color(0.55f, 0.30f, 0.32f, 1f);
            }

            ApplyVisual();
        }

        public void OnSelect(BaseEventData eventData)
        {
            _isSelected = true;
            ApplyVisual();
            _onFocused?.Invoke(_description);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isSelected = false;
            ApplyVisual();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && button.interactable && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }

        private void ApplyVisual()
        {
            if (backgroundImage != null)
            {
                backgroundImage.color = _isSelected ? SelectedBg : NormalBg;
            }

            if (borderImage != null)
            {
                borderImage.color = _isSelected ? SelectedBorder : NormalBorder;
            }
        }
    }
}
