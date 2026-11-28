using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using SpaceEngineers.Game.ModAPI.Ingame;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ObjectBuilders.Definitions;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace SePbHarness
{
    // Minimal real-type mocks implementing Space Engineers PB interfaces
    class FakeGrid : IMyCubeGrid
    {
        public Dictionary<Vector3I, FakeSlimBlock> Cells = new Dictionary<Vector3I, FakeSlimBlock>();
        public long EntityId { get; set; }
        public string CustomName { get; set; }
        public string Name { get { return CustomName; } }
        public string DisplayName { get { return CustomName; } }
        public MyCubeSize GridSizeEnum { get { return MyCubeSize.Large; } }
        public float GridSize { get { return 2.5f; } }
        public bool IsStatic { get { return true; } }
        public Vector3I Min { get; set; }
        public Vector3I Max { get; set; }
        public bool Closed { get { return false; } }
        public bool HasInventory { get { return false; } }
        public int InventoryCount { get { return 0; } }
        public Vector3 LinearVelocity { get { return Vector3.Zero; } }
        public float Speed { get { return 0f; } }
        public VRage.Game.Components.Interfaces.IMyEntityComponentContainer Components { get; private set; }
        public BoundingBoxD WorldAABB { get { return default(BoundingBoxD); } }
        public BoundingBoxD WorldAABBHr { get { return default(BoundingBoxD); } }
        public MatrixD WorldMatrix { get { return MatrixD.Identity; } }
        public BoundingSphereD WorldVolume { get { return default(BoundingSphereD); } }
        public BoundingSphereD WorldVolumeHr { get { return default(BoundingSphereD); } }

        public FakeGrid(long id) { EntityId = id; CustomName = "Grid_" + id; Components = new MyEntityComponentContainer(null); }

        public void Place(FakeBlock b)
        {
            b.CubeGrid = this;
            var slim = new FakeSlimBlock(b);
            for (int x = b.Min.X; x <= b.Max.X; x++)
            for (int y = b.Min.Y; y <= b.Max.Y; y++)
            for (int z = b.Min.Z; z <= b.Max.Z; z++)
                Cells[new Vector3I(x, y, z)] = slim;
        }

        public bool CubeExists(Vector3I pos) { return Cells.ContainsKey(pos); }
        public IMySlimBlock GetCubeBlock(Vector3I pos) { FakeSlimBlock s; return Cells.TryGetValue(pos, out s) ? s : null; }
        public Vector3D GridIntegerToWorld(Vector3I gridCoords) { return (Vector3D)gridCoords * 2.5; }
        public Vector3I WorldToGridInteger(Vector3D coords) { return Vector3I.Round(coords / 2.5); }
        public bool IsSameConstructAs(IMyCubeGrid other) { return other == this; }
        public Vector3D GetPosition() { return Vector3D.Zero; }
        public IMyInventory GetInventory() { return null; }
        public IMyInventory GetInventory(int index) { return null; }
    }

    class FakeSlimBlock : IMySlimBlock
    {
        public IMyCubeBlock FatBlock { get; private set; }
        public FakeSlimBlock(IMyCubeBlock b) { FatBlock = b; }
        public VRage.ObjectBuilders.SerializableDefinitionId BlockDefinition { get { return FatBlock.BlockDefinition; } }
        public float AccumulatedDamage { get { return 0f; } }
        public bool IsFullyDismounted { get { return false; } }
        public long OwnerId { get { return 0; } }
        public float BuildIntegrity { get { return 100f; } }
        public float BuildLevelRatio { get { return 1f; } }
        public float CurrentDamage { get { return 0f; } }
        public float DamageRatio { get { return 1f; } }
        public bool HasDeformation { get { return false; } }
        public bool IsDestroyed { get { return false; } }
        public bool IsFullIntegrity { get { return true; } }
        public bool IsReplenished { get { return false; } }
        public float Mass { get { return 100f; } }
        public float MaxDeformation { get { return 0f; } }
        public float MaxIntegrity { get { return 100f; } }
        public Vector3I Position { get { return FatBlock.Position; } }
        public bool ShowParts { get { return false; } }
        public bool StockpileAllocated { get { return false; } }
        public bool StockpileEmpty { get { return true; } }
        public Vector3 ColorMaskHSV { get { return Vector3.Zero; } }
        public MyStringHash SkinSubtypeId { get { return MyStringHash.NullOrEmpty; } }
        public IMyCubeGrid CubeGrid { get { return FatBlock.CubeGrid; } }
        public void GetMissingComponents(Dictionary<string, int> addToDictionary) { }
    }

    class FakeInventory : IMyInventory
    {
        public List<MyInventoryItem> Items = new List<MyInventoryItem>();
        public MyFixedPoint CurrentMass { get; set; }
        public MyFixedPoint MaxVolume { get; set; }
        public MyFixedPoint CurrentVolume { get; set; }
        public IMyEntity Owner { get; set; }
        public bool IsFull { get { return CurrentVolume >= MaxVolume; } }
        public int ItemCount { get { return Items.Count; } }
        public float VolumeFillFactor { get { return MaxVolume > 0 ? (float)CurrentVolume / (float)MaxVolume : 0f; } }
        public bool CanPutItems { get { return true; } }

        public FakeInventory(double curM3, double maxM3, double massKg, bool infinite = false)
        {
            CurrentVolume = (MyFixedPoint)curM3;
            MaxVolume = infinite ? MyFixedPoint.MaxValue : (MyFixedPoint)maxM3;
            CurrentMass = (MyFixedPoint)massKg;
        }

        public void AddItem(MyItemType t, double amount)
        {
            Items.Add(new MyInventoryItem(t, (uint)(Items.Count + 1), (MyFixedPoint)amount));
        }

        public bool CanItemsBeAdded(MyFixedPoint amount, MyItemType itemType) { return true; }
        public bool CanTransferItemTo(IMyInventory otherInventory, MyItemType itemType) { return true; }
        public bool ContainItems(MyFixedPoint amount, MyItemType itemType) { return GetItemAmount(itemType) >= amount; }
        public MyInventoryItem? FindItem(MyItemType itemType) { return null; }
        public void GetAcceptedItems(List<MyItemType> itemsTypes, Func<MyItemType, bool> filter = null) { }
        public MyFixedPoint GetItemAmount(MyItemType itemType)
        {
            MyFixedPoint s = 0;
            for (int i = 0; i < Items.Count; i++) if (Items[i].Type.Equals(itemType)) s += Items[i].Amount;
            return s;
        }
        public MyInventoryItem? GetItemAt(int index) { return index >= 0 && index < Items.Count ? (MyInventoryItem?)Items[index] : null; }
        public MyInventoryItem? GetItemByID(uint id) { return null; }
        public void GetItems(List<MyInventoryItem> items, Func<MyInventoryItem, bool> filter = null)
        {
            for (int i = 0; i < Items.Count; i++)
                if (filter == null || filter(Items[i])) items.Add(Items[i]);
        }
        public bool IsConnectedTo(IMyInventory otherInventory) { return true; }
        public bool IsItemAt(int position) { return position >= 0 && position < Items.Count; }
        public bool TransferItemFrom(IMyInventory sourceInventory, MyInventoryItem item, MyFixedPoint? amount = null) { return false; }
        public bool TransferItemFrom(IMyInventory sourceInventory, int sourceItemIndex, int? targetItemIndex = null, bool? stackIfPossible = null, MyFixedPoint? amount = null) { return false; }
        public bool TransferItemTo(IMyInventory dst, MyInventoryItem item, MyFixedPoint? amount = null) { return false; }
        public bool TransferItemTo(IMyInventory dst, int sourceItemIndex, int? targetItemIndex = null, bool? stackIfPossible = null, MyFixedPoint? amount = null) { return false; }
    }

    class FakeSurface : IMyTextSurface
    {
        public List<MySprite> LastFrameSprites = new List<MySprite>();
        public List<string> SelectedImages = new List<string>();
        public int DrawCount = 0;
        public string Name { get { return "Surface"; } }
        public string DisplayName { get { return "Surface"; } }
        public float FontSize { get; set; }
        public Color FontColor { get; set; }
        public Color BackgroundColor { get; set; }
        public byte BackgroundAlpha { get; set; }
        public float ChangeInterval { get; set; }
        public string Font { get; set; }
        public TextAlignment Alignment { get; set; }
        public string Script { get; set; }
        public ContentType ContentType { get; set; }
        public Vector2 SurfaceSize { get; set; }
        public Vector2 TextureSize { get; set; }
        public bool PreserveAspectRatio { get; set; }
        public float TextPadding { get; set; }
        public Color ScriptBackgroundColor { get; set; }
        public Color ScriptForegroundColor { get; set; }
        public string CurrentlyShownImage { get { return null; } }
        public string CurrentlyShownText { get; set; }

        public FakeSurface(float surfW, float surfH, float texW = 512f, float texH = 512f)
        {
            SurfaceSize = new Vector2(surfW, surfH);
            TextureSize = new Vector2(texW, texH);
            Font = "White";
            FontSize = 1f;
        }

        public MySpriteDrawFrame DrawFrame()
        {
            return new MySpriteDrawFrame(frame =>
            {
                LastFrameSprites.Clear();
                frame.AddToList(LastFrameSprites);
                DrawCount++;
            });
        }

        public Vector2 MeasureStringInPixels(StringBuilder text, string font, float scale)
        {
            return new Vector2(text.Length * 13.5f * scale, 28.8f * scale);
        }
        public Vector2 MeasureStringInPixels(string text, string font, float scale)
        {
            return new Vector2((text != null ? text.Length : 0) * 13.5f * scale, 28.8f * scale);
        }

        public void AddImageToSelection(string id, bool checkExistence = false) { }
        public void AddImagesToSelection(List<string> ids, bool checkExistence = false) { }
        public void ClearImagesFromSelection() { }
        public void GetFonts(List<string> fonts) { }
        public void GetScripts(List<string> scripts) { }
        public void GetSelectedImages(List<string> output) { output.AddRange(SelectedImages); }
        public void GetSprites(List<string> sprites) { }
        public string GetText() { return CurrentlyShownText ?? ""; }
        public void ReadText(StringBuilder buffer, bool append = false) { }
        public void RemoveImageFromSelection(string id, bool removeDuplicates = false) { }
        public void RemoveImagesFromSelection(List<string> ids, bool removeDuplicates = false) { }
        public bool WriteText(string value, bool append = false) { CurrentlyShownText = value; return true; }
        public bool WriteText(StringBuilder value, bool append = false) { CurrentlyShownText = value.ToString(); return true; }
    }

    class FakeBlock : IMyTerminalBlock
    {
        static long _nextId = 1000;
        public long EntityId { get; set; }
        public string CustomName { get; set; }
        public string CustomNameWithFaction { get { return CustomName; } }
        public string CustomData { get; set; }
        public string CustomInfo { get { return ""; } }
        public string DetailedInfo { get { return ""; } }
        public bool ShowInInventory { get; set; }
        public bool ShowInTerminal { get; set; }
        public bool ShowInToolbarConfig { get; set; }
        public bool ShowOnHUD { get; set; }
        public IMyCubeGrid CubeGrid { get; set; }
        public Vector3I Min { get; set; }
        public Vector3I Max { get; set; }
        public Vector3I Position { get { return (Min + Max) / 2; } }
        public MyBlockOrientation Orientation { get; set; }
        public VRage.ObjectBuilders.SerializableDefinitionId BlockDefinition { get; set; }
        public bool IsBeingHacked { get { return false; } }
        public bool IsFunctional { get; set; }
        public bool IsWorking { get { return IsFunctional; } }
        public bool Closed { get; set; }
        public float Mass { get { return 100f; } }
        public long OwnerId { get { return 0; } }
        public string DisplayNameText { get { return CustomName; } }
        public string Name { get { return CustomName; } }
        public string DisplayName { get { return CustomName; } }
        public string DefinitionDisplayNameText { get { return BlockDefinition.SubtypeName; } }
        public float DisassembleRatio { get { return 1f; } }
        public int NumberInGrid { get { return 1; } }
        public VRage.Game.Components.Interfaces.IMyEntityComponentContainer Components { get; protected set; }
        public List<FakeInventory> Inventories = new List<FakeInventory>();
        public bool HasInventory { get { return Inventories.Count > 0; } }
        public int InventoryCount { get { return Inventories.Count; } }
        public BoundingBoxD WorldAABB { get { return default(BoundingBoxD); } }
        public BoundingBoxD WorldAABBHr { get { return default(BoundingBoxD); } }
        public MatrixD WorldMatrix { get { return MatrixD.Identity; } }
        public BoundingSphereD WorldVolume { get { return default(BoundingSphereD); } }
        public BoundingSphereD WorldVolumeHr { get { return default(BoundingSphereD); } }

        public FakeBlock(string name, Vector3I min, Vector3I max, string typeId, string subtypeId)
        {
            EntityId = _nextId++;
            CustomName = name;
            CustomData = "";
            Min = min;
            Max = max;
            Orientation = new MyBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Up);
            BlockDefinition = new SerializableDefinitionId { TypeIdString = typeId, SubtypeName = subtypeId };
            IsFunctional = true;
            Components = new MyEntityComponentContainer(null);
        }

        public bool IsSameConstructAs(IMyTerminalBlock other) { return other != null && other.CubeGrid == CubeGrid; }
        public IMyInventory GetInventory() { return Inventories.Count > 0 ? Inventories[0] : null; }
        public IMyInventory GetInventory(int index) { return index >= 0 && index < Inventories.Count ? Inventories[index] : null; }
        public Vector3D GetPosition() { return Vector3D.Zero; }
        public void GetActions(List<ITerminalAction> resultList, Func<ITerminalAction, bool> collect = null) { }
        public void SearchActionsOfName(string name, List<ITerminalAction> resultList, Func<ITerminalAction, bool> collect = null) { }
        public ITerminalAction GetActionWithName(string name) { return null; }
        public ITerminalProperty GetProperty(string id) { return null; }
        public void GetProperties(List<ITerminalProperty> resultList, Func<ITerminalProperty, bool> collect = null) { }
        public void ApplyAction(string actionName) { }
        public void ApplyAction(string actionName, List<TerminalActionParameter> parameters) { }
        public bool HasAction(string actionName) { return false; }
        public bool HasLocalPlayerAccess() { return true; }
        public bool HasPlayerAccess(long playerId) { return true; }
        public bool HasPlayerAccess(long playerId, MyRelationsBetweenPlayerAndBlock defaultNoUser) { return true; }
        public bool HasNobodySafeAccessToBlock() { return true; }
        public bool HasNobodyPlayerAccessToBlock() { return true; }
        public bool HasPlayerAccessWithNobodyCheck(long playerId, bool onlyNoFaction = false) { return true; }
        public MyRelationsBetweenPlayerAndBlock GetPlayerRelationToOwner() { return MyRelationsBetweenPlayerAndBlock.Owner; }
        public MyRelationsBetweenPlayerAndBlock GetUserRelationToOwner(long playerId, MyRelationsBetweenPlayerAndBlock defaultNoUser) { return MyRelationsBetweenPlayerAndBlock.Owner; }
        public string GetOwnerFactionTag() { return "DUTC"; }
        public void SetCustomName(string text) { CustomName = text; }
        public void SetCustomName(StringBuilder text) { CustomName = text.ToString(); }
        public void UpdateIsWorking() { }
        public void UpdateVisual() { }
    }

    class FakeCargo : FakeBlock, IMyCargoContainer
    {
        public FakeCargo(string name, Vector3I min, Vector3I max, FakeInventory inv)
            : base(name, min, max, "MyObjectBuilder_CargoContainer", "LargeBlockLargeContainer")
        {
            Inventories.Add(inv);
        }
    }

    class FakeGasTank : FakeBlock, IMyGasTank
    {
        public bool Enabled { get; set; }
        public bool AutoRefillBottles { get; set; }
        public float Capacity { get; set; }
        public double FilledRatio { get; set; }
        public bool Stockpile { get; set; }
        public bool UseConveyorSystem { get; set; }

        public FakeGasTank(string name, Vector3I min, Vector3I max, string subtype, float capacityL, double fillRatio, FakeInventory bottleInv = null)
            : base(name, min, max, "MyObjectBuilder_OxygenTank", subtype)
        {
            Enabled = true;
            Capacity = capacityL;
            FilledRatio = fillRatio;
            if (bottleInv != null) Inventories.Add(bottleInv);
        }

        public void RefillBottles() { }
        public void RequestEnable(bool enable) { Enabled = enable; }
    }

    class FakeLcd : FakeBlock, IMyTextPanel
    {
        public FakeSurface Surface;
        public bool Enabled { get; set; }
        public bool UseLargeFont { get; set; }
        public int SurfaceCount { get { return 1; } }
        public bool UseGenericLcd { get { return true; } }

        public FakeLcd(string name, Vector3I min, Vector3I max, FakeSurface surface)
            : base(name, min, max, "MyObjectBuilder_TextPanel", "LargeLCDPanel")
        {
            Enabled = true;
            Surface = surface;
        }

        public IMyTextSurface GetSurface(int index) { return index == 0 ? Surface : null; }
        public void RequestEnable(bool enable) { Enabled = enable; }

        // IMyTextPanel legacy + IMyTextSurface forwarding
        public string CurrentlyShownImage { get { return Surface.CurrentlyShownImage; } }
        public string CurrentlyShownText { get { return Surface.CurrentlyShownText; } }
        public float FontSize { get { return Surface.FontSize; } set { Surface.FontSize = value; } }
        public Color FontColor { get { return Surface.FontColor; } set { Surface.FontColor = value; } }
        public Color BackgroundColor { get { return Surface.BackgroundColor; } set { Surface.BackgroundColor = value; } }
        public byte BackgroundAlpha { get { return Surface.BackgroundAlpha; } set { Surface.BackgroundAlpha = value; } }
        public float ChangeInterval { get { return Surface.ChangeInterval; } set { Surface.ChangeInterval = value; } }
        public string Font { get { return Surface.Font; } set { Surface.Font = value; } }
        public TextAlignment Alignment { get { return Surface.Alignment; } set { Surface.Alignment = value; } }
        public string Script { get { return Surface.Script; } set { Surface.Script = value; } }
        public ContentType ContentType { get { return Surface.ContentType; } set { Surface.ContentType = value; } }
        public Vector2 SurfaceSize { get { return Surface.SurfaceSize; } }
        public Vector2 TextureSize { get { return Surface.TextureSize; } }
        public bool PreserveAspectRatio { get { return Surface.PreserveAspectRatio; } set { Surface.PreserveAspectRatio = value; } }
        public float TextPadding { get { return Surface.TextPadding; } set { Surface.TextPadding = value; } }
        public Color ScriptBackgroundColor { get { return Surface.ScriptBackgroundColor; } set { Surface.ScriptBackgroundColor = value; } }
        public Color ScriptForegroundColor { get { return Surface.ScriptForegroundColor; } set { Surface.ScriptForegroundColor = value; } }
        public ShowTextOnScreenFlag ShowOnScreen { get { return ShowTextOnScreenFlag.PUBLIC; } }
        public bool ShowText { get { return true; } }
        public MySpriteDrawFrame DrawFrame() { return Surface.DrawFrame(); }
        public Vector2 MeasureStringInPixels(StringBuilder text, string font, float scale) { return Surface.MeasureStringInPixels(text, font, scale); }
        public Vector2 MeasureStringInPixels(string text, string font, float scale) { return Surface.MeasureStringInPixels(text, font, scale); }
        public void AddImageToSelection(string id, bool checkExistence = false) { }
        public void AddImagesToSelection(List<string> ids, bool checkExistence = false) { }
        public void ClearImagesFromSelection() { }
        public void GetFonts(List<string> fonts) { }
        public void GetScripts(List<string> scripts) { }
        public void GetSelectedImages(List<string> output) { Surface.GetSelectedImages(output); }
        public void GetSprites(List<string> sprites) { }
        public string GetText() { return Surface.GetText(); }
        public void ReadText(StringBuilder buffer, bool append = false) { }
        public void RemoveImageFromSelection(string id, bool removeDuplicates = false) { }
        public void RemoveImagesFromSelection(List<string> ids, bool removeDuplicates = false) { }
        public bool WriteText(string value, bool append = false) { return Surface.WriteText(value, append); }
        public bool WriteText(StringBuilder value, bool append = false) { return Surface.WriteText(value, append); }
        public string GetPrivateText() { return ""; }
        public string GetPrivateTitle() { return ""; }
        public string GetPublicText() { return Surface.GetText(); }
        public string GetPublicTitle() { return ""; }
        public void ReadPublicText(StringBuilder buffer, bool append = false) { }
        public void SetShowOnScreen(ShowTextOnScreenFlag set) { }
        public void ShowPrivateTextOnScreen() { }
        public void ShowPublicTextOnScreen() { }
        public void ShowTextureOnScreen() { }
        public bool WritePrivateText(string value, bool append = false) { return true; }
        public bool WritePrivateTitle(string value, bool append = false) { return true; }
        public bool WritePublicText(string value, bool append = false) { return Surface.WriteText(value, append); }
        public bool WritePublicText(StringBuilder value, bool append = false) { return Surface.WriteText(value, append); }
        public bool WritePublicTitle(string value, bool append = false) { return true; }
    }

    class FakeMultiSurface : FakeBlock, IMyTextSurfaceProvider
    {
        public FakeSurface[] Surfaces;
        public int SurfaceCount { get { return Surfaces.Length; } }
        public bool UseGenericLcd { get { return true; } }
        public FakeMultiSurface(string name, Vector3I min, Vector3I max, FakeSurface[] surfaces)
            : base(name, min, max, "MyObjectBuilder_Cockpit", "LargeBlockCockpit")
        {
            Surfaces = surfaces;
        }
        public IMyTextSurface GetSurface(int index) { return index >= 0 && index < Surfaces.Length ? Surfaces[index] : null; }
    }

    class FakePb : FakeBlock, IMyProgrammableBlock
    {
        public FakeSurface Screen = new FakeSurface(512f, 320f, 512f, 512f);
        public bool Enabled { get; set; }
        public bool IsRunning { get { return true; } }
        public string TerminalRunArgument { get { return ""; } }
        public int SurfaceCount { get { return 1; } }
        public bool UseGenericLcd { get { return true; } }

        public FakePb(string name, Vector3I pos) : base(name, pos, pos, "MyObjectBuilder_MyProgrammableBlock", "LargeProgrammableBlock") { Enabled = true; }
        public IMyTextSurface GetSurface(int index) { return index == 0 ? Screen : null; }
        public void RequestEnable(bool enable) { Enabled = enable; }
        public bool TryRun(string argument) { return true; }
    }

    class FakeRuntime : IMyGridProgramRuntimeInfo
    {
        public TimeSpan TimeSinceLastRun { get; set; }
        public double LastRunTimeMs { get { return 0.12; } }
        public int MaxInstructionCount { get { return 50000; } }
        public int CurrentInstructionCount { get { return 1500; } }
        public int MaxCallChainDepth { get { return 1000; } }
        public int CurrentCallChainDepth { get { return 10; } }
        public UpdateFrequency UpdateFrequency { get; set; }
        public long LifetimeTicks { get { return 0; } }
    }

    class FakeGts : IMyGridTerminalSystem
    {
        public List<IMyTerminalBlock> Blocks = new List<IMyTerminalBlock>();
        public void GetBlocks(List<IMyTerminalBlock> blocks) { blocks.Clear(); blocks.AddRange(Blocks); }
        public void GetBlockGroups(List<IMyBlockGroup> blockGroups, Func<IMyBlockGroup, bool> collect = null) { blockGroups.Clear(); }
        public void GetBlocksOfType<T>(List<IMyTerminalBlock> blocks, Func<IMyTerminalBlock, bool> collect = null) where T : class
        {
            blocks.Clear();
            foreach (var b in Blocks)
                if (b is T && (collect == null || collect(b))) blocks.Add(b);
        }
        public void GetBlocksOfType<T>(List<T> blocks, Func<T, bool> collect = null) where T : class
        {
            blocks.Clear();
            foreach (var b in Blocks)
            {
                var t = b as T;
                if (t != null && (collect == null || collect(t))) blocks.Add(t);
            }
        }
        public void SearchBlocksOfName(string name, List<IMyTerminalBlock> blocks, Func<IMyTerminalBlock, bool> collect = null) { blocks.Clear(); }
        public IMyTerminalBlock GetBlockWithName(string name) { return Blocks.FirstOrDefault(b => b.CustomName == name); }
        public IMyBlockGroup GetBlockGroupWithName(string name) { return null; }
        public IMyTerminalBlock GetBlockWithId(long id) { return Blocks.FirstOrDefault(b => b.EntityId == id); }
        public bool CanAccess(IMyTerminalBlock block, MyTerminalAccessScope scope = MyTerminalAccessScope.All) { return true; }
        public bool CanAccess(IMyCubeGrid grid, MyTerminalAccessScope scope = MyTerminalAccessScope.All) { return true; }
    }

    static class TestMain
    {
        static int passed = 0, failed = 0;

        static void Assert(bool cond, string name)
        {
            if (cond) { passed++; Console.WriteLine("[PASS] " + name); }
            else { failed++; Console.WriteLine("[FAIL] " + name); }
        }

        static bool HasText(FakeSurface s, string needle)
        {
            return s.LastFrameSprites.Any(sp => sp.Type == SpriteType.TEXT && sp.Data != null && sp.Data.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        static bool AllSpritesInBounds(FakeSurface s, out string reason)
        {
            if (s.LastFrameSprites.Count == 0) { reason = "0 sprites rendered"; return false; }
            Vector2 off = (s.TextureSize - s.SurfaceSize) * 0.5f;
            float minX = off.X - 4f, maxX = off.X + s.SurfaceSize.X + 4f;
            float minY = off.Y - 4f, maxY = off.Y + s.SurfaceSize.Y + 4f;
            foreach (var sp in s.LastFrameSprites)
            {
                if (!sp.Position.HasValue) continue;
                var p = sp.Position.Value;
                if (float.IsNaN(p.X) || float.IsNaN(p.Y) || float.IsInfinity(p.X) || float.IsInfinity(p.Y))
                { reason = "NaN/Inf sprite pos"; return false; }
                if (p.X < minX || p.X > maxX || p.Y < minY || p.Y > maxY)
                { reason = "Out of bounds (" + p.X.ToString("0.0") + "," + p.Y.ToString("0.0") + ") data=" + sp.Data; return false; }
            }
            reason = "OK";
            return true;
        }

        public static int Main()
        {
            string bin64 = @"c:\Program Files (x86)\Steam\steamapps\common\SpaceEngineers\Bin64";
            AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
            {
                string dll = System.IO.Path.Combine(bin64, new System.Reflection.AssemblyName(args.Name).Name + ".dll");
                return System.IO.File.Exists(dll) ? System.Reflection.Assembly.LoadFrom(dll) : null;
            };
            return RunAll();
        }

        static int RunAll()
        {
            var grid = new FakeGrid(1);
            var gts = new FakeGts();
            var pbBlock = new FakePb("PB Cargo Bars", new Vector3I(50, 0, 0));
            grid.Place(pbBlock);
            gts.Blocks.Add(pbBlock);

            // 1. 3x3x3 Large Cargo Container (Components) with 12 items + Corner LCD (512x86) on front face
            //    PLUS a small generic block beside the LCD to prove mounting-face priority wins!
            var cargoInv = new FakeInventory(142.5, 421.9, 84200);
            cargoInv.AddItem(MyItemType.MakeComponent("SteelPlate"), 14200);
            cargoInv.AddItem(MyItemType.MakeComponent("InteriorPlate"), 6100);
            cargoInv.AddItem(MyItemType.MakeComponent("Construction"), 4800);
            cargoInv.AddItem(MyItemType.MakeIngot("Stone"), 5000);
            cargoInv.AddItem(MyItemType.MakeOre("Iron"), 24000);
            cargoInv.AddItem(MyItemType.MakeComponent("Motor"), 1200);
            cargoInv.AddItem(MyItemType.MakeComponent("MetalGrid"), 2900);
            cargoInv.AddItem(MyItemType.MakeComponent("Girder"), 890);
            cargoInv.AddItem(MyItemType.MakeComponent("Computer"), 3200);
            cargoInv.AddItem(MyItemType.MakeComponent("Display"), 410);
            var cargo3x3 = new FakeCargo("Large Cargo Components (33.8%)", new Vector3I(0, 0, 0), new Vector3I(2, 2, 2), cargoInv);
            grid.Place(cargo3x3); gts.Blocks.Add(cargo3x3);

            // Decoy inventory block sitting to the LEFT of the corner LCD
            var decoyBlock = new FakeBlock("Decoy Connector", new Vector3I(0, 1, 3), new Vector3I(0, 1, 3), "MyObjectBuilder_ShipConnector", "Connector");
            decoyBlock.Inventories.Add(new FakeInventory(1, 10, 50));
            grid.Place(decoyBlock); gts.Blocks.Add(decoyBlock);

            // Corner LCD at (1,1,3) facing +Z (Forward = Backward -> local Backward = -Z -> hits (1,1,2) = cargo3x3!)
            var cornerSurf = new FakeSurface(512f, 86f, 512f, 512f);
            var cornerLcd = new FakeLcd("Corner LCD [CARGO]", new Vector3I(1, 1, 3), new Vector3I(1, 1, 3), cornerSurf);
            cornerLcd.Orientation = new MyBlockOrientation(Base6Directions.Direction.Backward, Base6Directions.Direction.Up);
            grid.Place(cornerLcd); gts.Blocks.Add(cornerLcd);

            // Square LCD (512x512) mounted on +X face of cargo3x3 at (3,1,1) facing +X (local Backward = -X -> hits (2,1,1))
            var sqSurf = new FakeSurface(512f, 512f, 512f, 512f);
            var sqLcd = new FakeLcd("Square LCD [Cargobar]", new Vector3I(3, 1, 1), new Vector3I(3, 1, 1), sqSurf);
            sqLcd.Orientation = new MyBlockOrientation(Base6Directions.Direction.Right, Base6Directions.Direction.Up);
            grid.Place(sqLcd); gts.Blocks.Add(sqLcd);

            // 2. 5x5x5 Modded Silo (distance from LCD to pivot > 3, would fail Isy's <=3!)
            var siloInv = new FakeInventory(950, 1000, 500000);
            siloInv.AddItem(MyItemType.MakeOre("Ice"), 180000);
            var silo5x5 = new FakeCargo("Modded Ice Silo", new Vector3I(10, 0, 0), new Vector3I(14, 4, 4), siloInv);
            grid.Place(silo5x5); gts.Blocks.Add(silo5x5);

            var siloSurf = new FakeSurface(512f, 256f, 512f, 512f);
            var siloLcd = new FakeLcd("Wide Silo [DUTC-BAR]", new Vector3I(12, 2, 5), new Vector3I(12, 2, 5), siloSurf);
            siloLcd.Orientation = new MyBlockOrientation(Base6Directions.Direction.Backward, Base6Directions.Direction.Up);
            grid.Place(siloLcd); gts.Blocks.Add(siloLcd);

            // 3. Hydrogen Tank (3x3x3) with Wide LCD + Square LCD + Flow/ETA test
            var h2Tank = new FakeGasTank("Main Hydrogen Tank", new Vector3I(20, 0, 0), new Vector3I(22, 2, 2), "LargeHydrogenTank", 15000000f, 0.50);
            h2Tank.Stockpile = true;
            h2Tank.AutoRefillBottles = true;
            grid.Place(h2Tank); gts.Blocks.Add(h2Tank);

            var h2SqSurf = new FakeSurface(512f, 512f, 512f, 512f);
            var h2SqLcd = new FakeLcd("Tank LCD [CARGO]", new Vector3I(21, 3, 1), new Vector3I(21, 3, 1), h2SqSurf); // mounted on top -> Down hits (21,2,1)!
            grid.Place(h2SqLcd); gts.Blocks.Add(h2SqLcd);

            // 4. Unbound LCD (floating in space) + Remote blockName= override LCD
            var unboundSurf = new FakeSurface(512f, 512f, 512f, 512f);
            var unboundLcd = new FakeLcd("Lonely LCD [CARGO]", new Vector3I(40, 10, 0), new Vector3I(40, 10, 0), unboundSurf);
            grid.Place(unboundLcd); gts.Blocks.Add(unboundLcd);

            var remoteSurf = new FakeSurface(512f, 512f, 512f, 512f);
            var remoteLcd = new FakeLcd("Remote LCD [CARGO]", new Vector3I(42, 10, 0), new Vector3I(42, 10, 0), remoteSurf);
            remoteLcd.CustomData = "blockName=Large Cargo Components\nfilter=!Gravel,Plate\nnote=CUSTOM NOTE\ncontentSort=count\n";
            grid.Place(remoteLcd); gts.Blocks.Add(remoteLcd);

            // 5. Multi-surface Cockpit with [CARGO:1] bound via @1 section
            var cockpitSurfs = new[] { new FakeSurface(512f, 512f), new FakeSurface(512f, 256f) };
            var cockpit = new FakeMultiSurface("Control Seat [CARGO:1]", new Vector3I(23, 1, 1), new Vector3I(23, 1, 1), cockpitSurfs); // touches h2Tank at (22,1,1)!
            cockpit.Orientation = new MyBlockOrientation(Base6Directions.Direction.Right, Base6Directions.Direction.Up);
            grid.Place(cockpit); gts.Blocks.Add(cockpit);

            // 6. Creative / Infinite Inventory Container
            var infInv = new FakeInventory(50, 0, 12000, infinite: true);
            var infCargo = new FakeCargo("Creative Box", new Vector3I(30, 0, 0), new Vector3I(30, 0, 0), infInv);
            grid.Place(infCargo); gts.Blocks.Add(infCargo);
            var infSurf = new FakeSurface(512f, 86f, 512f, 512f);
            var infLcd = new FakeLcd("Inf LCD [CARGO]", new Vector3I(30, 1, 0), new Vector3I(30, 1, 0), infSurf);
            grid.Place(infLcd); gts.Blocks.Add(infLcd);

            // 7. Small Grid Corner LCD Flat Bottom (SmallBlockCorner_LCD_Flat_2, 512x204.8 on 512x256, UNTAGGED auto-discover, mounted via Front!)
            var flatBotSurf = new FakeSurface(512f, 204.8f, 512f, 256f);
            var flatBotLcd = new FakeLcd("Corner LCD Flat Bottom", new Vector3I(1, 0, -1), new Vector3I(1, 0, -1), flatBotSurf);
            flatBotLcd.BlockDefinition = new SerializableDefinitionId { TypeIdString = "MyObjectBuilder_TextPanel", SubtypeName = "SmallBlockCorner_LCD_Flat_2" };
            flatBotLcd.Orientation = new MyBlockOrientation(Base6Directions.Direction.Backward, Base6Directions.Direction.Up); // local Forward = +Z -> hits cargo3x3 at (1,0,0)!
            grid.Place(flatBotLcd); gts.Blocks.Add(flatBotLcd);

            // 8. Untagged LCD with existing user text mounted on cargo3x3 -> MUST NOT be hijacked by auto-attach!
            var signSurf = new FakeSurface(512f, 512f, 512f, 512f);
            signSurf.ContentType = ContentType.TEXT_AND_IMAGE;
            signSurf.CurrentlyShownText = "DO NOT OVERWRITE";
            var signLcd = new FakeLcd("Wall Sign", new Vector3I(1, 2, -1), new Vector3I(1, 2, -1), signSurf);
            grid.Place(signLcd); gts.Blocks.Add(signLcd);

            // 9. Untagged LCD with selected image ("Danger") and empty text mounted on h2Tank -> MUST NOT be hijacked!
            var dangerSurf = new FakeSurface(512f, 512f, 512f, 512f);
            dangerSurf.ContentType = ContentType.TEXT_AND_IMAGE;
            dangerSurf.SelectedImages.Add("Danger");
            var dangerLcd = new FakeLcd("Text panel Danger", new Vector3I(21, 1, 3), new Vector3I(21, 1, 3), dangerSurf);
            grid.Place(dangerLcd); gts.Blocks.Add(dangerLcd);

            // Instantiate Program the same way SE's PB host does (inject runtime/GTS before invoking Program())
            var rt = new FakeRuntime { TimeSinceLastRun = TimeSpan.FromSeconds(0.5) };
            string lastEcho = "";
            var prog = (Program)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Program));
            prog.SetupTestHarness(gts, pbBlock, rt, s => lastEcho = s);
            typeof(Program).GetConstructor(Type.EmptyTypes).Invoke(prog, null);

            // Tick 1 & 2: initial scan & draw (9 bound LCDs -> 2 ticks at LCDS_PER_TICK=8)
            prog.Main("", UpdateType.Update10);
            prog.Main("", UpdateType.Update10);

            Assert(rt.UpdateFrequency == UpdateFrequency.Update10, "Constructor sets UpdateFrequency.Update10");
            Assert(cornerLcd.CustomData.Contains("showContents="), "Empty CustomData auto-seeded cleanly");
            Assert(remoteLcd.CustomData.Contains("note=CUSTOM NOTE"), "User CustomData preserved non-destructively");

            // Verify Corner LCD bound to 3x3x3 Cargo (NOT Decoy Connector) & stripped (33.8%) from title
            Assert(HasText(cornerSurf, "LARGE CARGO") && !HasText(cornerSurf, "(33.8%)") && !HasText(cornerSurf, "DECOY"), "Corner LCD bound to 3x3x3 cargo on mounting face and stripped (%)");
            Assert(HasText(cornerSurf, "33.8%"), "Corner LCD shows accurate fill percentage");
            Assert(HasText(cornerSurf, "142.5/421.9 kL"), "Corner LCD shows compact same-unit volume");

            // Verify Square LCD drop-in [Cargobar] tag & friendly names ("Steel Plate" on page 1, "Gravel" on page 2)
            Assert(HasText(sqSurf, "Steel Plate") && HasText(sqSurf, "PAGE 1/2"), "Square LCD renders page 1 friendly names and page counter");
            // Advance clock by 3.5s so auto-paging advances to Page 2 where low-volume Gravel lives
            rt.TimeSinceLastRun = TimeSpan.FromSeconds(3.5);
            prog.Main("", UpdateType.Update10);
            Assert(HasText(sqSurf, "Gravel") && HasText(sqSurf, "PAGE 2/2"), "Square LCD auto-pages to Page 2 showing Gravel for Stone Ingot");
            rt.TimeSinceLastRun = TimeSpan.FromSeconds(0.5);

            // Verify 5x5x5 Modded Silo bound cleanly on Wide LCD
            Assert(HasText(siloSurf, "MODDED ICE SILO") && HasText(siloSurf, "95.0%"), "5x5x5 modded silo detected via exact cell adjacency on Wide LCD");

            // Verify H2 Tank bound via Down face + Stockpile badge
            Assert(HasText(h2SqSurf, "MAIN HYDROGEN TANK") && HasText(h2SqSurf, "HYDROGEN") && HasText(h2SqSurf, "STOCKPILE"), "H2 Tank bound via Down face with gas type and STOCKPILE status");

            // Simulate 2 seconds passing with H2 Tank draining 1% (150 kL -> -75 kL/s)
            rt.TimeSinceLastRun = TimeSpan.FromSeconds(2.0);
            h2Tank.FilledRatio = 0.49;
            prog.Main("", UpdateType.Update10);
            Assert(HasText(h2SqSurf, "-75.0 kL/s") && HasText(h2SqSurf, "EMPTY IN"), "Gas tank live drain rate and ETA computed accurately");

            // Simulate filling (+150 kL over 2s -> positive flow)
            h2Tank.FilledRatio = 0.52;
            prog.Main("", UpdateType.Update10);
            prog.Main("", UpdateType.Update10); // let EMA settle positive
            h2Tank.FilledRatio = 0.55;
            prog.Main("", UpdateType.Update10);
            Assert(HasText(h2SqSurf, "+") && HasText(h2SqSurf, "FULL IN"), "Gas tank live fill rate and FULL IN ETA computed accurately");

            // Verify Unbound LCD shows crisp DUTC error state
            Assert(HasText(unboundSurf, "NO CONTAINER ATTACHED"), "Unbound LCD displays DUTC NO CONTAINER ATTACHED card");

            // Verify Remote blockName= override + negative/positive filters (!Gravel, Plate) + custom note
            Assert(HasText(remoteSurf, "Steel Plate") && !HasText(remoteSurf, "Gravel") && !HasText(remoteSurf, "Motor"), "Remote blockName= and filter=!Gravel,Plate work accurately");
            Assert(HasText(remoteSurf, "CUSTOM NOTE"), "Custom note= renders on LCD");

            // Verify Cockpit multi-surface [CARGO:1] only draws on Surface 1, not Surface 0
            Assert(cockpitSurfs[0].DrawCount == 0 && cockpitSurfs[1].DrawCount > 0 && HasText(cockpitSurfs[1], "MAIN HYDROGEN TANK"), "Multi-surface [CARGO:1] renders only on surface 1");

            // Verify Creative infinite inventory renders INF without NaN
            Assert(HasText(infSurf, "INF"), "Infinite/creative cargo container handled safely");

            // Verify untagged SmallBlockCorner_LCD_Flat_2 auto-discovered via Front face, uses Strip layout, and sets ScriptBackgroundColor
            Assert(flatBotSurf.DrawCount > 0 && HasText(flatBotSurf, "33.8%") && HasText(flatBotSurf, "LARGE CARGO"), "Untagged SmallBlockCorner_LCD_Flat_2 auto-discovered via Front mount and renders in Strip layout");
            Assert(flatBotSurf.ScriptBackgroundColor == new Color(8, 10, 16), "ScriptBackgroundColor explicitly set to DUTC COL_BG");
            Assert(signSurf.DrawCount == 0 && signSurf.CurrentlyShownText == "DO NOT OVERWRITE", "Untagged LCD with existing manual text is NOT hijacked by auto-attach");
            Assert(dangerSurf.DrawCount == 0 && dangerSurf.ContentType == ContentType.TEXT_AND_IMAGE, "Untagged LCD with selected image (Danger) is NOT hijacked by auto-attach");

            // Verify diag argument prints per-panel diagnostics
            prog.Main("diag", UpdateType.Terminal);
            Assert(lastEcho.Contains("DIAGNOSTICS") && lastEcho.Contains("SmallBlockCorner_LCD_Flat_2") && lastEcho.Contains("lay=strip"), "diag argument reports panel subtype and strip layout");

            // Verify PB own screen renders cleanly on 512x320 with version
            prog.Main("rescan", UpdateType.Terminal);
            Assert(pbBlock.Screen.DrawCount > 0 && HasText(pbBlock.Screen, "CARGO BARS") && HasText(pbBlock.Screen, "v1.0.0"), "PB own screen renders DUTC diagnostic view with version");
            Assert(lastEcho.Contains("v1.0.0"), "Echo output displays script version");

            // Verify ALL surfaces have 100% in-bounds, non-NaN sprites
            FakeSurface[] allSurfs = { cornerSurf, sqSurf, siloSurf, h2SqSurf, unboundSurf, remoteSurf, cockpitSurfs[1], infSurf, flatBotSurf, pbBlock.Screen };
            string[] surfNames = { "Corner(512x86)", "Square(512x512)", "Wide(512x256)", "TankSquare(512x512)", "Error(512x512)", "Remote(512x512)", "CockpitWide(512x256)", "InfiniteStrip(512x86)", "CornerFlatBottom(512x205)", "PBScreen(512x320)" };
            for (int i = 0; i < allSurfs.Length; i++)
            {
                string reason;
                bool ok = AllSpritesInBounds(allSurfs[i], out reason);
                Assert(ok, "All sprites in-bounds on " + surfNames[i] + " (" + allSurfs[i].LastFrameSprites.Count + " sprites): " + reason);
            }

            // Test pause / resume / reset commands
            int beforePause = cornerSurf.DrawCount;
            prog.Main("pause", UpdateType.Terminal);
            prog.Main("", UpdateType.Update10);
            Assert(cornerSurf.DrawCount == beforePause, "pause argument stops LCD redraws");
            prog.Main("resume", UpdateType.Terminal);
            Assert(cornerSurf.DrawCount > beforePause, "resume argument restarts LCD redraws");

            Console.WriteLine("\nSUMMARY: " + passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }
    }
}
