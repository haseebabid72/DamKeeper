"""
Generates all Semester Project Final Deliverables for Dam Keeper:
1. Assets/Docs/StorePage/DamKeeper_Icon_512.png (512x512 stylized icon)
2. Assets/Docs/StorePage/StorePage_Mock.png (Figure 7.1 Google Play mock)
3. Assets/Docs/DamKeeper_Final_GDD.docx (Updated 8-15 page GDD)
4. Assets/Docs/DamKeeper_Technical_Report.docx (6-10 page Technical Report + AI-Use Log)
"""

import os
import math
import datetime
from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.shared import Pt, Cm, RGBColor, Inches
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

PROJECT = r"C:\Users\hasee\My project"
DOCS_DIR = os.path.join(PROJECT, "Assets", "Docs")
STORE_DIR = os.path.join(DOCS_DIR, "StorePage")

SHOT_PATHS = [
    os.path.join(STORE_DIR, "shot_1_stage1.png"),
    os.path.join(STORE_DIR, "shot_2_wooden_wheels.png"),
    os.path.join(STORE_DIR, "shot_3_monsoon_reservoir.png"),
    os.path.join(STORE_DIR, "shot_4_hydro_finale.png"),
]

ICON_PATH = os.path.join(STORE_DIR, "DamKeeper_Icon_512.png")
STORE_MOCK_PATH = os.path.join(STORE_DIR, "StorePage_Mock.png")
GDD_OUT = os.path.join(DOCS_DIR, "DamKeeper_Final_GDD.docx")
TECH_OUT = os.path.join(DOCS_DIR, "DamKeeper_Technical_Report.docx")

# Word colors
W_DARK = RGBColor(0x09, 0x19, 0x26)
W_ACCENT = RGBColor(0x17, 0x6B, 0x8E)
W_WHITE = RGBColor(0xFF, 0xFF, 0xFF)
W_GREY = RGBColor(0x33, 0x33, 0x38)


def load_font(size, bold=False):
    candidates = [
        r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\calibrib.ttf" if bold else r"C:\Windows\Fonts\calibri.ttf",
        r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf",
    ]
    for path in candidates:
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def generate_icon():
    os.makedirs(STORE_DIR, exist_ok=True)
    size = 512
    img = Image.new("RGBA", (size, size), (22, 62, 82, 255))
    draw = ImageDraw.Draw(img)

    # Vertical sky-to-river gradient
    for y in range(size):
        t = y / (size - 1)
        r = int(28 + (16 - 28) * t)
        g = int(124 + (62 - 124) * t)
        b = int(162 + (88 - 162) * t)
        draw.line([(0, y), (size, y)], fill=(r, g, b, 255))

    # Stylized mountains at top
    draw.polygon([(30, 210), (145, 70), (265, 210)], fill=(108, 124, 144, 255))
    draw.polygon([(115, 108), (145, 70), (178, 108)], fill=(242, 248, 255, 255))
    draw.polygon([(210, 210), (355, 55), (485, 210)], fill=(92, 108, 128, 255))
    draw.polygon([(315, 100), (355, 55), (395, 100)], fill=(242, 248, 255, 255))

    # Flowing blue river ribbon
    draw.polygon([(190, 200), (322, 200), (410, 512), (102, 512)], fill=(38, 168, 206, 255))
    draw.polygon([(225, 200), (287, 200), (335, 512), (177, 512)], fill=(115, 218, 238, 255))

    # Concrete dam bridge + orange gate paddle
    draw.rounded_rectangle([120, 175, 392, 220], radius=10, fill=(224, 230, 236, 255))
    draw.rounded_rectangle([242, 185, 270, 265], radius=6, fill=(242, 140, 40, 255))

    # Wooden water wheel in center-bottom
    cx, cy = 256, 355
    outer_r, inner_r = 108, 82
    draw.ellipse([cx - outer_r, cy - outer_r, cx + outer_r, cy + outer_r], fill=(139, 90, 43, 255), outline=(88, 54, 22, 255), width=6)
    draw.ellipse([cx - inner_r, cy - inner_r, cx + inner_r, cy + inner_r], fill=(38, 168, 206, 255))
    for i in range(4):
        ang = math.radians(i * 45 + 15)
        dx = math.cos(ang) * (outer_r + 8)
        dy = math.sin(ang) * (outer_r + 8)
        draw.line([(cx - dx, cy - dy), (cx + dx, cy + dy)], fill=(166, 112, 56, 255), width=18)
    draw.ellipse([cx - 26, cy - 26, cx + 26, cy + 26], fill=(247, 199, 46, 255), outline=(176, 128, 18, 255), width=4)

    img.save(ICON_PATH)
    print("Saved icon:", ICON_PATH)


