using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ExiledToolkit.Web;

namespace PowerManagerMod.Core;

/// <summary>
/// One line of the fuel tab: an item, its name, how many are in home storage and the burn value one of it gives (0 for
/// an item the game does not burn).
/// </summary>
public readonly record struct FuelLine(int ConfigId, string Name, int Count, int Burn, string Icon = "");

/// <summary>One part of the view, by the name the page keeps it under.</summary>
public readonly record struct ViewPart(string Name, string Json);

/// <summary>
/// The JSON the window draws from, in parts. The window is opened with all of them and then sent the ones that changed,
/// so a battery that charges does not send three hundred devices again. Times are whole game minutes and power is the
/// game's units, rounded; the page words them.
/// </summary>
public static class PowerView
{
    public static IReadOnlyList<ViewPart> Parts(
        PowerScene? scene,
        PowerDetails details,
        IReadOnlyCollection<DeviceKey> low,
        IReadOnlyCollection<DeviceKey> shed,
        Func<long, bool> isRefuelling,
        string orderJson,
        string spareJson,
        PanelSettings settings) => new[]
    {
        new ViewPart("game", Flag(scene != null)),
        new ViewPart("battery", scene == null ? "null" : BatteryJson(scene.Battery, details.IsAllPowered)),
        new ViewPart("gens", Lines(scene?.Generators ?? Array.Empty<Generator>(), (json, generator) => Line(json, generator, details, isRefuelling(generator.Id)))),
        new ViewPart("sources", Lines(scene == null ? Array.Empty<Source>() : details.Sources, Line)),
        new ViewPart("devs", Lines(scene?.Devices ?? Array.Empty<Device>(), (json, device) => Line(json, device, details, low.Contains(device.Key), shed.Contains(device.Key)))),
        new ViewPart("order", orderJson),
        new ViewPart("spare", spareJson),
        new ViewPart("set", SettingsJson(settings)),
    };

    /// <summary>The parts that differ from the ones sent before, as one JSON object. Null when there are none.</summary>
    public static string? Changes(IReadOnlyList<ViewPart> parts, IReadOnlyList<ViewPart>? sent)
    {
        StringBuilder? json = null;

        for (var i = 0; i < parts.Count; i++)
        {
            if (sent != null && i < sent.Count && sent[i] == parts[i]) continue;

            json = json == null ? new StringBuilder(1024).Append('{') : json.Append(',');
            json.Append('"').Append(parts[i].Name).Append("\":").Append(parts[i].Json);
        }

        return json?.Append('}').ToString();
    }

    private static string BatteryJson(Battery battery, bool isAllPowered)
    {
        var forecast = Forecast.Of(battery);

        return new StringBuilder(160)
            .Append("{\"pct\":").Append(battery.Percent)
            .Append(",\"stored\":").Append(Whole(battery.Stored))
            .Append(",\"cap\":").Append(Whole(battery.Capacity))
            .Append(",\"gen\":").Append(Whole(battery.Generation))
            .Append(",\"cons\":").Append(Whole(battery.Consumption))
            .Append(",\"outage\":").Append(Flag(battery.IsOutage))
            .Append(",\"locked\":").Append(Flag(battery.IsLocked))
            .Append(",\"dark\":").Append(Flag(battery.IsOutage && !isAllPowered))
            .Append(",\"fc\":").Append(JsText.Literal(forecast.Kind.ToString()))
            .Append(",\"mins\":").Append(Whole(forecast.GameMinutes))
            .Append('}')
            .ToString();
    }

    private static void Line(StringBuilder json, Generator generator, PowerDetails details, bool isBusy)
    {
        var place = details.PlaceOf(generator.Id);
        var facts = details.Generators.TryGetValue(generator.Id, out var found) ? found : default;

        json.Append("{\"id\":").Append(JsText.Literal(Id(generator.Id)))
            .Append(",\"name\":").Append(JsText.Literal(generator.Name))
            .Append(",\"icon\":").Append(JsText.Literal(place.Icon))
            .Append(",\"room\":").Append(JsText.Literal(place.Room))
            .Append(",\"on\":").Append(Flag(generator.IsOn))
            .Append(",\"slots\":").Append(generator.FuelSlots)
            .Append(",\"max\":").Append(generator.MaxFuelSlots)
            .Append(",\"mins\":").Append(Whole(generator.FuelSeconds / 60f))
            .Append(",\"auto\":").Append(Flag(generator.AutoStart))
            .Append(",\"at\":").Append((int)Math.Round(generator.AutoStartAt * 100f))
            .Append(",\"makes\":").Append(Whole(facts.Making))
            .Append(",\"rated\":").Append(Whole(facts.Rated))
            .Append(",\"rate\":").Append(Tenths(facts.BurnRate))
            .Append(",\"busy\":").Append(Flag(isBusy))
            .Append('}');
    }

