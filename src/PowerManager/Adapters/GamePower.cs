using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.StrangerTrade;
using ExiledToolkit.Game;
using ExiledToolkit.Upgrades;
using ExiledToolkit.Web;
using PowerManagerMod.Core;

namespace PowerManagerMod.Adapters;

/// <summary>
/// The game's side of the panel. Reads go through the game's power manager and the home's electrical furniture (the
/// same list the game's power panel shows); every change is one of the game's button handlers. Each call fails
/// soft: an exception is logged once per kind of call and answered as nothing read or nothing done, and one device that
/// cannot be read is left out while the rest are not.
/// </summary>
internal sealed class GamePower : IPowerGame
{
    /// <summary>Outdoor defenses sit in this furniture slot (Defense Manager's DefenseSlot).</summary>
    private const int DefenseSlot = 10;

    private const int ConsumerType = 1;
    private const int GeneratorType = 3;

    /// <summary>The game's power panel's words for a device that is on without power, and for one that only runs while it is used.</summary>
    private const string CutStatus = "cut";
    private const string IdleStatus = "idle";

    /// <summary>The item category the game's task-item test looks at; an item of any other category is never a task item.</summary>
    private const int TaskCategory = 22;

    private readonly Action<string> _log;
    private readonly bool _isDefenseManagerLoaded;
    private readonly HashSet<string> _reportedFailures = new();
    private readonly List<FuelRow> _fuelRows = new();
    private readonly Dictionary<long, Place> _places = new();
    private readonly Dictionary<int, string> _roomNames = new();
    private readonly Dictionary<int, string> _itemIcons = new();
    private Task<(IconIndex Icons, string Note)>? _iconScan;
    private bool _areIconsNoted;

    /// <summary>The table <see cref="_fuelRows"/> was read from, held so its address is not reused by another.</summary>
    private Il2CppSystem.Collections.Generic.Dictionary<int, Config_Item>? _fuelTable;

    public GamePower(Action<string> log, bool isDefenseManagerLoaded)
    {
        _log = log;
        _isDefenseManagerLoaded = isDefenseManagerLoaded;
    }

