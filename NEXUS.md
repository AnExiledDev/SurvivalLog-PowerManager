Name: Power Manager
Summary: Run your home's power from one panel on a HUD button: start and stop generators, set their auto-start, and refuel them from storage in your own fuel order, junk paper first. A battery forecast shows how long power lasts, low-priority devices switch off when the battery runs low in a power cut, and auto-refuel keeps generators fed.

Description (BBCode):
[center][img]https://sldb.core-directive.com/media/save/1-save-safe.png[/img][/center]

Running your home's power means walking to each generator to start it, stop it and feed it fuel, and guessing how long the battery will last. Power Manager puts it all in one panel you can open from anywhere.

[size=5]Main features[/size]
[list]
[*][b]Battery forecast[/b]: how much the battery holds, what your home makes and uses, and how long until it is empty or full. When your home runs out of power, it says how much you need before the power comes back.[/*]
[*][b]Generators[/b]: every fuel generator with its fuel time left. [b]Start[/b], [b]Stop[/b] and [b]Refuel[/b] each one, or [b]Start all[/b], [b]Stop all[/b] and [b]Refuel all[/b].[/*]
[*][b]Other power sources[/b]: solar panels, wind generators and batteries, with what each one makes or holds. A source that makes nothing says why.[/*]
[*][b]Auto-start[/b]: turn on the game's auto-start for a generator and pick the battery level it starts below, for one generator or all of them.[/*]
[*][b]Refuel from home storage[/b]: fuel comes out of your home's storage, in your fuel order. No walking.[/*]
[*][b]Fuel order[/b]: the Fuel tab lists the items burned as fuel, top first, with how many you have. Each item shows its burn value and how long what you have lasts, and the one used next is marked. Move them up and down, remove them, or add any other item that burns, whether you have it or not. An item you remove can be added back right away. Items left off the list are never burned. The default burns notes, letters, flyers and other junk paper first, then Poor-Quality, Common and High-Proof Alcohol, then Diesel last.[/*]
[*][b]Auto-refuel[/b]: an option, off by default, that tops up a running generator, or one set to auto-start, when it has less than 60 in-game minutes of fuel left. The minutes can be changed.[/*]
[*][b]Devices[/b]: every powered device at home, grouped by room, with its power use and an on/off switch. Each room has All off and All on buttons. Search by device or room, or show only the ones that are on, low priority, switched off to save the battery or without power.[/*]
[*][b]Load shedding[/b]: mark devices as low priority. During a power cut they switch off when the battery falls below 20%, and back on once it is 10 points above. The level can be changed.[/*]
[*][b]Power and solar settings[/b]: battery size, device power use, when the city power is cut (or whether it is cut at all), Blackout panic, solar output and output in bad weather, generator power and fuel burn. These used to be in Game Rules and Machine Speed. Values you set there are carried over the first time the game starts with Power Manager. Each world can keep its own power settings: pick them for a new world in Customizable Difficulty, or, while you play, change them for that world alone on the Mods screen.[/*]
[*][b]Wind turbines[/b]: with [url=https://www.nexusmods.com/survivallog/mods/136]Wind Power[/url] 0.9.3 or newer installed, the WindMultiplier setting changes how much power its turbines make, like SolarMultiplier does for solar panels. With Wind Power 0.9.4 or newer, SmogOutput gives Heavy Smog some wind, so the turbines make power there too, as long as Wind Power's UseGameWind setting is off. Without Wind Power these settings do not show. They don't change the game's wind generators.[/*]
[*][b]HUD button[/b]: a lightning bolt at the top of the bottom-left tool column opens the panel.[/*]
[*][b]Messages[/b]: a line after each press says what happened. With the panel closed, auto-refuel and load shedding messages show as pop-ups.[/*]
[*][b]UI size[/b]: the UiScale setting sets the size of the panel. At 0 it follows Exiled's Toolkit's UI size.[/*]
[/list]

[size=5]Hotkeys[/size]
[list]
[*][b]Esc[/b]: close the panel.[/*]
[/list]
The panel key is unbound by default: the HUD button opens the panel. Set PanelKey in the config to open it from the keyboard too. It does nothing while you type in a text box. The game's hotkeys are off while the panel is open.

Every button does the same start, stop, auto-start, refuel or switch that the game's menus do, and refuelling uses the items up. The mod writes nothing into your save file. You can remove it at any time, and generators and devices stay as they are.

Works in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The game has no French pack, so to get French, pick it in the Toolkit's Language setting.

[size=5]Known issues[/size]
[list]
[*]Stopping a generator also turns its auto-start off. The game does this, so turn auto-start back on in the panel afterwards.[/*]
[*]While the game holds its power switches during some story events, nothing can be switched.[/*]
[*]Devices that Defense Manager powers are shown but cannot be switched or marked low priority here.[/*]
[*]A low-priority device you switch back on while the battery is still low is switched off again. Mark it normal priority to keep it on.[/*]
[*]Device priorities are kept for each save, so a new game must be saved once before devices can be marked low priority.[/*]
[*]Lowering the battery size drops any stored power above the new size.[/*]
[*]The battery forecast counts what your home makes and uses every 10 minutes, and the game's wind generators are in that. Defenses that fire, light up, reload or shield themselves in a fight take power straight from the battery, and a strike on the Lightning Rod fills it. Neither is in the forecast, so the battery can run out or fill up sooner than it says.[/*]
[/list]

[center][img]https://sldb.core-directive.com/img/mods-banner.jpg[/img]
[size=4][url=https://www.nexusmods.com/survivallog/mods/73]Get Mod Manager[/url] to set up all your mods in game  |  [url=https://sldb.core-directive.com/en/]Open the Survival Log wiki[/url] for items, recipes and maps[/size][/center]

[size=5]Requirements[/size]
[list]
[*]Survival Log 1.3.25706. A game update can break it until the mod is updated.[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/12]BepInEx for Survival Log[/url]. Install it first.[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/61]Exiled's Toolkit[/url] 0.51.0 or newer. Power Manager does not load without it. It keeps the panel key quiet while you type, shows messages as pop-ups while the panel is closed, applies settings changed on the Mod Manager's Mods screen without a restart, and lays out the HUD's tool buttons.[/*]
[*]Optional: [url=https://www.nexusmods.com/survivallog/mods/73]Mod Manager[/url]. With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file.[/*]
[*]Optional: [url=https://www.nexusmods.com/survivallog/mods/136]Wind Power[/url] 0.9.3 or newer. With it, the WindMultiplier setting changes how much power its turbines make, and with 0.9.4 or newer SmogOutput gives Heavy Smog some wind.[/*]
[/list]

[size=5]Installation[/size]
[list=1]
[*]Install [url=https://www.nexusmods.com/survivallog/mods/12]BepInEx[/url] [i](if no other mods were installed before, start the game once so BepInEx finishes setup, then quit)[/i].[/*]
[*]Install Exiled's Toolkit the same way. Download its zip and extract it into the game folder.[/*]
[*]Download the zip from the Files tab.[/*]
[*]Extract it into the game folder (the folder with [font=Courier New]SurvivalLog.exe[/font]). The zip holds a BepInEx folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
[code]C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\PowerManager.dll[/code][/*]
[/list]
If you use Game Rules or Machine Speed, update them to 0.7.0 or newer too: their power settings have moved here. Until you do, Power Manager leaves those settings to the old version and a message asks you to update it.

[size=5]Uninstall[/size]
Delete [font=Courier New]PowerManager.dll[/font] from the [font=Courier New]BepInEx\plugins[/font] folder. Devices the mod switched off to save the battery stay off. Switch them back on from the game's power panel.

[size=5]Configuration[/size]
Auto-refuel, its minutes, the load shedding level and the fuel order can be changed in the panel. Everything else, such as the key and the power and solar settings, can be changed in game on the Mod Manager's Mods screen, where changes take effect at once, or in [font=Courier New]BepInEx\config\com.dev.survivallog.powermanager.cfg[/font] while the game is closed. The cfg file explains each setting in English and Chinese, and [url=https://github.com/AnExiledDev/SurvivalLog-PowerManager/blob/main/CONFIG.md]CONFIG.md[/url] lists them all.

[size=5]Feedback[/size]
Found a bug or have an idea? Come say hi in the [url=https://discord.gg/pDrQtqbZgb]unofficial modding Discord for Survival Log[/url], or post in this page's Posts tab. For bugs, please include [font=Courier New]BepInEx\LogOutput.log[/font] and [font=Courier New]BepInEx\power-manager.log[/font].
To reach me directly, message [b]exiled.dev[/b] on Discord. You can find me in the [url=https://discord.gg/pDrQtqbZgb]unofficial modding Discord[/url] and the [url=https://discord.gg/MZGg4gQAUe]official Survival Log Discord[/url]. I'm also on X as [url=https://x.com/AnExiledDev]@AnExiledDev[/url]. My mods are on the [url=https://steamcommunity.com/id/AnExiledDev/myworkshopfiles?appid=4164790]Steam Workshop[/url] too.

[size=5]Source and license[/size]
Open source under MIT: [url=https://github.com/AnExiledDev/SurvivalLog-PowerManager]github.com/AnExiledDev/SurvivalLog-PowerManager[/url]

[line]
[size=5]简体中文[/size]

管理家里的电力，意味着要走到每台发电机跟前启动、关闭、添加燃料，还要猜蓄电池能撑多久。Power Manager 把这些都放进一个面板，在哪里都能打开。

[size=5]主要功能[/size]
[list]
[*][b]电量预测[/b]：蓄电池储存了多少电，家里发电和用电各多少，以及还要多久耗尽或充满。家里断电时，还会告诉你需要多少电才能恢复供电。[/*]
[*][b]发电机[/b]：列出每台燃油发电机和剩余燃料时间。可以单独「启动」「关闭」「加燃料」，也可以「全部启动」「全部关闭」「全部加燃料」。[/*]
[*][b]其他电源[/b]：列出太阳能板、风力发电机和蓄电池，以及各自的发电量或储电量。不发电的会说明原因。[/*]
[*][b]自动启动[/b]：为发电机开启游戏里的自动启动，并选择电量低于多少时启动，可以单独设置，也可以全部一起设置。[/*]
[*][b]从家中储物加燃料[/b]：燃料按你的燃料顺序从家里的储物中取用，不用走过去。[/*]
[*][b]燃料顺序[/b]：「燃料」标签页从上往下列出当作燃料的物品，以及你有多少。每个物品都会显示燃烧值和现有数量能用多久，并标出接下来会用哪一个。可以上移、下移、移除，或添加其他任何可燃物品，不管你有没有。移除的物品可以马上再加回来。不在列表中的物品永远不会被烧掉。默认先烧便条、信件、传单等没用的纸，再依次烧劣质酒精、普通酒精、烈性酒精，最后烧柴油。[/*]
[*][b]自动加燃料[/b]：一个默认关闭的选项，开启后运行中或设为自动启动的发电机剩余燃料少于 60 游戏分钟时会自动加满。分钟数可以修改。[/*]
[*][b]用电设备[/b]：按房间列出家里每个用电设备的耗电量和开关。每个房间都有「全部关闭」和「全部开启」按钮。可以按设备或房间搜索，也可以只看开着的、低优先级的、为省电已关闭的或未通电的设备。[/*]
[*][b]负载削减[/b]：把设备标为低优先级。停电期间电量低于 20% 时它们会关闭，回升 10 个百分点后重新开启。这个电量可以修改。[/*]
[*][b]电力和太阳能设置[/b]：蓄电池容量、设备耗电、市电何时切断（或是否切断）、「停电恐慌」、太阳能板发电量和恶劣天气下的发电量、发电机发电量和燃料消耗速度。这些设置原本在 Game Rules 和 Machine Speed 中。你在那里设置的数值会在首次带着 Power Manager 启动游戏时自动沿用。每个存档都可以有自己的电力设置：新存档可以在「自定义难度」里选，游戏中也可以在「模组」界面只为当前存档修改。[/*]
[*][b]风机[/b]：装了 [url=https://www.nexusmods.com/survivallog/mods/136]Wind Power[/url] 0.9.3 或更新版本时，WindMultiplier 设置能让它的风机多发电或少发电，就像 SolarMultiplier 对太阳能板一样。装了 Wind Power 0.9.4 或更新版本时，SmogOutput 设置能让「大雾霾天」也有风，风机那时也能发电（需要关闭 Wind Power 的 UseGameWind 设置）。没装 Wind Power 时不显示这些设置。这些设置不影响游戏里的风力发电机。[/*]
[*][b]HUD 按钮[/b]：左下角工具栏最上方的闪电按钮可以打开面板。[/*]
[*][b]提示信息[/b]：每次按下按钮后会有一行说明结果。面板关闭时，自动加燃料和负载削减的提示会以弹出通知显示。[/*]
[*][b]界面大小[/b]：UiScale 设置可以调整面板大小，设为 0 时跟随 Exiled's Toolkit 的界面大小。[/*]
[/list]

[size=5]快捷键[/size]
[list]
[*][b]Esc[/b]：关闭面板。[/*]
[/list]
面板按键默认不绑定，用 HUD 按钮打开面板。在配置中设置 PanelKey 后也可以用键盘打开。在输入框里打字时按键不起作用。面板打开时游戏的快捷键不起作用。

每个按钮的启动、关闭、自动启动、加燃料和开关都和游戏菜单里的完全一样，加燃料也会真的消耗物品。模组不会往存档里写入任何数据。你可以随时移除它，发电机和设备会保持原样。

支持英文、中文、韩文、日文、俄文、法文和西班牙文。韩文、日文、俄文、法文和西班牙文是机器翻译。游戏没有法语翻译包，想用法语请在 Toolkit 的「Language」设置中选择。

[size=5]已知问题[/size]
[list]
[*]关闭发电机时，它的自动启动也会关闭。游戏本来就会这样，之后可以在面板里重新开启。[/*]
[*]某些剧情事件期间游戏会锁定电源开关，此时无法切换任何东西。[/*]
[*]由 Defense Manager 控制供电的设备会显示出来，但不能在这里切换或标为低优先级。[/*]
[*]电量仍然偏低时，你手动重新打开的低优先级设备会再次被关闭。想让它保持开启，把它改回普通优先级。[/*]
[*]设备优先级按存档保存，所以新游戏要先保存一次才能标记低优先级设备。[/*]
[*]调低蓄电池容量后，超出新容量的储存电量会丢失。[/*]
[*]电量预计按家里每 10 分钟的发电和用电来算，游戏里的风力发电机也算在内。防御设施在战斗中开火、照明、装填或用电挡伤害时，会直接从蓄电池取电；雷击「避雷针」会给蓄电池充电。这两样都不在预计里，所以蓄电池可能比预计更早用完或充满。[/*]
[/list]

[url=https://www.nexusmods.com/survivallog/mods/73]获取 Mod Manager[/url]，在游戏里设置所有模组。[url=https://sldb.core-directive.com/zh/]打开 Survival Log 维基[/url]，物品、配方、地图一查就有。

[size=5]前置要求[/size]
[list]
[*]Survival Log 1.3.25706。游戏更新后模组可能暂时失效，直到模组更新为止。[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/12]BepInEx for Survival Log[/url]，请先安装。[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/61]Exiled's Toolkit[/url] 0.51.0 或更新版本。没有它本模组不会加载。它让面板按键在打字时不起作用，在面板关闭时把提示显示为弹出通知，让在 Mod Manager 的「模组」界面改动的设置无需重启即可生效，还负责排列 HUD 的工具按钮。[/*]
[*]可选：[url=https://www.nexusmods.com/survivallog/mods/73]Mod Manager[/url]。装了它，可以在游戏里它的「模组」界面修改每项设置，并看到每项的说明，不用打开配置文件。[/*]
[*]可选：[url=https://www.nexusmods.com/survivallog/mods/136]Wind Power[/url] 0.9.3 或更新版本。装了它，WindMultiplier 设置可以改变它的风机的发电量。装了 0.9.4 或更新版本时，SmogOutput 设置还能让「大雾霾天」有些风。[/*]
[/list]

[size=5]安装[/size]
[list=1]
[*]安装 [url=https://www.nexusmods.com/survivallog/mods/12]BepInEx[/url] [i]（如果之前没有装过其他模组，先启动一次游戏，让 BepInEx 完成初始化，然后退出）[/i]。[/*]
[*]用同样的方式安装 Exiled's Toolkit，下载它的压缩包并解压到游戏目录。[/*]
[*]在「文件」页下载压缩包。[/*]
[*]把压缩包解压到游戏目录（[font=Courier New]SurvivalLog.exe[/font] 所在的文件夹）。压缩包里带有 BepInEx 文件夹，DLL 会自动放到正确位置。如果提示合并文件夹，选择合并。解压后应为：
[code]C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\PowerManager.dll[/code][/*]
[/list]
如果你在用 Game Rules 或 Machine Speed，请一并更新到 0.7.0 或更新版本：它们的电力设置已经移到这里。更新之前，Power Manager 会把这些设置留给旧版本处理，并提示你更新。

[size=5]卸载[/size]
从 [font=Courier New]BepInEx\plugins[/font] 文件夹中删除 [font=Courier New]PowerManager.dll[/font]。模组为节省电量而关闭的设备会保持关闭，可以在游戏的电力面板中重新打开。

[size=5]配置[/size]
自动加燃料、它的分钟数、负载削减的电量和燃料顺序可以在面板里修改。其他设置，例如按键以及电力和太阳能设置，可以在游戏内 Mod Manager 的「模组」界面修改（立即生效），也可以在游戏关闭时编辑 [font=Courier New]BepInEx\config\com.dev.survivallog.powermanager.cfg[/font]。配置文件中每项设置都有中文说明，完整说明见 [url=https://github.com/AnExiledDev/SurvivalLog-PowerManager/blob/main/CONFIG.md]CONFIG.md[/url]（英文）。

[size=5]反馈[/size]
发现 bug 或有好点子？欢迎来 [url=https://discord.gg/pDrQtqbZgb]Survival Log 非官方模组 Discord[/url] 打个招呼，或在本页的「Posts」标签里发帖。报告 bug 时，请附上 [font=Courier New]BepInEx\LogOutput.log[/font] 和 [font=Courier New]BepInEx\power-manager.log[/font]。
想直接联系我，可以在 Discord 上给 [b]exiled.dev[/b] 发消息，我在 [url=https://discord.gg/pDrQtqbZgb]Survival Log 非官方模组 Discord[/url] 和 [url=https://discord.gg/MZGg4gQAUe]Survival Log 官方 Discord[/url] 里。也可以在 X 上找我：[url=https://x.com/AnExiledDev]@AnExiledDev[/url]。我的模组也发布在 [url=https://steamcommunity.com/id/AnExiledDev/myworkshopfiles?appid=4164790]Steam 创意工坊[/url]。

[size=5]源代码与许可[/size]
基于 MIT 许可开源：[url=https://github.com/AnExiledDev/SurvivalLog-PowerManager]github.com/AnExiledDev/SurvivalLog-PowerManager[/url]
