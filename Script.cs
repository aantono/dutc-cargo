// ========================================
//         DUTC CARGO BARS  v1.0.0
// ========================================
// Live cargo and gas fill bars on LCDs directly attached to cargo containers,
// gas tanks, or inventory blocks. Unified DUTC Screen Kit styling with
// responsive Corner, Wide, and Square LCD layouts and optional content panels.
// Source: https://github.com/aantono/dutc-cargo
//
// QUICK START
// 1. Paste into a Programmable Block. Runs by itself, no timer block needed.
// 2. Mount any LCD (Corner, Wide, Standard, Transparent, Sci-Fi, Inset) directly
//    onto a Cargo Container, Gas Tank, or other inventory block.
// 3. Add [CARGO] (or [DUTC-BAR] / [Cargobar]) to the LCD's name.
//    Multi-surface blocks: [CARGO:0], [CARGO:1] or "@0 [CARGO]" in Custom Data.
// 4. Optional: edit the LCD's Custom Data to toggle contents, exact volume,
//    mass, gas flow/ETA, custom title, item filters, notes, or blockName=.
//
// Toolbar / terminal arguments (optional):
//   rescan    = reload LCDs and attached container bindings right away
//   pause     = pause LCD updates
//   resume    = resume LCD updates
//   reset     = re-seed missing default keys in LCD Custom Data
//   reset all = restore full default Custom Data template on all tagged LCDs

// ---------------- CONFIG ----------------

string[] LCD_TAGS = { "[CARGO]", "[DUTC-BAR]", "[Cargobar]" };
string IGNORE_TAG = "[ignore]";
bool AUTO_ATTACH_UNTAGGED = true;    // true = auto-claim fresh/blank LCDs mounted on cargo containers or gas tanks
bool INCLUDE_DOCKED = false;         // false = this ship/station (+ subgrids); true = include docked ships
bool TINT_BY_TYPE = true;            // tint header accent by gas type (H2/O2) or DUTC cargo category
float UI_SCALE = 1.0f;               // global sprite scale (override per LCD with uiScale= in Custom Data)
double PAGE_SECONDS = 3.0;           // seconds per page when item list scrolls across pages
double RESCAN_SECONDS = 5.0;         // automatic grid rescan interval
int LCDS_PER_TICK = 8;               // max LCDs redrawn per script tick (big-base performance)

// Color thresholds (%)
double CARGO_WARN_PCT = 75;          // cargo bar turns amber at or above this %
double CARGO_CRIT_PCT = 90;          // cargo bar turns red at or above this %
double TANK_WARN_PCT = 30;           // gas tank bar turns amber at or below this %
double TANK_LOW_PCT = 15;            // gas tank bar turns red at or below this %

// Master defaults (all overridable per LCD in Custom Data)
bool DEFAULT_SHOW_NAME = true;       // show container/tank name
bool DEFAULT_SHOW_PERCENT = true;    // show fill percentage
bool DEFAULT_SHOW_EXACT = true;      // show exact volume (L / kL / ML)
bool DEFAULT_SHOW_MASS = true;       // show cargo mass (kg / t) on Wide/Square LCDs
bool DEFAULT_SHOW_CONTENTS = true;   // show item list (cargo) or flow/ETA tiles (tanks) on Wide/Square LCDs
bool DEFAULT_SHOW_FLOW = true;       // show tank fill/drain rate and ETA
bool DEFAULT_SHOW_TICKS = true;      // subtle 25% / 50% / 75% tick marks on progress bars
bool DEFAULT_STRIP_EXACT = true;     // show exact volume / status text on Corner/Strip LCDs
bool DEFAULT_STRIP_TOP_ITEM = false; // show top item summary on Corner/Strip LCDs
bool DEFAULT_FRIENDLY_NAMES = true;  // format "SteelPlate" as "Steel Plate", "Ingot/Stone" as "Gravel"
string DEFAULT_CONTENT_SORT = "volume"; // "volume", "count", or "name"
string DEFAULT_COLOR_MODE = "auto";  // "auto", "cargo", "fuel", "brand", or "category"

//======= no need to edit below =======

const string VERSION = "1.0.0";

// Unified DUTC Screen Kit palette
Color COL_BG    = new Color(8, 10, 16);
Color COL_FRAME = new Color(95, 105, 125);
Color COL_TEXT  = new Color(210, 220, 235);
Color COL_DIM   = new Color(110, 120, 140);
Color COL_GOOD  = new Color(80, 220, 120);
Color COL_WARN  = new Color(255, 190, 60);
Color COL_BAD   = new Color(255, 80, 70);
Color COL_H2    = new Color(255, 140, 60);
Color COL_O2    = new Color(80, 180, 255);
Color COL_BLUE  = new Color(120, 160, 255);
Color COL_PANEL = new Color(18, 22, 32);
Color COL_BRAND = new Color(80, 200, 220); // Cargo Bars accent (Teal/Cyan)

// DUTC Inventory category colors: Ore, Ingot, Component, Tool, Ammo, Bottle, Food, Ice, Gravel
const int CAT_ORE = 0, CAT_INGOT = 1, CAT_COMP = 2, CAT_TOOL = 3, CAT_AMMO = 4,
          CAT_BOTTLE = 5, CAT_FOOD = 6, CAT_ICE = 7, CAT_GRAVEL = 8;

Color[] CAT_COLORS = {
    new Color(200, 140, 80),
    new Color(170, 190, 210),
    new Color(100, 160, 255),
    new Color(255, 190, 60),
    new Color(255, 110, 90),
    new Color(80, 180, 255),
    new Color(150, 210, 110),
    new Color(140, 220, 235),
    new Color(150, 145, 135)
};

string[] CAT_NAMES = { "Ores", "Ingots", "Components", "Tools", "Ammo", "Bottles", "Food", "Ice", "Gravel" };

// Known tags belonging to other DUTC / IIM scripts so AUTO_ATTACH_UNTAGGED never hijacks them
string[] OTHER_SCRIPT_TAGS = {
    "DUTC-main", "DUTC-inv", "DUTC-warn", "DUTC-act", "Autocrafting",
    "IIM-main", "IIM-inventory", "IIM-warnings", "IIM-actions",
    "[BATT", "[POWER", "[H2", "[O2", "[GAS", "[DRAIN", "[DOCKED",
    "[SOLAR", "[BAR", "[IsyLCD]"
};

enum TargetKind { None, Cargo, GasTank, Inventory }
enum GasKind { Unknown, Hydrogen, Oxygen, Other }

class LcdConfig
{
    public string BlockName = "";
    public string Title = "";
    public string Layout = "auto";
    public float UiScale = 1.0f;
    public bool ShowName = true;
    public bool ShowPercent = true;
    public bool ShowExact = true;
    public bool ShowMass = true;
    public bool ShowContents = true;
    public bool ShowFlow = true;
    public bool ShowTicks = true;
    public bool StripExact = true;
    public bool StripTopItem = false;
    public bool FriendlyNames = true;
    public bool ReverseColor = false;
    public string ContentSort = "volume";
    public int MaxItems = 0;
    public string Filter = "";
    public string ColorMode = "auto";
    public string Note = "";
    public int InventoryIndex = -1; // -1 = all inventories
}

class PanelBinding
{
    public IMyTerminalBlock Host;
    public IMyTextSurface Surface;
    public int SurfaceIndex;
    public bool MultiSection;
    public LcdConfig Cfg = new LcdConfig();
    public IMyTerminalBlock Target;
    public TargetKind Kind = TargetKind.None;
    public GasKind Gas = GasKind.Unknown;
    public string GasLabel = "GAS";
    public string Error = "";
    public string LastCustomData = null;
    public bool AutoAttached = false;
    public string LastLayout = "";
    public bool NeedsWakeup = true;
}

class TankFlowState
{
    public double LastRatio;
    public double LastClockSec;
    public double SmoothRateLps; // liters per second (+ filling, - draining)
    public bool HasSample;
}

class ItemEntry
{
    public MyItemType Type;
    public string Label;
    public double Amount;
    public double VolumeL; // estimated liters for volume-sorting
    public int Category;
}

List<PanelBinding> bindings = new List<PanelBinding>();
List<IMyTerminalBlock> allTargets = new List<IMyTerminalBlock>();
List<IMyTerminalBlock> scanBlocks = new List<IMyTerminalBlock>();
Dictionary<long, TankFlowState> tankFlows = new Dictionary<long, TankFlowState>();
Dictionary<MyItemType, int> itemCatCache = new Dictionary<MyItemType, int>();
Dictionary<string, string> friendlyCache = new Dictionary<string, string>();
Dictionary<MyItemType, double> aggAmounts = new Dictionary<MyItemType, double>();
List<MyInventoryItem> tmpItems = new List<MyInventoryItem>();
List<ItemEntry> itemEntries = new List<ItemEntry>();
List<string> tmpImages = new List<string>();
StringBuilder measureSb = new StringBuilder(64);

double simClock = 0;
double lastRescanClock = -999;
int tick = 0;
int drawCursor = 0;
bool paused = false;
bool diagMode = false;
int cargoCount = 0, tankCount = 0, otherInvCount = 0, unboundCount = 0;
double avgMs = 0;
int lastInst = 0;
string lastAction = "";

static readonly char[] SPINNER = { '|', '/', '-', '\\' };

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
}

public void Main(string argument, UpdateType updateSource)
{
    double dt = Runtime.TimeSinceLastRun.TotalSeconds;
    if (dt < 0 || dt > 10) dt = 0.166;
    simClock += dt;
    tick++;

    string arg = (argument ?? "").Trim();
    string argLow = arg.ToLowerInvariant();
    bool forceRescan = false;

    if (argLow == "pause") { paused = true; lastAction = "Paused"; }
    else if (argLow == "resume") { paused = false; lastAction = "Resumed"; forceRescan = true; }
    else if (argLow == "rescan") { forceRescan = true; lastAction = "Rescanned"; }
    else if (argLow == "diag") { diagMode = !diagMode; forceRescan = true; lastAction = diagMode ? "Diagnostics ON" : "Diagnostics OFF"; }
    else if (argLow == "reset") { ResetCustomData(false); forceRescan = true; lastAction = "Reset missing keys"; }
    else if (argLow == "reset all") { ResetCustomData(true); forceRescan = true; lastAction = "Reset all LCD configs"; }

    if (forceRescan || simClock - lastRescanClock >= RESCAN_SECONDS || bindings.Count == 0 && tick == 1)
    {
        ScanAndBind();
        lastRescanClock = simClock;
    }

    if (!paused && bindings.Count > 0)
    {
        int total = bindings.Count;
        int batch = Math.Min(LCDS_PER_TICK, total);
        for (int n = 0; n < batch; n++)
        {
            if (Runtime.CurrentInstructionCount > 35000) break;
            if (drawCursor >= total) drawCursor = 0;
            var pb = bindings[drawCursor++];
            if (pb.Host == null || pb.Host.Closed) continue;
            if (pb.Target != null && pb.Target.Closed)
            {
                RebindSingle(pb);
            }
            if (pb.Host.CustomData != pb.LastCustomData)
            {
                RefreshPanelConfig(pb);
                RebindSingle(pb);
            }
            DrawPanel(pb);
        }
    }

    if (tick % 6 == 0 || arg != "")
    {
        UpdateCounts();
        DrawPbScreen();
    }

    lastInst = Runtime.CurrentInstructionCount;
    double ms = Runtime.LastRunTimeMs;
    avgMs = avgMs <= 0 ? ms : avgMs * 0.9 + ms * 0.1;
    WriteEcho();
}

