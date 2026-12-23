using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine
{
    /// <summary>
    /// Controls a single slot machine reel's UI Image.
    /// Handles rapid sprite-swapping spin illusion, stop bounce/punch animation,
    /// and visual highlights for wins or near-miss anticipation.
    /// </summary>
    public class ReelController : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("The UI Image component that displays the current symbol sprite.")]
        [SerializeField] private Image symbolImage;

        [Tooltip("Optional border/glow Image behind or around the symbol for win/anticipation highlights.")]
        [SerializeField] private Image highlightImage;

        [Header("Spin Animation Settings")]
        [Tooltip("How fast sprites swap during spinning (in seconds).")]
        [SerializeField] private float spriteSwapInterval = 0.06f;

        [Tooltip("Peak scale during the stop bounce/punch effect.")]
        [SerializeField] private float bounceScale = 1.18f;

        [Tooltip("Total duration of the stop bounce/punch effect (in seconds).")]
        [SerializeField] private float bounceDuration = 0.2f;

        private Coroutine _spinCoroutine;
        private Coroutine _highlightCoroutine;
        private Vector3 _originalScale;

        /// <summary>
        /// True while this reel is actively spinning or finishing its stop bounce.
        /// </summary>
        public bool IsSpinning { get; private set; }

        private void Awake()
        {
            if (symbolImage != null)
            {
                _originalScale = symbolImage.rectTransform.localScale;
            }
            else
            {
                _originalScale = Vector3.one;
            }

            ResetHighlight();
        }

        /// <summary>
        /// Immediately sets the displayed symbol without spinning (used on game start).
        /// </summary>
        public void SetSymbolImmediate(SymbolData symbol)
        {
            if (symbolImage != null && symbol != null)
            {
                symbolImage.sprite = symbol.symbolSprite;
            }
        }

        /// <summary>
        /// Starts spinning the reel for <paramref name="spinDuration"/> seconds,
        /// then lands on <paramref name="targetSymbol"/> with a subtle bounce.
        /// </summary>
        public void StartSpin(SymbolData targetSymbol, SymbolData[] symbolPool, float spinDuration, Action onReelStopped = null)
        {
            if (_spinCoroutine != null)
            {
                StopCoroutine(_spinCoroutine);
            }

            ResetHighlight();
            _spinCoroutine = StartCoroutine(SpinRoutine(targetSymbol, symbolPool, spinDuration, onReelStopped));
        }

        private IEnumerator SpinRoutine(SymbolData targetSymbol, SymbolData[] symbolPool, float spinDuration, Action onReelStopped)
        {
            IsSpinning = true;
            float elapsed = 0f;

            // Rapidly swap through random sprites to create a spinning illusion
            while (elapsed < spinDuration)
            {
                if (symbolImage != null && symbolPool != null && symbolPool.Length > 0)
                {
                    int randomIndex = UnityEngine.Random.Range(0, symbolPool.Length);
                    if (symbolPool[randomIndex] != null)
                    {
                        symbolImage.sprite = symbolPool[randomIndex].symbolSprite;
                    }
                }

                yield return new WaitForSeconds(spriteSwapInterval);
                elapsed += spriteSwapInterval;
            }

            // Land on the pre-determined outcome symbol
            if (symbolImage != null && targetSymbol != null)
            {
                symbolImage.sprite = targetSymbol.symbolSprite;
            }

            // Play subtle scale bounce/punch on stop
            yield return StartCoroutine(PlayStopBounce());

            IsSpinning = false;
            _spinCoroutine = null;
            onReelStopped?.Invoke();
        }

        private IEnumerator PlayStopBounce()
        {
            if (symbolImage == null) yield break;

            RectTransform rect = symbolImage.rectTransform;
            float halfDuration = bounceDuration * 0.5f;
            Vector3 peakScale = _originalScale * bounceScale;

            // Scale up
            float t = 0f;
            while (t < halfDuration)
            {
                t += Time.deltaTime;
                rect.localScale = Vector3.Lerp(_originalScale, peakScale, t / halfDuration);
                yield return null;
            }

            // Ease back to original scale
            t = 0f;
            while (t < halfDuration)
            {
                t += Time.deltaTime;
                rect.localScale = Vector3.Lerp(peakScale, _originalScale, t / halfDuration);
                yield return null;
            }

            rect.localScale = _originalScale;
        }

        /// <summary>
        /// Highlights this reel for a win or near-miss anticipation.
        /// </summary>
        /// <param name="highlightColor">Color for the highlight pulse.</param>
        /// <param name="pulse">If true, gently pulses the highlight alpha and symbol scale.</param>
        public void SetHighlight(Color highlightColor, bool pulse = true)
        {
            if (_highlightCoroutine != null)
            {
                StopCoroutine(_highlightCoroutine);
                _highlightCoroutine = null;
            }

            if (highlightImage != null)
            {
                highlightImage.gameObject.SetActive(true);
                highlightImage.color = highlightColor;
            }

            if (pulse)
            {
                _highlightCoroutine = StartCoroutine(PulseHighlightRoutine(highlightColor));
            }
        }

        /// <summary>
        /// Clears any active win or anticipation highlight.
        /// </summary>
        public void ResetHighlight()
        {
            if (_highlightCoroutine != null)
            {
                StopCoroutine(_highlightCoroutine);
                _highlightCoroutine = null;
            }

            if (highlightImage != null)
            {
                highlightImage.gameObject.SetActive(false);
            }

            if (symbolImage != null)
            {
                symbolImage.rectTransform.localScale = _originalScale;
            }
        }

        private IEnumerator PulseHighlightRoutine(Color baseColor)
        {
            float timer = 0f;
            while (true)
            {
                timer += Time.deltaTime * 5f;
                float wave = (Mathf.Sin(timer) + 1f) * 0.5f; // 0 to 1

                if (highlightImage != null)
                {
                    Color c = baseColor;
                    c.a = Mathf.Lerp(0.35f, 1f, wave);
                    highlightImage.color = c;
                }

                if (symbolImage != null)
                {
                    float scaleFactor = Mathf.Lerp(1f, 1.07f, wave);
                    symbolImage.rectTransform.localScale = _originalScale * scaleFactor;
                }

                yield return null;
            }
        }
    }
}
