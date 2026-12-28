using PowerManagerMod.Core;
using Xunit;

namespace PowerManagerMod.Tests;

/// <summary>Reading the game's power panel JSON, and the list of sources and batteries the window makes from it.</summary>
public class PowerDetailsTests
{
    private const string Panel = """
        {"gen":[
          {"id":"11","name":"Diesel Generator","status":"gen","power":60},
          {"id":"9007199254740993","name":"Solar Panel","status":"idle","reason":"night","power":0},
          {"id":"13","name":"Solar Panel","status":"idle","reason":"night","power":0},
          {"id":"14","name":"Solar Panel","status":"gen","reason":"","power":8},
          {"id":15,"name":"Rat Cage","status":"gen","power":12.4,"catPct":20}],
         "bat":[{"id":"21","name":"Battery","status":"charge","val":300,"max":500},{"id":"22","name":"Battery","status":"charge","val":100,"max":500}],
         "use":[{"id":"31","name":"Lamp","status":"cut","power":2}]}
        """;

    private static Place Home(long id) => new("p.png", id == 14 ? "Roof" : "Balcony");

    [Fact]
    public void The_panel_is_read_with_full_ids_reasons_and_the_cat_bonus()
    {
        var lists = Facilities.Parse(Panel);

        Assert.Equal(new long[] { 11, 9007199254740993, 13, 14, 15 }, lists.Sources.Select(entry => entry.Id));
        Assert.Equal("night", lists.Sources[1].Reason);
        Assert.Equal((12, 20), (lists.Sources[4].Power, lists.Sources[4].CatBonus));
        Assert.Equal((300, 500), (lists.Batteries[0].Stored, lists.Batteries[0].Capacity));
        Assert.Equal("cut", lists.Devices.Single().Status);
    }

    [Fact]
    public void Alike_sources_in_one_room_become_one_row_and_fuel_generators_are_left_out()
    {
        var sources = Facilities.Group(Facilities.Parse(Panel), id => id == 11, Home);

        Assert.Equal(new[] { ("Solar Panel", "Balcony", 2), ("Solar Panel", "Roof", 1), ("Rat Cage", "Balcony", 1), ("Battery", "Balcony", 2) }, sources.Select(source => (source.Name, source.Room, source.Count)));
        Assert.Equal((400, 1000), (sources[3].Stored, sources[3].Capacity));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{\"gen\":3,\"bat\":[4,{\"name\":\"no id\"}]}")]
    public void A_panel_with_nothing_usable_reads_as_empty(string? json)
    {
        var lists = Facilities.Parse(json);

        Assert.Empty(lists.Sources);
        Assert.Empty(lists.Batteries);
        Assert.Empty(lists.Devices);
    }
}