// ================= DISCOVERY & BINDING =================

void ScanAndBind()
{
    allTargets.Clear();
    scanBlocks.Clear();
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(scanBlocks, b => !b.Closed && GridOk(b));

    for (int i = 0; i < scanBlocks.Count; i++)
    {
        var b = scanBlocks[i];
        if (!IsIgnored(b) && IsTargetBlock(b)) allTargets.Add(b);
    }

    // Preserve existing binding objects where possible to avoid reparsing unchanged CustomData
    var oldMap = new Dictionary<long, PanelBinding>();
    for (int i = 0; i < bindings.Count; i++)
    {
        var pb = bindings[i];
        if (pb.Host != null && !pb.Host.Closed)
            oldMap[BindingKey(pb.Host.EntityId, pb.SurfaceIndex)] = pb;
    }

    bindings.Clear();
    var seenTankIds = new HashSet<long>();

    for (int i = 0; i < scanBlocks.Count; i++)
    {
        var b = scanBlocks[i];
        if (b == Me || IsIgnored(b)) continue;
        var prov = b as IMyTextSurfaceProvider;
        var directSurf = b as IMyTextSurface;
        int surfCount = prov != null ? prov.SurfaceCount : (directSurf != null ? 1 : 0);
        if (surfCount <= 0) continue;

        bool addedAny = false;

        // 1. Multi-section "@0 [CARGO]" directives in CustomData
        if (!string.IsNullOrEmpty(b.CustomData) && b.CustomData.IndexOf('@') >= 0)
        {
            var matches = System.Text.RegularExpressions.Regex.Matches(b.CustomData, @"(?m)^\s*@(\d+)([^\r\n]*)");
            foreach (System.Text.RegularExpressions.Match m in matches)
            {
                if (!HasAnyTag(m.Groups[2].Value, LCD_TAGS)) continue;
                int sIdx;
                if (!int.TryParse(m.Groups[1].Value, out sIdx)) continue;
                if (sIdx < 0 || sIdx >= surfCount) continue;
                IMyTextSurface surf = ResolveSurface(b, prov, directSurf, sIdx);
                AddOrUpdateBinding(b, surf, sIdx, true, false, oldMap);
                addedAny = true;
            }
        }

        // 2. Block name tag: "[CARGO]" or "[CARGO:1]"
        if (!addedAny)
        {
            int sIdx;
            if (TryFindNameTag(b.CustomName, out sIdx))
            {
                if (sIdx >= 0 && sIdx < surfCount)
                {
                    IMyTextSurface surf = ResolveSurface(b, prov, directSurf, sIdx);
                    AddOrUpdateBinding(b, surf, sIdx, false, false, oldMap);
                    addedAny = true;
                }
            }
        }

        // 3. Auto-attach untagged fresh/blank LCDs mounted directly on a Cargo Container or Gas Tank
        if (!addedAny && AUTO_ATTACH_UNTAGGED && b is IMyTextPanel && !HasOtherScriptTag(b))
        {
            bool alreadyOurs = oldMap.ContainsKey(BindingKey(b.EntityId, 0));
            if (alreadyOurs || IsBlankForAutoAttach((IMyTextPanel)b))
            {
                IMyTerminalBlock adj = FindDirectlyAttachedTarget(b, true);
                if (adj != null)
                {
                    IMyTextSurface surf = ResolveSurface(b, prov, directSurf, 0);
                    AddOrUpdateBinding(b, surf, 0, false, true, oldMap);
                }
            }
        }
    }

    // Track active tanks and prune dead flow states
    for (int i = 0; i < bindings.Count; i++)
    {
        var pb = bindings[i];
        if (pb.Target is IMyGasTank) seenTankIds.Add(pb.Target.EntityId);
    }
    var staleTanks = new List<long>();
    foreach (var id in tankFlows.Keys)
        if (!seenTankIds.Contains(id)) staleTanks.Add(id);
    for (int i = 0; i < staleTanks.Count; i++) tankFlows.Remove(staleTanks[i]);

    UpdateCounts();
    if (drawCursor >= bindings.Count) drawCursor = 0;
}

IMyTextSurface ResolveSurface(IMyTerminalBlock b, IMyTextSurfaceProvider prov, IMyTextSurface directSurf, int sIdx)
{
    // Prefer IMyTextSurface directly on standalone IMyTextPanel blocks (Corner, Flat, Wide, Standard)
    if (sIdx == 0 && b is IMyTextPanel && directSurf != null) return directSurf;
    if (prov != null && sIdx >= 0 && sIdx < prov.SurfaceCount) return prov.GetSurface(sIdx);
    return sIdx == 0 ? directSurf : null;
}

bool IsBlankForAutoAttach(IMyTextPanel panel)
{
    if (panel.ContentType == ContentType.TEXT_AND_IMAGE)
    {
        if (!string.IsNullOrWhiteSpace(panel.GetText())) return false;
        tmpImages.Clear();
        panel.GetSelectedImages(tmpImages);
        if (tmpImages.Count > 0) return false;
    }
    if (panel.ContentType == ContentType.SCRIPT && !string.IsNullOrEmpty(panel.Script))
        return false;
    return true;
}

void AddOrUpdateBinding(IMyTerminalBlock host, IMyTextSurface surface, int surfaceIndex, bool multiSection, bool autoAttached, Dictionary<long, PanelBinding> oldMap)
{
    if (surface == null) return;
    long key = BindingKey(host.EntityId, surfaceIndex);
    PanelBinding pb;
    if (!oldMap.TryGetValue(key, out pb))
    {
        pb = new PanelBinding { Host = host, Surface = surface, SurfaceIndex = surfaceIndex, MultiSection = multiSection, AutoAttached = autoAttached, NeedsWakeup = true };
    }
    else
    {
        pb.Host = host;
        pb.Surface = surface;
        pb.MultiSection = multiSection;
        pb.AutoAttached = autoAttached;
    }

    if (!multiSection && host is IMyTextPanel && string.IsNullOrWhiteSpace(host.CustomData))
    {
        host.CustomData = DefaultCustomDataTemplate();
    }

    if (host.CustomData != pb.LastCustomData)
        RefreshPanelConfig(pb);

    RebindSingle(pb);
    bindings.Add(pb);
}

void RebindSingle(PanelBinding pb)
{
    pb.Target = null;
    pb.Kind = TargetKind.None;
    pb.Gas = GasKind.Unknown;
    pb.GasLabel = "GAS";
    pb.Error = "";

    IMyTerminalBlock found = null;
    if (!string.IsNullOrEmpty(pb.Cfg.BlockName))
    {
        found = FindTargetByName(pb.Cfg.BlockName);
        if (found == null)
        {
            pb.Error = "NOT FOUND: " + pb.Cfg.BlockName;
            return;
        }
    }
    else
    {
        // Self-binding if the screen lives on a container/tank block itself
        if (IsTargetBlock(pb.Host))
            found = pb.Host;
        else
            found = FindDirectlyAttachedTarget(pb.Host, pb.AutoAttached);

        if (found == null)
        {
            pb.Error = "NO CONTAINER ATTACHED";
            return;
        }
    }

    pb.Target = found;
    if (found is IMyGasTank)
    {
        pb.Kind = TargetKind.GasTank;
        var tk = (IMyGasTank)found;
        pb.Gas = DetectGasKind(tk, out pb.GasLabel);
    }
    else if (found is IMyCargoContainer)
    {
        pb.Kind = TargetKind.Cargo;
    }
    else if (found.HasInventory)
    {
        pb.Kind = TargetKind.Inventory;
    }
}

