"""
Generate Assignment_3_DamKeeper_Report.docx from the markdown deliverables.
Run:  python gen_report.py
"""

import sys, os, datetime

try:
    from docx import Document
    from docx.shared import Pt, Cm, RGBColor, Inches
    from docx.enum.text import WD_ALIGN_PARAGRAPH
    from docx.oxml.ns import qn
    from docx.oxml import OxmlElement
except ImportError:
    sys.exit("python-docx not installed. Run: pip install python-docx")

PROJECT = r"C:\Users\hasee\My project"
DOCS    = os.path.join(PROJECT, "Assets", "Docs")
PREVIEW = os.path.join(PROJECT, "Logs", "stage1_preview.png")
OUT     = os.path.join(PROJECT, "Assets", "Docs", "Assignment_3_DamKeeper_Report.docx")

DARK   = RGBColor(0x09, 0x19, 0x26)   # dark navy
ACCENT = RGBColor(0x17, 0x6B, 0x8E)   # teal
GOLD   = RGBColor(0xE8, 0xBE, 0x38)   # coin gold
WHITE  = RGBColor(0xFF, 0xFF, 0xFF)
GREY   = RGBColor(0x40, 0x40, 0x44)

def shade_cell(cell, hex_str):
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), hex_str)
    cell._tc.get_or_add_tcPr().append(shd)

def set_cell_font(cell, text, bold=False, color=None, size=10, align=WD_ALIGN_PARAGRAPH.LEFT):
    p = cell.paragraphs[0]
    p.alignment = align
    run = p.add_run(text)
    run.bold = bold
    run.font.size = Pt(size)
    if color:
        run.font.color.rgb = color

def heading(doc, text, level=1):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(16 if level == 1 else 10)
    p.paragraph_format.space_after = Pt(4)
    run = p.add_run(text)
    run.bold = True
    run.font.size = Pt(20 if level == 1 else 15 if level == 2 else 12)
    run.font.color.rgb = ACCENT if level <= 2 else DARK
    return p

def body(doc, text, italic=False, color=None, size=10.5):
    p = doc.add_paragraph(style="Normal")
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after  = Pt(4)
    run = p.add_run(text)
    run.italic = italic
    run.font.size = Pt(size)
    if color:
        run.font.color.rgb = color
    return p