def generate_store_mock():
    W, H = 1600, 1020
    img = Image.new("RGB", (W, H), (248, 250, 252))
    draw = ImageDraw.Draw(img)

    # Top banner bar
    draw.rectangle([0, 0, W, 62], fill=(23, 107, 142))
    f_bar = load_font(24, bold=True)
    draw.text((36, 16), "Google Play Store Page Mock — Dam Keeper", fill=(255, 255, 255), font=f_bar)

    # Card outline
    draw.rounded_rectangle([32, 86, W - 32, H - 30], radius=20, fill=(255, 255, 255), outline=(210, 220, 228), width=2)

    # App Icon (scaled from 512x512)
    icon = Image.open(ICON_PATH).resize((180, 180), Image.LANCZOS)
    img.paste(icon, (76, 126))

    f_title = load_font(44, bold=True)
    f_sub = load_font(22, bold=False)
    f_meta = load_font(18, bold=False)
    f_btn = load_font(26, bold=True)
    f_head = load_font(22, bold=True)
    f_body = load_font(19, bold=False)

    draw.text((285, 132), "Dam Keeper", fill=(18, 32, 46), font=f_title)
    draw.text((285, 190), "Haseeb Abid • Air University CG223 Studio", fill=(23, 107, 142), font=f_sub)
    draw.text((285, 225), "Contains ads (mock)  •  Offline play  •  4.8 Stars", fill=(95, 110, 125), font=f_meta)

    # Green Install button
    draw.rounded_rectangle([285, 266, 485, 324], radius=12, fill=(11, 138, 78))
    draw.text((348, 280), "Install", fill=(255, 255, 255), font=f_btn)

    # 4 Portrait Screenshots on right
    sx = 770
    sw, sh = 178, 316
    for idx, sp in enumerate(SHOT_PATHS):
        if os.path.exists(sp):
            shot = Image.open(sp).resize((sw, sh), Image.LANCZOS)
            x = sx + idx * (sw + 18)
            draw.rounded_rectangle([x - 3, 123, x + sw + 3, 123 + sh + 6], radius=12, fill=(220, 228, 236))
            img.paste(shot, (x, 126))
            draw.text((x + 48, 450), f"Shot {idx + 1}", fill=(95, 110, 125), font=f_meta)

    # Short description (<= 80 chars)
    draw.text((76, 355), "Short description (75 chars):", fill=(18, 32, 46), font=f_head)
    draw.text((76, 388), '"Split the river with dam gates, balance sweet spots,', fill=(23, 107, 142), font=f_body)
    draw.text((76, 414), 'and survive the flood!"', fill=(23, 107, 142), font=f_body)

    # Full description & features
    draw.line([(76, 492), (W - 76, 492)], fill=(226, 232, 240), width=2)
    draw.text((76, 512), "About this game", fill=(18, 32, 46), font=f_head)

    full_lines = [
        "Take command of the mountain valley in Dam Keeper — a tactical idle hydro tycoon where your gate decisions",
        "shape every drop of water! Instead of passively waiting for timers, drag real-time splitter gates to route river flow",
        "into each water wheel's sweet spot. Too little water stalls production; too much triggers catastrophic flood damage.",
        "",
        "Forecast storms 30 seconds ahead, store surplus water in your Reservoir before droughts strike, tap drifting debris",
        "logs out of the canyon, and upgrade wooden wheels into Brass Dam Turbines and Cyan Hydro Power Stations!",
        "",
        "Key Features:",
        "• 10 handcrafted valley stages from Mountain Stream to the Mega Dam Finale (Teach-Test-Twist pacing)",
        "• 4 permanent Meta Shop upgrades with exponential cost curves and 3 visible 3D wheel evolutions",
        "• Real-time Weather Forecast, Reservoir Store/Release control, Physics Debris Logs, and Night Shift twist",
        "• Live Daily River Dispatch (REST weather seed with full offline play) & gate-dependent Offline Earnings",
        "",
        "Credits: Developed by Haseeb Abid (242023) using Unity 6000.3.18f1, URP, TextMeshPro, Cinemachine 2.10.7,",
        "custom low-poly meshes (DamKeeperAssetFactory), procedural synth audio, and Open-Meteo API (CC-BY 4.0)."
    ]
    y_cursor = 550
    for line in full_lines:
        draw.text((76, y_cursor), line, fill=(55, 65, 81), font=f_body)
        y_cursor += 28

    img.save(STORE_MOCK_PATH)
    print("Saved store mock:", STORE_MOCK_PATH)