IMyTerminalBlock FindTargetByName(string query)
{
    IMyTerminalBlock partial = null;
    for (int i = 0; i < allTargets.Count; i++)
    {
        var b = allTargets[i];
        if (b.Closed) continue;
        if (string.Equals(b.CustomName, query, StringComparison.OrdinalIgnoreCase))
            return b;
        if (partial == null && b.CustomName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
            partial = b;
    }
    return partial;
}

// Exact grid-cell face adjacency via Min..Max and CubeGrid.GetCubeBlock
IMyTerminalBlock FindDirectlyAttachedTarget(IMyTerminalBlock lcd, bool primaryOnly = false)
{
    if (lcd == null || lcd.CubeGrid == null) return null;

    // Pass 1: primary mounting faces (back of standard LCD, bottom/top of corner LCDs, front of flat corner LCDs)
    Base6Directions.Direction[] mountDirs = {
        lcd.Orientation.TransformDirection(Base6Directions.Direction.Backward),
        lcd.Orientation.TransformDirection(Base6Directions.Direction.Down),
        lcd.Orientation.TransformDirection(Base6Directions.Direction.Up),
        lcd.Orientation.TransformDirection(Base6Directions.Direction.Forward)
    };
    IMyTerminalBlock hit = ProbeDirections(lcd, mountDirs, primaryOnly);
    if (hit != null) return hit;

    // Pass 2: remaining touching side faces (left, right)
    Base6Directions.Direction[] sideDirs = {
        lcd.Orientation.TransformDirection(Base6Directions.Direction.Left),
        lcd.Orientation.TransformDirection(Base6Directions.Direction.Right)
    };
    return ProbeDirections(lcd, sideDirs, primaryOnly);
}

IMyTerminalBlock ProbeDirections(IMyTerminalBlock lcd, Base6Directions.Direction[] dirs, bool primaryOnly)
{
    IMyTerminalBlock primaryHit = null;
    IMyTerminalBlock fallbackHit = null;
    Vector3I min = lcd.Min;
    Vector3I max = lcd.Max;
    var grid = lcd.CubeGrid;

    for (int d = 0; d < dirs.Length; d++)
    {
        Vector3I step = Base6Directions.GetIntVector(dirs[d]);
        int x0 = step.X > 0 ? max.X + 1 : (step.X < 0 ? min.X - 1 : min.X);
        int x1 = step.X > 0 ? max.X + 1 : (step.X < 0 ? min.X - 1 : max.X);
        int y0 = step.Y > 0 ? max.Y + 1 : (step.Y < 0 ? min.Y - 1 : min.Y);
        int y1 = step.Y > 0 ? max.Y + 1 : (step.Y < 0 ? min.Y - 1 : max.Y);
        int z0 = step.Z > 0 ? max.Z + 1 : (step.Z < 0 ? min.Z - 1 : min.Z);
        int z1 = step.Z > 0 ? max.Z + 1 : (step.Z < 0 ? min.Z - 1 : max.Z);

        for (int x = x0; x <= x1; x++)
        for (int y = y0; y <= y1; y++)
        for (int z = z0; z <= z1; z++)
        {
            var slim = grid.GetCubeBlock(new Vector3I(x, y, z));
            if (slim == null || slim.FatBlock == null || slim.FatBlock == lcd) continue;
            var tb = slim.FatBlock as IMyTerminalBlock;
            if (tb == null || tb.Closed || IsIgnored(tb) || !GridOk(tb)) continue;

            if (tb is IMyCargoContainer || tb is IMyGasTank)
            {
                if (primaryHit == null) primaryHit = tb;
            }
            else if (!primaryOnly && tb.HasInventory)
            {
                if (fallbackHit == null) fallbackHit = tb;
            }
        }
        if (primaryHit != null) return primaryHit;
    }
    return primaryOnly ? null : fallbackHit;
}

bool IsTargetBlock(IMyTerminalBlock b)
{
    return b is IMyCargoContainer || b is IMyGasTank || b.HasInventory;
}

bool GridOk(IMyTerminalBlock b)
{
    return INCLUDE_DOCKED || b.IsSameConstructAs(Me);
}

bool IsIgnored(IMyTerminalBlock b)
{
    return !string.IsNullOrEmpty(IGNORE_TAG) &&
           b.CustomName.IndexOf(IGNORE_TAG, StringComparison.OrdinalIgnoreCase) >= 0;
}

bool HasOtherScriptTag(IMyTerminalBlock b)
{
    for (int i = 0; i < OTHER_SCRIPT_TAGS.Length; i++)
    {
        if (b.CustomName.IndexOf(OTHER_SCRIPT_TAGS[i], StringComparison.OrdinalIgnoreCase) >= 0)
            return true;
    }
    return false;
}

bool HasAnyTag(string text, string[] tags)
{
    if (string.IsNullOrEmpty(text)) return false;
    for (int i = 0; i < tags.Length; i++)
    {
        if (text.IndexOf(tags[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
    }
    return false;
}

// Finds [TAG] or [TAG:index] anywhere in a block name (case-insensitive)
bool TryFindNameTag(string name, out int surfaceIndex)
{
    surfaceIndex = 0;
    if (string.IsNullOrEmpty(name)) return false;
    for (int i = 0; i < LCD_TAGS.Length; i++)
    {
        string tag = LCD_TAGS[i];
        if (string.IsNullOrEmpty(tag)) continue;

        // Exact tag match first
        if (name.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0)
        {
            surfaceIndex = 0;
            return true;
        }

        // Indexed tag variant: "[CARGO]" -> "[CARGO:1]"
        if (tag.EndsWith("]"))
        {
            string stem = tag.Substring(0, tag.Length - 1) + ":";
            int pos = 0;
            while (pos < name.Length)
            {
                int p = name.IndexOf(stem, pos, StringComparison.OrdinalIgnoreCase);
                if (p < 0) break;
                int after = p + stem.Length;
                int end = name.IndexOf(']', after);
                if (end > after)
                {
                    int idx;
                    if (int.TryParse(name.Substring(after, end - after), out idx))
                    {
                        surfaceIndex = idx;
                        return true;
                    }
                }
                pos = after;
            }
        }
    }
    return false;
}

// ================= CONFIG PARSING =================

string DefaultCustomDataTemplate()
{
    return "# DUTC Cargo Bars - per-LCD settings\n"
         + "# Delete any line to inherit the PB script default.\n"
         + "blockName=\n"
         + "title=\n"
         + "layout=auto\n"
         + "uiScale=" + UI_SCALE.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "\n"
         + "showName=" + BoolStr(DEFAULT_SHOW_NAME) + "\n"
         + "showPercent=" + BoolStr(DEFAULT_SHOW_PERCENT) + "\n"
         + "showExact=" + BoolStr(DEFAULT_SHOW_EXACT) + "\n"
         + "showMass=" + BoolStr(DEFAULT_SHOW_MASS) + "\n"
         + "showContents=" + BoolStr(DEFAULT_SHOW_CONTENTS) + "\n"
         + "contentSort=" + DEFAULT_CONTENT_SORT + "\n"
         + "maxItems=0\n"
         + "filter=\n"
         + "showFlow=" + BoolStr(DEFAULT_SHOW_FLOW) + "\n"
         + "colorMode=" + DEFAULT_COLOR_MODE + "\n"
         + "note=\n";
}

LcdConfig CreateDefaultConfig()
{
    return new LcdConfig
    {
        UiScale = UI_SCALE,
        ShowName = DEFAULT_SHOW_NAME,
        ShowPercent = DEFAULT_SHOW_PERCENT,
        ShowExact = DEFAULT_SHOW_EXACT,
        ShowMass = DEFAULT_SHOW_MASS,
        ShowContents = DEFAULT_SHOW_CONTENTS,
        ShowFlow = DEFAULT_SHOW_FLOW,
        ShowTicks = DEFAULT_SHOW_TICKS,
        StripExact = DEFAULT_STRIP_EXACT,
        StripTopItem = DEFAULT_STRIP_TOP_ITEM,
        FriendlyNames = DEFAULT_FRIENDLY_NAMES,
        ContentSort = DEFAULT_CONTENT_SORT,
        ColorMode = DEFAULT_COLOR_MODE
    };
}

void RefreshPanelConfig(PanelBinding pb)
{
    pb.LastCustomData = pb.Host.CustomData;
    var cfg = CreateDefaultConfig();
    string section = ExtractConfigSection(pb.Host.CustomData, pb.MultiSection ? pb.SurfaceIndex : -1);
    ParseConfigInto(section, cfg);
    pb.Cfg = cfg;
}

string ExtractConfigSection(string customData, int sectionIndex)
{
    if (string.IsNullOrEmpty(customData)) return "";
    if (sectionIndex < 0) return customData;

    var sb = new StringBuilder();
    bool active = false;
    string[] lines = customData.Split('\n');
    for (int i = 0; i < lines.Length; i++)
    {
        string l = lines[i].Trim();
        if (l.StartsWith("@"))
        {
            var m = System.Text.RegularExpressions.Regex.Match(l, @"^@(\d+)");
            int idx;
            active = m.Success && int.TryParse(m.Groups[1].Value, out idx) && idx == sectionIndex;
            continue;
        }
        if (active) sb.AppendLine(lines[i]);
    }
    return sb.ToString();
}

void ParseConfigInto(string text, LcdConfig cfg)
{
    if (string.IsNullOrEmpty(text)) return;
    string[] lines = text.Split('\n');
    for (int i = 0; i < lines.Length; i++)
    {
        string l = lines[i].Trim();
        if (l.Length == 0 || l.StartsWith("#") || l.StartsWith("//") || l.StartsWith("=")) continue;
        int eq = l.IndexOf('=');
        if (eq <= 0) continue;

        string key = l.Substring(0, eq).Trim().ToLowerInvariant();
        string val = l.Substring(eq + 1).Trim();
        if (val.Length == 0) continue;

        bool bv;
        int iv;
        float fv;

        switch (key)
        {
            case "blockname": cfg.BlockName = val; break;
            case "title": cfg.Title = val; break;
            case "layout": cfg.Layout = val.ToLowerInvariant(); break;
            case "uiscale":
                if (float.TryParse(val.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out fv) && fv >= 0.3f && fv <= 3.0f)
                    cfg.UiScale = fv;
                break;
            case "showname":
            case "showcontainername":
                if (TryParseBool(val, out bv)) cfg.ShowName = bv; break;
            case "showpercent":
            case "showpercentage":
                if (TryParseBool(val, out bv)) cfg.ShowPercent = bv; break;
            case "showexact":
            case "showexactvalues":
                if (TryParseBool(val, out bv)) cfg.ShowExact = bv; break;
            case "showmass":
                if (TryParseBool(val, out bv)) cfg.ShowMass = bv; break;
            case "showcontents":
                if (TryParseBool(val, out bv)) cfg.ShowContents = bv; break;
            case "showflow":
                if (TryParseBool(val, out bv)) cfg.ShowFlow = bv; break;
            case "showticks":
                if (TryParseBool(val, out bv)) cfg.ShowTicks = bv; break;
            case "stripexact":
                if (TryParseBool(val, out bv)) cfg.StripExact = bv; break;
            case "striptopitem":
                if (TryParseBool(val, out bv)) cfg.StripTopItem = bv; break;
            case "friendlynames":
                if (TryParseBool(val, out bv)) cfg.FriendlyNames = bv; break;
            case "reversecolor":
                if (TryParseBool(val, out bv)) cfg.ReverseColor = bv; break;
            case "contentsort":
                string s = val.ToLowerInvariant();
                if (s == "volume" || s == "count" || s == "name") cfg.ContentSort = s;
                break;
            case "maxitems":
                if (int.TryParse(val, out iv) && iv >= 0) cfg.MaxItems = iv; break;
            case "filter": cfg.Filter = val; break;
            case "colormode": cfg.ColorMode = val.ToLowerInvariant(); break;
            case "note": cfg.Note = val; break;
            case "inventory":
                if (val.Equals("all", StringComparison.OrdinalIgnoreCase)) cfg.InventoryIndex = -1;
                else if (int.TryParse(val, out iv) && iv >= 0) cfg.InventoryIndex = iv;
                break;
        }
    }
}

void ResetCustomData(bool overwriteAll)
{
    string tmpl = DefaultCustomDataTemplate();
    string[] tmplLines = tmpl.Split('\n');

    for (int i = 0; i < bindings.Count; i++)
    {
        var pb = bindings[i];
        if (pb.Host == null || pb.Host.Closed || pb.MultiSection || !(pb.Host is IMyTextPanel)) continue;
        if (overwriteAll)
        {
            pb.Host.CustomData = tmpl;
            pb.LastCustomData = null;
            continue;
        }
        string cd = pb.Host.CustomData ?? "";
        var sb = new StringBuilder(cd.TrimEnd());
        for (int k = 0; k < tmplLines.Length; k++)
        {
            string l = tmplLines[k].Trim();
            if (l.Length == 0 || l.StartsWith("#")) continue;
            int eq = l.IndexOf('=');
            if (eq <= 0) continue;
            string keyPrefix = l.Substring(0, eq + 1);
            if (cd.IndexOf(keyPrefix, StringComparison.OrdinalIgnoreCase) < 0)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(l);
            }
        }
        pb.Host.CustomData = sb.ToString();
        pb.LastCustomData = null;
    }
}

// ================= TELEMETRY =================

// Reads gas type from the tank's accepted resource sink (mod-safe, Power Deck method)
GasKind DetectGasKind(IMyGasTank tank, out string label)
{
    label = "GAS";
    MyResourceSinkComponent sink;
    if (tank.Components.TryGet(out sink))
    {
        foreach (var res in sink.AcceptedResources)
        {
            string sn = res.SubtypeName;
            if (string.Equals(sn, "Hydrogen", StringComparison.OrdinalIgnoreCase)) { label = "HYDROGEN"; return GasKind.Hydrogen; }
            if (string.Equals(sn, "Oxygen", StringComparison.OrdinalIgnoreCase)) { label = "OXYGEN"; return GasKind.Oxygen; }
            if (!string.IsNullOrEmpty(sn) && !string.Equals(sn, "Electricity", StringComparison.OrdinalIgnoreCase))
            {
                label = sn.ToUpperInvariant();
                return GasKind.Other;
            }
        }
    }
    string sub = tank.BlockDefinition.SubtypeId;
    if (sub.IndexOf("Hydrogen", StringComparison.OrdinalIgnoreCase) >= 0) { label = "HYDROGEN"; return GasKind.Hydrogen; }
    if (sub.IndexOf("Oxygen", StringComparison.OrdinalIgnoreCase) >= 0) { label = "OXYGEN"; return GasKind.Oxygen; }
    return GasKind.Unknown;
}

void UpdateTankFlow(IMyGasTank tank, out double rateLps, out string etaText)
{
    rateLps = 0;
    etaText = "STABLE";
    long id = tank.EntityId;
    TankFlowState st;
    if (!tankFlows.TryGetValue(id, out st))
    {
        st = new TankFlowState { LastRatio = tank.FilledRatio, LastClockSec = simClock, HasSample = true };
        tankFlows[id] = st;
        return;
    }

    double dt = simClock - st.LastClockSec;
    if (dt >= 0.5)
    {
        double curRatio = tank.FilledRatio;
        double deltaL = (curRatio - st.LastRatio) * tank.Capacity;
        double instRate = deltaL / dt;
        st.SmoothRateLps = st.SmoothRateLps == 0 ? instRate : st.SmoothRateLps * 0.65 + instRate * 0.35;
        st.LastRatio = curRatio;
        st.LastClockSec = simClock;
    }

    rateLps = Math.Abs(st.SmoothRateLps) < 0.05 ? 0 : st.SmoothRateLps;
    if (rateLps > 0 && tank.FilledRatio < 0.999)
    {
        double remainL = (1.0 - tank.FilledRatio) * tank.Capacity;
        etaText = "FULL IN " + FmtTime(remainL / rateLps);
    }
    else if (rateLps < 0 && tank.FilledRatio > 0.001)
    {
        double remainL = tank.FilledRatio * tank.Capacity;
        etaText = "EMPTY IN " + FmtTime(remainL / (-rateLps));
    }
    else if (tank.FilledRatio >= 0.999) etaText = "FULL";
    else if (tank.FilledRatio <= 0.001) etaText = "EMPTY";
}

void ReadInventoryStats(IMyTerminalBlock block, int invIndex, out double curL, out double maxL, out double massKg, out bool infinite)
{
    curL = 0; maxL = 0; massKg = 0; infinite = false;
    if (!block.HasInventory) return;
    int start = invIndex >= 0 && invIndex < block.InventoryCount ? invIndex : 0;
    int end = invIndex >= 0 && invIndex < block.InventoryCount ? invIndex + 1 : block.InventoryCount;

    for (int i = start; i < end; i++)
    {
        var inv = block.GetInventory(i);
        curL += (double)inv.CurrentVolume * 1000.0;
        massKg += (double)inv.CurrentMass;
        if (inv.MaxVolume == VRage.MyFixedPoint.MaxValue || inv.MaxVolume <= 0)
            infinite = true;
        else
            maxL += (double)inv.MaxVolume * 1000.0;
    }
}

void CollectItems(IMyTerminalBlock block, LcdConfig cfg)
{
    aggAmounts.Clear();
    itemEntries.Clear();
    if (!block.HasInventory) return;

    int start = cfg.InventoryIndex >= 0 && cfg.InventoryIndex < block.InventoryCount ? cfg.InventoryIndex : 0;
    int end = cfg.InventoryIndex >= 0 && cfg.InventoryIndex < block.InventoryCount ? cfg.InventoryIndex + 1 : block.InventoryCount;

    for (int idx = start; idx < end; idx++)
    {
        tmpItems.Clear();
        block.GetInventory(idx).GetItems(tmpItems);
        for (int i = 0; i < tmpItems.Count; i++)
        {
            var it = tmpItems[i];
            double cur;
            aggAmounts.TryGetValue(it.Type, out cur);
            aggAmounts[it.Type] = cur + (double)it.Amount;
        }
    }

    string[] filters = null;
    if (!string.IsNullOrEmpty(cfg.Filter))
        filters = cfg.Filter.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

    foreach (var kv in aggAmounts)
    {
        if (kv.Value <= 0) continue;
        int cat = ItemCategory(kv.Key);
        string label = ItemLabel(kv.Key, cfg.FriendlyNames);
        if (filters != null && !PassesFilter(kv.Key, label, cat, filters)) continue;

        itemEntries.Add(new ItemEntry
        {
            Type = kv.Key,
            Label = label,
            Amount = kv.Value,
            VolumeL = kv.Value * ApproxItemVolumeL(kv.Key, cat),
            Category = cat
        });
    }

    if (cfg.ContentSort == "count")
        itemEntries.Sort((a, b) => b.Amount.CompareTo(a.Amount));
    else if (cfg.ContentSort == "name")
        itemEntries.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
    else
        itemEntries.Sort((a, b) => b.VolumeL.CompareTo(a.VolumeL));

    if (cfg.MaxItems > 0 && itemEntries.Count > cfg.MaxItems)
        itemEntries.RemoveRange(cfg.MaxItems, itemEntries.Count - cfg.MaxItems);
}

bool PassesFilter(MyItemType t, string label, int cat, string[] filters)
{
    bool hasPositive = false;
    bool matchedPositive = false;
    string full = t.TypeId + "/" + t.SubtypeId;
    string catName = cat >= 0 && cat < CAT_NAMES.Length ? CAT_NAMES[cat] : "";

    for (int i = 0; i < filters.Length; i++)
    {
        string f = filters[i].Trim();
        if (f.Length == 0) continue;
        bool neg = f.StartsWith("!");
        string term = neg ? f.Substring(1).Trim() : f;
        if (term.Length == 0) continue;

        bool hit = full.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                || label.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                || (catName.Length > 0 && catName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);

        if (neg) { if (hit) return false; }
        else { hasPositive = true; if (hit) matchedPositive = true; }
    }
    return !hasPositive || matchedPositive;
}

// ================= COLOR SEMANTICS =================

Color HeaderAccent(PanelBinding pb)
{
    if (!TINT_BY_TYPE || pb.Target == null) return COL_BRAND;
    if (pb.Kind == TargetKind.GasTank)
    {
        if (pb.Gas == GasKind.Hydrogen) return COL_H2;
        if (pb.Gas == GasKind.Oxygen) return COL_O2;
        return COL_BLUE;
    }
    int cat = DetectContainerCategory(pb.Target.CustomName);
    if (cat >= 0) return CAT_COLORS[cat];
    return COL_BRAND;
}

Color BarColor(PanelBinding pb, double pct, Color accent)
{
    string mode = pb.Cfg.ColorMode;
    bool fuelMode = mode == "fuel" || (mode == "auto" && pb.Kind == TargetKind.GasTank);
    if (pb.Cfg.ReverseColor) fuelMode = !fuelMode;

    if (mode == "brand") return COL_BRAND;
    if (mode == "category") return accent;

    if (fuelMode)
    {
        if (pct <= TANK_LOW_PCT) return COL_BAD;
        if (pct <= TANK_WARN_PCT) return COL_WARN;
        if (pb.Kind == TargetKind.GasTank)
            return pb.Gas == GasKind.Hydrogen ? COL_H2 : (pb.Gas == GasKind.Oxygen ? COL_O2 : COL_GOOD);
        return COL_GOOD;
    }

    if (pct >= CARGO_CRIT_PCT) return COL_BAD;
    if (pct >= CARGO_WARN_PCT) return COL_WARN;
    return COL_GOOD;
}

int DetectContainerCategory(string name)
{
    if (string.IsNullOrEmpty(name)) return -1;
    // Check Ice and Gravel before Ore/Ingot so specialized containers tint accurately
    if (ContainsWord(name, "Ice")) return CAT_ICE;
    if (ContainsWord(name, "Gravel")) return CAT_GRAVEL;
    if (ContainsWord(name, "Ores") || ContainsWord(name, "Ore")) return CAT_ORE;
    if (ContainsWord(name, "Ingots") || ContainsWord(name, "Ingot")) return CAT_INGOT;
    if (ContainsWord(name, "Components") || ContainsWord(name, "Component")) return CAT_COMP;
    if (ContainsWord(name, "Tools") || ContainsWord(name, "Tool")) return CAT_TOOL;
    if (ContainsWord(name, "Ammo")) return CAT_AMMO;
    if (ContainsWord(name, "Bottles") || ContainsWord(name, "Bottle")) return CAT_BOTTLE;
    if (ContainsWord(name, "Food")) return CAT_FOOD;
    return -1;
}

// ================= RENDERING =================

void DrawPanel(PanelBinding pb)
{
    var s = pb.Surface;
    if (s == null) return;
    var f = Frame(s, pb.NeedsWakeup);
    pb.NeedsWakeup = false;
    Vector2 size = s.SurfaceSize;
    Vector2 off = (s.TextureSize - size) * 0.5f;
    float W = size.X, H = size.Y;
    float aspect = H > 1 ? W / H : 1f;
    bool isCornerPanel = pb.Host != null && pb.Host.BlockDefinition.SubtypeId.IndexOf("Corner_LCD", StringComparison.OrdinalIgnoreCase) >= 0;

    if (pb.Target == null || pb.Target.Closed)
    {
        DrawError(f, s, off, W, H, aspect, pb.Error != "" ? pb.Error : "NO TARGET ATTACHED");
        f.Dispose();
        return;
    }

    Color accent = HeaderAccent(pb);
    string title = !string.IsNullOrEmpty(pb.Cfg.Title) ? pb.Cfg.Title : CleanName(pb.Target.CustomName);
    string badge = pb.Kind == TargetKind.GasTank
        ? (pb.Gas == GasKind.Hydrogen ? "H2" : (pb.Gas == GasKind.Oxygen ? "O2" : "GAS"))
        : (pb.Kind == TargetKind.Cargo ? "CARGO" : "INV");

    double curL = 0, maxL = 0, massKg = 0, ratio = 0, rateLps = 0;
    bool infinite = false;
    bool tankStockpile = false, tankRefill = false, blockOffline = !pb.Target.IsFunctional;
    int tankBottles = 0;
    string etaText = "STABLE";

    if (pb.Kind == TargetKind.GasTank)
    {
        var tk = (IMyGasTank)pb.Target;
        ratio = Clamp01(tk.FilledRatio);
        maxL = tk.Capacity;
        curL = ratio * maxL;
        tankStockpile = tk.Stockpile;
        tankRefill = tk.AutoRefillBottles;
        blockOffline = !tk.IsFunctional || !tk.Enabled;
        if (pb.Cfg.ShowFlow) UpdateTankFlow(tk, out rateLps, out etaText);
        if (tk.HasInventory)
        {
            tmpItems.Clear();
            tk.GetInventory(0).GetItems(tmpItems);
            tankBottles = tmpItems.Count;
        }
    }
    else
    {
        ReadInventoryStats(pb.Target, pb.Cfg.InventoryIndex, out curL, out maxL, out massKg, out infinite);
        ratio = infinite ? 0 : (maxL > 0 ? Clamp01(curL / maxL) : 0);
        if (pb.Cfg.ShowContents || (aspect >= 2.8f && pb.Cfg.StripTopItem))
            CollectItems(pb.Target, pb.Cfg);
    }

    double pct = ratio * 100.0;
    Color barCol = blockOffline ? COL_DIM : BarColor(pb, pct, accent);

    string layout = pb.Cfg.Layout;
    if (layout != "strip" && layout != "wide" && layout != "card")
        layout = (isCornerPanel || aspect >= 2.4f) ? "strip" : (aspect >= 1.5f ? "wide" : "card");
    pb.LastLayout = layout;

    if (layout == "strip")
        DrawStrip(f, s, off, W, H, pb, title, accent, barCol, ratio, pct, curL, maxL, infinite, tankStockpile, blockOffline, rateLps);
    else if (layout == "wide")
        DrawWide(f, s, off, W, H, pb, title, badge, accent, barCol, ratio, pct, curL, maxL, massKg, infinite, tankStockpile, tankRefill, tankBottles, blockOffline, rateLps, etaText);
    else
        DrawCard(f, s, off, W, H, pb, title, badge, accent, barCol, ratio, pct, curL, maxL, massKg, infinite, tankStockpile, tankRefill, tankBottles, blockOffline, rateLps, etaText);

    f.Dispose();
}

// Profile A: Strip / Corner LCD (e.g. 512x86, aspect >= 2.8)
void DrawStrip(MySpriteDrawFrame f, IMyTextSurface s, Vector2 off, float W, float H,
    PanelBinding pb, string title, Color accent, Color barCol,
    double ratio, double pct, double curL, double maxL, bool infinite,
    bool stockpile, bool offline, double rateLps)
{
    // Cap scale by both height and width so tall Small Corner Flat LCDs (512x204.8) keep room for title + metric
    float hs = Math.Min(H / 100f, W / 540f) * pb.Cfg.UiScale;
    float pad = 10f * hs;
    float topH = H * 0.50f;

    // Header strip background + slim top accent rule + 3 diagonal DUTC hazard stripes
    f.Add(Box(off + new Vector2(W * 0.5f, topH * 0.5f), new Vector2(W, topH), COL_PANEL));
    f.Add(Box(off + new Vector2(W * 0.5f, 1.5f * hs), new Vector2(W, 3f * hs), accent));
    for (int i = 0; i < 3; i++)
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
            off + new Vector2((14f + i * 9f) * hs, topH * 0.54f),
            new Vector2(4f * hs, topH * 0.48f), accent, null, TextAlignment.CENTER, 0.5f));

    float leftX = 44f * hs;
    float rightEdge = W - pad;
    float textScale = Math.Min(0.95f * hs, (topH * 0.68f) / 28.8f);
    float textY = topH * 0.54f - (28.8f * textScale) * 0.5f;

    // Right: percentage
    if (pb.Cfg.ShowPercent)
    {
        string pctTxt = offline ? "OFF" : (infinite ? "INF" : pct.ToString("0.0") + "%");
        f.Add(Txt(pctTxt, off + new Vector2(rightEdge, textY), textScale, barCol, TextAlignment.RIGHT));
        rightEdge -= MeasureW(s, pctTxt, textScale) + 12f * hs;
    }

    // Center-right: optional compact metric / note / stockpile / top item
    string midTxt = "";
    Color midCol = COL_DIM;
    if (!string.IsNullOrEmpty(pb.Cfg.Note))
    {
        midTxt = pb.Cfg.Note;
    }
    else if (pb.Kind == TargetKind.GasTank && stockpile)
    {
        midTxt = "STOCKPILE" + (pb.Cfg.StripExact ? " " + FmtVolPair(curL, maxL) : "");
        midCol = COL_WARN;
    }
    else if (pb.Kind == TargetKind.GasTank && pb.Cfg.StripExact)
    {
        midTxt = FmtVolPair(curL, maxL);
        if (pb.Cfg.ShowFlow && rateLps != 0)
            midTxt += " " + (rateLps > 0 ? "+" : "-") + FmtVol(Math.Abs(rateLps)) + "/s";
    }
    else if (pb.Cfg.StripTopItem && itemEntries.Count > 0)
    {
        midTxt = itemEntries[0].Label + " " + FmtNum(itemEntries[0].Amount);
    }
    else if (pb.Cfg.StripExact && pb.Cfg.ShowExact)
    {
        midTxt = infinite ? FmtVol(curL) + "/INF" : FmtVolPair(curL, maxL);
    }

    float midScale = textScale * 0.82f;
    if (midTxt.Length > 0 && rightEdge - leftX > W * 0.34f)
    {
        float maxMidW = (rightEdge - leftX) * 0.48f;
        string fitMid = TruncPx(s, midTxt, midScale, maxMidW);
        float midY = topH * 0.54f - (28.8f * midScale) * 0.5f;
        f.Add(Txt(fitMid, off + new Vector2(rightEdge, midY), midScale, midCol, TextAlignment.RIGHT));
        rightEdge -= MeasureW(s, fitMid, midScale) + 12f * hs;
    }

    // Left: container/tank title
    if (pb.Cfg.ShowName && rightEdge > leftX + 20f)
    {
        string fitTitle = TruncPx(s, title.ToUpperInvariant(), textScale, rightEdge - leftX);
        f.Add(Txt(fitTitle, off + new Vector2(leftX, textY), textScale, COL_TEXT, TextAlignment.LEFT));
    }

    // Bottom half: full-width DUTC framed progress bar
    float bw = W - pad * 2f;
    float bh = Math.Max(8f, H * 0.28f);
    float bt = Math.Max(1.5f, 2f * hs);
    DrawBar(f, off + new Vector2(W * 0.5f, topH + (H - topH) * 0.5f), bw, bh, bt, ratio, barCol, pb.Cfg.ShowTicks);
}

// Profile B: Wide LCD (e.g. 512x256, 1.5 <= aspect < 2.8)
void DrawWide(MySpriteDrawFrame f, IMyTextSurface s, Vector2 off, float W, float H,
    PanelBinding pb, string title, string badge, Color accent, Color barCol,
    double ratio, double pct, double curL, double maxL, double massKg, bool infinite,
    bool stockpile, bool refill, int bottles, bool offline, double rateLps, string etaText)
{
    float sc = (H / 256f) * pb.Cfg.UiScale;
    float headH = 36f * sc;

    // Compact DUTC Header
    f.Add(Box(off + new Vector2(W * 0.5f, headH * 0.5f), new Vector2(W, headH), COL_PANEL));
    f.Add(Box(off + new Vector2(W * 0.5f, headH + 1.5f * sc), new Vector2(W, 3f * sc), accent));
    for (int i = 0; i < 4; i++)
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
            off + new Vector2((18f + i * 9f) * sc, headH * 0.5f),
            new Vector2(4f * sc, 16f * sc), accent, null, TextAlignment.CENTER, 0.5f));

    string rightBadge = badge + "  DUTC";
    float badgeScale = 0.5f * sc;
    f.Add(new MySprite(SpriteType.TEXT, rightBadge, off + new Vector2(W - 12f * sc, 10f * sc),
        null, COL_DIM, "Monospace", TextAlignment.RIGHT, badgeScale));
    if (pb.Cfg.ShowName)
    {
        float titleScale = 0.72f * sc;
        float maxTitleW = W - 62f * sc - MeasureW(s, rightBadge, badgeScale) - 18f * sc;
        f.Add(Txt(TruncPx(s, title.ToUpperInvariant(), titleScale, maxTitleW),
            off + new Vector2(58f * sc, 7f * sc), titleScale, COL_TEXT, TextAlignment.LEFT));
    }

    bool showContent = pb.Cfg.ShowContents;
    float gaugeTop = showContent ? 48f * sc : H * 0.34f;

    // Gauge band: left bold %, right wide bar
    float barLeft = pb.Cfg.ShowPercent ? W * 0.25f : W * 0.04f;
    float barRight = W * 0.96f;
    float bw = barRight - barLeft;
    float bh = showContent ? 20f * sc : 28f * sc;
    float barCenterY = gaugeTop + 18f * sc;

    if (pb.Cfg.ShowPercent)
    {
        string pctTxt = offline ? "OFF" : (infinite ? "INF" : pct.ToString("0.0") + "%");
        float pScale = showContent ? 1.15f * sc : 1.45f * sc;
        f.Add(Txt(pctTxt, off + new Vector2(W * 0.04f, barCenterY - (28.8f * pScale) * 0.5f), pScale, barCol, TextAlignment.LEFT));
    }
    DrawBar(f, off + new Vector2(barLeft + bw * 0.5f, barCenterY), bw, bh, 2.5f * sc, ratio, barCol, pb.Cfg.ShowTicks);

    // Subtitle telemetry row
    float subY = barCenterY + bh * 0.5f + 10f * sc;
    string subLeft = "";
    string subRight = "";
    Color subRightCol = COL_DIM;

    if (pb.Kind == TargetKind.GasTank)
    {
        if (pb.Cfg.ShowExact) subLeft = FmtVol(curL) + " / " + FmtVol(maxL);
        subRight = stockpile ? "STOCKPILE ON" : (offline ? "OFFLINE" : pb.GasLabel);
        subRightCol = stockpile ? COL_WARN : (offline ? COL_BAD : accent);
    }
    else
    {
        if (pb.Cfg.ShowExact) subLeft = infinite ? FmtVol(curL) + " / INFINITE" : FmtVol(curL) + " / " + FmtVol(maxL);
        if (pb.Cfg.ShowMass) subRight = "MASS " + FmtMass(massKg);
        if (!string.IsNullOrEmpty(pb.Cfg.Note)) subRight = pb.Cfg.Note;
    }

    float subScale = 0.56f * sc;
    if (subLeft.Length > 0)
        f.Add(Txt(subLeft, off + new Vector2(W * 0.04f, subY), subScale, COL_TEXT, TextAlignment.LEFT));
    if (subRight.Length > 0)
        f.Add(Txt(subRight, off + new Vector2(W * 0.96f, subY), subScale, subRightCol, TextAlignment.RIGHT));

    if (!showContent) return;

    float divY = subY + 24f * sc;
    f.Add(Box(off + new Vector2(W * 0.5f, divY), new Vector2(W * 0.94f, 2f * sc), COL_FRAME));
    float bodyTop = divY + 8f * sc;
    float bodyH = H - bodyTop - 6f * sc;
    if (bodyH < 24f * sc) return;

    if (pb.Kind == TargetKind.GasTank)
    {
        // 3 compact telemetry tiles across the bottom
        float tileW = W * 0.295f;
        float tileH = Math.Min(bodyH - 12f * sc, 78f * sc);
        float tileY = bodyTop + bodyH * 0.5f;

        string flowVal = !pb.Cfg.ShowFlow ? "HIDDEN"
            : (rateLps > 0 ? "+" + FmtVol(rateLps) + "/s" : (rateLps < 0 ? "-" + FmtVol(-rateLps) + "/s" : "IDLE"));
        Color flowCol = rateLps > 0 ? COL_GOOD : (rateLps < 0 ? COL_WARN : COL_DIM);

        DrawTile(f, off + new Vector2(W * 0.19f, tileY), tileW, tileH, sc * 0.95f, "FLOW RATE", flowVal, flowCol);
        DrawTile(f, off + new Vector2(W * 0.50f, tileY), tileW, tileH, sc * 0.95f, "ESTIMATED", pb.Cfg.ShowFlow ? etaText : "-", rateLps != 0 ? COL_TEXT : COL_DIM);
        string modeVal = bottles > 0 ? ("BOTTLES " + bottles) : (refill ? "REFILL ON" : "REFILL OFF");
        DrawTile(f, off + new Vector2(W * 0.81f, tileY), tileW, tileH, sc * 0.95f, "TANK MODE", modeVal, refill ? COL_GOOD : COL_DIM);
    }
    else
    {
        // 2-column zebra-striped item breakdown
        if (itemEntries.Count == 0)
        {
            f.Add(Txt("CONTAINER EMPTY", off + new Vector2(W * 0.5f, bodyTop + bodyH * 0.35f), 0.7f * sc, COL_DIM));
            return;
        }

        float rowH = 22f * sc;
        int rowsPerCol = Math.Max(1, (int)((bodyH - 14f * sc) / rowH));
        int perPage = rowsPerCol * 2;
        int pages = (itemEntries.Count + perPage - 1) / perPage;
        int page = Page(pages);
        int start = page * perPage;

        float colW = W * 0.45f;
        float[] colLeft = { W * 0.04f, W * 0.51f };

        for (int r = 0; r < rowsPerCol; r++)
        {
            float ry = bodyTop + r * rowH;
            if (r % 2 == 0)
                f.Add(Box(off + new Vector2(W * 0.5f, ry + rowH * 0.45f), new Vector2(W * 0.94f, rowH * 0.92f), COL_PANEL));

            for (int c = 0; c < 2; c++)
            {
                int idx = start + c * rowsPerCol + r;
                if (idx >= itemEntries.Count) continue;
                var it = itemEntries[idx];
                Color dotCol = it.Category >= 0 ? CAT_COLORS[it.Category] : COL_DIM;
                float cx = colLeft[c];
                string amt = FmtNum(it.Amount);
                float iScale = 0.52f * sc;
                float amtW = MeasureW(s, amt, iScale);

                f.Add(Box(off + new Vector2(cx + 5f * sc, ry + rowH * 0.42f), new Vector2(7f * sc, 7f * sc), dotCol));
                f.Add(Txt(TruncPx(s, it.Label, iScale, colW - amtW - 22f * sc),
                    off + new Vector2(cx + 14f * sc, ry + 1f * sc), iScale, COL_TEXT, TextAlignment.LEFT));
                f.Add(Txt(amt, off + new Vector2(cx + colW - 2f * sc, ry + 1f * sc), iScale, dotCol, TextAlignment.RIGHT));
            }
        }

        if (pages > 1)
        {
            f.Add(Txt("PAGE " + (page + 1) + "/" + pages + "  (" + itemEntries.Count + " ITEMS)",
                off + new Vector2(W * 0.5f, H - 15f * sc), 0.46f * sc, COL_DIM));
        }
    }
}

