using PowerManagerMod.Core;
using Xunit;

namespace PowerManagerMod.Tests;

/// <summary>page.js in a fake browser: the HUD button, the panel it draws from the plugin's JSON, and what its buttons send.</summary>
public class PageScriptTests
{
    private static readonly DeviceKey LampKey = new(1, 0, 0, 0);

    private const long Diesel = 9007199254740993;

    private static readonly PanelSettings Settings = new("F2", AutoRefuel: false, AutoRefuelMinutes: 60, ShedBelow: 20);

    private static readonly FuelLine[] Order = { new(42001, "Shopping Receipt", 3, 300), new(20101, "Cardboard", 0, 3000) };

    private static readonly FuelLine[] Spare = { new(11111, "Old Chair", 2, 1200), new(15506, "High-Proof Alcohol", 0, 9000) };

    private static IReadOnlyList<ViewPart> Parts(
        Battery? battery = null,
        Device? device = null,
        Generator? generator = null,
        IReadOnlyCollection<DeviceKey>? low = null,
        IReadOnlyCollection<DeviceKey>? shed = null,
        PowerDetails? details = null,
        IReadOnlyList<Device>? devices = null,
        (IReadOnlyList<FuelLine> Order, IReadOnlyList<FuelLine> Spare)? fuel = null)
    {
        var scene = new PowerScene(
            battery ?? new Battery(400f, 1000f, 10f, 30f, IsOutage: true, IsLocked: false),
            new[] { generator ?? new Generator(Diesel, "Diesel Generator", false, 1, 4, 3600f, false, 0.3f) },
            devices ?? new[] { device ?? new Device(77, LampKey, "Lamp", true, 2.5f) },
            new GameLoad(1, 1));

        return PowerView.Parts(
            scene, details ?? PowerDetails.None, low ?? Array.Empty<DeviceKey>(), shed ?? Array.Empty<DeviceKey>(), _ => false,
            PowerView.FuelJson(fuel?.Order ?? Order), PowerView.FuelJson(fuel?.Spare ?? Spare), Settings);
    }

    /// <summary>The whole view, as the plugin sends it when the window opens.</summary>
    private static string View(IReadOnlyList<ViewPart>? parts = null) => PowerView.Changes(parts ?? Parts(), null)!;

    private static PowerDetails Details(
        Dictionary<long, Place>? places = null, Source[]? sources = null, Dictionary<long, GeneratorFacts>? generators = null, long[]? cut = null, long[]? inUse = null, bool isAllPowered = true) =>
        new(isAllPowered, places ?? new(), sources ?? Array.Empty<Source>(), generators ?? new(), new HashSet<long>(cut ?? Array.Empty<long>()), new HashSet<long>(inUse ?? Array.Empty<long>()));

    /// <summary>What the player can read in the window.</summary>
    private static string Seen(PageScript page) => page.Text("shownText(panel())");

    private static PageScript OpenPanel(string view, bool isChinese = false)
    {
        var page = new PageScript();

        page.Run(Texts.Words.Script(isChinese));
        page.Open(view);

        return page;
    }

    [Fact]
    public void In_a_game_the_bolt_button_goes_first_in_the_hud_tool_column_and_toggles_the_panel()
    {
        var page = new PageScript();

        page.Run(Texts.Words.Script(false));
        page.Run("openHud()");
        page.Live(true, "F2");
        page.Poll();

        Assert.True(page.Is("hudButton() && hudButton().parentNode.firstChild === hudButton()"));
        Assert.Equal("50", page.Text("hudButton().getAttribute('data-etk-dock')"));
        Assert.True(page.Is("isCoveredForClicks(hudButton())"));

        page.Click("hudButton()");

        Assert.Equal(new PageCommand[] { new PageCommand.Toggle() }, page.Sent);
    }

    [Fact]
    public void An_unbound_panel_key_is_left_out_of_the_bolt_buttons_tip()
    {
        var page = new PageScript();

        page.Run(Texts.Words.Script(false));
        page.Run("openHud()");
        page.Live(true, "");
        page.Poll();

        Assert.True(page.Is("hudButton()"));
        Assert.False(page.Is("hudButton().querySelector('.entry-tip-key')"));
    }

    [Fact]
    public void A_bound_panel_key_shows_in_the_bolt_buttons_tip()
    {
        var page = new PageScript();

        page.Run(Texts.Words.Script(false));
        page.Run("openHud()");
        page.Live(true, "F2");
        page.Poll();

        Assert.Equal("F2", page.Text("hudButton().querySelector('.entry-tip-key').textContent"));
    }

