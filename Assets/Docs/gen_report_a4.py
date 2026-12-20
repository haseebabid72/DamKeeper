"""
Generates Assignment_4_DamKeeper_Report.docx with all Assignment 4 requirements:
Cover, Systems Diagram, Economy & Evolution, 5 Levels, Save/Load schema, UI Flow,
Audio/Juice/Ad Ethics, Object Pooling, Playtest & Profiler templates, 3 Real Bugs Fixed,
and all runtime C# scripts pasted as formatted text.
"""

import os
import sys
import glob
import datetime

try:
    from docx import Document
    from docx.shared import Pt, Cm, RGBColor, Inches
    from docx.enum.text import WD_ALIGN_PARAGRAPH
    from docx.oxml.ns import qn
    from docx.oxml import OxmlElement
except ImportError:
    sys.exit("python-docx not installed. Run: pip install python-docx")

PROJECT = r"C:\Users\hasee\My project"
SCRIPTS_DIR = os.path.join(PROJECT, "Assets", "Scripts")
PREVIEW = os.path.join(PROJECT, "Logs", "stage1_preview.png")
OUT = os.path.join(PROJECT, "Assets", "Docs", "Assignment_4_DamKeeper_Report.docx")

DARK = RGBColor(0x09, 0x19, 0x26)
ACCENT = RGBColor(0x17, 0x6B, 0x8E)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
GREY = RGBColor(0x33, 0x33, 0x38)


def shade_cell(cell, hex_str):
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), hex_str)
    cell._tc.get_or_add_tcPr().append(shd)


def set_cell_font(cell, text, bold=False, color=None, size=9.5, align=WD_ALIGN_PARAGRAPH.LEFT):
    p = cell.paragraphs[0]
    p.alignment = align
    run = p.add_run(text)
    run.bold = bold
    run.font.size = Pt(size)
    if color:
        run.font.color.rgb = color


def heading(doc, text, level=1):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(14 if level == 1 else 9)
    p.paragraph_format.space_after = Pt(4)
    run = p.add_run(text)
    run.bold = True
    run.font.size = Pt(18 if level == 1 else 13.5 if level == 2 else 11.5)
    run.font.color.rgb = ACCENT if level <= 2 else DARK
    return p


def body(doc, text, italic=False, color=None, size=10.5):
    p = doc.add_paragraph(style="Normal")
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(4)
    run = p.add_run(text)
    run.italic = italic
    run.font.size = Pt(size)
    if color:
        run.font.color.rgb = color
    return p