// Profile C: Square / Standard / Transparent / Inset LCD (e.g. 512x512, aspect < 1.5)
void DrawCard(MySpriteDrawFrame f, IMyTextSurface s, Vector2 off, float W, float H,
    PanelBinding pb, string title, string badge, Color accent, Color barCol,
    double ratio, double pct, double curL, double maxL, double massKg, bool infinite,
    bool stockpile, bool refill, int bottles, bool offline, double rateLps, string etaText)
{
    float sc = Math.Min(W, H) / 512f * pb.Cfg.UiScale;

    // Standard DUTC Screen Kit header
    string headTitle = pb.Cfg.ShowName ? TruncPx(s, title.ToUpperInvariant(), 0.92f * sc, W - 165f * sc) : badge;
    Head(f, off, W, sc, headTitle, badge + "  DUTC", accent);

    bool showContent = pb.Cfg.ShowContents;
    float heroTop = showContent ? 66f * sc : H * 0.30f;

    // Hero percentage
    if (pb.Cfg.ShowPercent)
    {
        string pctTxt = offline ? "OFFLINE" : (infinite ? "INFINITE" : pct.ToString("0.0") + "%");
        f.Add(Txt(pctTxt, off + new Vector2(W * 0.5f, heroTop), 2.0f * sc, barCol));
    }

    // Main framed DUTC fill bar
    float barY = heroTop + (pb.Cfg.ShowPercent ? 74f * sc : 22f * sc);
    float bw = W * 0.86f;
    float bh = 26f * sc;
    DrawBar(f, off + new Vector2(W * 0.5f, barY), bw, bh, 3.5f * sc, ratio, barCol, pb.Cfg.ShowTicks);

    // Exact volume & secondary line
    float infoY = barY + bh * 0.5f + 14f * sc;
    if (pb.Cfg.ShowExact)
    {
        string volTxt = infinite
            ? "USED  " + FmtVol(curL) + "  /  INFINITE"
            : FmtVol(curL) + "  /  " + FmtVol(maxL);
        f.Add(Txt(volTxt, off + new Vector2(W * 0.5f, infoY), 0.78f * sc, COL_TEXT));
        infoY += 26f * sc;
    }

    string subLine = "";
    Color subCol = COL_DIM;
    if (!string.IsNullOrEmpty(pb.Cfg.Note))
    {
        subLine = pb.Cfg.Note;
    }
    else if (pb.Kind == TargetKind.GasTank)
    {
        subLine = pb.GasLabel + (stockpile ? "   |   STOCKPILE ON" : "   |   NORMAL")
                + (refill ? "   |   REFILL ON" : "");
        subCol = stockpile ? COL_WARN : COL_DIM;
    }
    else
    {
        if (pb.Cfg.ShowMass) subLine = "MASS  " + FmtMass(massKg);
        if (showContent)
            subLine += (subLine.Length > 0 ? "   |   " : "") + itemEntries.Count + (itemEntries.Count == 1 ? " ITEM" : " ITEMS");
    }

    if (subLine.Length > 0)
    {
        f.Add(Txt(TruncPx(s, subLine, 0.62f * sc, W * 0.92f), off + new Vector2(W * 0.5f, infoY), 0.62f * sc, subCol));
        infoY += 24f * sc;
    }

    if (!showContent) return;

    // Hairline divider
    float divY = Math.Max(infoY + 6f * sc, 224f * sc);
    f.Add(Box(off + new Vector2(W * 0.5f, divY), new Vector2(W * 0.94f, 2f * sc), COL_FRAME));
    float listTop = divY + 12f * sc;
    float footerH = 26f * sc;
    float availH = H - listTop - footerH;
    if (availH < 40f * sc) return;

    if (pb.Kind == TargetKind.GasTank)
    {
        // 2x2 DUTC telemetry tiles (matching DUTC Build & Repair style)
        float tileW = W * 0.43f;
        float tileH = Math.Min((availH - 12f * sc) * 0.46f, 96f * sc);
        float row1Y = listTop + tileH * 0.5f + 6f * sc;
        float row2Y = row1Y + tileH + 14f * sc;

        string flowVal = !pb.Cfg.ShowFlow ? "HIDDEN"
            : (rateLps > 0 ? "+" + FmtVol(rateLps) + "/s" : (rateLps < 0 ? "-" + FmtVol(-rateLps) + "/s" : "IDLE"));
        Color flowCol = rateLps > 0 ? COL_GOOD : (rateLps < 0 ? COL_WARN : COL_DIM);

        DrawTile(f, off + new Vector2(W * 0.27f, row1Y), tileW, tileH, sc, "GAS TYPE", pb.GasLabel, accent);
        DrawTile(f, off + new Vector2(W * 0.73f, row1Y), tileW, tileH, sc, "FLOW RATE", flowVal, flowCol);
        DrawTile(f, off + new Vector2(W * 0.27f, row2Y), tileW, tileH, sc, "ESTIMATED", pb.Cfg.ShowFlow ? etaText : "-", rateLps != 0 ? COL_TEXT : COL_DIM);
        string stVal = stockpile ? "STOCKPILE" : (offline ? "OFFLINE" : (bottles > 0 ? bottles + " BOTTLES" : (refill ? "REFILL ON" : "READY")));
        Color stCol = stockpile ? COL_WARN : (offline ? COL_BAD : COL_GOOD);
        DrawTile(f, off + new Vector2(W * 0.73f, row2Y), tileW, tileH, sc, "STATUS", stVal, stCol);
        return;
    }

    // Cargo container paged item list with zebra stripes and volume-share micro bars
    int total = itemEntries.Count;
    if (total == 0)
    {
        f.Add(Txt("CONTAINER EMPTY", off + new Vector2(W * 0.5f, listTop + availH * 0.4f), 0.85f * sc, COL_DIM));
        return;
    }

    double maxMetric = 0;
    for (int i = 0; i < total; i++)
    {
        double m = pb.Cfg.ContentSort == "count" ? itemEntries[i].Amount : itemEntries[i].VolumeL;
        if (m > maxMetric) maxMetric = m;
    }

    float rowPx = 29f * sc;
    int maxRows = Math.Max(1, (int)(availH / rowPx));
    int pages = (total + maxRows - 1) / maxRows;
    int page = Page(pages);
    int start = page * maxRows;
    float rightMargin = pages > 1 ? W * 0.945f : W * 0.96f;

    for (int i = start; i < total && i < start + maxRows; i++)
    {
        int r = i - start;
        var it = itemEntries[i];
        float ry = listTop + r * rowPx;
        if (r % 2 == 0)
            f.Add(Box(off + new Vector2(W * 0.495f, ry + rowPx * 0.44f), new Vector2(W * 0.93f, rowPx * 0.88f), COL_PANEL));

        Color c = it.Category >= 0 ? CAT_COLORS[it.Category] : COL_TEXT;
        float iScale = 0.60f * sc;
        float nameMaxW = W * 0.48f;
        f.Add(Txt(TruncPx(s, it.Label, iScale, nameMaxW), off + new Vector2(W * 0.05f, ry + 2f * sc), iScale, COL_TEXT, TextAlignment.LEFT));
        f.Add(Txt(FmtNum(it.Amount), off + new Vector2(W * 0.70f, ry + 2f * sc), 0.56f * sc, c, TextAlignment.RIGHT));

        double frac = maxMetric > 0 ? (pb.Cfg.ContentSort == "count" ? it.Amount / maxMetric : it.VolumeL / maxMetric) : 0;
        float mbw = (rightMargin - W * 0.73f);
        DrawBar(f, off + new Vector2(W * 0.73f + mbw * 0.5f, ry + rowPx * 0.44f), mbw, 10f * sc, 2f * sc, frac, c, false);
    }

    Footer(f, off, W, H, sc, listTop, rowPx * maxRows, page, pages, total, accent);
}

