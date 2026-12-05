using System;
using RpgProject.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RpgProject.Battle.UI
{
    /// <summary>
    /// End-of-battle modal overlay for Victory, Defeat, and Fled states,
    /// with battle summary stats and keyboard/gamepad + mouse action buttons.
    /// </summary>
    public sealed class BattleEndOverlayUI : MonoBehaviour
    {
        private static readonly Color VictoryAccent = new(1f, 0.88f, 0.25f, 1f);
        private static readonly Color DefeatAccent = new(0.92f, 0.24f, 0.30f, 1f);
        private static readonly Color FledAccent = new(0.45f, 0.82f, 1f, 1f);

        [SerializeField] private GameObject rootPanel;
        [SerializeField] private UnityEngine.UI.Image borderImage;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI summaryText;
        [SerializeField] private UnityEngine.UI.Button primaryButton;
        [SerializeField] private TextMeshProUGUI primaryButtonLabel;
        [SerializeField] private UnityEngine.UI.Button secondaryButton;
        [SerializeField] private TextMeshProUGUI secondaryButtonLabel;

        public event Action OnPrimaryClicked;
        public event Action OnSecondaryClicked;

        private bool _buttonsWired;

        public void ConfigureReferences(
            GameObject root,
            UnityEngine.UI.Image border,
            TextMeshProUGUI title,
            TextMeshProUGUI subtitle,
            TextMeshProUGUI summary,
            UnityEngine.UI.Button primaryBtn,
            TextMeshProUGUI primaryLbl,
            UnityEngine.UI.Button secondaryBtn,
            TextMeshProUGUI secondaryLbl)
        {
            rootPanel = root;
            borderImage = border;
            titleText = title;
            subtitleText = subtitle;
            summaryText = summary;
            primaryButton = primaryBtn;
            primaryButtonLabel = primaryLbl;
            secondaryButton = secondaryBtn;
            secondaryButtonLabel = secondaryLbl;
        }

        private void Awake()
        {
            EnsureButtonsWired();
        }

        private void EnsureButtonsWired()
        {
            if (_buttonsWired)
            {
                return;
            }

            _buttonsWired = true;
            if (primaryButton != null)
            {
                primaryButton.onClick.RemoveAllListeners();
                primaryButton.onClick.AddListener(() => OnPrimaryClicked?.Invoke());
            }

            if (secondaryButton != null)
            {
                secondaryButton.onClick.RemoveAllListeners();
                secondaryButton.onClick.AddListener(() => OnSecondaryClicked?.Invoke());
            }
        }

        public void Show(
            BattleState resultState,
            string encounterName,
            int totalTurns,
            int damageDealtByParty,
            int survivingHeroes,
            int totalHeroes,
            string primaryActionText = "JOGAR NOVAMENTE",
            string secondaryActionText = "PRÓXIMO ENCONTRO")
        {
            EnsureButtonsWired();

            if (rootPanel != null)
            {
                rootPanel.SetActive(true);
            }

            Color accent;
            string title;
            string subtitle;

            switch (resultState)
            {
                case BattleState.Victory:
                    accent = VictoryAccent;
                    title = "VITÓRIA!";
                    subtitle = $"Encontro vencido: {encounterName}";
                    break;
                case BattleState.Defeat:
                    accent = DefeatAccent;
                    title = "DERROTA";
                    subtitle = $"O grupo foi derrotado em: {encounterName}";
                    break;
                default:
                    accent = FledAccent;
                    title = "RETIRADA";
                    subtitle = $"O grupo recuou de: {encounterName}";
                    break;
            }

            if (borderImage != null)
            {
                borderImage.color = accent;
            }

            if (titleText != null)
            {
                titleText.SetText(title);
                titleText.color = accent;
            }

            if (subtitleText != null)
            {
                subtitleText.SetText(subtitle);
            }

            if (summaryText != null)
            {
                summaryText.SetText(
                    $"Turnos jogados: {totalTurns}    |    Dano causado: {damageDealtByParty}    |    Heróis de pé: {survivingHeroes}/{totalHeroes}");
            }

            if (primaryButtonLabel != null)
            {
                primaryButtonLabel.SetText(primaryActionText);
            }

            if (secondaryButtonLabel != null)
            {
                secondaryButtonLabel.SetText(secondaryActionText);
            }

            if (primaryButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(primaryButton.gameObject);
            }
        }

        public void Hide()
        {
            if (rootPanel != null)
            {
                rootPanel.SetActive(false);
            }
        }
    }
}