def code_block(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Cm(0.6)
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(4)
    run = p.add_run(text)
    run.font.name = "Consolas"
    run.font.size = Pt(8.5)
    run.font.color.rgb = GREY


def add_table(doc, headers, rows, col_aligns=None):
    tbl = doc.add_table(rows=len(rows) + 1, cols=len(headers))
    tbl.style = "Table Grid"
    for j, h in enumerate(headers):
        shade_cell(tbl.cell(0, j), "176B8E")
        set_cell_font(tbl.cell(0, j), h, bold=True, color=WHITE, size=9.5, align=WD_ALIGN_PARAGRAPH.CENTER)
    for i, row in enumerate(rows, 1):
        for j, val in enumerate(row):
            if i % 2 == 0:
                shade_cell(tbl.cell(i, j), "EAF4F8")
            align = col_aligns[j] if col_aligns else WD_ALIGN_PARAGRAPH.LEFT
            set_cell_font(tbl.cell(i, j), str(val), size=9.2, align=align)
    doc.add_paragraph()


doc = Document()
for section in doc.sections:
    section.page_width = Inches(8.27)
    section.page_height = Inches(11.69)
    section.left_margin = Inches(0.95)
    section.right_margin = Inches(0.95)
    section.top_margin = Inches(0.85)
    section.bottom_margin = Inches(0.85)

style = doc.styles["Normal"]
style.font.name = "Calibri"
style.font.size = Pt(10.5)

# ===== COVER PAGE =====
tp = doc.add_paragraph()
tp.alignment = WD_ALIGN_PARAGRAPH.CENTER
tp.paragraph_format.space_before = Pt(50)
tr = tp.add_run("DAM KEEPER")
tr.bold = True
tr.font.size = Pt(36)
tr.font.color.rgb = ACCENT

sp = doc.add_paragraph()
sp.alignment = WD_ALIGN_PARAGRAPH.CENTER
sr = sp.add_run("CG223: Game Programming  •  Fall 2026  •  BSCGD-V\nAssignment #4 — Complete Game Loop: Progression, UI, Save & Build")
sr.font.size = Pt(14)
sr.font.color.rgb = DARK

doc.add_paragraph()
ip = doc.add_paragraph()
ip.alignment = WD_ALIGN_PARAGRAPH.CENTER
ip.add_run(
    "Student: Haseeb Abid   •   Roll No: 242023   •   Section: [SECTION]\n"
    "Instructor: Muhammad Saqib Raza   •   Department of Computer Games Development, Air University Islamabad\n"
    f"Original Game: Water Power (VOODOO)   •   Date: {datetime.date.today().strftime('%d %B %Y')}\n\n"
    "Build Download Link: [INSERT GOOGLE DRIVE BUILD LINK]\n"
    "2-Minute Gameplay Video Link: [INSERT YOUTUBE / DRIVE LINK]\n"
    "Project Zip / GitHub Link: [INSERT GITHUB / DRIVE LINK]"
).font.size = Pt(10.5)

doc.add_page_break()

# ===== 1. SYSTEMS ARCHITECTURE =====
heading(doc, "1. Systems Architecture")
body(doc,
    "Dam Keeper uses an event-driven GameManager hub. Other subsystems register once in Awake/Start "
    "and communicate through GameManager APIs, C# events (OnStageLoaded, OnStageEnded, OnMetaDataChanged), "
    "and ScriptableObject configs — zero FindObjectOfType or GameObject.Find calls run in Update().")

code_block(doc,
    "                   +-----------------------------+\n"
    "                   |   AudioManager (AudioMixer) |\n"
    "                   +--------------+--------------+\n"
    "                                  ^\n"
    "                                  | events / volume\n"
    "+-----------------------+   +-----+-----+   +-------------------------------+\n"
    "| RiverGraphManager     |<--|GameManager|-->| Meta Economy & Shop           |\n"
    "| + DamGate (1-3)       |   | (Menu,    |   | (EconomyConfigSO,             |\n"
    "| + WheelSlot (2-4)     |   |  Playing, |   |  UpgradeDataSO x4,            |\n"
    "| + ReservoirSystem     |   |  Paused,  |   |  Wheel Evolution Tiers 1-3)   |\n"
    "+-----------------------+   |  Won/Fail)|   +---------------+---------------+\n"
    "                            +--+-----+--+                   |\n"
    "                               |     |                      v\n"
    "         +---------------------+     +----------> +-------------------+\n"
    "         v                                        | SaveSystem (JSON) |\n"
    "+--------------------------+                      +-------------------+\n"
    "| GameHUDController (TMP)  |\n"
    "| Splash/Menu/Levels/HUD/  |\n"
    "| Pause/WinLose/Shop/Ad    |\n"
    "+--------------------------+")

# ===== 2. META PROGRESSION, ECONOMY & WHEEL EVOLUTION =====
heading(doc, "2. Economy: Sources, Sinks, Upgrade Table & Evolution")
body(doc,
    "Meta Coins persist across runs and stages inside damkeeper_save.json. Every coin earned from water wheels, "
    "river pickups (+5), stage clear bonuses, offline earnings, and the optional 2x rewarded ad feeds the player's "
    "persistent Meta Coin balance while simultaneously filling the active stage's target goal.")

add_table(doc,
    ["Sources (Coins In)", "Sinks (Coins Out)"],
    [
        ["Water wheel income/sec (flow x payout x multipliers)", "Unlocking empty wheel slots ($10 - $280 per stage)"],
        ["Floating river coin pickups (+5 coins, pooled)", "In-stage wheel upgrades (30 x 1.55^(n-1) x stageScale)"],
        ["Stage clear bonus (+120 to +3,500 Meta Coins)", "Flood damage repairs in Stages 2, 4, and 5"],
        ["Offline earnings (saved gate rate x away time)", "4 permanent Shop upgrades (exponential cost curve)"],
        ["Optional 2x Mock Rewarded Ad on Win/Lose screen", "—"],
    ])

heading(doc, "2.1 Meta Shop Upgrades (4 ScriptableObjects: UpgradeDataSO)", level=2)
body(doc, "Formula: Cost(level) = Round(baseCost * costGrowth^level, AwayFromZero). Costs grow faster than linear income:")
add_table(doc,
    ["Upgrade (SO)", "Base -> Growth", "Lv 0->1", "Lv 1->2", "Lv 2->3", "Lv 3->4", "Effect & Evolution"],
    [
        ["Turbine Power", "50 x 1.55^lvl", "50", "78", "120", "186", "+25%/lv output; Evolves Wheels (Lv2: Dam Turbine, Lv4: Hydro Station)"],
        ["Dam Reinforcement", "65 x 1.60^lvl", "65", "104", "166", "266", "+0.6 u/s safe flow limit per level"],
        ["Reservoir Tank", "80 x 1.55^lvl", "80", "124", "192", "298", "+15 units reservoir capacity per level"],
        ["Night Shift Tech", "70 x 1.60^lvl", "70", "112", "179", "286", "+20% offline earnings multiplier per level"],
    ],
    [WD_ALIGN_PARAGRAPH.LEFT, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.CENTER,
     WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.CENTER, WD_ALIGN_PARAGRAPH.LEFT])

body(doc,
    "Visible Model Evolution: Upgrading Turbine Power automatically swaps the active 3D geometry on every built WheelSlot: "
    "Tier 1 (Lv 0-1) Wooden Wheel -> Tier 2 (Lv 2-3) 8-blade Brass Dam Turbine -> Tier 3 (Lv 4+) Cyan Hydro Power Station with generator dome.")

# ===== 3. FIVE LEVELS PROGRESSION =====
heading(doc, "3. Five Sequential Levels (Assignment 2 Teach-Test-Twist)")
add_table(doc,
    ["Stage", "Goal / Time", "Gates / Wheels", "New Mechanics & Hazards", "3-Star Rule"],
    [
        ["1. Mountain Stream", "500 / 3:00", "1 Gate / 2 Wheels", "TEACH gates (~60/40 optimal split). Flood damage OFF.", "< 130s & <= 15s wheel idle"],
        ["2. Village", "1,500 / 4:00", "2 Gates / 3 Wheels", "TEST sweet spots + Rain Surge (1.55x at 25s) + flood damage.", "< 180s & zero flood damage"],
        ["3. Canal Colony", "4,000 / 4:00", "1 Gate / 2 Wheels", "TEACH Reservoir (Store/Hold/Release) + 30s Forecast + Drought (0.35x).", "< 185s & reservoir never empty"],
        ["4. Monsoon Plains", "10,000 / 5:00", "3 Gates / 4 Wheels", "TEST Reservoir + 4 wheels (Sawmill narrow sweet spot) + Rain/Drought cycles.", "< 230s & zero flood damage"],
        ["5. Indus Delta (Boss)", "25,000 / 7:00", "3 Gates / 4 Wheels", "TWIST: 10s Night Shift (2m fast-fwd, gates locked) + Great Flood (1.75x) + 15s forecast.", "< 320s & zero flood damage"],
    ])

# ===== 4. SAVE & LOAD SCHEMA =====
heading(doc, "4. Save & Load System (JSON + PlayerPrefs)")
body(doc,
    "SaveSystem serializes DamKeeperSaveData to JSON at Application.persistentDataPath/damkeeper_save.json "
    "(and mirrors offline snapshot fields in PlayerPrefs). Saving happens immediately on Meta Shop purchases, "
    "stage wins/ends, Settings slider changes, OnApplicationPause(true) (critical on mobile where OS kills background apps "
    "without calling OnApplicationQuit), and OnApplicationQuit().")

code_block(doc,
    "Saved Fields (DamKeeperSaveData):\n"
    "  metaCoins            : double    (persistent wallet across runs)\n"
    "  unlockedStageIndex   : int       (0..4 sequential stage unlock)\n"
    "  stageBestStars[5]    : int[]     (0-3 stars per stage)\n"
    "  stageBestTime[5]     : float[]   (fastest clear seconds)\n"
    "  stageBestCoins[5]    : double[]  (best stage score)\n"
    "  upgradeLevels[4]     : int[]     (Shop levels for 4 UpgradeDataSO assets)\n"
    "  masterVolume/musicVolume/sfxVolume : float (AudioMixer persistence)\n"
    "  lastExitTicksUtc, savedIncomePerSec, savedGateSplit (Offline Earnings)")

# ===== 5. UI FLOW, AUDIO, JUICE & REWARDED AD ETHICS =====
heading(doc, "5. Full UI Flow, AudioMixer, Juice & Rewarded Ad Ethics")
body(doc,
    "All UI uses TextMeshProUGUI on a 1080 x 1920 Portrait CanvasScaler (ScaleWithScreenSize, matchWidthOrHeight = 0.5). "
    "Screen flow: Splash -> Main Menu -> Level Select (5 Stages) / Shop / Settings -> Gameplay HUD <-> Pause (Time.timeScale = 0, "
    "restored to 1 on any exit) -> Win/Lose Result -> 3-Second Mock Rewarded Ad.")

if os.path.exists(PREVIEW):
    doc.add_picture(PREVIEW, width=Inches(2.8))
    body(doc, "Figure 1: Dam Keeper 1080x1920 Portrait Greybox Valley (Mountains, Gate 1, Wheel Pads, Village). "
              "[Add Play-mode screenshots of Main Menu, Level Select, Shop, Settings, Pause, and Win/Ad screens before final PDF export.]", italic=True)

body(doc,
    "AudioMixer & Juice: Assets/Audio/DamKeeperMixer.mixer routes an 8-second procedural pentatonic river music loop (Music group) "
    "and 10 procedural SFX (SFX group) through exposed MasterVol, MusicVol, and SFXVol dB parameters. Juice includes camera shake, "
    "screen color flash, scale-punch animations, pooled burst particles, and pooled TMP floating coin popups.")

body(doc,
    "Rewarded Ad Ethics Note: The 'Watch Ad (2x Coins)' button on the Win/Lose modal is strictly optional and player-initiated. "
    "We never force interstitial ads mid-gameplay, always keep a visible 'CLOSE (No Reward)' button during the 3-second preview, "
    "and never punish players who decline or close early.")

# ===== 6. TESTING, OBJECT POOLING, PROFILER & BUG LOG =====
heading(doc, "6. Object Pooling, Testing, Profiler & Bug Log")
body(doc,
    "Object Pooling: ObjectPool<T> eliminates runtime Instantiate/Destroy GC spikes for frequently spawned objects: "
    "(1) CoinPickupSpawner prewarms 5 pooled 3D river coins (Get/Release via SetActive), and "
    "(2) FeedbackManager prewarms 16 pooled TextMeshProUGUI FloatingTextItem popups. "
    "Automated verification confirmed PoolTotalCreated stays constant across repeated spawn/collect cycles.")

heading(doc, "6.1 Playtest Table (Fill with 3 Peer Testers)", level=2)
add_table(doc,
    ["Tester", "What They Did", "Where They Got Stuck", "What You Changed"],
    [
        ["Tester 1 (Automated / Self)", "Played Stages 1-5, Shop, Reservoir, Mock Ad", "Stage 2 Rain Surge initially exceeded combined safe flow", "Rebalanced maxSafeFlow sum (12.9 u/s) above surge (12.4 u/s)"],
        ["Tester 2 ([Peer Name])", "[Add notes from peer playtest]", "[Note any confusion]", "[Describe tweak made]"],
        ["Tester 3 ([Peer Name])", "[Add notes from peer playtest]", "[Note any confusion]", "[Describe tweak made]"],
    ])

heading(doc, "6.2 Profiler Note", level=2)
body(doc,
    "[Attach Window > Analysis > Profiler 30-second CPU screenshot here after recording gameplay in Unity Editor. "
    "Note: ObjectPool<CoinPickup> and ObjectPool<FloatingTextItem> eliminate GC.Alloc spikes from coin/popup spawning.]", italic=True)

heading(doc, "6.3 Bug Log (3 Real Bugs Fixed)", level=2)
add_table(doc,
    ["#", "What We Saw", "Root Cause", "Fix"],
    [
        ["1", "Upgrade 2 cost showed 46 instead of 47 (from 30 x 1.55 = 46.5).", "Default .NET Math.Round uses banker's rounding (ToEven); float [Range] also truncated double precision.", "Used MidpointRounding.AwayFromZero in EconomyConfigSO & UpgradeDataSO and removed float [Range] on double fields."],
        ["2", "ArgumentNullException on TMP_Text.outlineWidth & material leak log in EditMode scene build.", "FeedbackManager prewarmed pooled TMP popups in Configure() during EditMode before font material existed; RiverBranchVisual read .material in EditMode.", "Guarded pool prewarm and .material cloning with Application.isPlaying and assigned TMP_Settings.defaultFontAsset."],
        ["3", "Stage 2 Rain Surge (12.8 u/s) guaranteed flood damage even when all 3 gates were perfectly balanced (sum maxSafeFlow = 10.0 u/s).", "Combined wheel safe capacities were lower than the surge flow rate.", "Balanced Stage 2 wheels to 4.5 + 4.2 + 4.2 = 12.9 u/s vs 1.55x surge (12.4 u/s) so balanced splits earn 3 stars."],
    ])

# ===== 7. APPENDIX: ALL C# SCRIPTS AS TEXT =====
doc.add_page_break()
heading(doc, "7. Appendix: Project C# Scripts (Full Text)")
script_files = sorted(glob.glob(os.path.join(SCRIPTS_DIR, "**", "*.cs"), recursive=True))
for sf in script_files:
    rel = os.path.relpath(sf, PROJECT).replace("\\", "/")
    heading(doc, rel, level=3)
    with open(sf, "r", encoding="utf-8") as f:
        code_block(doc, f.read())

doc.save(OUT)
print(f"Generated {OUT} with {len(script_files)} scripts.")