void DrawError(MySpriteDrawFrame f, IMyTextSurface s, Vector2 off, float W, float H, float aspect, string msg)
{
    if (aspect >= 2.8f)
    {
        float hs = H / 100f;
        f.Add(Box(off + new Vector2(W * 0.5f, H * 0.5f), new Vector2(W, H), COL_PANEL));
        f.Add(Box(off + new Vector2(W * 0.5f, 2f * hs), new Vector2(W, 4f * hs), COL_BAD));
        float ts = Math.Min(0.95f * hs, (H * 0.5f) / 28.8f);
        f.Add(Txt(TruncPx(s, "DUTC CARGO BARS  |  " + msg, ts, W - 24f * hs),
            off + new Vector2(W * 0.5f, H * 0.5f - 14.4f * ts), ts, COL_BAD));
        return;
    }

    float sc = Math.Min(W, H) / 512f;
    Head(f, off, W, sc, "CARGO BARS", "DUTC", COL_BAD);
    f.Add(Txt(TruncPx(s, msg, 0.85f * sc, W * 0.90f), off + new Vector2(W * 0.5f, H * 0.42f), 0.85f * sc, COL_BAD));
    f.Add(Txt("MOUNT DIRECTLY ON A CONTAINER OR TANK", off + new Vector2(W * 0.5f, H * 0.56f), 0.58f * sc, COL_DIM));
    f.Add(Txt("OR SET blockName= IN CUSTOM DATA", off + new Vector2(W * 0.5f, H * 0.64f), 0.58f * sc, COL_DIM));
}