    [Fact]
    public void Out_of_a_game_the_bolt_button_is_taken_away()
    {
        var page = new PageScript();

        page.Run(Texts.Words.Script(false));
        page.Run("openHud()");
        page.Live(true, "F2");
        page.Poll();
        page.Live(false, "F2");
        page.Poll();

        Assert.False(page.Is("hudButton()"));
    }

    // ===== Load order (Exiled's Toolkit's page API) =====

    /// <summary>The plugin sends everything again when the page says it is ready, so the page must say it once it can work.</summary>
    [Fact]
    public void With_the_Toolkit_loaded_first_the_page_says_ready_and_shows_its_button()
    {
        var page = new PageScript(isToolkitFirst: true);

        page.Run("openHud()");
        page.Live(true, "F2");

        Assert.True(page.HasSaidReady);
        Assert.True(page.Is("hudButton()"));
    }

    /// <summary>
    /// The game can run Power Manager's script before the Toolkit's. Until the Toolkit's arrives the page says nothing,
    /// and then it says it is ready and shows the button with what the plugin already sent.
    /// </summary>
    [Fact]
    public void With_the_page_loaded_first_it_waits_for_the_Toolkit_then_says_ready_and_shows_its_button()
    {
        var page = new PageScript(isToolkitFirst: false);

        page.Run(Texts.Words.Script(false));
        page.Run("openHud()");
        page.Live(true, "F2");

        Assert.False(page.HasSaidReady);
        Assert.False(page.Is("hudButton()"));

        page.LoadToolkit();

        Assert.True(page.HasSaidReady);
        Assert.True(page.Is("hudButton().parentNode.firstChild === hudButton()"));
        Assert.Equal("F2", page.Text("hudButton().querySelector('.entry-tip-key').textContent"));
    }

    /// <summary>A panel opened before the Toolkit's script ran is drawn at once and gets its style when the Toolkit arrives.</summary>
    [Fact]
    public void A_panel_opened_before_the_Toolkit_loaded_gets_its_style_when_it_arrives()
    {
        var page = new PageScript(isToolkitFirst: false);

        page.Run(Texts.Words.Script(false));
        page.Open(View());

        Assert.True(page.Is("document.getElementById('pm-root')"));
        Assert.False(page.Is("document.getElementById('pm-style')"));

        page.LoadToolkit();

        Assert.True(page.Is("document.getElementById('pm-style').textContent.indexOf('#pm-root') >= 0"));
    }

    [Fact]
    public void Generator_buttons_send_the_full_id_and_the_new_auto_start_level()
    {
        var page = OpenPanel(View());

        page.Click("panelButton('start')");
        page.Status("Started Diesel Generator.");
        Assert.Equal(new PageCommand.Start(9007199254740993), page.Sent[0]);

        page.Click("panelButton('autoat', '9007199254740993|0.4')");
        Assert.Contains(new PageCommand.AutoAt(9007199254740993, 0.4f), page.Sent);
    }

    [Fact]
    public void A_device_switch_and_its_priority_toggle_send_the_change()
    {
        var page = OpenPanel(View());

        page.Click("panelButton('device', '77|0')");

        Assert.Equal(new PageCommand.Device(77, false), page.Sent.Single());
        Assert.True(page.Is("panelButton('low', '77|1')"));
    }

    [Fact]
    public void A_defense_manager_device_has_its_switches_greyed_out()
    {
        var page = OpenPanel(View(Parts(device: new Device(77, LampKey, "Turret", true, 2.5f, IsManaged: true))));

        Assert.True(page.Is("panelButton('device', '77|0').disabled"));
        Assert.True(page.Is("panelButton('low', '77|1').disabled"));

        page.Click("panelButton('device', '77|0')");

        Assert.Empty(page.Sent);
    }

    [Fact]
    public void While_the_game_holds_the_switches_device_switches_are_greyed_out()
    {
        var page = OpenPanel(View(Parts(battery: new Battery(400f, 1000f, 0f, 0f, IsOutage: true, IsLocked: true))));

        Assert.True(page.Is("panelButton('device', '77|0').disabled"));
    }

    [Fact]
    public void The_fuel_tab_lists_the_order_and_moves_and_adds_items()
    {
        var page = OpenPanel(View());

        page.Click("panelButton('tab', 'fuel')");

        Assert.True(page.Is("panelButton('fuelup', '42001').disabled"), "the first item cannot move up");

        page.Click("panelButton('fueldown', '42001')");
        Assert.Equal(new PageCommand.FuelDown(42001), page.Sent.Single());
        Assert.True(page.Is("panelButton('fueladd', '11111')"));
    }

