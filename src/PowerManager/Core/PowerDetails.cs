using System;
using System.Collections.Generic;
using System.Text.Json;

namespace PowerManagerMod.Core;

/// <summary>Where a piece of furniture stands and its picture. Room is "" when the game has no name for the spot.</summary>
public readonly record struct Place(string Icon, string Room)
{
    public static readonly Place Unknown = new("", "");
}

/// <summary>
/// A home power source that burns no fuel (a solar panel, a wind turbine, a rat cage, a treadmill), or a battery. Status
/// and Reason are the game's words from its power panel: "idle" with the reason "night", for example. Several of the
/// same kind in one room that do the same thing are one source, with Count of them and their power added up. Capacity
/// is above 0 for batteries only.
/// </summary>
public sealed record Source(long Id, string Name, string Icon, string Room, string Status, string Reason, int Power, int Stored, int Capacity, int CatBonus, int Count);

/// <summary>
/// What a fuel generator makes now, what it makes while it runs, and the burn value it uses every 10 game minutes.
/// </summary>
public readonly record struct GeneratorFacts(int Making, int Rated, float BurnRate);

/// <summary>What the window shows about the home's power beyond what the work needs, read only while it is open.</summary>
public sealed record PowerDetails(
    bool IsAllPowered,
    IReadOnlyDictionary<long, Place> Places,
    IReadOnlyList<Source> Sources,
    IReadOnlyDictionary<long, GeneratorFacts> Generators,
    IReadOnlySet<long> WithoutPower,
    IReadOnlySet<long> OnlyInUse)
{
    public static readonly PowerDetails None = new(
        true, new Dictionary<long, Place>(), Array.Empty<Source>(), new Dictionary<long, GeneratorFacts>(), new HashSet<long>(), new HashSet<long>());

    public Place PlaceOf(long id) => Places.TryGetValue(id, out var place) ? place : Place.Unknown;
}

/// <summary>
/// The JSON behind the game's power panel: every source, battery and device with what it makes or draws and why it
/// is idle. An entry with no id, or of an unexpected shape, is left out.
/// </summary>
public static class Facilities
{
    public sealed record Entry(long Id, string Name, string Status, string Reason, int Power, int Stored, int Capacity, int CatBonus);

    public sealed record Lists(IReadOnlyList<Entry> Sources, IReadOnlyList<Entry> Batteries, IReadOnlyList<Entry> Devices)
    {
        public static readonly Lists Empty = new(Array.Empty<Entry>(), Array.Empty<Entry>(), Array.Empty<Entry>());
    }

    public static Lists Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Lists.Empty;

        using var document = JsonDocument.Parse(json);

        return new Lists(Read(document.RootElement, "gen"), Read(document.RootElement, "bat"), Read(document.RootElement, "use"));
    }

    /// <summary>
    /// The sources and batteries as the window lists them, without the fuel generators, which have cards of their own.
    /// </summary>
    public static IReadOnlyList<Source> Group(Lists lists, Func<long, bool> isGenerator, Func<long, Place> placeOf)
    {
        var sources = new List<Source>();
        var at = new Dictionary<(string, string, string, string, bool), int>();

        void Add(Entry entry)
        {
            var place = placeOf(entry.Id);
            var key = (entry.Name, place.Room, entry.Status, entry.Reason, entry.Capacity > 0);

            if (at.TryGetValue(key, out var index))
            {
                var first = sources[index];

                sources[index] = first with
                {
                    Power = first.Power + entry.Power,
                    Stored = first.Stored + entry.Stored,
                    Capacity = first.Capacity + entry.Capacity,
                    CatBonus = Math.Max(first.CatBonus, entry.CatBonus),
                    Count = first.Count + 1,
                };

                return;
            }

            at[key] = sources.Count;
            sources.Add(new Source(entry.Id, entry.Name, place.Icon, place.Room, entry.Status, entry.Reason, entry.Power, entry.Stored, entry.Capacity, entry.CatBonus, 1));
        }

        foreach (var entry in lists.Sources)
        {
            if (!isGenerator(entry.Id)) Add(entry);
        }

        foreach (var entry in lists.Batteries) Add(entry);

        return sources;
    }

    private static List<Entry> Read(JsonElement root, string name)
    {
        var entries = new List<Entry>();

        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(name, out var rows) || rows.ValueKind != JsonValueKind.Array) return entries;

        foreach (var row in rows.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object || !long.TryParse(Text(row, "id"), out var id)) continue;

            entries.Add(new Entry(id, Text(row, "name"), Text(row, "status"), Text(row, "reason"), Number(row, "power"), Number(row, "val"), Number(row, "max"), Number(row, "catPct")));
        }

        return entries;
    }

    private static string Text(JsonElement row, string name) => !row.TryGetProperty(name, out var value) ? "" : value.ValueKind switch
    {
        JsonValueKind.String => value.GetString() ?? "",
        JsonValueKind.Number => value.GetRawText(),
        _ => "",
    };

    private static int Number(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && Math.Abs(number) < int.MaxValue ? (int)Math.Round(number) : 0;
}