void DrawPbScreen()
{
    var s = Me.GetSurface(0);
    if (s == null) return;
    var f = Frame(s);
    Vector2 size = s.SurfaceSize;
    Vector2 off = (s.TextureSize - size) * 0.5f;
    float W = size.X, H = size.Y;
    float sc = Math.Min(W, H) / 512f;

    string right = paused ? "PAUSED" : ("v" + VERSION + " " + SPINNER[tick % 4]);
    Head(f, off, W, sc, "CARGO BARS", right, COL_BRAND);

    float tileW = W * 0.43f, tileH = 82f * sc;
    DrawTile(f, off + new Vector2(W * 0.27f, 114f * sc), tileW, tileH, sc, "CARGO LCDS", (cargoCount + otherInvCount).ToString(), COL_BRAND);
    DrawTile(f, off + new Vector2(W * 0.73f, 114f * sc), tileW, tileH, sc, "GAS TANK LCDS", tankCount.ToString(), COL_H2);
    DrawTile(f, off + new Vector2(W * 0.27f, 208f * sc), tileW, tileH, sc, "TOTAL BOUND", (bindings.Count - unboundCount).ToString(), COL_GOOD);
    DrawTile(f, off + new Vector2(W * 0.73f, 208f * sc), tileW, tileH, sc, "UNBOUND", unboundCount.ToString(), unboundCount > 0 ? COL_BAD : COL_DIM);

    f.Add(Box(off + new Vector2(W * 0.5f, 266f * sc), new Vector2(W * 0.92f, 2f * sc), COL_FRAME));
    f.Add(Txt("AVG RUNTIME  " + avgMs.ToString("0.00") + " ms   |   INST  " + lastInst,
        off + new Vector2(W * 0.5f, 282f * sc), 0.60f * sc, COL_DIM));
    f.Add(Txt("TAGS: " + string.Join("  ", LCD_TAGS),
        off + new Vector2(W * 0.5f, 314f * sc), 0.54f * sc, COL_DIM));

    if (unboundCount > 0)
    {
        float y = 352f * sc;
        f.Add(Txt("UNBOUND PANELS:", off + new Vector2(W * 0.06f, y), 0.58f * sc, COL_WARN, TextAlignment.LEFT));
        y += 24f * sc;
        int shown = 0;
        for (int i = 0; i < bindings.Count && shown < 4; i++)
        {
            if (bindings[i].Target != null) continue;
            f.Add(Txt(TruncPx(s, bindings[i].Host.CustomName + " - " + bindings[i].Error, 0.52f * sc, W * 0.88f),
                off + new Vector2(W * 0.06f, y), 0.52f * sc, COL_BAD, TextAlignment.LEFT));
            y += 22f * sc;
            shown++;
        }
    }
    else if (bindings.Count == 0)
    {
        f.Add(Txt("NO TAGGED LCDS FOUND", off + new Vector2(W * 0.5f, 380f * sc), 0.78f * sc, COL_WARN));
        f.Add(Txt("ADD [CARGO] TO AN LCD MOUNTED ON A CONTAINER", off + new Vector2(W * 0.5f, 418f * sc), 0.54f * sc, COL_DIM));
    }
    else
    {
        f.Add(Txt("ALL PANELS BOUND & ACTIVE", off + new Vector2(W * 0.5f, 390f * sc), 0.76f * sc, COL_GOOD));
    }

    f.Dispose();
}

