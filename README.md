# 2D Unity Slot Machine

A clean, modular 2D Slot Machine game built in Unity using Unity UI (`Canvas`, `Image`, `TextMeshPro`) and decoupled C# OOP architecture.

---

## Game Overview

Players start with a balance of **1,000** credits and can adjust their bet between **10**, **50** (default), and **100** credits. Pressing **SPIN** triggers a 3-reel slot machine with staggered reel stops, subtle stop-bounce animations, a paytable overlay, and animated win count-ups.

### Core Gameplay Loop
1. Adjust your bet (`10` / `50` / `100`) using the **+** and **-** buttons.
2. Click **SPIN** (locks input while reels are spinning).
3. Watch the 3 reels spin and land sequentially from left to right.
4. Match 3 symbols (or substitute with a **Wild** symbol) to win `CurrentBet × SymbolPayoutMultiplier`.

---

## Folder Structure

```text
UnitySlotMachine/
├── .gitignore
├── README.md
└── Assets/
    ├── Animations/          # Optional Animator controllers / clips
    ├── Prefabs/             # Reusable UI or Reel prefabs
    ├── Scripts/
    │   ├── SymbolData.cs        # ScriptableObject defining symbol properties & RNG weight
    │   ├── ReelController.cs    # Single reel spin illusion, bounce, & highlight visuals
    │   ├── SlotGameManager.cs   # Decoupled game logic, weighted RNG, & win evaluation
    │   └── UIManager.cs         # TextMeshPro HUD updates, button hooks, & count-up animation
    ├── Sounds/              # Optional SFX (spin, reel stop, win)
    ├── Sprites/             # Slot symbol sprites (Cherry, Bell, BAR, Seven)
    └── UI/                  # Cabinet frames, buttons, backgrounds, and panels
```

---

## How to Run the WebGL Build

### Option A: Build & Run from Unity Editor
1. Open the project in **Unity** (2021.3 LTS / 2022.3 LTS / Unity 6 recommended).
2. Go to **File → Build Settings**.
3. Select **WebGL** and click **Switch Platform**.
4. Ensure your main scene is added under **Scenes In Build**.
5. Click **Build And Run** (Unity will compile the WebGL build and launch a local server automatically).

### Option B: Serve an Existing WebGL Build Locally
> **Note:** Browsers block WebGL builds opened directly via `file://` due to CORS/WASM security restrictions. Always serve over `http://localhost`.

1. Open a terminal inside your exported WebGL build folder (the folder containing `index.html`).
2. Start a lightweight local HTTP server:
   ```bash
   python3 -m http.server 8000
   ```
3. Open `http://localhost:8000` in your browser.

---

## Technical Approach

### 1. Weighted RNG (Outcome-First Design)
Instead of relying on visual frame timing to decide the winner, `SlotGameManager` calculates all 3 reel outcomes **before** the reels begin spinning:
- Each `SymbolData` ScriptableObject defines a `spawnWeight`.
- `GetWeightedRandomSymbol()` sums all weights in `symbolPool` and selects a symbol using `Random.Range(0f, totalWeight)`.
- This guarantees deterministic, easily tunable RTP/probabilities without coupling math to frame rate.

### 2. Decoupled OOP Architecture
- **`SymbolData` (Data Layer):** Pure `ScriptableObject` assets. Designers can add/rebalance symbols in the Inspector without touching code.
- **`ReelController` (View/Animation Layer):** Knows nothing about bets, balances, or win rules. It only spins its `Image`, lands on the assigned `SymbolData`, plays a scale punch, and toggles highlights.
- **`SlotGameManager` (Logic Layer):** Owns economy state (`balance`, `currentBet`, `lastWin`), weighted RNG, staggered spin orchestration, and win evaluation.
- **`UIManager` (Presentation Layer):** Handles `TextMeshProUGUI` updates, button interactability, win count-up coroutines, and the Paytable panel toggle.

---

## Bonus Features

- **Wild Symbol Bonus:** Any `SymbolData` asset with `isWild = true` automatically substitutes for any other symbol during 3-of-a-kind win evaluation.
- **Near-Miss Anticipation:** When Reels 1 and 2 land on compatible symbols (matching or paired with a Wild), `SlotGameManager` highlights Reels 1 & 2 in cyan, updates the status text, and extends Reel 3's spin duration (`nearMissExtraDelay`) to build suspense before the final reveal.