    private static void Line(StringBuilder json, Source source) => json
        .Append("{\"id\":").Append(JsText.Literal(Id(source.Id)))
        .Append(",\"name\":").Append(JsText.Literal(source.Name))
        .Append(",\"icon\":").Append(JsText.Literal(source.Icon))
        .Append(",\"room\":").Append(JsText.Literal(source.Room))
        .Append(",\"status\":").Append(JsText.Literal(source.Status))
        .Append(",\"reason\":").Append(JsText.Literal(source.Reason))
        .Append(",\"makes\":").Append(Whole(source.Power))
        .Append(",\"stored\":").Append(Whole(source.Stored))
        .Append(",\"cap\":").Append(Whole(source.Capacity))
        .Append(",\"cat\":").Append(Whole(source.CatBonus))
        .Append(",\"n\":").Append(Whole(source.Count))
        .Append('}');

    private static void Line(StringBuilder json, Device device, PowerDetails details, bool isLow, bool isShed)
    {
        var place = details.PlaceOf(device.Id);

        json.Append("{\"id\":").Append(JsText.Literal(Id(device.Id)))
            .Append(",\"name\":").Append(JsText.Literal(device.Name))
            .Append(",\"icon\":").Append(JsText.Literal(place.Icon))
            .Append(",\"room\":").Append(JsText.Literal(place.Room))
            .Append(",\"on\":").Append(Flag(device.IsOn))
            .Append(",\"w\":").Append(Tenths(device.Watts))
            .Append(",\"low\":").Append(Flag(isLow))
            .Append(",\"shed\":").Append(Flag(isShed))
            .Append(",\"cut\":").Append(Flag(device.IsOn && details.WithoutPower.Contains(device.Id)))
            .Append(",\"use\":").Append(Flag(details.OnlyInUse.Contains(device.Id)))
            .Append(",\"managed\":").Append(Flag(device.IsManaged))
            .Append('}');
    }

    private static string SettingsJson(PanelSettings settings) => new StringBuilder(96)
        .Append("{\"key\":").Append(JsText.Literal(settings.Key))
        .Append(",\"autoRefuel\":").Append(Flag(settings.AutoRefuel))
        .Append(",\"autoMinutes\":").Append(settings.AutoRefuelMinutes)
        .Append(",\"shedBelow\":").Append(settings.ShedBelow)
        .Append(",\"restoreAt\":").Append(settings.ShedBelow + Shedding.RestoreMargin)
        .Append('}')
        .ToString();

    /// <summary>
    /// The fuel tab's two lists: the fuel order with what storage holds of each, and the add list, which is every item the
    /// game burns that is not on the order, held or not, weakest first. An item taken off the order is back in the add
    /// list in the same read.
    /// </summary>
    public static (List<FuelLine> Order, List<FuelLine> Spare) FuelLines(FuelOrder order, IReadOnlyList<FuelStack> stock, IReadOnlyList<FuelItem> items, Func<int, string> name, Func<int, string>? icon = null)
    {
        var counts = new Dictionary<int, int>();

        foreach (var stack in stock) counts[stack.ConfigId] = (counts.TryGetValue(stack.ConfigId, out var held) ? held : 0) + Math.Max(0, stack.Count);

        var burns = new Dictionary<int, int>(items.Count);

        foreach (var item in items)
        {
            if (item.BurnValue > 0) burns[item.ConfigId] = item.BurnValue;
        }

        var listed = new List<FuelLine>(order.Ids.Count);

        foreach (var id in order.Ids) listed.Add(new FuelLine(id, name(id), Held(counts, id), burns.TryGetValue(id, out var burn) ? burn : 0, icon?.Invoke(id) ?? ""));

        var spare = new List<FuelLine>();

        foreach (var (id, burn) in burns)
        {
            if (!order.Contains(id)) spare.Add(new FuelLine(id, name(id), Held(counts, id), burn, icon?.Invoke(id) ?? ""));
        }

        spare.Sort((a, b) => a.Burn != b.Burn ? a.Burn.CompareTo(b.Burn) : a.ConfigId.CompareTo(b.ConfigId));

        return (listed, spare);
    }

    /// <summary>One of the fuel tab's lists, built apart so it is rebuilt only when the list changes.</summary>
    public static string FuelJson(IReadOnlyList<FuelLine> lines) => Lines(lines, (json, line) => json
        .Append("{\"cfg\":").Append(line.ConfigId.ToString(CultureInfo.InvariantCulture))
        .Append(",\"name\":").Append(JsText.Literal(line.Name))
        .Append(",\"icon\":").Append(JsText.Literal(line.Icon))
        .Append(",\"n\":").Append(line.Count.ToString(CultureInfo.InvariantCulture))
        .Append(",\"burn\":").Append(line.Burn.ToString(CultureInfo.InvariantCulture))
        .Append('}'));

    private static int Held(Dictionary<int, int> counts, int id) => counts.TryGetValue(id, out var held) ? held : 0;

    private static string Lines<T>(IReadOnlyList<T> items, Action<StringBuilder, T> line)
    {
        var json = new StringBuilder(2 + items.Count * 128).Append('[');

        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0) json.Append(',');

            line(json, items[i]);
        }

        return json.Append(']').ToString();
    }

    /// <summary>Ids go as strings: a 64-bit id is past what a JavaScript number holds exactly.</summary>
    private static string Id(long id) => id.ToString(CultureInfo.InvariantCulture);

    private static string Flag(bool value) => value ? "true" : "false";

    private static string Whole(float value) => float.IsFinite(value) ? ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture) : "0";

    private static string Tenths(float value) => float.IsFinite(value) ? Math.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture) : "0";
}
