using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine
{
    /// <summary>
    /// Manages all TextMeshPro HUD labels, button listeners, win count-up animation,
    /// and the Paytable overlay panel.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Core Reference")]
        [SerializeField] private SlotGameManager gameManager;

        [Header("HUD Text (TextMeshPro)")]
        [SerializeField] private TextMeshProUGUI balanceText;
        [SerializeField] private TextMeshProUGUI betText;
        [SerializeField] private TextMeshProUGUI lastWinText;
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button increaseBetButton;
        [SerializeField] private Button decreaseBetButton;
        [SerializeField] private Button paytableToggleButton;
        [SerializeField] private Button paytableCloseButton;

        [Header("Panels")]
        [Tooltip("Optional Paytable GameObject toggled by the Paytable button.")]
        [SerializeField] private GameObject paytablePanel;

        [Header("Win Animation")]
        [SerializeField] private float winCountUpDuration = 0.8f;

        private Coroutine _countUpCoroutine;

        private void Awake()
        {
            if (spinButton != null)
                spinButton.onClick.AddListener(OnSpinClicked);

            if (increaseBetButton != null)
                increaseBetButton.onClick.AddListener(OnIncreaseBetClicked);

            if (decreaseBetButton != null)
                decreaseBetButton.onClick.AddListener(OnDecreaseBetClicked);

            if (paytableToggleButton != null)
                paytableToggleButton.onClick.AddListener(TogglePaytablePanel);

            if (paytableCloseButton != null)
                paytableCloseButton.onClick.AddListener(ClosePaytablePanel);

            if (paytablePanel != null)
                paytablePanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (spinButton != null)
                spinButton.onClick.RemoveListener(OnSpinClicked);

            if (increaseBetButton != null)
                increaseBetButton.onClick.RemoveListener(OnIncreaseBetClicked);

            if (decreaseBetButton != null)
                decreaseBetButton.onClick.RemoveListener(OnDecreaseBetClicked);

            if (paytableToggleButton != null)
                paytableToggleButton.onClick.RemoveListener(TogglePaytablePanel);

            if (paytableCloseButton != null)
                paytableCloseButton.onClick.RemoveListener(ClosePaytablePanel);
        }

        public void UpdateBalance(int amount)
        {
            if (balanceText != null)
                balanceText.text = $"Balance: {amount}";
        }

        public void UpdateBet(int amount)
        {
            if (betText != null)
                betText.text = $"Bet: {amount}";
        }

        public void UpdateLastWin(int amount)
        {
            if (_countUpCoroutine != null)
            {
                StopCoroutine(_countUpCoroutine);
                _countUpCoroutine = null;
            }

            if (lastWinText != null)
                lastWinText.text = $"Win: {amount}";
        }

        public void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }

        /// <summary>
        /// Enables or disables Spin and Bet buttons while reels are spinning.
        /// </summary>
        public void SetButtonsInteractable(bool interactable)
        {
            if (spinButton != null)
                spinButton.interactable = interactable;

            if (increaseBetButton != null)
                increaseBetButton.interactable = interactable;

            if (decreaseBetButton != null)
                decreaseBetButton.interactable = interactable;
        }

        /// <summary>
        /// Smoothly counts up the Last Win text from 0 to targetWin.
        /// </summary>
        public void AnimateWinCountUp(int targetWin)
        {
            if (_countUpCoroutine != null)
            {
                StopCoroutine(_countUpCoroutine);
            }

            _countUpCoroutine = StartCoroutine(CountUpRoutine(targetWin));
        }

        private IEnumerator CountUpRoutine(int targetWin)
        {
            if (lastWinText == null) yield break;

            float elapsed = 0f;
            while (elapsed < winCountUpDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / winCountUpDuration);
                int displayedValue = Mathf.RoundToInt(Mathf.Lerp(0, targetWin, progress));
                lastWinText.text = $"Win: {displayedValue}";
                yield return null;
            }

            lastWinText.text = $"Win: {targetWin}";
            _countUpCoroutine = null;
        }

        public void TogglePaytablePanel()
        {
            if (paytablePanel != null)
            {
                paytablePanel.SetActive(!paytablePanel.activeSelf);
            }
        }

        public void ClosePaytablePanel()
        {
            if (paytablePanel != null)
            {
                paytablePanel.SetActive(false);
            }
        }

        private void OnSpinClicked() => gameManager?.Spin();
        private void OnIncreaseBetClicked() => gameManager?.IncreaseBet();
        private void OnDecreaseBetClicked() => gameManager?.DecreaseBet();
    }
}