void UpdateCounts()
{
    cargoCount = 0; tankCount = 0; otherInvCount = 0; unboundCount = 0;
    for (int i = 0; i < bindings.Count; i++)
    {
        var k = bindings[i].Kind;
        if (k == TargetKind.Cargo) cargoCount++;
        else if (k == TargetKind.GasTank) tankCount++;
        else if (k == TargetKind.Inventory) otherInvCount++;
        else unboundCount++;
    }
}

void WriteEcho()
{
    var sb = new StringBuilder();
    sb.Append("DUTC CARGO BARS v").Append(VERSION).Append(' ').Append(paused ? "[PAUSED]" : SPINNER[tick % 4].ToString()).Append('\n');
    sb.Append("======================\n");
    sb.Append("Bound LCDs: ").Append(bindings.Count - unboundCount).Append(" / ").Append(bindings.Count).Append('\n');
    sb.Append("  Cargo: ").Append(cargoCount).Append("  Tanks: ").Append(tankCount);
    if (otherInvCount > 0) sb.Append("  Other: ").Append(otherInvCount);
    sb.Append('\n');
    if (unboundCount > 0) sb.Append("Unbound: ").Append(unboundCount).Append('\n');
    if (lastAction != "") sb.Append("Last cmd: ").Append(lastAction).Append('\n');
    sb.Append("Runtime: ").Append(avgMs.ToString("0.00")).Append(" ms | Inst: ").Append(lastInst).Append('\n');
    if (diagMode)
    {
        sb.Append("--- DIAGNOSTICS ---\n");
        for (int i = 0; i < bindings.Count; i++)
        {
            var pb = bindings[i];
            if (pb.Host == null) continue;
            var sf = pb.Surface;
            sb.Append(pb.Host.CustomName).Append(" [").Append(pb.Host.BlockDefinition.SubtypeId).Append("]\n  ");
            var fb = pb.Host as IMyFunctionalBlock;
            sb.Append(pb.AutoAttached ? "AUTO" : "TAG").Append(" lay=").Append(pb.LastLayout);
            if (fb != null) sb.Append(" en=").Append(fb.Enabled ? "1" : "0").Append(" wrk=").Append(fb.IsWorking ? "1" : "0");
            if (sf != null)
                sb.Append(" ct=").Append(sf.ContentType)
                  .Append(" surf=").Append(Math.Round(sf.SurfaceSize.X)).Append('x').Append(Math.Round(sf.SurfaceSize.Y))
                  .Append(" tex=").Append(Math.Round(sf.TextureSize.X)).Append('x').Append(Math.Round(sf.TextureSize.Y));
            sb.Append(" -> ").Append(pb.Target != null ? pb.Target.CustomName : ("ERR:" + pb.Error)).Append('\n');
        }
    }
    Echo(sb.ToString());
}

// ================= DUTC SCREEN KIT =================

void Head(MySpriteDrawFrame f, Vector2 off, float W, float sc, string title, string right, Color accent)
{
    f.Add(Box(off + new Vector2(W * 0.5f, 26f * sc), new Vector2(W, 52f * sc), COL_PANEL));
    f.Add(Box(off + new Vector2(W * 0.5f, 53.5f * sc), new Vector2(W, 3f * sc), accent));
    for (int i = 0; i < 4; i++)
        f.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple",
            off + new Vector2((24f + i * 11f) * sc, 26f * sc),
            new Vector2(5f * sc, 22f * sc), accent, null, TextAlignment.CENTER, 0.5f));
    f.Add(Txt(title, off + new Vector2(76f * sc, 12f * sc), 0.92f * sc, COL_TEXT, TextAlignment.LEFT));
    f.Add(new MySprite(SpriteType.TEXT, right, off + new Vector2(W - 16f * sc, 17f * sc),
        null, COL_DIM, "Monospace", TextAlignment.RIGHT, 0.58f * sc));
}