    /// <summary>Whether a game is loaded and past the prologue, so the HUD button and the panel have something to show.</summary>
    public static bool IsLive()
    {
        try
        {
            return LoadedGame() != null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public PowerScene? Read()
    {
        try
        {
            return ReadScene();
        }
        catch (Exception ex)
        {
            ReportOnce("power read", ex);

            return null;
        }
    }

    /// <summary>
    /// Starts looking through the game's icon files on a worker thread, so it is done long before a save is loaded, and
    /// logs what it found. Called every frame; it costs nothing after that.
    /// </summary>
    public void WarmUpIcons()
    {
        if (_areIconsNoted) return;

        try
        {
            _iconScan ??= WebIcons.StartScan();

            if (!_iconScan.IsCompleted) return;

            _areIconsNoted = true;
            _log(_iconScan.Result.Note);
        }
        catch (Exception ex)
        {
            _areIconsNoted = true;
            ReportOnce("icon scan", ex);
        }
    }

    /// <summary>The next read of the details looks up again where everything stands and what the rooms are called.</summary>
    public void ForgetPlaces()
    {
        _places.Clear();
        _roomNames.Clear();
    }

    /// <summary>
    /// What the game's power panel shows, from the call that panel makes, so another mod's change to that panel (Wind
    /// Power's turbines) is in here too.
    /// </summary>
    public PowerDetails Details(PowerScene scene)
    {
        try
        {
            var game = LoadedGame();

            if (game == null || game.Value.World._PowerManager is not { } power) return PowerDetails.None;

            var (_, config, agents) = game.Value;
            var lists = Facilities.Parse(power.CollectFacilitiesJson(0, power.BuildSignalStationRow(out _), out _));
            var generatorIds = new HashSet<long>();
            var making = new Dictionary<long, int>();

            foreach (var generator in scene.Generators) generatorIds.Add(generator.Id);

            foreach (var entry in lists.Sources)
            {
                if (generatorIds.Contains(entry.Id)) making[entry.Id] = entry.Power;
            }

            var sources = Facilities.Group(lists, generatorIds.Contains, id => PlaceOf(id, config, agents));
            var generators = new Dictionary<long, GeneratorFacts>();

            foreach (var id in generatorIds)
            {
                PlaceOf(id, config, agents);
                generators[id] = FactsOf(id, making.TryGetValue(id, out var power10) ? power10 : 0, config, agents);
            }

            foreach (var device in scene.Devices) PlaceOf(device.Id, config, agents);

            var withoutPower = new HashSet<long>();
            var onlyInUse = new HashSet<long>();

            foreach (var entry in lists.Devices)
            {
                if (entry.Status == CutStatus) withoutPower.Add(entry.Id);
                if (entry.Status == IdleStatus) onlyInUse.Add(entry.Id);
            }

            return new PowerDetails(power._IsAllPowered_k__BackingField, _places, sources, generators, withoutPower, onlyInUse);
        }
        catch (Exception ex)
        {
            ReportOnce("power details read", ex);

            return PowerDetails.None;
        }
    }

    public string ItemIcon(int configId)
    {
        if (_itemIcons.TryGetValue(configId, out var icon)) return icon;

        try
        {
            var rows = GameSingleton.Existing<ConfigManager>()?._Config_Item_Dict;

            if (rows == null || !rows.TryGetValue(configId, out var row) || row == null) return "";

            icon = WebIcons.Icons.Resolve(GameNames.NonEmpty(row.WebIcon) ?? GameNames.NonEmpty(row.Icon)) ?? "";

            if (WebIcons.IsReady) _itemIcons[configId] = icon;

            return icon;
        }
        catch (Exception ex)
        {
            ReportOnce("item icon", ex);

            return "";
        }
    }

    public IReadOnlyList<FuelStack> Fuel()
    {
        var stock = new List<FuelStack>();

        try
        {
            var game = LoadedGame();

            if (game == null) return stock;

            var (world, config, agents) = game.Value;
            var items = world._ItemManager;
            var rows = config._Config_Item_Dict;

            if (items == null || rows == null) return stock;

            var found = agents.GetFurnituresWithBag(agents.GetHomeMapId(), true, true);

            for (var i = 0; found != null && i < found.Count; i++)
            {
                var storage = found[i];

                if (storage == null || IsSetApart(storage)) continue;

                var held = items.GetItemDataList(storage._InstanceId_k__BackingField);

                for (var j = 0; held != null && j < held.Count; j++)
                {
                    var item = held[j];

                    if (item == null || item.ItemCount <= 0) continue;

                    var configId = item.ItemConfigId;

                    if (IsFuel(rows, configId)) stock.Add(new FuelStack(item._InstanceId_k__BackingField, configId, item.ItemCount));
                }
            }
        }
        catch (Exception ex)
        {
            ReportOnce("fuel read", ex);
        }

        return stock;
    }

    /// <summary>
    /// Every item a generator takes as fuel: burnable, with a burn value above 0, and not a task item. Read from the item
    /// table once per table (a config reload swaps the dictionary), then checked each call only for
    /// task items, whose state changes with the game: the same test the generator's fuel handler makes.
    /// </summary>
    public IReadOnlyList<FuelItem> FuelItems()
    {
        try
        {
            var rows = GameSingleton.Existing<ConfigManager>()?._Config_Item_Dict;

            if (rows == null) return Array.Empty<FuelItem>();

            if (_fuelTable == null || _fuelTable.Pointer != rows.Pointer) ReadFuelRows(rows);

            var items = new List<FuelItem>(_fuelRows.Count);

            foreach (var row in _fuelRows)
            {
                if (row.IsTaskCategory && GiveAwayRules.IsTaskItem(row.ConfigId)) continue;

                items.Add(new FuelItem(row.ConfigId, row.BurnValue));
            }

            return items;
        }
        catch (Exception ex)
        {
            ReportOnce("fuel item read", ex);

            return Array.Empty<FuelItem>();
        }
    }

    public string ItemName(int configId)
    {
        try
        {
            var config = GameSingleton.Existing<ConfigManager>();

            if (config != null && GameNames.ItemName(config, configId) is { } name) return name;
        }
        catch (Exception ex)
        {
            ReportOnce("item name", ex);
        }

        return $"#{configId}";
    }

    public bool Toggle(long generatorId)
    {
        try
        {
            var generator = FurnitureOf(generatorId);

            if (generator == null) return false;

            generator.OnFuelGeneratorToggle();

            return true;
        }
        catch (Exception ex)
        {
            ReportOnce("generator toggle", ex);

            return false;
        }
    }

    public bool SetAutoStart(long generatorId, bool isOn, float at)
    {
        try
        {
            var generator = FurnitureOf(generatorId);

            if (generator == null) return false;

            generator.OnFuelGeneratorSetAutoStart(isOn, at);

            return true;
        }
        catch (Exception ex)
        {
            ReportOnce("generator auto-start", ex);

            return false;
        }
    }

    /// <summary>
    /// The game's handler returns nothing, so what it did is read off the generator: the fuel it holds grows when the
    /// item went in. A generator already full is answered before the call, so nothing is asked of the game.
    /// </summary>
    public FuelAdd AddFuel(long generatorId, long itemId)
    {
        try
        {
            var generator = FurnitureOf(generatorId);
            var fuel = generator == null ? null : AgentTools.GetAgentComponent<GeneratorFuelComponent>(generator);

            if (generator == null || fuel == null) return FuelAdd.Gone;
            if (fuel.IsFull()) return FuelAdd.Full;

            var before = fuel.GetTotalRemainingBurnValue();

            generator.OnFuelGeneratorFuelAdd(itemId);

            return fuel.GetTotalRemainingBurnValue() > before ? FuelAdd.Added : FuelAdd.Refused;
        }
        catch (Exception ex)
        {
            ReportOnce("generator refuel", ex);

            return FuelAdd.Gone;
        }
    }

    /// <summary>The game ignores the call while its power switches are locked, so the switch is read back rather than assumed.</summary>
    public bool? Switch(long deviceId, bool isOn)
    {
        try
        {
            var power = GameSingleton.Existing<BattleLogicWorld>()?._PowerManager;

            if (power == null) return null;

            power.SetConsumerSwitch(deviceId, isOn);

            return power.IsConsumerOn(deviceId);
        }
        catch (Exception ex)
        {
            ReportOnce("device switch", ex);

            return null;
        }
    }

    private PowerScene? ReadScene()
    {
        var game = LoadedGame();

        if (game == null) return null;

        var (world, config, _) = game.Value;
        var power = world._PowerManager;

        if (power == null) return null;

        var battery = new Battery(
            power._CurrentStoredPower_k__BackingField,
            power._TotalCapacity_k__BackingField,
            power._TotalGeneration_k__BackingField,
            power._TotalConsumption_k__BackingField,
            power.IsInPowerOutage(),
            power._IsLocked_k__BackingField);
        var generators = new List<Generator>();
        var devices = new List<Device>();
        var found = power.GetHomeElectricalFurnituresSnapshot();

        for (var i = 0; found != null && i < found.Count; i++)
        {
            var furniture = found[i];

            if (furniture == null || furniture._IsDead_k__BackingField) continue;

            try
            {
                ReadOne(furniture, config, power, generators, devices);
            }
            catch (Exception ex)
            {
                ReportOnce("power furniture read", ex);
            }
        }

        return new PowerScene(battery, generators, devices, ReadLoad(world));
    }

    private void ReadOne(Furniture furniture, ConfigManager config, PowerManager power, List<Generator> generators, List<Device> devices)
    {
        var configId = furniture._AgentConfigId_k__BackingField;
        var rows = config._Config_Furniture_Dict;

        if (rows == null || !rows.TryGetValue(configId, out var row) || row == null) return;

        var electrical = ElectricalRow(config, row);
        var id = furniture._InstanceId_k__BackingField;

        if (electrical?._ElectricalType_k__BackingField == GeneratorType)
        {
            var fuel = AgentTools.GetAgentComponent<GeneratorFuelComponent>(furniture);

            if (fuel == null || fuel._IsFuelHeater_k__BackingField) return;

            var slots = fuel._FuelSlots_k__BackingField;

            generators.Add(new Generator(
                id,
                NameOf(config, row, configId),
                power.GetGeneratorState(id),
                slots?.Count ?? 0,
                fuel.MaxFuelSlots,
                fuel.GetRemainingGameSeconds(),
                fuel._AutoStartEnabled_k__BackingField,
                fuel._AutoStartThreshold_k__BackingField));

            return;
        }

        if (row._ElectricalType_k__BackingField != ConsumerType && electrical?._ElectricalType_k__BackingField != ConsumerType) return;

        var transform = AgentTools.GetAgentComponent<TransformComponent>(furniture);
        var position = transform?.Position;
        // Upgraded furniture has another id, but to the player it is the same device, so its marks stay with it.
        var key = DeviceKey.Of(FurnitureUpgrades.BaseId(configId), position?.x ?? 0f, position?.y ?? 0f, position?.z ?? 0f);
        var isManaged = _isDefenseManagerLoaded && row._SlotType_k__BackingField == DefenseSlot;

        devices.Add(new Device(id, key, NameOf(config, row, configId), power.IsConsumerOn(id, row._PowerMode_k__BackingField), PowerManager.GetEffectivePowerCost(row, id), isManaged));
    }

    private Place PlaceOf(long id, ConfigManager config, AgentManager agents)
    {
        if (_places.TryGetValue(id, out var place)) return place;

        place = Place.Unknown;

        try
        {
            if (agents.GetAgent(id)?.TryCast<Furniture>() is { } furniture && config._Config_Furniture_Dict is { } rows && rows.TryGetValue(furniture._AgentConfigId_k__BackingField, out var row) && row != null)
            {
                place = new Place(WebIcons.Icons.Resolve(GameNames.NonEmpty(row.ICON)) ?? "", RoomOf(furniture));
            }
        }
        catch (Exception ex)
        {
            ReportOnce("furniture place read", ex);
        }

        // Until the icons are in, the place is looked up again at the next read.
        if (WebIcons.IsReady) _places[id] = place;

        return place;
    }

    private string RoomOf(Furniture furniture)
    {
        var area = EnvAreaHelper.GetFurnitureAreaId(furniture);

        if (_roomNames.TryGetValue(area, out var name)) return name;

        return _roomNames[area] = GameNames.NonEmpty(EnvAreaHelper.GetAreaDisplayName(area)) ?? "";
    }

    private static GeneratorFacts FactsOf(long id, int making, ConfigManager config, AgentManager agents)
    {
        var furniture = agents.GetAgent(id)?.TryCast<Furniture>();
        var fuel = furniture == null ? null : AgentTools.GetAgentComponent<GeneratorFuelComponent>(furniture);
        var rows = config._Config_Furniture_Dict;
        var rated = furniture != null && rows != null && rows.TryGetValue(furniture._AgentConfigId_k__BackingField, out var row) && row != null ? ElectricalRow(config, row)?.BasePower ?? 0f : 0f;

        return new GeneratorFacts(making, (int)Math.Round(rated), fuel?.GetEffectiveFuelRate() ?? 0f);
    }

    private static Config_FurnitureElectrical? ElectricalRow(ConfigManager config, Config_Furniture row)
    {
        var rows = config._Config_FurnitureElectrical_Dict;

        return rows != null && rows.TryGetValue(row._ElectricalFurnitureID_k__BackingField, out var electrical) ? electrical : null;
    }

    private void ReadFuelRows(Il2CppSystem.Collections.Generic.Dictionary<int, Config_Item> rows)
    {
        _fuelRows.Clear();
        _fuelTable = null;

        foreach (var row in rows.Values)
        {
            if (row == null || !row._Burnable_k__BackingField || row._BurnValue_k__BackingField <= 0) continue;

            _fuelRows.Add(new FuelRow(row._ID_k__BackingField, row._BurnValue_k__BackingField, row._Category_k__BackingField == TaskCategory));
        }

        _fuelTable = rows;
    }

    /// <summary>
    /// Burnable and not a task item: the game's test in the generator's fuel handler, so nothing offered here is
    /// refused there.
    /// </summary>
    private static bool IsFuel(Il2CppSystem.Collections.Generic.Dictionary<int, Config_Item> rows, int configId) =>
        rows.TryGetValue(configId, out var row) && row != null && row._Burnable_k__BackingField && !GiveAwayRules.IsTaskItem(configId);

    /// <summary>
    /// Storage the game keeps out of the home's shared pool, the neighbor's basket (what is there is going to her), and
    /// stoves (their pot food belongs to the dish).
    /// </summary>
    private static bool IsSetApart(Furniture storage)
    {
        if (ItemManager.IsExcludedFromCostPool(storage._InstanceId_k__BackingField)) return true;
        if (AgentTools.GetAgentComponent<CookingComponent>(storage) != null) return true;

        var basketId = NeighborRules.GetBasketFurnitureId();

        return basketId > 0 && storage._AgentConfigId_k__BackingField == basketId;
    }

    /// <summary>Null on the title screen, while a save loads and in the prologue.</summary>
    private static (BattleLogicWorld World, ConfigManager Config, AgentManager Agents)? LoadedGame()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;

        if (world == null || config == null || agents == null || world._GameTimeManager?.WorldStateType != WorldStateType.PostDisaster) return null;

        return (world, config, agents);
    }

    private static Furniture? FurnitureOf(long id) => GameSingleton.Existing<BattleLogicWorld>()?._AgentManager?.GetAgent(id)?.TryCast<Furniture>();

    /// <summary>
    /// The load, by the addresses of the game objects behind it, so a reload is told apart from the same game going on.
    /// </summary>
    private static GameLoad ReadLoad(BattleLogicWorld world)
    {
        var save = GameSingleton.Existing<GameSaveManager>()?.gameSave;

        return new GameLoad(world.Pointer.ToInt64(), save?.Pointer.ToInt64() ?? 0);
    }

    private static string NameOf(ConfigManager config, Config_Furniture row, int configId) =>
        GameNames.Translate(config, row._Name_k__BackingField) ?? GameNames.NonEmpty(row._Name_Local_k__BackingField) ?? GameNames.NonEmpty(row._Name_k__BackingField) ?? $"#{configId}";

    private void ReportOnce(string operation, Exception ex)
    {
        if (_reportedFailures.Add(operation)) _log($"{operation} failed (each kind reported once): {ex}");
    }

    private readonly record struct FuelRow(int ConfigId, int BurnValue, bool IsTaskCategory);
}
