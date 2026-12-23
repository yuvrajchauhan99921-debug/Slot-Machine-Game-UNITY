using UnityEngine;

namespace SlotMachine
{
    /// <summary>
    /// ScriptableObject representing a single slot machine symbol.
    /// Create instances via: Right-click in Project -> Create -> Slot Machine -> Symbol Data.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSymbolData", menuName = "Slot Machine/Symbol Data")]
    public class SymbolData : ScriptableObject
    {
        [Header("Visuals")]
        [Tooltip("Display name of the symbol (e.g., Cherry, Bell, BAR, Seven, Wild).")]
        public string symbolName;

        [Tooltip("Sprite rendered on the reel UI Image.")]
        public Sprite symbolSprite;

        [Header("Payout & RNG")]
        [Tooltip("Multiplier applied to the current bet when 3 matching symbols land (e.g., 5 = 5x bet).")]
        [Min(1)]
        public int payoutMultiplier = 2;

        [Tooltip("Relative probability weight for weighted RNG. Higher values appear more frequently.")]
        [Min(0.01f)]
        public float spawnWeight = 10f;

        [Header("Bonus")]
        [Tooltip("If true, this symbol acts as a Wild and substitutes for any other symbol.")]
        public bool isWild = false;
    }
}