    [Fact]
    public void Every_fuel_line_in_both_lists_shows_its_burn_value()
    {
        var page = OpenPanel(View());

        page.Click("panelButton('tab', 'fuel')");

        var order = page.Text("document.querySelector('.pm-order').textContent");
        var spare = page.Text("document.querySelector('.pm-spare').textContent");

        Assert.Contains("3 in storage, burn value 300", order);
        Assert.Contains("0 in storage, burn value 3000", order);
        Assert.Contains("2 in storage, burn value 1200", spare);
        Assert.Contains("0 in storage, burn value 9000", spare);
    }

    [Fact]
    public void An_item_removed_from_the_order_shows_in_the_add_list_when_the_next_view_arrives()
    {
        var items = new[] { new FuelItem(42001, 300), new FuelItem(20101, 3000) };
        var order = FuelOrder.Parse("42001,20101");
        var page = OpenPanel(View(Parts(fuel: Fuel(order, items))));

        page.Click("panelButton('tab', 'fuel')");
        Assert.True(page.Is("panelButton('fueloff', '20101')"));
        Assert.False(page.Is("panelButton('fueladd', '20101')"));

        page.Show(PowerView.Changes(Parts(fuel: Fuel(order.Remove(20101), items)), Parts(fuel: Fuel(order, items)))!);

        Assert.False(page.Is("panelButton('fueloff', '20101')"));
        Assert.True(page.Is("panelButton('fueladd', '20101')"));
    }

    private static (IReadOnlyList<FuelLine>, IReadOnlyList<FuelLine>) Fuel(FuelOrder order, IReadOnlyList<FuelItem> items) =>
        PowerView.FuelLines(order, Array.Empty<FuelStack>(), items, id => "item " + id);

    [Fact]
    public void The_settings_tab_steps_shedding_by_five()
    {
        var page = OpenPanel(View());

        page.Click("panelButton('tab', 'settings')");
        page.Click("panelButton('set', 'shedbelow|25')");

        Assert.Equal(new PageCommand.Setting(new SettingChange.ShedBelow(25)), page.Sent.Single());
    }

    [Fact]
    public void The_panel_shows_the_battery_forecast_in_words()
    {
        var page = OpenPanel(View());

        // 400 stored, losing 20 every 10 minutes: 200 minutes.
        Assert.Contains("Empty in 3 h 20 min", page.Text("shownText(panel())"));
    }

    [Theory]
    [InlineData(false, "Battery 40%", "Empty in 3 h 20 min")]
    [InlineData(true, "\u84c4\u7535\u6c60 40%", "")]
    public void The_title_bar_shows_the_battery_and_its_forecast(bool isChinese, string battery, string forecast)
    {
        var page = OpenPanel(View(), isChinese);

        Assert.Equal(battery, page.Text("document.querySelector('.ex-sub').children[0].textContent"));
        Assert.StartsWith(forecast, page.Text("document.querySelector('.ex-sub').children[1].textContent"));
    }

    [Fact]
    public void In_chinese_the_panel_uses_the_chinese_words()
    {
        var page = OpenPanel(View(), isChinese: true);
        var drawing = page.Text("shownText(panel())");

        Assert.Contains("全部启动", drawing);
        Assert.DoesNotContain("Start all", drawing);
    }

    [Fact]
    public void The_close_button_sends_close()
    {
        var page = OpenPanel(View());

        page.Click("panelButton('close')");

        Assert.Equal(new PageCommand[] { new PageCommand.Close() }, page.Sent);
    }

    [Fact]
    public void With_no_game_loaded_the_panel_says_to_load_one()
    {
        var page = OpenPanel(PowerView.Changes(PowerView.Parts(null, PowerDetails.None, Array.Empty<DeviceKey>(), Array.Empty<DeviceKey>(), _ => false, "[]", "[]", Settings), null)!);

        Assert.Contains("Load a game first.", Seen(page));
        Assert.DoesNotContain("Start all", Seen(page));

        // The settings work without a game.
        page.Click("panelButton('tab', 'settings')");

        Assert.DoesNotContain("Load a game first.", Seen(page));
        Assert.True(page.Is("panelButton('set', 'autorefuel|1')"));
    }

    // ===== Refreshes =====

