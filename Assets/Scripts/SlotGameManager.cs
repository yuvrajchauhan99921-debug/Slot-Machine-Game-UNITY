
using System.Collections;
using UnityEngine;

namespace SlotMachine
{
    /// <summary>
    /// Decoupled core controller for the 3-reel Slot Machine.
    /// Determines outcomes upfront using weighted RNG, orchestrates staggered reel stops,
    /// triggers near-miss anticipation on Reel 3, evaluates Wild-supported wins, and updates UI.
    /// </summary>
    public class SlotGameManager : MonoBehaviour
    {
        [Header("Scene References")]
        [Tooltip("Assign the 3 ReelController components in left-to-right order.")]
        [SerializeField] private ReelController[] reels = new ReelController[3];

        [Tooltip("Reference to the UIManager handling HUD text and button states.")]
        [SerializeField] private UIManager uiManager;

        [Header("Symbol Configuration")]
        [Tooltip("All available SymbolData assets used by the weighted RNG.")]
        [SerializeField] private SymbolData[] symbolPool;

        [Header("Economy Settings")]
        [SerializeField] private int startingBalance = 1000;
        [SerializeField] private int[] betOptions = { 10, 50, 100 };
        [SerializeField] private int defaultBetIndex = 1; // Defaults to 50

        [Header("Spin & Anticipation Timing")]
        [Tooltip("Base spin time for Reel 1 (in seconds).")]
        [SerializeField] private float baseSpinDuration = 1.0f;

        [Tooltip("Additional delay added to each subsequent reel for staggered stops.")]
        [SerializeField] private float reelStaggerDelay = 0.45f;

        [Tooltip("Extra spin time added to Reel 3 when Reels 1 & 2 match (near-miss anticipation).")]
        [SerializeField] private float nearMissExtraDelay = 1.25f;

        [Header("Highlight Colors")]
        [SerializeField] private Color winHighlightColor = new Color(1f, 0.84f, 0f, 1f);        // Gold
        [SerializeField] private Color anticipationHighlightColor = new Color(0.2f, 0.85f, 1f, 1f); // Cyan

        [Header("Optional Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip spinClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winClip;

        private int _balance;
        private int _currentBetIndex;
        private int _lastWin;
        private bool _isSpinning;

        public int CurrentBalance => _balance;
        public int CurrentBet => betOptions[_currentBetIndex];
        public int LastWin => _lastWin;
        public bool IsSpinning => _isSpinning;

        private void Start()
        {
            _balance = startingBalance;
            _currentBetIndex = Mathf.Clamp(defaultBetIndex, 0, betOptions.Length - 1);
            _lastWin = 0;

            InitializeReels();
            RefreshUI("Press SPIN to play!");
        }

        private void InitializeReels()
        {
            if (symbolPool == null || symbolPool.Length == 0) return;

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null)
                {
                    SymbolData initialSymbol = symbolPool[i % symbolPool.Length];
                    reels[i].SetSymbolImmediate(initialSymbol);
                }
            }
        }

        /// <summary>
        /// Called by UIManager when the SPIN button is clicked.
        /// </summary>
        public void Spin()
        {
            if (_isSpinning) return;

            if (symbolPool == null || symbolPool.Length == 0)
            {
                uiManager?.SetStatus("Error: No symbols assigned in SlotGameManager!");
                return;
            }

            if (_balance < CurrentBet)
            {
                uiManager?.SetStatus("Insufficient balance! Lower your bet.");
                return;
            }

            StartCoroutine(ExecuteSpinRoutine());
        }

        /// <summary>
        /// Steps up the bet to the next tier (10 -> 50 -> 100).
        /// </summary>
        public void IncreaseBet()
        {
            if (_isSpinning) return;
            if (_currentBetIndex < betOptions.Length - 1)
            {
                _currentBetIndex++;
                RefreshUI($"Bet set to {CurrentBet}");
            }
        }

        /// <summary>
        /// Steps down the bet to the previous tier (100 -> 50 -> 10).
        /// </summary>
        public void DecreaseBet()
        {
            if (_isSpinning) return;
            if (_currentBetIndex > 0)
            {
                _currentBetIndex--;
                RefreshUI($"Bet set to {CurrentBet}");
            }
        }