void DrawBar(MySpriteDrawFrame f, Vector2 center, float w, float h, float border, double frac, Color col, bool ticks)
{
    f.Add(Box(center, new Vector2(w + border * 2f, h + border * 2f), COL_FRAME));
    f.Add(Box(center, new Vector2(w, h), COL_BG));
    float fw = (float)(w * Clamp01(frac));
    if (fw > 1f)
        f.Add(Box(center + new Vector2(-w * 0.5f + fw * 0.5f, 0), new Vector2(fw, h), col));
    if (ticks && w > 60f)
    {
        float tw = Math.Max(1.5f, border * 0.6f);
        for (int q = 1; q <= 3; q++)
        {
            float tx = -w * 0.5f + w * (q * 0.25f);
            f.Add(Box(center + new Vector2(tx, 0), new Vector2(tw, h), COL_BG));
        }
    }
}

void DrawTile(MySpriteDrawFrame f, Vector2 center, float w, float h, float sc, string label, string val, Color valCol)
{
    f.Add(Box(center, new Vector2(w, h), COL_PANEL));
    f.Add(Txt(label, center - new Vector2(0, h * 0.36f), 0.50f * sc, COL_DIM));
    float vScale = val.Length > 12 ? 0.62f * sc : (val.Length > 8 ? 0.74f * sc : 0.90f * sc);
    f.Add(Txt(val, center - new Vector2(0, h * 0.04f), vScale, valCol));
}

void Footer(MySpriteDrawFrame f, Vector2 off, float W, float H, float sc, float topPx, float listH, int page, int pages, int total, Color accent)
{
    if (pages <= 1) return;
    float x = W - 7f * sc;
    f.Add(Box(off + new Vector2(x, topPx + listH * 0.5f), new Vector2(4f * sc, listH), COL_PANEL));
    f.Add(Box(off + new Vector2(x, topPx + listH * (page + 0.5f) / pages), new Vector2(4f * sc, listH / pages), accent));
    f.Add(Txt("PAGE " + (page + 1) + "/" + pages + "   (" + total + " ITEMS)",
        off + new Vector2(W * 0.5f, H - 22f * sc), 0.56f * sc, COL_DIM));
}

MySpriteDrawFrame Frame(IMyTextSurface s, bool wakeup = false)
{
    bool switching = s.ContentType != ContentType.SCRIPT || s.Script != "";
    s.ContentType = ContentType.SCRIPT;
    s.Script = "";
    s.ScriptBackgroundColor = COL_BG;
    s.ScriptForegroundColor = COL_TEXT;
    var frame = s.DrawFrame();
    if (wakeup || switching) frame.Add(new MySprite()); // forces SE sprite cache upload on first frame
    frame.Add(Box((s.TextureSize - s.SurfaceSize) * 0.5f + s.SurfaceSize * 0.5f, s.SurfaceSize, COL_BG));
    return frame;
}

MySprite Box(Vector2 pos, Vector2 size, Color c)
{
    return new MySprite() { Type = SpriteType.TEXTURE, Data = "SquareSimple", Position = pos, Size = size, Color = c, Alignment = TextAlignment.CENTER };
}

MySprite Txt(string text, Vector2 pos, float scale, Color c, TextAlignment al = TextAlignment.CENTER)
{
    return new MySprite() { Type = SpriteType.TEXT, Data = text, Position = pos, RotationOrScale = scale, Color = c, Alignment = al, FontId = "White" };
}

// ================= ITEM & FORMAT HELPERS =================

int ItemCategory(MyItemType t)
{
    int c;
    if (itemCatCache.TryGetValue(t, out c)) return c;
    string ty = t.TypeId;
    string sub = t.SubtypeId;
    if (ty.EndsWith("_Ore"))
        c = sub.IndexOf("Ice", StringComparison.OrdinalIgnoreCase) >= 0 ? CAT_ICE : CAT_ORE;
    else if (ty.EndsWith("_Ingot"))
        c = sub == "Stone" ? CAT_GRAVEL : CAT_INGOT;
    else if (ty.EndsWith("_Component")) c = CAT_COMP;
    else if (ty.EndsWith("_AmmoMagazine")) c = CAT_AMMO;
    else if (ty.EndsWith("_OxygenContainerObject") || ty.EndsWith("_GasContainerObject")) c = CAT_BOTTLE;
    else if (ty.Contains("Consumable") || ty.Contains("Seed") || ty.Contains("Food") || ty.Contains("Ingredient")) c = CAT_FOOD;
    else if (ty.EndsWith("_PhysicalGunObject") || ty.EndsWith("_PhysicalObject") || ty.EndsWith("_Datapad")) c = CAT_TOOL;
    else c = -1;
    itemCatCache[t] = c;
    return c;
}

double ApproxItemVolumeL(MyItemType t, int cat)
{
    // Relative per-unit volume weights for accurate space-usage sorting (vanilla SE averages)
    switch (cat)
    {
        case CAT_ORE:
        case CAT_ICE: return 0.37;
        case CAT_INGOT:
        case CAT_GRAVEL: return 0.127;
        case CAT_BOTTLE: return 120.0;
        case CAT_TOOL: return 15.0;
        case CAT_AMMO: return 16.0;
        case CAT_COMP: return 8.0;
        default: return 1.0;
    }
}

string ItemLabel(MyItemType t, bool friendly)
{
    if (!friendly) return t.SubtypeId;
    if (t.TypeId.EndsWith("_Ingot") && t.SubtypeId == "Stone") return "Gravel";
    string key = t.TypeId + "|" + t.SubtypeId;
    string cached;
    if (friendlyCache.TryGetValue(key, out cached)) return cached;

    string s = t.SubtypeId.Replace('_', ' ');
    var sb = new StringBuilder(s.Length + 6);
    for (int i = 0; i < s.Length; i++)
    {
        char ch = s[i];
        if (i > 0 && char.IsUpper(ch) && char.IsLower(s[i - 1])) sb.Append(' ');
        sb.Append(ch);
    }
    string res = sb.ToString().Trim();
    if (t.TypeId.EndsWith("_Ore") && res.IndexOf("Ice", StringComparison.OrdinalIgnoreCase) < 0)
        res += " Ore";
    else if (t.TypeId.EndsWith("_Ingot"))
        res += " Ingot";
    friendlyCache[key] = res;
    return res;
}

string CleanName(string name)
{
    if (string.IsNullOrEmpty(name)) return "CONTAINER";
    // Strip "(xx.x%)" injected by DUTC Inventory / Isy's IIM
    string s = System.Text.RegularExpressions.Regex.Replace(name, @"\s*\(\d+\.?\d*%\)", "");
    return s.Trim();
}

bool ContainsWord(string text, string word)
{
    int p = text.IndexOf(word, StringComparison.OrdinalIgnoreCase);
    if (p < 0) return false;
    bool leftOk = p == 0 || !char.IsLetterOrDigit(text[p - 1]);
    int end = p + word.Length;
    bool rightOk = end >= text.Length || !char.IsLetterOrDigit(text[end]);
    return leftOk && rightOk;
}

float MeasureW(IMyTextSurface s, string text, float scale)
{
    if (string.IsNullOrEmpty(text)) return 0;
    try
    {
        measureSb.Clear();
        measureSb.Append(text);
        float w = s.MeasureStringInPixels(measureSb, "White", scale).X;
        if (w > 0) return w;
    }
    catch { }
    return text.Length * 13.5f * scale;
}

string TruncPx(IMyTextSurface s, string text, float scale, float maxW)
{
    if (string.IsNullOrEmpty(text) || maxW <= 8f) return "";
    if (MeasureW(s, text, scale) <= maxW) return text;
    int lo = 1, hi = text.Length;
    while (lo < hi)
    {
        int mid = (lo + hi + 1) / 2;
        if (MeasureW(s, text.Substring(0, mid) + "..", scale) <= maxW) lo = mid;
        else hi = mid - 1;
    }
    return lo > 1 ? text.Substring(0, lo).TrimEnd() + ".." : text.Substring(0, 1);
}

int Page(int pages)
{
    if (pages <= 1) return 0;
    double dur = PAGE_SECONDS > 0.5 ? PAGE_SECONDS : 3.0;
    return (int)(simClock / dur) % pages;
}

long BindingKey(long entityId, int surfaceIdx) { return (entityId * 397L) ^ surfaceIdx; }
double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
string BoolStr(bool v) { return v ? "true" : "false"; }

bool TryParseBool(string val, out bool result)
{
    string v = val.Trim().ToLowerInvariant();
    if (v == "true" || v == "1" || v == "yes" || v == "on") { result = true; return true; }
    if (v == "false" || v == "0" || v == "no" || v == "off") { result = false; return true; }
    result = false;
    return false;
}

string FmtVol(double liters)
{
    if (liters >= 1e9) return (liters / 1e9).ToString("0.0") + " GL";
    if (liters >= 1e6) return (liters / 1e6).ToString("0.0") + " ML";
    if (liters >= 1e3) return (liters / 1e3).ToString("0.0") + " kL";
    return Math.Round(liters).ToString("0") + " L";
}

string FmtVolPair(double curL, double maxL)
{
    if (maxL >= 1e9 && curL >= 1e9) return (curL / 1e9).ToString("0.0") + "/" + (maxL / 1e9).ToString("0.0") + " GL";
    if (maxL >= 1e6 && curL >= 1e6) return (curL / 1e6).ToString("0.0") + "/" + (maxL / 1e6).ToString("0.0") + " ML";
    if (maxL >= 1e3 && curL >= 1e3) return (curL / 1e3).ToString("0.0") + "/" + (maxL / 1e3).ToString("0.0") + " kL";
    if (maxL < 1e3 && curL < 1e3) return Math.Round(curL).ToString("0") + "/" + Math.Round(maxL).ToString("0") + " L";
    return FmtVol(curL) + "/" + FmtVol(maxL);
}

string FmtMass(double kg)
{
    if (kg >= 1e6) return (kg / 1e6).ToString("0.0") + " kt";
    if (kg >= 1e3) return (kg / 1e3).ToString("0.0") + " t";
    return Math.Round(kg).ToString("0") + " kg";
}

string FmtNum(double v)
{
    if (v >= 1e6) return (v / 1e6).ToString("0.0") + "M";
    if (v >= 1e4) return (v / 1e3).ToString("0.0") + "k";
    return Math.Round(v).ToString("0");
}

string FmtTime(double sec)
{
    if (sec <= 0 || double.IsNaN(sec) || double.IsInfinity(sec)) return "-";
    if (sec >= 86400)
    {
        int d = (int)(sec / 86400);
        int h = (int)((sec % 86400) / 3600);
        return d + "D " + h + "H";
    }
    if (sec >= 3600)
    {
        int h = (int)(sec / 3600);
        int m = (int)((sec % 3600) / 60);
        return h + "H " + m + "M";
    }
    if (sec >= 60)
    {
        int m = (int)(sec / 60);
        int s = (int)(sec % 60);
        return m + "M " + s + "S";
    }
    return Math.Ceiling(sec).ToString("0") + "S";
}