    /// <summary>The plugin sends only the parts that changed, so the rest must stay as they were.</summary>
    [Fact]
    public void A_refresh_of_one_part_keeps_everything_else()
    {
        var before = Parts(low: new[] { LampKey });
        var after = Parts(low: new[] { LampKey }, battery: new Battery(800f, 1000f, 50f, 30f, IsOutage: true, IsLocked: false));
        var page = OpenPanel(View(before));

        page.Run("var lamp = panelButton('device', '77|0')");
        page.Show(PowerView.Changes(after, before)!);

        var seen = Seen(page);

        Assert.Contains("80%", seen);
        Assert.Contains("Lamp", seen);
        Assert.Contains("Diesel Generator", seen);
        Assert.True(page.Is("panelButton('low', '77|0')"), "the low priority mark stays");
        Assert.True(page.Is("panelButton('device', '77|0') === lamp"), "the row is not drawn again");
    }

    [Fact]
    public void When_the_game_locks_the_switches_a_battery_refresh_alone_greys_them_out()
    {
        var before = Parts();
        var after = Parts(battery: new Battery(400f, 1000f, 10f, 30f, IsOutage: true, IsLocked: true));
        var page = OpenPanel(View(before));

        Assert.False(page.Is("panelButton('device', '77|0').disabled"));

        page.Show(PowerView.Changes(after, before)!);

        Assert.True(page.Is("panelButton('device', '77|0').disabled"));
        Assert.Contains("The game has locked the power switches for now.", Seen(page));
    }

    // ===== What makes power =====

    [Fact]
    public void A_source_that_makes_nothing_says_why()
    {
        var sources = new[]
        {
            new Source(1, "Small Solar Panel", "", "Balcony", "idle", "night", 0, 0, 0, 0, 3),
            new Source(2, "Rat Cage", "", "Basement", "gen", "", 12, 0, 0, 20, 1),
            new Source(3, "Battery", "", "Basement", "charge", "", 0, 300, 500, 0, 1),
        };
        var seen = Seen(OpenPanel(View(Parts(details: Details(sources: sources)))));

        Assert.Contains("Small Solar Panel x3", seen);
        Assert.Contains("No sun at night", seen);
        Assert.Contains("Cat bonus 20%", seen);
        Assert.Contains("+12", seen);
        Assert.Contains("300 / 500", seen);
        Assert.Contains("Charging", seen);
    }

    // 900 of burn value on the list at 30 every 10 minutes is 300 minutes.
    [Fact]
    public void The_window_says_how_long_the_fuel_in_storage_lasts()
    {
        var details = Details(generators: new() { [Diesel] = new GeneratorFacts(0, 60, 30f) });

        Assert.Contains("About 5 h 0 min", Seen(OpenPanel(View(Parts(details: details)))));
    }

    [Fact]
    public void With_the_power_gone_the_window_says_how_much_brings_it_back()
    {
        var seen = Seen(OpenPanel(View(Parts(details: Details(isAllPowered: false)))));

        Assert.Contains("Not enough power", seen);
        Assert.Contains("over 150.", seen);
    }

    // ===== Rooms, filters and the search =====

    private static readonly Device[] House =
    {
        new(1, new DeviceKey(1, 1, 0, 0), "Lamp", true, 2f),
        new(2, new DeviceKey(1, 2, 0, 0), "Fridge", true, 10f),
        new(3, new DeviceKey(1, 3, 0, 0), "Oven", false, 40f),
        new(4, new DeviceKey(1, 4, 0, 0), "Television", false, 5f),
        new(5, new DeviceKey(1, 5, 0, 0), "Auto Turret", true, 9f, IsManaged: true),
    };

    private static PowerDetails HouseDetails(long[]? cut = null) => Details(
        places: new() { [1] = new("", "Kitchen"), [2] = new("", "Kitchen"), [3] = new("", "Kitchen"), [4] = new("", "Lounge"), [5] = new("", "Kitchen") }, inUse: new long[] { 3 }, cut: cut);

    [Fact]
    public void A_rooms_buttons_switch_only_that_rooms_devices_and_leave_defense_managers_alone()
    {
        var page = OpenPanel(View(Parts(devices: House, details: HouseDetails())));

        // Kitchen uses the most, so it comes first.
        page.Click("panelButton('room', '0')");

        var sent = Assert.IsType<PageCommand.Devices>(page.Sent.Single());

        Assert.Equal(new long[] { 1, 2, 3 }, sent.Ids.OrderBy(id => id));
        Assert.False(sent.IsOn);
    }

