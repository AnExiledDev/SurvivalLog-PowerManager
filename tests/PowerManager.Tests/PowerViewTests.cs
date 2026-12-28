using System.Text.Json;
using PowerManagerMod.Core;
using Xunit;

namespace PowerManagerMod.Tests;

/// <summary>The parts of the view: what each says, and that a refresh sends only the ones that changed.</summary>
public class PowerViewTests
{
    private static readonly PanelSettings Settings = new("F2", AutoRefuel: false, AutoRefuelMinutes: 60, ShedBelow: 20);

    private static IReadOnlyList<ViewPart> Parts(float stored = 400f, bool isLampOn = true, PowerDetails? details = null) => PowerView.Parts(
        new PowerScene(new Battery(stored, 1000f, 10f, 30f, IsOutage: true, IsLocked: false), Array.Empty<Generator>(), new[] { new Device(77, new DeviceKey(1, 0, 0, 0), "Lamp", isLampOn, 2.5f) }, new GameLoad(1, 1)),
        details ?? PowerDetails.None, Array.Empty<DeviceKey>(), Array.Empty<DeviceKey>(), _ => false, "[]", "[]", Settings);

    [Fact]
    public void A_window_that_has_nothing_yet_gets_every_part()
    {
        using var json = JsonDocument.Parse(PowerView.Changes(Parts(), null)!);

        Assert.Equal(new[] { "game", "battery", "gens", "sources", "devs", "order", "spare", "set" }, json.RootElement.EnumerateObject().Select(part => part.Name));
    }

    [Fact]
    public void A_battery_that_charged_sends_the_battery_alone()
    {
        using var json = JsonDocument.Parse(PowerView.Changes(Parts(stored: 500f), Parts())!);

        Assert.Equal("battery", json.RootElement.EnumerateObject().Single().Name);
    }

    [Fact]
    public void Nothing_changed_sends_nothing()
    {
        Assert.Null(PowerView.Changes(Parts(), Parts()));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Only_a_device_that_is_on_counts_as_without_power(bool isOn, bool isCut)
    {
        var details = PowerDetails.None with { WithoutPower = new HashSet<long> { 77 }, Places = new Dictionary<long, Place> { [77] = new("lamp.png", "Kitchen") } };
        using var json = JsonDocument.Parse(PowerView.Changes(Parts(isLampOn: isOn, details: details), null)!);
        var lamp = json.RootElement.GetProperty("devs")[0];

        Assert.Equal(isCut, lamp.GetProperty("cut").GetBoolean());
        Assert.Equal("Kitchen", lamp.GetProperty("room").GetString());
        Assert.Equal("lamp.png", lamp.GetProperty("icon").GetString());
    }
}