def code_block(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Cm(1)
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after  = Pt(2)
    run = p.add_run(text)
    run.font.name = "Courier New"
    run.font.size = Pt(9)
    run.font.color.rgb = GREY

doc = Document()

# --- Page margins ---
for section in doc.sections:
    section.page_width  = Inches(8.27)
    section.page_height = Inches(11.69)
    section.left_margin = Inches(1.1)
    section.right_margin = Inches(1.1)
    section.top_margin  = Inches(1.0)
    section.bottom_margin = Inches(1.0)

# Default style
style = doc.styles["Normal"]
style.font.name = "Calibri"
style.font.size = Pt(10.5)

# ===== COVER =====
title_p = doc.add_paragraph()
title_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
title_p.paragraph_format.space_before = Pt(60)
title_run = title_p.add_run("DAM KEEPER")
title_run.bold = True
title_run.font.size = Pt(38)
title_run.font.color.rgb = ACCENT

sub_p = doc.add_paragraph()
sub_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
sub_r = sub_p.add_run("Assignment 3 — Core Mechanics Prototype")
sub_r.font.size = Pt(16)
sub_r.font.color.rgb = DARK

doc.add_paragraph()
info_p = doc.add_paragraph()
info_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
info_p.add_run(
    f"Student ID: [YOUR ID HERE]   •   Date: {datetime.date.today().strftime('%d %B %Y')}\n"
    "Video Link: [INSERT YOUTUBE/DRIVE LINK HERE]"
).font.size = Pt(11)

doc.add_page_break()

# ===== 1. GAME CONCEPT SUMMARY =====
heading(doc, "1. Game Concept Summary")
body(doc,
    "Dam Keeper is a mobile idle/incremental strategy game in which the player manages a "
    "mountain river system to power a downstream village. The core loop from Assignment 2 is "
    "preserved exactly: buy water wheels on empty branch slots, drag gate sliders to route the "
    "right amount of water into each wheel's sweet spot, upgrade wheels to amplify income, "
    "collect floating river coins, and earn passive coins offline. Assignment 3 implements all "
    "mechanics as a fully playable Unity prototype.")

# ===== 2. ASSIGNMENT 3 DELIVERABLES =====
heading(doc, "2. Deliverables Checklist")
items = [
    ("Playable Unity prototype",         "✅ DamKeeper.unity — greybox scene, plays in-editor"),
    ("Two data-driven stages",           "✅ Stage1_MountainStream.asset, Stage2_Village.asset"),
    ("Gate slider mechanic",             "✅ DamGate.cs — splits flow, animates paddle, updates river visuals"),
    ("Buy / Upgrade wheel mechanic",     "✅ WheelSlot.cs — exponential cost curve, +25%/lvl payout"),
    ("Sweet spot income formula",        "✅ Min(flow, optimalFlow) × payout × multiplier"),
    ("Flood damage & repair (Stage 2)", "✅ DamagePercent, Repair button, Destruction → Fail"),
    ("Win / Fail / Restart loop",        "✅ GameManager — target coins + timer + flood fail + 3-star rating"),
    ("Offline earnings",                 "✅ OfflineEarningsManager — PlayerPrefs snapshot, test button in HUD"),
    ("River coin tap pickups",           "✅ CoinPickupSpawner — New Input System raycast"),
    ("Procedural audio + camera shake",  "✅ FeedbackManager — 7 synth clips, no external audio files"),
    ("Mechanic Cards (×6)",             "✅ Assets/Docs/MechanicCards.md"),
    ("Technical Note",                   "✅ Assets/Docs/TechnicalNote.md"),
    ("Automated verification suite",    "✅ DamKeeperVerifier.cs — all checks passed, ExitCode=0"),
]
tbl = doc.add_table(rows=len(items)+1, cols=2)
tbl.style = "Table Grid"
shade_cell(tbl.cell(0,0), "176B8E"); shade_cell(tbl.cell(0,1), "176B8E")
set_cell_font(tbl.cell(0,0), "Deliverable", bold=True, color=WHITE, size=11, align=WD_ALIGN_PARAGRAPH.CENTER)
set_cell_font(tbl.cell(0,1), "Status / Location", bold=True, color=WHITE, size=11, align=WD_ALIGN_PARAGRAPH.CENTER)
for i, (d, s) in enumerate(items, 1):
    if i % 2 == 0: shade_cell(tbl.cell(i,0), "EAF4F8"); shade_cell(tbl.cell(i,1), "EAF4F8")
    set_cell_font(tbl.cell(i,0), d, size=10)
    set_cell_font(tbl.cell(i,1), s, size=10)

doc.add_paragraph()

# ===== 3. MECHANIC CARDS =====
heading(doc, "3. Mechanic Cards")

mechanics = [
    {
        "title": "Mechanic 1: Gate Slider (Dam Gate Control)",
        "action": "Drag a horizontal UI slider → orange paddle rotates inside a concrete gate structure → water divides between Left and Right branches in real time.",
        "consequence": "Optimal split: 60% Left (3.0 u/s) + 40% Right (2.0 u/s) = 6.0 coins/s\n50/50 split: Wheel B receives 2.5 u/s > its 2.0 optimalFlow cap; income capped to same as capped wheel. Wheel A stalls if split is too low.\n100/0 split: Wheel B stalls → income drops to 3.0/s.",
        "feedback": "Live HUD label: 'GATE 1: L 60% (3.0 u/s) | R 40% (2.0 u/s)'. River branch width + colour updates. Gate tick SFX (rate-limited 80ms). Orange paddle sweeps.",
        "teach": "Stage 1 banner: 'TEACH: Drag the gate slider (~60/40) to maximize income.' Wheel cards colour-code each wheel in real time (Green = Sweet Spot, Yellow = Stalled, Red = Flood).",
    },
    {
        "title": "Mechanic 2: Buy & Upgrade Water Wheel",
        "action": "Tap an orange empty pad in 3D world (raycast) OR press 'BUY $X' on HUD card → spends coins → wheel assembly appears and spins.",
        "consequence": "Income activates only once a wheel is built. Each upgrade costs baseCost × 1.55^(level-1) (rounded away-from-zero) and adds +25% payout per level, creating compounding income. The two-slot budget dilemma: buy second wheel early for +income route, or upgrade existing wheel for +multiplier.",
        "feedback": "Bump-scale pop animation + build SFX thump + 'Wheel A Built!' floating text. Upgrade: green particle burst + 'Lv.2!' text. Card header updates to show '+3.00/s'.",
        "teach": "Early coins flow in too slowly → player feels pressure to buy fast → discovers river coins to close the gap. After both wheels are running, upgrade cost curve teaches exponential budgeting.",
    },
    {
        "title": "Mechanic 3: Flood Damage & Repair (Stage 2)",
        "action": "Any wheel above its maxSafeFlow accumulates damage % per second (12%/s per excess unit). At 100% → wheel destroyed → Stage FAIL. 'FIX $X' button appears on card when damage > 5%.",
        "consequence": "Rain Surge (+60% flow, 22s) forces immediate gate re-adjustment. Failing to lower the gate before surge ends destroys a wheel in ~8 seconds. Repair cost = repairBaseCost × (damagePercent / 100) — always proportional, never trivially cheap.",
        "feedback": "Red damage bar fills on wheel card. Wheel shakes procedurally. Weather banner turns red: 'RAIN SURGE! Flow 12.4 u/s (18s) — Watch Wheel Limits!' Flood alarm SFX + camera shake on destruction.",
        "teach": "Stage 2 banner: 'TEST: Keep 3 wheels inside sweet spots during the Rain Surge!' — 20s countdown before surge gives players time to adjust gates proactively.",
    },
    {
        "title": "Mechanic 4: River Coin Pickups",
        "action": "Spinning gold disc objects appear along river banks every 7 seconds (up to 3 at once). Tap the 3D disc → +5 coins instantly.",
        "consequence": "Minor burst income bridges the early-game gap before first wheel purchase. Creates an optional activity layer alongside gate management.",
        "feedback": "Coin pickup SFX trill. Gold '+5' floating text. Gold particle burst. Coin disc bobs (sine wave) and spins (110°/s) for strong discoverability.",
        "teach": "Coins appearing near the river surface introduce world-tap interaction before the more complex gate sliders are needed.",
    },
    {
        "title": "Mechanic 5: Offline Earnings",
        "action": "On app pause/close, current gate income rate and timestamp are saved to PlayerPrefs. On return, elapsed time (up to 8 hours) is multiplied by saved income rate and shown in a popup.",
        "consequence": "Players are rewarded for maintaining a good gate setup before closing. Encourages thoughtful gate adjustment as the last action before quitting.",
        "feedback": "Return popup: 'Away for 2m 15s • Saved gate setup (60%/40%): +2.3/s → +312 COINS'. [COLLECT] button credits coins. '+2m Offline' HUD button triggers popup mid-session for demo recording.",
        "teach": "Demonstrates the idle loop's core promise: time away = passive progress. Amount visually rewards efficient gate placement.",
    },
    {
        "title": "Mechanic 6: Win / Fail / Restart Loop",
        "action": "Win: reach targetCoins before timer expires. Fail: timer reaches 0 OR a wheel is destroyed by flood. Result modal shows title, 1–3 stars, stats, [RESTART] and [NEXT STAGE].",
        "consequence": "Creates clear session goals. 3-star criteria tightens the challenge: finish fast + no damage. Time pressure increases value of optimal gate splits.",
        "feedback": "Win: ascending arpeggio SFX + 'STAGE CLEAR!' modal. Fail: descending arpeggio + camera shake + 'FLOOD FAILURE!' or 'TIME UP!' modal. Restart resets all state without leaving Play mode (zero load screen).",
        "teach": "Restart-without-reload means players can iterate rapidly — feel the feedback loop from gate decision → income rate → timer → result in a single tight cycle.",
    },
]

for m in mechanics:
    heading(doc, m["title"], level=2)
    body(doc, "🕹 Player Action: " + m["action"], italic=True)
    body(doc, "💰 Economy Consequence: " + m["consequence"])
    body(doc, "📣 Feedback: " + m["feedback"])
    body(doc, "🎓 Teach Moment: " + m["teach"])
    doc.add_paragraph()

# ===== 4. TECHNICAL NOTE =====
heading(doc, "4. Technical Note")

heading(doc, "4.1 Architecture", level=2)
body(doc,
    "All tunable values are stored in ScriptableObjects (EconomyConfigSO, WheelConfigSO, "
    "StageConfigSO). GameManager.LoadStage(index) resets all runtime state without exiting "
    "Play mode. The river is modelled as a DAG: source → Gate 1 → Gate 2 (optional) → "
    "WheelSlots → village channel. EvaluateGraph(sourceFlow) propagates flow every frame.")

heading(doc, "4.2 Sweet Spot Income Formula", level=2)
code_block(doc,
    "effectiveFlow   = Min(currentFlow, wheel.optimalFlow)\n"
    "PowerMultiplier = 1.0 + upgradeLevel × 0.25\n"
    "incomePerSec    = effectiveFlow × baseCoinsPerWaterUnit × PowerMultiplier")

heading(doc, "4.3 Upgrade Cost Curve", level=2)
cost_data = [
    ("1 (base)", "10", "1.00×"),
    ("2",        "30", "1.25×"),
    ("3",        "47", "1.50×"),
    ("4",        "72", "1.75×"),
    ("5",        "112","2.00×"),
    ("6",        "173","2.25×"),
]
ct = doc.add_table(rows=len(cost_data)+1, cols=3)
ct.style = "Table Grid"
for j, h in enumerate(["Upgrade Level","Cost (coins)","Payout Multiplier"]):
    shade_cell(ct.cell(0,j), "176B8E")
    set_cell_font(ct.cell(0,j), h, bold=True, color=WHITE, size=10, align=WD_ALIGN_PARAGRAPH.CENTER)
for i, row in enumerate(cost_data, 1):
    for j, val in enumerate(row):
        if i % 2 == 0: shade_cell(ct.cell(i,j), "EAF4F8")
        set_cell_font(ct.cell(i,j), val, size=10, align=WD_ALIGN_PARAGRAPH.CENTER)
doc.add_paragraph()
body(doc, "Formula: cost = Round(30 × 1.55^(level-1), MidpointRounding.AwayFromZero). "
         "Standard .NET banker's rounding caused 46.5 → 46 (not 47); fixed by explicit "
         "MidpointRounding.AwayFromZero in EconomyConfigSO.GetUpgradeCost().")

heading(doc, "4.4 Offline Earnings", level=2)
code_block(doc,
    "On exit : PlayerPrefs[LastTicks] = DateTime.UtcNow.Ticks\n"
    "          PlayerPrefs[SavedRate]  = currentTotalIncomePerSec\n"
    "          PlayerPrefs[GateSplit]  = primaryGate.LeftSplitRatio\n"
    "\n"
    "On start : elapsedSec = (now - savedTicks).TotalSeconds\n"
    "           coinsEarned = Clamp(elapsedSec, 0, maxOfflineHours×3600) × savedRate × 1.0×")

heading(doc, "4.5 Procedural Audio", level=2)
body(doc,
    "FeedbackManager synthesises 7 AudioClips at runtime using sin-wave tone ramps and "
    "arpeggios (no external audio files required). Clips: coin trill, build thump, upgrade "
    "arpeggio, gate tick (rate-limited 80ms), alarm crash, win arpeggio, fail descent.")

heading(doc, "4.6 Verification Suite", level=2)
body(doc,
    "DamKeeperVerifier.RunAllChecks() runs in batchmode and asserts: scene references, "
    "NumberFormatter K/M/B output, upgrade cost table (5 levels), Stage 1 gate math + "
    "win/restart, Stage 2 flood damage + repair + fail + restart, offline earnings + "
    "PlayerPrefs roundtrip. Camera preview rendered to Logs/stage1_preview.png. "
    "Final result: ExitCode=0, all checks passed, zero material-leak warnings.")

# ===== 5. STAGE DESIGN =====
heading(doc, "5. Stage Designs")

heading(doc, "Stage 1 — Mountain Stream (Tutorial)", level=2)
stage1_rows = [
    ("Goal",             "500 coins"),
    ("Time Limit",       "3:00"),
    ("3-Star Time",      "< 2:10"),
    ("3-Star Condition", "Wheel idle time ≤ 15 seconds total"),
    ("Source Flow",      "5.0 u/s constant"),
    ("Flood Damage",     "OFF (safe mode)"),
    ("Rain Surge",       "None"),
    ("Gate Count",       "1 (primary only)"),
    ("Default Split",    "50/50 (player must discover 60/40)"),
    ("Wheel A",          "Timber — base 1.0 coins/u/s, opt 3.0, unlock $10"),
    ("Wheel B",          "Brass  — base 1.5 coins/u/s, opt 2.0, unlock $20"),
    ("Teach Goal",       "Find the 60/40 split that puts both wheels in Sweet Spot"),
]
st = doc.add_table(rows=len(stage1_rows)+1, cols=2)
st.style = "Table Grid"
shade_cell(st.cell(0,0), "176B8E"); shade_cell(st.cell(0,1), "176B8E")
set_cell_font(st.cell(0,0), "Parameter", bold=True, color=WHITE, size=10)
set_cell_font(st.cell(0,1), "Value",     bold=True, color=WHITE, size=10)
for i, (k, v) in enumerate(stage1_rows, 1):
    if i % 2 == 0: shade_cell(st.cell(i,0), "EAF4F8"); shade_cell(st.cell(i,1), "EAF4F8")
    set_cell_font(st.cell(i,0), k, bold=True, size=10)
    set_cell_font(st.cell(i,1), v, size=10)
doc.add_paragraph()

heading(doc, "Stage 2 — Village (Test)", level=2)
stage2_rows = [
    ("Goal",             "1500 coins"),
    ("Time Limit",       "3:40"),
    ("3-Star Time",      "< 2:55"),
    ("3-Star Condition", "Zero flood damage taken"),
    ("Source Flow",      "8.0 u/s normal, 12.4 u/s during surge"),
    ("Flood Damage",     "ON — wheels take damage above maxSafeFlow"),
    ("Rain Surge",       "Starts at 25s, lasts 22s, ×1.55 multiplier"),
    ("Gate Count",       "2 (primary + branch)"),
    ("Default Split",    "Gate 1: 38/62, Gate 2: 50/50"),
    ("Wheel A",          "Timber — same as Stage 1, unlock $10"),
    ("Wheel B",          "Brass  — opt 2.0, maxSafe 4.2, unlock $25"),
    ("Wheel C",          "Iron   — opt 2.5, maxSafe 4.2, unlock $45"),
    ("Test Goal",        "Pre-adjust 2 gates before surge, sustain zero damage for 3 stars"),
]
st2 = doc.add_table(rows=len(stage2_rows)+1, cols=2)
st2.style = "Table Grid"
shade_cell(st2.cell(0,0), "176B8E"); shade_cell(st2.cell(0,1), "176B8E")
set_cell_font(st2.cell(0,0), "Parameter", bold=True, color=WHITE, size=10)
set_cell_font(st2.cell(0,1), "Value",     bold=True, color=WHITE, size=10)
for i, (k, v) in enumerate(stage2_rows, 1):
    if i % 2 == 0: shade_cell(st2.cell(i,0), "EAF4F8"); shade_cell(st2.cell(i,1), "EAF4F8")
    set_cell_font(st2.cell(i,0), k, bold=True, size=10)
    set_cell_font(st2.cell(i,1), v, size=10)
doc.add_paragraph()

# ===== 6. SCREENSHOT =====
heading(doc, "6. Greybox Scene Screenshot")
if os.path.exists(PREVIEW):
    doc.add_picture(PREVIEW, width=Inches(3.2))
    body(doc, "Figure 1: Stage 1 — Mountain Stream greybox (720×1280, Mobile Portrait). "
              "Mountains top, Gate 1 concrete bridge with orange paddle, two river branches "
              "feeding empty orange wheel pads, village houses bottom.", italic=True)
else:
    body(doc, "[Screenshot: Logs/stage1_preview.png — render Unity and re-run gen_report.py]", italic=True)

doc.add_paragraph()

# ===== 7. VIDEO LINK =====
heading(doc, "7. Gameplay Video")
body(doc, "Video Link: [INSERT YOUTUBE / GOOGLE DRIVE LINK HERE]", color=ACCENT)
body(doc,
    "The 2–3 minute video demonstrates:\n"
    "  • Stage 1: Buy both wheels → discover optimal 60/40 gate split → upgrade → win\n"
    "  • Stage 2: Manage 2 gates → survive Rain Surge → trigger flood fail → restart\n"
    "  • Offline earnings popup (simulated with '+2m Offline' button)\n"
    "  • Restart-without-reload from both win and fail modals")

doc.save(OUT)
print(f"Report saved: {OUT}")