    // The only device off in the kitchen runs only while somebody uses it, which the game does by itself.
    [Fact]
    public void A_room_with_nothing_left_to_switch_on_has_that_button_greyed_out()
    {
        var page = OpenPanel(View(Parts(devices: House, details: HouseDetails())));

        Assert.True(page.Is("panelButton('room', '1').disabled"));
        Assert.False(page.Is("panelButton('room', '0').disabled"));
        Assert.Contains("Runs only while in use", Seen(page));
    }

    [Fact]
    public void The_search_finds_devices_by_name_or_room_and_a_room_button_then_takes_only_those()
    {
        var page = OpenPanel(View(Parts(devices: House, details: HouseDetails())));

        page.Type("find", "LOUNGE");
        Assert.Contains("Television", Seen(page));
        Assert.DoesNotContain("Fridge", Seen(page));

        page.Type("find", "fridge");
        page.Click("panelButton('room', '0')");
        Assert.Equal(new long[] { 2 }, page.Sent.OfType<PageCommand.Devices>().Single().Ids);

        page.Type("find", "zzz");
        Assert.Contains("Nothing matches.", Seen(page));

        page.Click("panelButton('clearfind')");
        Assert.Contains("Fridge", Seen(page));
    }

    [Fact]
    public void A_filter_whose_last_device_leaves_it_goes_back_to_all()
    {
        var before = Parts(devices: House, details: HouseDetails(cut: new long[] { 2 }));
        var page = OpenPanel(View(before));

        page.Click("panelButton('show', 'cut')");
        Assert.Contains("Fridge", Seen(page));
        Assert.DoesNotContain("Lamp", Seen(page));

        page.Show(PowerView.Changes(Parts(devices: House, details: HouseDetails()), before)!);

        Assert.Contains("Lamp", Seen(page));
        Assert.False(page.Is("panelButton('show', 'cut')"));
    }

    /// <summary>A big home draws its first devices only. The room's button still takes every device in the room.</summary>
    [Fact]
    public void A_big_home_draws_part_of_its_list_and_a_room_button_still_takes_the_whole_room()
    {
        var devices = Enumerable.Range(1, 300).Select(id => new Device(id, new DeviceKey(1, id, 0, 0), "Lamp " + id, true, 2f)).ToList();
        var page = OpenPanel(View(Parts(devices: devices)));

        Assert.Equal("60", page.Text("panelButtons('device').length"));

        page.Click("panelButton('room', '0')");

        Assert.Equal(300, Assert.IsType<PageCommand.Devices>(page.Sent.Single()).Ids.Count);
    }

    /// <summary>The game burns hundreds of items, so the add list draws its first ones only. The search looks through all.</summary>
    [Fact]
    public void A_long_add_list_draws_part_of_itself_and_the_search_still_finds_the_rest()
    {
        var spare = Enumerable.Range(1, 200).Select(id => new FuelLine(id, "Book " + id, 1, 300)).ToList();
        var page = OpenPanel(View(Parts(fuel: (Order, spare))));

        page.Click("panelButton('tab', 'fuel')");
        Assert.Equal("40", page.Text("panelButtons('fueladd').length"));

        page.Type("findfuel", "book 187");
        Assert.Equal("187", page.Text("panelButtons('fueladd').map(function (n) { return n.getAttribute('data-args'); }).join()"));
    }

    [Fact]
    public void A_refresh_that_changes_one_device_leaves_the_others_rows_alone()
    {
        var before = Parts(devices: House, details: HouseDetails());
        var page = OpenPanel(View(before));
        var changed = House.ToArray();

        changed[1] = changed[1] with { IsOn = false };
        page.Run("var rows = panel().querySelectorAll('.pm-dev')");
        page.Show(PowerView.Changes(Parts(devices: changed, details: HouseDetails()), before)!);

        Assert.True(page.Is("panel().querySelectorAll('.pm-dev').every(function (row, i) { return row === rows[i]; })"));
        Assert.True(page.Is("panelButton('device', '2|1')"));
    }

    [Fact]
    public void Typing_in_the_search_box_asks_for_the_keyboard_and_closing_gives_it_back()
    {
        var page = OpenPanel(View());

        page.Type("find", "lamp");

        Assert.Equal(new PageCommand[] { new PageCommand.Focus(true) }, page.Sent.Where(command => command is PageCommand.Focus));

        page.Run("window.__slpower.close()");

        Assert.Equal(new PageCommand[] { new PageCommand.Focus(true), new PageCommand.Focus(false) }, page.Sent.Where(command => command is PageCommand.Focus));
    }
}
