using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RpgProject.Battle.UI
{
    /// <summary>
    /// One cell of the 2x2 mockup command grid (Attack/Skills, Defend, Items, Flee).
    /// Supports simultaneous keyboard/gamepad navigation and mouse hover/click.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class CommandButtonUI : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
    {
        private static readonly Color SelectedBorderColor = new(1f, 0.90f, 0.24f, 1f);
        private static readonly Color UnselectedBorderColor = new(0.90f, 0.19f, 0.28f, 1f);
        private static readonly Color DisabledColor = new(0.32f, 0.32f, 0.36f, 0.85f);

        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private UnityEngine.UI.Image borderImage;
        [SerializeField] private UnityEngine.UI.Image iconImage;
        [SerializeField] private GameObject leftArrow;
        [SerializeField] private GameObject rightArrow;
        [SerializeField] private string labelText;

        private bool _isSelected;
        public event Action<CommandButtonUI> OnFocused;

        public UnityEngine.UI.Button Button => button;
        public string LabelText => labelText;

        private void Awake()
        {
            if (button == null)
            {
                button = GetComponent<UnityEngine.UI.Button>();
            }

            ApplyVisualState();
        }

        public void ConfigureReferences(
            UnityEngine.UI.Button btn,
            UnityEngine.UI.Image border,
            UnityEngine.UI.Image icon,
            GameObject leftArrowGo,
            GameObject rightArrowGo,
            string displayLabel)
        {
            button = btn;
            borderImage = border;
            iconImage = icon;
            leftArrow = leftArrowGo;
            rightArrow = rightArrowGo;
            labelText = displayLabel;
            ApplyVisualState();
        }

        public void SetInteractable(bool interactable)
        {
            if (button == null)
            {
                button = GetComponent<UnityEngine.UI.Button>();
            }

            button.interactable = interactable;
            if (!interactable)
            {
                _isSelected = false;
            }

            ApplyVisualState();
        }

        public void SetSelectedVisual(bool selected)
        {
            _isSelected = selected && (button == null || button.interactable);
            ApplyVisualState();
        }

        public void OnSelect(BaseEventData eventData)
        {
            _isSelected = true;
            ApplyVisualState();
            OnFocused?.Invoke(this);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isSelected = false;
            ApplyVisualState();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && button.interactable && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }

        private void ApplyVisualState()
        {
            bool enabledState = button == null || button.interactable;

            if (borderImage != null)
            {
                borderImage.color = !enabledState
                    ? DisabledColor
                    : (_isSelected ? SelectedBorderColor : UnselectedBorderColor);
            }

            if (iconImage != null)
            {
                iconImage.color = !enabledState
                    ? DisabledColor
                    : (_isSelected ? Color.white : UnselectedBorderColor);
            }

            if (leftArrow != null)
            {
                leftArrow.SetActive(enabledState && _isSelected);
            }

            if (rightArrow != null)
            {
                rightArrow.SetActive(enabledState && _isSelected);
            }
        }
    }
}