        private IEnumerator ExecuteSpinRoutine()
        {
            _isSpinning = true;
            _balance -= CurrentBet;
            _lastWin = 0;

            uiManager?.SetButtonsInteractable(false);
            uiManager?.UpdateBalance(_balance);
            uiManager?.UpdateLastWin(0);
            uiManager?.SetStatus("Spinning...");

            PlaySound(spinClip);

            // 1. Determine all 3 outcomes upfront using weighted RNG
            SymbolData[] outcome = new SymbolData[reels.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                outcome[i] = GetWeightedRandomSymbol();
            }

            // 2. Check if Reels 1 and 2 match (or pair via Wild) for Near-Miss Anticipation
            bool triggerAnticipation = reels.Length >= 3 && AreSymbolsCompatible(outcome[0], outcome[1]);

            int stoppedReels = 0;

            // 3. Launch all reels with staggered stop timings
            for (int i = 0; i < reels.Length; i++)
            {
                float duration = baseSpinDuration + (i * reelStaggerDelay);
                if (i == 2 && triggerAnticipation)
                {
                    duration += nearMissExtraDelay;
                }

                int reelIndex = i;
                reels[i].StartSpin(outcome[i], symbolPool, duration, () =>
                {
                    stoppedReels++;
                    PlaySound(reelStopClip);

                    // Once Reel 2 stops during an anticipation spin, highlight Reels 1 & 2
                    if (triggerAnticipation && reelIndex == 1)
                    {
                        reels[0].SetHighlight(anticipationHighlightColor, true);
                        reels[1].SetHighlight(anticipationHighlightColor, true);
                        uiManager?.SetStatus("Almost there! Waiting for Reel 3...");
                    }
                });
            }

            // Wait until all reels have finished spinning and bouncing
            while (stoppedReels < reels.Length)
            {
                yield return null;
            }

            // Clear anticipation highlights before evaluating final result
            foreach (ReelController reel in reels)
            {
                reel.ResetHighlight();
            }

            // 4. Evaluate win (including Wild symbol substitution)
            int winAmount = EvaluateWin(outcome, out bool isWin);

            if (isWin && winAmount > 0)
            {
                _lastWin = winAmount;
                _balance += winAmount;

                foreach (ReelController reel in reels)
                {
                    reel.SetHighlight(winHighlightColor, true);
                }

                PlaySound(winClip);
                uiManager?.SetStatus($"WINNER! You won {winAmount}!");
                uiManager?.UpdateBalance(_balance);
                uiManager?.AnimateWinCountUp(winAmount);
            }
            else
            {
                uiManager?.SetStatus(triggerAnticipation ? "So close! Try again!" : "No win. Spin again!");
            }

            _isSpinning = false;
            uiManager?.SetButtonsInteractable(true);
        }

        /// <summary>
        /// Selects a SymbolData from symbolPool using cumulative spawnWeight probability.
        /// </summary>
        private SymbolData GetWeightedRandomSymbol()
        {
            float totalWeight = 0f;
            foreach (SymbolData symbol in symbolPool)
            {
                if (symbol != null)
                {
                    totalWeight += Mathf.Max(0f, symbol.spawnWeight);
                }
            }

            if (totalWeight <= 0f)
            {
                return symbolPool[0];
            }

            float roll = Random.Range(0f, totalWeight);
            float cumulative = 0f;

            foreach (SymbolData symbol in symbolPool)
            {
                if (symbol == null) continue;
                cumulative += Mathf.Max(0f, symbol.spawnWeight);
                if (roll <= cumulative)
                {
                    return symbol;
                }
            }

            return symbolPool[symbolPool.Length - 1];
        }

        /// <summary>
        /// Returns true if two symbols are identical or if at least one is a Wild.
        /// </summary>
        private bool AreSymbolsCompatible(SymbolData a, SymbolData b)
        {
            if (a == null || b == null) return false;
            return a == b || a.isWild || b.isWild;
        }

        /// <summary>
        /// Evaluates a 3-of-a-kind match across all reels, supporting Wild symbol substitution.
        /// </summary>
        private int EvaluateWin(SymbolData[] outcome, out bool isWin)
        {
            isWin = false;
            if (outcome == null || outcome.Length < 3) return 0;

            SymbolData referenceSymbol = null;

            // Find the first non-Wild symbol to serve as the target match
            foreach (SymbolData s in outcome)
            {
                if (s != null && !s.isWild)
                {
                    referenceSymbol = s;
                    break;
                }
            }

            // If all 3 symbols are Wild, use the Wild symbol's own payout multiplier
            if (referenceSymbol == null)
            {
                referenceSymbol = outcome[0];
                isWin = true;
                return CurrentBet * referenceSymbol.payoutMultiplier;
            }

            // Verify every reel matches the reference symbol or is Wild
            foreach (SymbolData s in outcome)
            {
                if (s != referenceSymbol && !s.isWild)
                {
                    return 0;
                }
            }

            isWin = true;
            return CurrentBet * referenceSymbol.payoutMultiplier;
        }

        private void RefreshUI(string statusMessage)
        {
            if (uiManager == null) return;
            uiManager.UpdateBalance(_balance);
            uiManager.UpdateBet(CurrentBet);
            uiManager.UpdateLastWin(_lastWin);
            uiManager.SetStatus(statusMessage);
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
    }
}
