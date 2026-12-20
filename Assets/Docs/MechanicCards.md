
# MECHANIC CARD 1: Gate Slider (Dam Gate Control)
---

## Overview
The player drags a **UI slider** that rotates an orange paddle inside a concrete gate structure.
This divides incoming mountain water between two (or three) downstream river branches.

## Player Action
- **Input:** Drag horizontal slider (mobile finger or mouse)
- **Result:** Increases Left % flow / decreases Right % flow in real time
- **Feedback:** Paddle rotates visually, river branch width widens/narrows, label shows "L 60% (3.0 u/s) | R 40% (2.0 u/s)" live

## Economy Consequence
| Gate Split | Wheel A (optimalFlow 3.0) | Wheel B (optimalFlow 2.0) | Total /s |
|------------|--------------------------|--------------------------|----------|
| 50 / 50    | 2.5 u/s → Stalled (B at 2.5 > 2.0 capped, A stalled) | 2.5 u/s | 3.75 |
| **60 / 40**| **3.0 u/s → Sweet Spot** | **2.0 u/s → Sweet Spot** | **6.00** |
| 100 / 0    | 3.0 u/s capped           | 0 u/s → Stalled          | 3.00     |

## Teach Moment (Stage 1)
HUD banner: *"TEACH: Drag the gate slider (~60/40) to maximize income."*
Wheel cards colour-code each wheel: 🟢 Sweet Spot / 🟡 Stalled / 🔴 Flood.
Players discover optimal split through trial-and-error within 2–3 adjustments.

## Design Rules
- Min flow to spin: 0.8 u/s (configurable per WheelConfigSO)
- Income capped at optimalFlow — excess water over cap earns nothing extra
- Stage 2: Second slider appears for Gate 2 (Branch Gate), adding a 3rd branch

---

# MECHANIC CARD 2: Buy / Upgrade Water Wheel
---

## Overview
Orange **BUY $X** pads sit on empty slots in the river. Tapping any pad (3D world tap OR HUD card button) spends coins to place a Timber, Brass, or Iron water wheel.
Upgrading (+Lv) multiplies base payout by 1.25x per level.

## Player Action
- **Buy:** Tap empty pad OR press "BUY $10" card → costs unlockCost coins
- **Upgrade:** Press "UPGRADE $30" → costs `baseCost × 1.55^(level-1)`, rounded (AwayFromZero)
- **Feedback:** Bump-scale pop + build/upgrade SFX + floating "+Built!" / "+Lv.2!" text

## Economy Curve (Upgrade Cost Table)
| Level | Cost | Payout Multiplier |
|-------|------|-------------------|
| 1     | 10   | 1.00×             |
| 2     | 30   | 1.25×             |
| 3     | 47   | 1.50×             |
| 4     | 72   | 1.75×             |
| 5     | 112  | 2.00×             |
| 6     | 173  | 2.25×             |

## Design Rules
- Slots start **empty** — buying is the first meaningful choice
- Multiple slots create a **budget dilemma**: buy second wheel now vs. upgrade first wheel?
- Upgrade cost grows exponentially (1.55× per step) → self-limiting without hard caps

---

# MECHANIC CARD 3: Flood Damage & Repair (Stage 2 Only)
---

## Overview
In Stage 2, `allowFloodDamage = true`. Any wheel receiving flow above its **maxSafeFlow**
accumulates damage % per second. At 100% → wheel is **destroyed** → Stage **FAIL**.

## Fail Trigger Chain
```
Rain Surge fires (+60% source flow)
  → Some branch now carries 7+ u/s instead of 4.5 safe max
  → Wheel.DamagePercent increases ~12%/s per excess unit
  → Red damage bar fills on HUD card
  → Wheel shakes procedurally
  → At 100% → "FLOOD FAILURE!" banner → GameState.Failed
```

## Repair Sub-Mechanic
Before destruction, player can press **"FIX $X"**:
- Cost = `repairBaseCost × (damagePercent / 100)` — proportional, never free
- Resets DamagePercent to 0 instantly, re-enables income

## Teach Moment (Stage 2)
*"TEST: Keep 3 wheels inside sweet spots during the Rain Surge!"*
- Rain Surge announced 20s before it hits (orange weather banner countdown)
- Player must **pre-adjust** Gate 1 & Gate 2 sliders before surge arrives
- Reward: 3-star bonus requires zero damage taken during the whole run

---

# MECHANIC CARD 4: River Coin Pickups (Tap-to-Collect)
---

## Overview
Spinning gold disc objects appear along river banks every 7 seconds (up to 3 at once).
Tapping them in the world (raycast via New Input System `Pointer`) awards +5 coins instantly.

## Player Action
- **Input:** Tap/click on 3D coin disc in world space
- **Result:** Coin removed → `+5` floating popup → `PlayCoinFeedback` SFX + gold particles
- **Feel:** Coin bobs up/down (sin wave) and spins (110°/s) for strong discoverability

## Economy Role
- Acts as a minor **drip of burst income** while gate management drives steady income
- Prevents idle waiting during early game (before first wheel is bought)
- Used to demonstrate tap interaction for mobile recording

---

# MECHANIC CARD 5: Offline Earnings
---

## Overview
When the app goes to background (`OnApplicationPause`), the player's current gate split setup
and income rate are saved to **PlayerPrefs**. On return, elapsed time is computed and coins
are credited instantly, up to 8 hours.

## Player Experience
- Return popup: *"Away for 2m 15s • Saved gate setup (60%/40%): +2.3/s"*
- Coin amount shown in gold: *"+312 COINS"*
- **[COLLECT]** button credits coins + triggers coin SFX

## Test Button
An **"+2m Offline"** button in the HUD calls `TriggerOfflineSimulationDemo(2.0)` to trigger the
popup mid-session without leaving the editor — useful for demo video recording.

## Design Rules
- Minimum 5 seconds away before popup fires (no nuisance popups on alt-tab)
- Maximum 8 hours accumulated (diminishing returns cap)
- Income multiplier = 1.0× (not boosted offline — upgrade purchases encourage active play)

---

# MECHANIC CARD 6: Win / Fail / Restart Loop
---

## Overview
Every stage has a **coin target** and a **time limit**. Reaching the target wins; running out of
time (or destroying a wheel via flood) fails. Both outcomes show a result modal.

## Win Path
- Reach `targetCoins` before `timeLimitSeconds` → `GameState.Won`
- 1–3 Stars based on speed and no-damage bonus
- Modal: title, stars, stats, **[RESTART]** / **[NEXT STAGE]** buttons

## Fail Paths
| Trigger | Message |
|---------|---------|
| Timer hits 0 | "TIME UP! You earned X / Y coins." |
| Wheel destroyed | "FLOOD FAILURE! [SlotLabel] was destroyed." |

## Restart-Without-Reload
`GameManager.RestartStage()` resets all state **without** exiting Play mode:
- Coins → startingCoins (20)
- All wheels → empty
- Timer → full
- Gates → default split
- Particles & damage → cleared

This ensures zero load-screen friction and fast iteration for the demo recording.