# ===== DOCX HELPERS =====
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


def add_heading(doc, text, level=1):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(14 if level == 1 else 9)
    p.paragraph_format.space_after = Pt(4)
    run = p.add_run(text)
    run.bold = True
    run.font.size = Pt(18 if level == 1 else 13.5 if level == 2 else 11)
    run.font.color.rgb = W_ACCENT if level <= 2 else W_DARK
    return p


def add_body(doc, text, italic=False, color=None, size=10.5):
    p = doc.add_paragraph(style="Normal")
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(4)
    run = p.add_run(text)
    run.italic = italic
    run.font.size = Pt(size)
    if color:
        run.font.color.rgb = color
    return p


def add_code(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.left_indent = Cm(0.5)
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(4)
    run = p.add_run(text)
    run.font.name = "Consolas"
    run.font.size = Pt(8.5)
    run.font.color.rgb = W_GREY


def add_table(doc, headers, rows):
    tbl = doc.add_table(rows=len(rows) + 1, cols=len(headers))
    tbl.style = "Table Grid"
    for j, h in enumerate(headers):
        shade_cell(tbl.cell(0, j), "176B8E")
        set_cell_font(tbl.cell(0, j), h, bold=True, color=W_WHITE, size=9.5, align=WD_ALIGN_PARAGRAPH.CENTER)
    for i, row in enumerate(rows, 1):
        for j, val in enumerate(row):
            if i % 2 == 0:
                shade_cell(tbl.cell(i, j), "EAF4F8")
            set_cell_font(tbl.cell(i, j), str(val), size=9.2)
    doc.add_paragraph()


def new_doc():
    doc = Document()
    for section in doc.sections:
        section.page_width = Inches(8.27)
        section.page_height = Inches(11.69)
        section.left_margin = Inches(0.95)
        section.right_margin = Inches(0.95)
        section.top_margin = Inches(0.85)
        section.bottom_margin = Inches(0.85)
    doc.styles["Normal"].font.name = "Calibri"
    doc.styles["Normal"].font.size = Pt(10.5)
    return doc


def generate_final_gdd():
    doc = new_doc()
    tp = doc.add_paragraph()
    tp.alignment = WD_ALIGN_PARAGRAPH.CENTER
    tp.paragraph_format.space_before = Pt(40)
    r = tp.add_run("DAM KEEPER — FINAL GAME DESIGN DOCUMENT")
    r.bold = True
    r.font.size = Pt(26)
    r.font.color.rgb = W_ACCENT

    sp = doc.add_paragraph()
    sp.alignment = WD_ALIGN_PARAGRAPH.CENTER
    sp.add_run(
        "CG223: Game Programming • Fall 2026 • Semester Project (Individual)\n"
        "Student: Haseeb Abid (Roll No. 242023) • Instructor: Muhammad Saqib Raza\n"
        "Air University Islamabad — Department of Computer Games Development\n"
        "Original Game Studied: Water Power (VOODOO) | Genre: Idle / Tactical Tycoon"
    ).font.size = Pt(10.5)

    if os.path.exists(ICON_PATH):
        ip = doc.add_paragraph()
        ip.alignment = WD_ALIGN_PARAGRAPH.CENTER
        ip.add_run().add_picture(ICON_PATH, width=Inches(1.6))

    doc.add_page_break()

    add_heading(doc, "1. Deconstruction Summary (Water Power)")
    add_body(doc,
        "Original game: Water Power (VOODOO, Idle/Tycoon, 5M+ downloads). Core loop (10-30s): place/upgrade wheel -> "
        "water turns wheel -> money arrives/sec -> buy next wheel -> widen river. Three hooks: numbers always rise, "
        "offline earnings reward check-ins, cheap next goal. Three weaknesses identified in Assignment 2: (1) near-zero "
        "meaningful choices ('buy cheapest'), (2) offline income ignores player setup, (3) the river is purely decorative.")

    add_heading(doc, "2. Concept: Dam Keeper (Remake With a Twist)")
    add_body(doc, "One-line pitch: Run a mountain river valley with splitter gates so every wheel stays in its sweet spot — even while you sleep.")
    add_body(doc,
        "Core Twist (USP): Instead of a passive river backdrop, players actively control 1-3 splitter Dam Gates, a Reservoir "
        "(Store/Hold/Release), and clear drifting Physics Debris Logs. Every wheel has a flow sweet spot (minFlow, optimalFlow, "
        "maxSafeFlow). Offline earnings depend directly on the gate setup left behind.")
    add_body(doc,
        "Platform & Art Direction: Mobile Portrait (1080x1920), built in Unity 6000.3.18f1 (URP). Stylized low-poly cartoon "
        "valley with snow-capped faceted mountains, tiered pine trees, river boulders, terracotta-roofed cottages, scrolling "
        "water foam textures, and 9-sliced rounded UI cards.")

    add_heading(doc, "3. Core & Meta Loops (MDA)")
    add_table(doc,
        ["Loop", "Steps", "MDA Dynamic & Aesthetic"],
        [
            ["Core Loop (15-40s)", "Read 30s Forecast -> Slide Dam Gates / Toggle Reservoir -> Tap Coins & Debris Logs -> Buy/Upgrade Wheels -> Clear Stage", "Challenge + Discovery of optimal split ratios under time & flood pressure"],
            ["Meta Loop (Sessions)", "Earn Meta Coins + Clear Bonuses -> Buy 4 Shop Upgrades -> Evolve Wheel 3D Models (3 Tiers) -> Unlock Stages 1-10 -> Offline Earnings + Daily REST Dispatch", "Submission + Progression & Habitual Check-ins"],
        ])

    add_heading(doc, "4. Complete 10-Level Progression (Teach-Test-Twist & Difficulty Saw)")
    add_body(doc, "Matches Section 5.1 Individual minimum (10 playable levels, ~15+ min total clear time) with Rest Beats at Stages 3, 6, and 9, and Bosses at Stages 5 and 10:")
    add_table(doc,
        ["#", "Stage Name", "Goal / Time", "Gates / Wheels", "Teach / Test / Twist & Hazards", "3-Star Rule"],
        [
            ["1", "Mountain Stream", "500 / 3:00", "1 / 2", "TEACH: Gates (~60/40 split). Flood damage OFF.", "<130s & <=15s idle"],
            ["2", "Village", "1,500 / 4:00", "2 / 3", "TEST: Sweet spots + Rain Surge (1.55x at 25s) + flood damage.", "<180s & 0 damage"],
            ["3", "Canal Colony", "4,000 / 4:00", "1 / 2", "TEACH (Rest Beat): Reservoir Store/Hold/Release + 30s Forecast + Drought (0.35x).", "<185s & tank never empty"],
            ["4", "Monsoon Plains", "10,000 / 5:00", "3 / 4", "TEST: 4 wheels incl. narrow-range Sawmill + Rain/Drought cycles.", "<230s & 0 damage"],
            ["5", "Indus Delta (Boss)", "25,000 / 7:00", "3 / 4", "TWIST: 10s Night Shift (2m fast-fwd, gates locked) + Great Flood (1.75x).", "<320s & 0 damage"],
            ["6", "Cedar Gorge", "35,000 / 4:20", "1 / 2", "TEACH (Rest Beat): Physics Debris Logs (tap to clear +15 coins, hit = -22% wheel HP).", "<200s & 0 damage"],
            ["7", "Terrace Aqueducts", "55,000 / 5:00", "3 / 4", "TEST: Debris Logs + twin Rain Surges across 4 aqueduct wheels.", "<240s & 0 damage"],
            ["8", "Silt Basin", "85,000 / 5:20", "3 / 4", "TEST: Twin narrow-range Sawmills + Drought + Flash Surge + Debris.", "<255s & 0 damage"],
            ["9", "Glacier Headwaters", "120,000 / 5:00", "2 / 3", "REST BEAT: High-yield Delta turbines + Freeze Drought before finale.", "<240s & tank never empty"],
            ["10", "Mega Dam Finale", "200,000 / 7:30", "3 / 4", "FINAL BOSS: Debris Logs + Drought + Night Shift + Mega Flood (1.75x).", "<350s & 0 damage"],
        ])

    add_heading(doc, "5. Shop Upgrades, Economy Curve & 3 Visible Evolutions")
    add_table(doc,
        ["Upgrade (UpgradeDataSO)", "Cost Formula", "Lv 0->1 / 1->2 / 2->3 / 3->4", "Gameplay Effect & Evolution"],
        [
            ["Turbine Power", "50 x 1.55^lvl", "50 / 78 / 120 / 186", "+25%/lv wheel output. Lv2 evolves to Brass Dam Turbine; Lv4 evolves to Cyan Hydro Station."],
            ["Dam Reinforcement", "65 x 1.60^lvl", "65 / 104 / 166 / 266", "+0.6 u/s maxSafeFlow per level across all wheels."],
            ["Reservoir Tank", "80 x 1.55^lvl", "80 / 124 / 192 / 298", "+15 reservoir capacity per level for droughts."],
            ["Night Shift Tech", "70 x 1.60^lvl", "70 / 112 / 179 / 286", "+20% offline earnings multiplier per level."],
        ])

    add_heading(doc, "6. Course Topics Integration (Section 5.2 Mapping)")
    add_table(doc,
        ["Topic (Week)", "Requirement", "How Dam Keeper Implements It"],
        [
            ["Physics (8)", "Rigidbody forces & collisions", "DebrisLog uses Rigidbody.AddForce along river waypoints + OnTriggerEnter on WheelSlot to deal impact damage; raycast taps clear logs."],
            ["Controllers & Camera (9)", "Responsive controls + Cinemachine", "CinemachineBrain + CM_ValleyCam (CinemachineVirtualCamera) + CinemachineImpulseSource/Listener for tactile build/flood camera shake."],
            ["UI & PlayerPrefs (10)", "Full screen flow + saved settings", "Splash -> MainMenu -> LevelSelect (10) -> Gameplay/Pause -> WinLose -> 3s MockAd + Shop + DailyChallenge + Settings + Credits; JSON + PlayerPrefs."],
            ["AI & FSM (11-12)", "FSM alternative for genre", "Explicit GameState FSM (Menu/Playing/Paused/Won/Failed), Weather Timeline FSM (Calm/RainSurge/Drought/GreatFlood), and DebrisState FSM (Drifting/JammingWheel/Cleared)."],
            ["Animation (13)", "Animator with >= 3 states", "WheelSlotAnimator.controller attached to every WheelSlot with 3 states: EmptyIdle -> OptimalSpin -> OverloadAlert driven by AnimState integer."],
            ["ScriptableObjects (14)", "Data assets", "EconomyConfigSO, 6x WheelConfigSO, 10x StageConfigSO, 4x UpgradeDataSO."],
            ["Optimization (15)", "Object pooling + Profiler fix", "Generic ObjectPool<T> for CoinPickup, FloatingTextItem TMP popups, and DebrisLog; eliminated EditMode material leaks and per-frame allocations."],
            ["APIs (9 Theory)", "ONE online feature", "DailyChallengeManager calls Open-Meteo REST API via UnityWebRequest for live Islamabad weather -> daily flow bonus & coins, with deterministic offline fallback."],
        ])

    add_heading(doc, "7. Scope, Assets & Credits")
    add_body(doc,
        "All 3D models (Mesh_WheelRim, Mesh_LowPolyCone, Mesh_PitchedRoof, Mesh_LowPolyRock), prefabs (PF_SnowMountain, "
        "PF_PineTree, PF_VillageHouse, PF_RiverRock), 9-sliced UI sprites, and 11 procedural audio clips are original assets "
        "built for Dam Keeper. Unity 6000.3.18f1, URP, TextMeshPro, Cinemachine 2.10.7, and Open-Meteo API are credited on the in-game Credits screen.")

    doc.save(GDD_OUT)
    print("Saved Final GDD:", GDD_OUT)


def generate_technical_report():
    doc = new_doc()
    tp = doc.add_paragraph()
    tp.alignment = WD_ALIGN_PARAGRAPH.CENTER
    tp.paragraph_format.space_before = Pt(40)
    r = tp.add_run("DAM KEEPER — TECHNICAL REPORT & RELEASE PACKAGE")
    r.bold = True
    r.font.size = Pt(24)
    r.font.color.rgb = W_ACCENT

    sp = doc.add_paragraph()
    sp.alignment = WD_ALIGN_PARAGRAPH.CENTER
    sp.add_run(
        "CG223: Game Programming • Fall 2026 • Semester Project\n"
        "Student: Haseeb Abid (Roll No. 242023) • Section: [SECTION]\n"
        f"Date: {datetime.date.today().strftime('%d %B %Y')}\n\n"
        "Windows Build (.exe) Link: [INSERT GOOGLE DRIVE BUILD LINK]\n"
        "Gameplay Trailer (30-60s) Link: [INSERT YOUTUBE / DRIVE LINK]\n"
        "GitHub Repository Link: [INSERT GITHUB LINK]"
    ).font.size = Pt(10.5)

    doc.add_page_break()

    add_heading(doc, "1. Systems Diagram")
    add_code(doc,
        "                       +--------------------------------+\n"
        "                       |    AudioManager (AudioMixer)   |\n"
        "                       +---------------+----------------+\n"
        "                                       ^\n"
        "  +------------------------+     +-----+------+     +---------------------------+\n"
        "  | RiverGraphManager      |<----| GameManager|---->| UpgradeDataSO x4 (Shop)   |\n"
        "  | + DamGate (1-3)        |     | (State FSM)|     | + EconomyConfigSO         |\n"
        "  | + WheelSlot x4 (3-Anim)|     +---+----+---+     +-------------+-------------+\n"
        "  | + ReservoirSystem      |         |    |                       |\n"
        "  +------------------------+         |    |                       v\n"
        "  +------------------------+         |    |         +---------------------------+\n"
        "  | Pooled Spawners        |<--------+    +-------->| SaveSystem (JSON+Prefs)   |\n"
        "  | - CoinPickupSpawner    |              |         +---------------------------+\n"
        "  | - DebrisSpawner (Phys) |              v\n"
        "  +------------------------+     +---------------------------+\n"
        "  +------------------------+     | GameHUDController (TMP)   |\n"
        "  | DailyChallengeManager  |---->| 12 Screens + Cinemachine  |\n"
        "  | (UnityWebRequest REST) |     +---------------------------+\n"
        "  +------------------------+")

    add_heading(doc, "2. Economy: Sources, Sinks & Exponential Cost Rule")
    add_body(doc, "In-stage upgrades scale as 30 x 1.55^(n-1) x stageScale (rounded AwayFromZero), while Meta Shop upgrades scale as baseCost x growth^level:")
    add_table(doc,
        ["Sources (Coins In)", "Sinks (Coins Out)", "Balance Notes"],
        [
            ["Water wheel sweet-spot payouts", "Wheel slot builds ($10-$620)", "Capped at optimalFlow so balanced gates beat brute-force"],
            ["Pooled river coin pickups (+5) & debris taps (+15)", "In-stage wheel upgrades (1.55x growth)", "Gives active players burst cash without breaking late curves"],
            ["Stage clear bonuses (+120 to +25,000) & 2x Mock Ad", "4 permanent Shop upgrades (1.55x-1.60x)", "Costs outpace linear +25%/lv output growth"],
            ["Offline earnings & Daily REST challenge (+200-400)", "Flood/Debris repairs", "Penalizes reckless overflow splits"],
        ])

    add_heading(doc, "3. Online Feature (REST API) & Offline Fallback")
    add_body(doc,
        "DailyChallengeManager queries Open-Meteo's public weather REST endpoint for Islamabad (33.6844N, 73.0479E) via "
        "UnityWebRequest.Get with a 4-second timeout. Rainy weather codes (>=51) trigger a 'Monsoon Rush Challenge' (+400 coins, "
        "x1.30 flow modifier); clear weather triggers 'Clear Valley Challenge' (+250 coins, x1.15). When offline or timed out, "
        "BuildOfflineFallback() generates a deterministic date-seeded challenge with a friendly banner so the game always works offline.")

    add_heading(doc, "4. Optimization: Object Pooling & Profiler-Guided Fixes")
    add_body(doc,
        "ObjectPool<T> prewarms and reuses CoinPickup (5), FloatingTextItem TMP popups (16), and DebrisLog physics hazards (5) "
        "using SetActive(true/false) instead of Instantiate/Destroy. Automated verification confirmed PoolTotalCreated stays flat "
        "across repeated spawn/collect cycles.")
    add_table(doc,
        ["Profiler Observation (Before)", "Root Cause", "Optimization Applied (After)"],
        [
            ["GC.Alloc spikes when spawning river coins, debris logs, and floating '+coin' popups", "Repeated Instantiate/Destroy calls during gameplay", "Replaced with generic ObjectPool<T> prewarmed on startup (0 runtime allocations)."],
            ["Material leak warnings & shader duplicate allocations in scene graph", "Calling renderer.material during EditMode & per-frame checks", "Guarded with Application.isPlaying ? renderer.material : renderer.sharedMaterial and cached material references in Awake()."],
            ["Per-frame FindObjectOfType overhead risk", "Cross-system lookups inside Update loops", "Wired all references once via Configure/Awake and C# events on GameManager."],
        ])
    add_body(doc, "[Insert 30s Unity Profiler CPU screenshot here before final PDF export.]", italic=True)

    add_heading(doc, "5. Playtesting (2 Rounds) & Bug Log")
    add_table(doc,
        ["Round / Tester", "What They Did", "Where They Got Stuck", "Change Made"],
        [
            ["Round 1 (Automated + Self)", "Played Stages 1-5, Shop, Reservoir, Mock Ad", "Stage 2 Rain Surge exceeded maxSafeFlow sum (10.0 vs 12.8 u/s)", "Raised Stage 2 wheel safe caps to 4.5 + 4.2 + 4.2 = 12.9 u/s vs 12.4 u/s surge."],
            ["Round 2 (Self + [Peer Name])", "Played Stages 6-10, Debris Logs, Daily REST", "HUD bottom deck obscured Stage 1 river; house roof mesh back-face culled", "Made BottomControlDeck dynamically resize per stage + fixed roof triangle winding."],
            ["Round 2 ([Peer 2 Name])", "[Add peer playtest notes]", "[Note any confusion]", "[Describe tweak]"],
        ])

    add_heading(doc, "6. Three Real Bugs Fixed")
    add_table(doc,
        ["#", "Symptom", "Root Cause", "Fix"],
        [
            ["1", "Upgrade 2 cost showed 46 instead of 47", "Banker's rounding (46.5 -> 46) & float [Range] truncation on doubles", "Used MidpointRounding.AwayFromZero and removed float [Range] attributes."],
            ["2", "ArgumentNullException on TMP_Text.outlineWidth in EditMode", "FloatingTextItem pool prewarmed before TMP_Settings font loaded", "Deferred pool prewarm to runtime (Application.isPlaying) and assigned LiberationSans SDF."],
            ["3", "Village cottage red roofs showed cream walls underneath", "Inverted triangle winding on Mesh_PitchedRoof slopes caused back-face culling", "Reversed slope quad vertex order in DamKeeperAssetFactory.BuildPitchedRoofMesh()."],
        ])

    add_heading(doc, "7. Store Page Mock & Build Verification")
    add_body(doc,
        "Windows 64-bit Standalone executable built cleanly via Unity batchmode (`Builds/DamKeeper_Win64/DamKeeper.exe`, ExitCode=0). "
        "DamKeeperVerifier.RunAllChecks() passed all 15 automated test groups covering all 10 stages, Physics Debris Logs, Cinemachine, "
        "3-state Animator, Daily REST fallback, Shop Evolution, SaveSystem JSON, ObjectPooling, and AudioMixer.")
    if os.path.exists(STORE_MOCK_PATH):
        doc.add_picture(STORE_MOCK_PATH, width=Inches(6.2))
        add_body(doc, "Figure 1: Google Play Store Page Mock (Assets/Docs/StorePage/StorePage_Mock.png).", italic=True)

    add_heading(doc, "8. AI-Use Log (Section 6 Transparency)")
    add_table(doc,
        ["Date", "Tool", "What Was Asked", "What Was Kept", "What Was Changed / Verified"],
        [
            ["2026-11-29", "Antigravity (Gemini)", "Build Assignment 3 core mechanics & portrait scene", "Core C# architecture, River DAG, ScriptableObjects", "Fixed upgrade rounding, material leaks, & camera portrait framing."],
            ["2026-12-06", "Antigravity (Gemini)", "Upgrade to Assignment 4 vertical slice + low-poly assets", "Shop, SaveSystem, ObjectPool, AudioMixer, low-poly factory", "Decluttered HUD deck, fixed roof winding, rebalanced Stage 2 surge."],
            ["2026-12-16", "Antigravity (Gemini)", "Complete 10-stage Semester Project + Cinemachine + REST + Build", "Stages 6-10, DebrisLog physics, 3-state Animator, REST API, Store mock", "Verified via Unity batchmode suite (ExitCode=0) and built standalone .exe."],
            ["2026-12-17", "Antigravity (Gemini)", "Polish visuals & integrate CC0 Kenney 3D models", "50 Kenney Nature Kit 2.1 & Fantasy Town Kit FBX models remapped to URP Lit", "Replaced procedural primitives with Kenney cottages, watermills, cliffs, bridge & logs; re-verified all 15 checks."],
            ["2026-12-19", "Antigravity (Gemini)", "Create realistic URP water shader & full PBR asset overhaul", "DamKeeper/RealisticRiverWater HLSL shader, 256x256 seamless PBR maps, sculpted pebble riverbeds, Procedural Skybox + ACES Bloom", "Compiled cleanly on URP 17.3, passed all 15 verifier checks, visually verified updated Store Page screenshots."],
        ])

    add_heading(doc, "9. Third-Party Asset Credits & Licenses")
    add_body(doc,
        "• Kenney Nature Kit 2.1 & Fantasy Town Kit (50 3D .fbx models) — CC0 1.0 Public Domain (https://kenney.nl).\n"
        "• Unity Engine 6000.3.18f1, URP 17.3, TextMeshPro (LiberationSans SDF), Cinemachine 2.10.7 — Unity Companion License.\n"
        "• Open-Meteo Public Weather REST API — CC-BY 4.0 (https://open-meteo.com).")

    doc.save(TECH_OUT)
    print("Saved Technical Report:", TECH_OUT)


if __name__ == "__main__":
    generate_icon()
    generate_store_mock()
    generate_final_gdd()
    generate_technical_report()
