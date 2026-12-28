// Power Manager's web half. Runs in Root.html, the document every game page iframe sits in. Draws the window over all of
// them: the battery and the buttons for every generator on the left, then what makes power, then what uses it, with a tab
// for the fuel order and one for settings. It also puts a button in the HUD's tool column (bottom left, above the phone
// and bag buttons) through Exiled's Toolkit. Talks to the plugin through the Toolkit's send ("slmod|powermanager|<verb>")
// and is driven by window.__slpower. The plugin sends only the parts of the view that changed, and only what shows them
// is drawn again.
(function () {
  if (window.__slpower) return;

  var PREFIX = 'slmod|powermanager|';
  var HUD_CLASS = 'pm-hud-btn';
  // Where the button sits in the tool column among the other mods' buttons (Exiled's Toolkit sorts them by this).
  var DOCK_ORDER = 50;
  var UI_SIZE_NAME = 'PowerManager';
  var BUSY_TIMEOUT_MS = 5000;
  // How many devices are drawn at first, and how many more each time the list is scrolled to its end.
  var DEVICE_STEP = 60;
  var FUEL_STEP = 40;
  // The game brings lost power back once what is stored and made is over this many times the use of 10 minutes.
  var RECOVER_TIMES = 5;
  var SVG_NS = 'http://www.w3.org/2000/svg';
  var BOLT_PATH = 'M13 2L4 14h6l-1 8 9-12h-6z';
  var TABS = ['power', 'fuel', 'settings'];
  var TAB_WORD = { power: 'tabPower', fuel: 'tabFuel', settings: 'tabSettings' };
  var FORECAST_WORD = { CityPower: 'fcCity', NoBattery: 'fcNoBattery', Steady: 'fcSteady', Draining: 'fcDraining', Charging: 'fcCharging', Empty: 'fcEmpty', Full: 'fcFull' };
  // Why a source makes nothing, and what a battery is doing, by the names the game gives them.
  var REASON_WORD = {
    night: 'rNight', bad_weather: 'rWeather', no_light: 'rLight', no_mouse: 'rRats', no_food: 'rFood', grid_power: 'rCity', battery_full: 'rFull',
    indoor: 'rIndoor', no_wind: 'rWind', lightning_wait: 'rLightning'
  };
  var BATTERY_WORD = { full: 'bFull', empty: 'bEmpty', charge: 'bCharge', discharge: 'bInUse', idle: 'bIdle' };
  // The plugin keeps every number in range and to its step; these only grey out a button at the end of the range.
  var STEPS = {
    autominutes: { min: 10, max: 1440, step: 10 },
    shedbelow: { min: 0, max: 90, step: 5 }
  };
  var AUTO_AT = { min: 10, max: 90, step: 10 };
  // Which devices the list shows: [filter, its words, whether a device is in it, whether it is offered with none].
  var SHOWS = [
    ['all', 'fAll', function () { return true; }, true],
    ['on', 'on', function (dev) { return dev.on; }, true],
    ['low', 'low', function (dev) { return dev.low; }, true],
    ['shed', 'fShed', function (dev) { return dev.shed; }, false],
    ['cut', 'noPower', function (dev) { return dev.cut; }, false]
  ];
  var LOCAL = {
    tab: function (tab) { state.tab = tab; render(); },
    show: function (show) { state.show = show; restartDevices(); drawDevices(); },
    clearfind: function () { clearFind('find'); },
    clearfuel: function () { clearFind('findfuel'); }
  };

  var state = { data: emptyData(), isOpen: false, isLive: false, key: '', tab: 'power', show: 'all', find: '', findfuel: '', shown: DEVICE_STEP, fuelShown: FUEL_STEP, typing: null };
  var ui = null;
  var isBusy = false;
  var busyTimer = 0;
  var hasReportedHudPlaced = false;

  // The Toolkit's page API (window.ExiledToolkit). The game can run its script after this one, so this stays null
  // until it has; the HUD button and the messages to the plugin start then.
  var etk = null;
  // The bolt button in the HUD's tool column. The Toolkit keeps it there and writes changes into it in place.
  var hudButton = null;

  function emptyData() {
    return { game: false, battery: null, gens: [], sources: [], devs: [], order: [], spare: [], set: null };
  }

  // The plugin sends the words in the game's language before every call, so a missing one is a bug; its key shows.
  function say(key) {
    var words = window.__slpowerWords || {};
    var text = words[key] || key;

    for (var i = 1; i < arguments.length; i++) text = text.split('{' + (i - 1) + '}').join(String(arguments[i]));

    return text;
  }

  // Through the Toolkit's bridge. Nothing goes before its page API is there; the page says it is ready once it is.
  function send(message) {
    if (etk) etk.send(PREFIX, message);
  }

  // The game keeps the web view's keyboard off, so the plugin turns it on while a text box has focus.
  function typing(box) {
    if (state.typing === box) return;

    state.typing = box;
    send('focus|' + (box ? '1' : '0'));
  }

  // One press at a time: a double click would otherwise ask twice. Every press is answered by a status line, which
  // frees the buttons; the timer frees them anyway if that answer never comes.
  function sendAction(message) {
    if (isBusy) return;

    isBusy = true;
    clearTimeout(busyTimer);
    busyTimer = setTimeout(clearBusy, BUSY_TIMEOUT_MS);
    send(message);
  }

  function clearBusy() {
    isBusy = false;
    clearTimeout(busyTimer);
  }


  // ---------- pieces ----------

  // The shared look, which the plugin sends ahead of this script.
  function look() {
    return window.ExiledLook;
  }

  function el(tag, className, content) {
    return look().el(document, tag, className, content);
  }

  function put(parent) {
    for (var i = 1; i < arguments.length; i++) {
      if (arguments[i]) parent.appendChild(arguments[i]);
    }

    return parent;
  }

  function write(node, content) {
    look().text(node, content);

    return node;
  }

  // Words that stay the same until the game's language changes. drawWords writes them.
  function word(node, key) {
    ui.words.push([node, key]);

    return node;
  }

  function drawWords() {
    ui.words.forEach(function (pair) {
      if (pair[0].tagName === 'INPUT') look().attr(pair[0], 'placeholder', say(pair[1]));
      else write(pair[0], say(pair[1]));
    });
  }

  function act(node, action, args) {
    look().attr(node, 'data-act', action);
    look().attr(node, 'data-args', args);

    return node;
  }

  function textBox(field, key) {
    var input = el('input');

    input.setAttribute('data-field', field);

    return word(input, key);
  }

  function heading(key) {
    var node = el('div', 'ex-h');

    node.pmCount = el('em');

    return put(node, word(el('span'), key), node.pmCount);
  }

  // An icon in a box of a fixed size. Without a picture, or with a broken one, the box shows the name's first letter.
  function pic(size) {
    var node = el('span', 'pm-pic ' + size);

    node.pmSize = size;
    node.pmImg = node.appendChild(el('img'));

    return node;
  }

  function drawPic(node, item) {
    var src = item && item.icon || '';
    var letter = item ? String(item.name || '?').charAt(0).toUpperCase() : '';

    if (node.pmSrc === src && node.pmLetter === letter) return node;

    node.pmSrc = src;
    node.pmLetter = letter;
    look().cls(node, 'pm-pic ' + node.pmSize + (src ? '' : ' none'));
    look().attr(node, 'data-letter', letter);
    look().img(node.pmImg, src);

    return node;
  }

  function onBrokenPicture(e) {
    var box = e.target && e.target.tagName === 'IMG' && e.target.parentNode;

    if (box && box.pmSize) look().cls(box, 'pm-pic ' + box.pmSize + ' none');
  }

  function drawPill(node, content, tone) {
    look().show(node, !!content);
    look().cls(node, 'ex-pill' + (tone ? ' ' + tone : ''));
    write(node, content);
  }

  function drawSwitch(node, isOn) {
    look().cls(node, 'ex-sw' + (isOn ? ' on' : ''));
  }

  // One line of the Settings tab.
  function settingRow(key, note, control) {
    return put(el('div', 'pm-setrow'), put(el('div', 'pm-lbl'), word(el('b'), key), note ? word(el('small'), note) : null), control);
  }

  function svg(path) {
    var node = document.createElementNS(SVG_NS, 'svg');
    var shape = document.createElementNS(SVG_NS, 'path');

    node.setAttribute('viewBox', '0 0 24 24');
    shape.setAttribute('d', path);
    shape.setAttribute('fill', 'currentColor');
    node.appendChild(shape);

    return node;
  }

  function idOf(thing) {
    return thing.id;
  }

  var CSS = [
    '#pm-root{z-index:2147483000}',
    '.pm-win{width:min(1400px,96vw);height:min(800px,92vh)}',
    '.pm-tabs{gap:4px;margin:0 6px 0 4px;border-radius:9px;overflow:hidden}',
    '.pm-tabs .ex-tab{flex:none;min-width:92px;padding:0 14px}',
    '.pm-pic{position:relative;display:inline-flex;align-items:center;justify-content:center;flex:none;color:#a9a196;font-weight:700}',
    '.pm-pic img{width:100%;height:100%;object-fit:contain}',
    '.pm-pic.none img{display:none}',
    '.pm-pic.none::after{content:attr(data-letter)}',
    '.p38{width:38px;height:38px}.p46{width:46px;height:46px;font-size:20px}',
    '.pm-line{display:flex;align-items:center;gap:8px}',
    '.pm-grow{flex:1;min-width:0}',
    '.pm-wrap>*{white-space:normal}',
    '.pm-notes{display:flex;flex-wrap:wrap;column-gap:10px;white-space:normal}.pm-notes span:empty{display:none}',
    // The left column
    '.pm-left{width:290px}',
    '.pm-left .ex-scroll{display:flex;flex-direction:column;gap:10px}.pm-left .ex-scroll>*{flex:none}',
    '.pm-box{display:flex;flex-direction:column;gap:6px;padding:12px;border-radius:10px;background:#14181b}',
    '.pm-pct{font-size:30px;font-weight:700;line-height:36px}',
    '.pm-box .ex-bar{height:8px;border-radius:4px}',
    '.pm-kv{display:flex;align-items:baseline;gap:8px}.pm-kv span{flex:1;min-width:0;color:#a9a196}.pm-kv b{font-size:15px}',
    '.pm-alert{padding:8px 10px;border-radius:8px;background:#4a2620;color:#ffd9d2}',
    '.pm-alert b,.pm-alert span{display:block}.pm-alert.soft{background:#443417;color:#ffe2ad}',
    '.pm-all{display:grid;grid-template-columns:1fr 1fr;gap:6px}',
    '.pm-all button{height:auto;min-height:36px;padding:6px 8px;white-space:normal;line-height:1.2}',
    '.pm-all .wide{grid-column:1/3}',
    // What makes power
    '.pm-makes{flex:0 0 400px;border-right:1px solid #ffffff1c}',
    '.pm-stack{display:flex;flex-direction:column;gap:6px}.pm-stack:empty{display:none}',
    '.pm-makes .ex-scroll>.ex-h{margin:14px 0 6px}.pm-makes .ex-scroll>.ex-h:first-child{margin-top:0}',
    '.pm-makes .ex-scroll,.pm-uses .ex-scroll,.pm-fuel .ex-scroll{padding-bottom:12px}',
    '.pm-gen{display:flex;flex-direction:column;gap:8px}',
    '.pm-gen .ex-bar{flex:1;height:6px}',
    '.pm-gen .pm-do>button{flex:1}',
    '.pm-gen .ex-step b{min-width:72px}',
    '.pm-src .ex-bar{width:90px;flex:none;height:6px}',
    '.pm-src>b{white-space:nowrap}',
    // What uses power
    '.pm-uses .ex-find{width:260px;margin:0 8px 0 auto}',
    '.pm-uses>.ex-h{flex:none}',
    '.pm-room{margin-bottom:12px}',
    '.pm-room .ex-h{min-height:30px;margin-bottom:6px;padding-right:2px}',
    '.pm-rows{display:grid;grid-template-columns:repeat(auto-fill,minmax(300px,1fr));gap:6px}',
    '.pm-dev{min-height:52px;contain:content}',
    '.pm-dev.off .pm-pic,.pm-dev.off .ex-two{opacity:.55}',
    '.pm-low{height:24px;padding:0 9px;border-radius:12px;font-size:11px;font-weight:400}',
    '.pm-clear{min-width:22px;height:22px;padding:0;border-radius:6px;font-size:12px}',
    // Fuel and settings
    '.pm-fuel{flex:1.35;border-right:1px solid #ffffff1c}',
    '.pm-add{flex:1;border:0}',
    '.pm-when{display:flex;flex-direction:column;align-items:flex-end;gap:3px;flex:none}',
    '.pm-fuel .ex-row{margin-bottom:4px;min-height:46px}',
    '.pm-num{width:20px;flex:none;color:#a9a196;text-align:center}',
    '.pm-out>.pm-pic,.pm-out>.ex-two{opacity:.55}',
    '.pm-move{width:28px;padding:0}',
    '.pm-set{display:flex;flex-direction:column;gap:6px;max-width:900px;padding-bottom:12px}',
    '.pm-set .ex-h{margin-top:12px}.pm-set .ex-h:first-child{margin-top:0}',
    '.pm-setrow{display:flex;align-items:center;gap:12px;min-height:44px;padding:8px 12px;border-radius:8px;background:#211b16}',
    '.pm-lbl{flex:1;min-width:0}.pm-lbl b,.pm-lbl small{display:block}.pm-lbl small{color:#a9a196;font-size:12px}',
    '.pm-setrow .ex-step b{min-width:92px}',
    '.pm-key{padding:3px 12px;border-radius:6px;background:#40372d}'
  ].join('\n');

  function build() {
    if (ui && document.body.contains(ui.root)) return;

    var root = el('div', 'ex-ui ex-mask');

    root.id = 'pm-root';
    root.style.display = 'none';
    ui = {
      root: root, win: el('div', 'ex-win pm-win unity-interactive'), sub: notes('ex-sub'), tabs: el('div', 'ex-tabs pm-tabs'), body: el('div', 'ex-cols'),
      status: el('div', 'ex-say'), keys: el('span'), words: [], seenWords: null
    };

    put(ui.win,
      put(el('div', 'ex-head'), put(el('div', 'ex-logo'), svg(BOLT_PATH)), put(el('div'), el('div', 'ex-title', 'Power Manager'), ui.sub), el('div', 'ex-gap'),
        ui.tabs, act(el('button', 'ex-x', 'X'), 'close')),
      put(ui.body, ui.away = word(el('div', 'ex-note'), 'noGame'), buildLeft(), buildMakes(), buildUses(), buildOrder(), buildSpare(), buildSettings()),
      put(el('div', 'ex-foot'), ui.status, ui.keys));
    root.appendChild(ui.win);
    document.body.appendChild(root);

    root.addEventListener('click', onClick);
    root.addEventListener('input', onInput);
    root.addEventListener('focusin', function (e) { typing(e.target.tagName === 'INPUT' ? e.target : null); });
    root.addEventListener('focusout', function () { typing(null); });
    // Clicks inside the window must not reach the game pages underneath; the mask itself closes nothing on purpose.
    root.addEventListener('mousedown', function (e) { e.stopPropagation(); });
    // Error events do not bubble, so they are caught on the way down.
    root.addEventListener('error', onBrokenPicture, true);

    if (etk) dressWindow();
  }

  // The window's style, and the player's UI size from the Toolkit. The full-screen mask always fills the screen, so the
  // window on it is what must fit. A window drawn before the Toolkit arrived gets both when it does.
  function dressWindow() {
    look().dress(document);
    etk.addStyle(document, 'pm-style', CSS);
    etk.size(ui.root, { mod: UI_SIZE_NAME, fit: ui.win });
  }

  function onClick(e) {
    var target = e.target.closest('[data-act]');

    if (!target) return;

    e.stopPropagation();

    if (target.disabled) return;

    var action = target.getAttribute('data-act');
    var args = target.getAttribute('data-args');

    if (LOCAL[action]) LOCAL[action](args);
    // Shutting the window gets no status line back, so it must not hold the buttons busy.
    else if (action === 'close') send(action);
    else if (action === 'room') switchRoom(target.pmRoom, args);
    else sendAction(args ? action + '|' + args : action);
  }

  function onInput(e) {
    var field = e.target.getAttribute('data-field');

    if (!field) return;

    state[field] = e.target.value;
    drawFound(field);
  }

  function clearFind(field) {
    state[field] = '';
    ui[field].value = '';
    drawFound(field);
  }

  function drawFound(field) {
    if (field === 'find') {
      restartDevices();
      drawDevices();
    } else {
      state.fuelShown = FUEL_STEP;
      ui.spare.scrollTop = 0;
      drawSpare();
    }
  }

  // A search box with a button that empties it.
  function searchBox(field, key, clear) {
    var input = ui[field] = textBox(field, key);

    ui[field + 'Clear'] = act(el('button', 'ex-btn pm-clear', 'X'), clear);

    return put(el('div', 'ex-find'), input, ui[field + 'Clear']);
  }

  function matches(name, find) {
    return !find || String(name).toLowerCase().indexOf(find) >= 0;
  }

  function finding(field) {
    look().show(ui[field + 'Clear'], state[field] !== '');

    return state[field].trim().toLowerCase();
  }

  function isLocked() {
    return !!(state.data.battery && state.data.battery.locked);
  }

  // Game minutes as the window words them: minutes under an hour, hours and minutes under a day, then days and hours.
  function duration(minutes) {
    var total = Math.max(0, Math.round(minutes));

    if (total < 60) return say('minutes', total);
    if (total < 1440) return say('hours', Math.floor(total / 60), total % 60);

    return say('days', Math.floor(total / 1440), Math.floor((total % 1440) / 60));
  }

  function forecast(battery) {
    var word = FORECAST_WORD[battery.fc] || 'fcSteady';

    return word === 'fcDraining' || word === 'fcCharging' ? say(word, duration(battery.mins)) : say(word);
  }

  // ===== Drawing =====

  function drawTabs() {
    look().list(ui.tabs, TABS, String, function (tab) { return act(el('button'), 'tab', tab); }, function (node, tab) {
      look().cls(node, 'ex-tab' + (state.tab === tab ? ' on' : ''));
      write(node, say(TAB_WORD[tab]));
    });
  }

  // Everything the open tab shows.
  function render() {
    var words = window.__slpowerWords;
    var isGame = !!state.data.game;
    var isPower = isGame && state.tab === 'power';
    var isFuel = isGame && state.tab === 'fuel';

    if (ui.seenWords !== words) {
      ui.seenWords = words;
      drawWords();
    }

    drawTabs();
    look().show(ui.away, !isGame && state.tab !== 'settings');
    look().show(ui.left, isPower || isFuel);
    look().show(ui.makes, isPower);
    look().show(ui.uses, isPower);
    look().show(ui.orderSide, isFuel);
    look().show(ui.spareSide, isFuel);
    look().show(ui.settings, state.tab === 'settings');
    drawParts(null);
    drawKeys();
  }

  // Draws what shows the parts of the view named in `changed`, or everything for null. Only the open tab is drawn.
  function drawParts(changed) {
    function has() {
      for (var i = 0; i < arguments.length; i++) if (!changed || changed[arguments[i]] !== undefined) return true;

      return false;
    }

    var isPower = state.tab === 'power';

    if (has('battery')) drawTitle();
    if (state.tab === 'settings') {
      if (has('set')) drawSettings();

      return;
    }

    if (!state.data.game) return;
    if (has('battery')) drawBattery();
    if (has('gens')) drawAllButtons();
    if (has('gens', 'order')) drawFuelLeft();
    if (isPower && has('gens')) drawGenerators();
    if (isPower && has('sources')) drawSources();
    if (isPower && has('set')) drawShedNote();
    if (isPower && has('devs', 'battery')) drawDevices(!has('devs'));
    if (!isPower && has('order', 'gens')) drawOrder();
    if (!isPower && has('spare')) drawSpare();
  }

  function drawTitle() {
    var battery = state.data.battery;

    drawNotes(ui.sub, battery ? [battery.cap > 0 ? say('batteryHead', battery.pct) : '', forecast(battery)] : []);
  }

  // ===== The left column: the battery, every generator at once, the fuel in storage =====

  function buildLeft() {
    ui.pct = el('b', 'pm-pct');
    ui.supply = el('span', 'ex-pill');
    ui.bar = put(el('div', 'ex-bar'), el('i'));
    ui.stored = el('div', 'ex-soft');
    ui.forecast = el('div');
    ui.making = el('b');
    ui.using = el('b');
    ui.dark = put(el('div', 'pm-alert'), word(el('b'), 'dark'), ui.darkNote = el('span'));
    ui.locked = word(el('div', 'pm-alert soft'), 'locked');
    ui.startAll = word(el('button', 'ex-btn'), 'startAll');
    ui.stopAll = word(el('button', 'ex-btn'), 'stopAll');
    ui.refuelAll = word(el('button', 'ex-go wide'), 'refuelAll');
    ui.autoAll = el('button', 'ex-btn wide');
    ui.lasts = el('b', 'ex-name');
    ui.lastsNote = el('div', 'ex-soft');

    return ui.left = put(el('div', 'ex-side pm-left'), put(el('div', 'ex-scroll'),
      ui.dark, ui.locked,
      put(el('div', 'pm-box'), word(el('div', 'ex-h'), 'battery'), put(el('div', 'pm-line'), ui.pct, el('span', 'pm-grow'), ui.supply), ui.bar, ui.stored, ui.forecast,
        put(el('div', 'pm-kv'), word(el('span'), 'making'), ui.making), put(el('div', 'pm-kv'), word(el('span'), 'using'), ui.using)),
      put(el('div', 'pm-box'), word(el('div', 'ex-h'), 'allGenerators'), put(el('div', 'pm-all'), act(ui.startAll, 'startall'), act(ui.stopAll, 'stopall'), act(ui.refuelAll, 'refuelall'), ui.autoAll)),
      put(el('div', 'pm-box'), word(el('div', 'ex-h'), 'fuelStock'), ui.lasts, ui.lastsNote)));
  }

  function drawBattery() {
    var battery = state.data.battery;
    var pct = Math.max(0, Math.min(100, battery.pct));

    look().show(ui.dark, battery.dark);
    write(ui.darkNote, say('darkNote', battery.cons * RECOVER_TIMES));
    look().show(ui.locked, battery.locked);
    write(ui.pct, say('percent', battery.pct));
    drawPill(ui.supply, say(battery.outage ? 'cityOff' : 'cityOn'), battery.outage ? 'warn' : 'good');
    look().cls(ui.bar, 'ex-bar' + (pct < 20 ? ' bad' : pct < 50 ? ' warn' : ''));
    look().bar(ui.bar, pct / 100);
    look().show(ui.stored, battery.cap > 0);
    write(ui.stored, say('stored', battery.stored, battery.cap));
    write(ui.forecast, forecast(battery));
    write(ui.making, battery.gen);
    write(ui.using, battery.cons);
    look().cls(ui.using, battery.outage && battery.cons > battery.gen ? 'ex-warn' : '');
  }

  function drawAllButtons() {
    var gens = state.data.gens;
    var isNone = gens.length === 0;
    var isAuto = gens.some(function (gen) { return gen.auto; });

    [ui.startAll, ui.stopAll, ui.refuelAll, ui.autoAll].forEach(function (node) { look().off(node, isNone); });
    act(write(ui.autoAll, say(isAuto ? 'autoAllOff' : 'autoAllOn')), 'autoall', isAuto ? '0' : '1');
  }

  // The burn value used every 10 minutes by the generators that run, or by all of them while none does.
  function burnRate() {
    var running = 0;
    var all = 0;

    state.data.gens.forEach(function (gen) {
      all += gen.rate;

      if (gen.on) running += gen.rate;
    });

    return { value: running || all, isRunning: running > 0 };
  }

  function drawFuelLeft() {
    var rate = burnRate();
    var burn = state.data.order.reduce(function (sum, line) { return sum + line.n * line.burn; }, 0);
    var isKnown = burn > 0 && rate.value > 0;

    write(ui.lasts, isKnown ? say('lasts', duration(burn / rate.value * 10)) : say('noFuel'));
    look().cls(ui.lasts, 'ex-name' + (burn > 0 ? '' : ' ex-bad'));
    look().show(ui.lasts, isKnown || burn === 0);
    look().show(ui.lastsNote, isKnown || rate.value === 0);
    write(ui.lastsNote, rate.value === 0 ? say('noGenerators') : say(rate.isRunning ? 'lastsRunning' : 'lastsAll'));
  }

  // ===== What makes power =====

  function buildMakes() {
    ui.gens = el('div', 'pm-stack');
    ui.noGens = word(el('div', 'ex-note'), 'noGenerators');
    ui.sources = el('div', 'pm-stack');
    ui.batteries = el('div', 'pm-stack');

    return ui.makes = put(el('div', 'ex-main pm-makes'), put(el('div', 'ex-scroll'),
      ui.gensHead = heading('generators'), ui.noGens, ui.gens,
      ui.sourcesHead = heading('sources'), ui.sources,
      ui.batteriesHead = heading('batteries'), ui.batteries));
  }

  function drawGenerators() {
    var gens = state.data.gens;

    write(ui.gensHead.pmCount, gens.length || '');
    look().show(ui.noGens, gens.length === 0);
    look().list(ui.gens, gens, idOf, makeGenerator, drawGenerator);
  }

  function makeGenerator() {
    var node = el('div', 'ex-card pm-gen');
    var bits = node.pmBits = {
      pic: pic('p46'), name: el('b'), note: notes(), pill: el('span'), fuel: el('span'), slots: el('span', 'ex-soft'), bar: put(el('div', 'ex-bar'), el('i')),
      power: el('button'), refuel: el('button'), autoSay: el('span', 'pm-grow'), auto: el('button'), less: el('button', 'ex-btn', '-'), at: el('b'), more: el('button', 'ex-btn', '+')
    };

    return put(node,
      put(el('div', 'pm-line'), bits.pic, put(el('div', 'ex-two pm-wrap'), bits.name, bits.note), bits.pill),
      put(el('div', 'pm-line'), bits.fuel, bits.bar, bits.slots),
      put(el('div', 'pm-line pm-do'), bits.power, bits.refuel),
      put(el('div', 'pm-line'), bits.autoSay, bits.auto, put(el('div', 'ex-step'), bits.less, bits.at, bits.more)));
  }

  function drawGenerator(node, gen) {
    var bits = node.pmBits;
    // The battery share the generator starts below, in tenths as the game keeps it; sent as a share (0.3 for 30%).
    var at = Math.round(gen.at / AUTO_AT.step) * AUTO_AT.step;

    drawPic(bits.pic, gen);
    write(bits.name, gen.name);
    drawNotes(bits.note, [gen.room, say('perTick', gen.on ? gen.makes : gen.rated)]);
    drawPill(bits.pill, say(gen.busy ? 'refuelling' : gen.on ? 'running' : 'stopped'), gen.busy ? 'warn' : gen.on ? 'good' : '');
    write(bits.fuel, gen.mins > 0 ? say('fuelLeft', duration(gen.mins)) : say('noFuel'));
    look().cls(bits.fuel, gen.mins > 0 ? '' : 'ex-bad');
    look().bar(bits.bar, gen.max > 0 ? gen.slots / gen.max : 0);
    write(bits.slots, say('slots', gen.slots, gen.max));
    look().cls(bits.power, 'ex-btn');
    act(write(bits.power, say(gen.on ? 'stop' : 'start')), gen.on ? 'stop' : 'start', gen.id);
    look().cls(bits.refuel, 'ex-btn');
    look().off(bits.refuel, gen.busy);
    act(write(bits.refuel, say('refuel')), 'refuel', gen.id);
    write(bits.autoSay, say('auto'));
    drawSwitch(bits.auto, gen.auto);
    act(bits.auto, 'auto', gen.id + '|' + (gen.auto ? '0' : '1'));
    write(bits.at, say('autoBelow', at));
    drawStep(bits.less, 'autoat', gen.id + '|' + share(at - AUTO_AT.step), at > AUTO_AT.min);
    drawStep(bits.more, 'autoat', gen.id + '|' + share(at + AUTO_AT.step), at < AUTO_AT.max);
  }

  // A small line of up to three separate notes, so none of them needs a mark between it and the next.
  function notes(className) {
    var node = el('small', (className || '') + ' pm-notes');

    node.pmSpans = [0, 1, 2].map(function () { return node.appendChild(el('span')); });

    return node;
  }

  function drawNotes(node, texts, tone) {
    node.pmSpans.forEach(function (span, i) { write(span, texts[i] || ''); });
    look().cls(node.pmSpans[1], tone || '');
  }

  function share(percent) {
    return String(Math.round(percent / 10) / 10);
  }

  function drawStep(node, action, args, isOn) {
    look().off(node, !isOn);
    act(node, action, args);
  }

  function drawSources() {
    var sources = state.data.sources.filter(function (source) { return source.cap === 0; });
    var batteries = state.data.sources.filter(function (source) { return source.cap > 0; });

    look().show(ui.sourcesHead, sources.length > 0);
    look().show(ui.batteriesHead, batteries.length > 0);
    write(ui.sourcesHead.pmCount, countOf(sources));
    write(ui.batteriesHead.pmCount, countOf(batteries));
    look().list(ui.sources, sources, sourceKey, makeSource, drawSource);
    look().list(ui.batteries, batteries, sourceKey, makeSource, drawSource);
  }

  function countOf(sources) {
    return sources.reduce(function (sum, source) { return sum + source.n; }, 0);
  }

  // Several alike share one row, and which of them comes first can change, so the row goes by what it shows.
  function sourceKey(source) {
    return source.name + '|' + source.room + '|' + source.reason;
  }

  function makeSource() {
    var node = el('div', 'ex-row pm-src');
    var bits = node.pmBits = { pic: pic('p38'), name: el('b'), note: notes(), bar: put(el('div', 'ex-bar'), el('i')), value: el('b') };

    return put(node, bits.pic, put(el('div', 'ex-two pm-wrap'), bits.name, bits.note), bits.bar, bits.value);
  }

  function drawSource(node, source) {
    var bits = node.pmBits;
    var isBattery = source.cap > 0;
    var why = isBattery ? BATTERY_WORD[source.status] : REASON_WORD[source.reason] || (source.makes > 0 ? '' : 'notUsed');

    drawPic(bits.pic, source);
    write(bits.name, source.n > 1 ? source.name + ' x' + source.n : source.name);
    drawNotes(bits.note, [source.room, say(why || 'makesNow'), source.cat > 0 ? say('catBonus', source.cat) : '']);
    look().show(bits.bar, isBattery);

    if (isBattery) look().bar(bits.bar, source.stored / source.cap);

    write(bits.value, isBattery ? source.stored + ' / ' + source.cap : source.makes > 0 ? '+' + source.makes : '0');
    look().cls(bits.value, isBattery ? '' : source.makes > 0 ? 'ex-good' : 'ex-soft');
  }

  // ===== What uses power =====

  function buildUses() {
    ui.shedNote = el('div', 'ex-soft');
    ui.shows = el('div', 'ex-chips');
    ui.rooms = el('div', 'ex-scroll');
    ui.noDevices = el('div', 'ex-note');
    ui.uses = put(el('div', 'ex-main pm-uses'), ui.devicesHead = put(heading('devices'), ui.findDevice = searchBox('find', 'findDevice', 'clearfind')), ui.shedNote, ui.shows, ui.noDevices, ui.rooms);
    ui.grow = look().grow(ui.rooms, moreDevices);

    return ui.uses;
  }

  function drawShedNote() {
    var set = state.data.set;

    write(ui.shedNote, set && set.shedBelow > 0 ? say('shedNote', set.shedBelow, set.restoreAt) : say('shedOffNote'));
  }

  function restartDevices() {
    state.shown = DEVICE_STEP;
    ui.rooms.scrollTop = 0;
  }

  function moreDevices() {
    if (state.shown >= (ui.found || 0)) return;

    state.shown += DEVICE_STEP;
    drawDevices();
    ui.grow.again();
  }

  // The devices by room, the biggest users first. A battery that only charged changes nothing here unless the game has
  // just locked or freed the switches.
  function drawDevices(isOnlyBattery) {
    if (isOnlyBattery === true && ui.drawnLock === isLocked()) return;

    ui.drawnLock = isLocked();

    var devs = state.data.devs;
    var find = finding('find');
    var show = SHOWS.filter(function (s) { return s[0] === state.show; })[0];

    // The last device of a filter that comes and goes has left it.
    if (!show[3] && !devs.some(show[2])) {
      show = SHOWS[0];
      state.show = show[0];
    }

    var found = devs.filter(function (dev) { return show[2](dev) && (matches(dev.name, find) || matches(dev.room, find)); });
    var rooms = byRoom(found);
    var left = state.shown;

    ui.found = found.length;
    write(ui.devicesHead.pmCount, devs.length || '');
    look().show(ui.shows, devs.length > 0);
    look().show(ui.findDevice, devs.length > 0);
    look().list(ui.shows, SHOWS.filter(function (s) { return s[3] || devs.some(s[2]); }), function (s) { return s[0]; }, function (s) {
      var node = act(el('button', 'ex-chip'), 'show', s[0]);

      node.pmSay = node.appendChild(el('span'));
      node.pmCount = node.appendChild(el('b'));

      return node;
    }, function (node, s) {
      look().cls(node, 'ex-chip' + (s === show ? ' on' : s[0] === 'cut' ? ' warn' : ''));
      write(node.pmSay, say(s[1]));
      write(node.pmCount, devs.filter(s[2]).length);
    });
    look().show(ui.noDevices, found.length === 0);
    write(ui.noDevices, say(devs.length === 0 ? 'noDevices' : 'noMatch'));

    // Rooms past the ones that fit wait for the scroll.
    rooms = rooms.filter(function (room) {
      room.shown = room.devs.slice(0, Math.max(0, left));
      left -= room.devs.length;

      return room.shown.length > 0;
    });
    look().list(ui.rooms, rooms, function (room) { return room.name; }, makeRoom, drawRoom);
  }

  function byRoom(devs) {
    var rooms = {};
    var list = [];

    devs.forEach(function (dev) {
      var key = '$' + dev.room;

      if (!rooms[key]) list.push(rooms[key] = { name: dev.room, devs: [], all: 0, uses: 0 });

      rooms[key].devs.push(dev);
      rooms[key].all += dev.w;

      if (dev.on && !dev.cut) rooms[key].uses += dev.w;
    });
    list.forEach(function (room) { room.devs.sort(function (a, b) { return b.w - a.w || (a.name < b.name ? -1 : a.name > b.name ? 1 : 0) || (a.id < b.id ? -1 : 1); }); });

    return list.sort(function (a, b) { return b.all - a.all || (a.name < b.name ? -1 : 1); });
  }

  function makeRoom() {
    var node = el('div', 'pm-room');
    var bits = node.pmBits = { name: el('span'), count: el('em'), uses: el('em', 'pm-grow'), off: el('button', 'ex-btn'), on: el('button', 'ex-btn'), rows: el('div', 'pm-rows') };

    act(bits.off, 'room', '0');
    act(bits.on, 'room', '1');

    return put(node, put(el('div', 'ex-h'), bits.name, bits.count, bits.uses, bits.off, bits.on), bits.rows);
  }

  function drawRoom(node, room) {
    var bits = node.pmBits;
    var free = isLocked() ? [] : room.devs.filter(function (dev) { return !dev.managed; });

    write(bits.name, room.name || say('elsewhere'));
    write(bits.count, room.devs.length);
    write(bits.uses, say('usesNow', Math.round(room.uses * 10) / 10));
    write(bits.off, say('allOff'));
    write(bits.on, say('allOn'));
    look().off(bits.off, !free.some(function (dev) { return dev.on; }));
    look().off(bits.on, !free.some(function (dev) { return !dev.on && !dev.use; }));
    bits.off.pmRoom = bits.on.pmRoom = room;
    look().list(bits.rows, room.shown, idOf, makeDevice, drawDevice);
  }

  // Every device of the room the filter and the search leave in, the ones further down the list too.
  function switchRoom(room, isOn) {
    sendAction('devices|' + room.devs.filter(function (dev) { return !dev.managed; }).map(idOf).join(',') + '|' + isOn);
  }

  function makeDevice() {
    var node = el('div', 'ex-row pm-dev');
    var bits = node.pmBits = { pic: pic('p38'), name: el('b'), note: notes(), low: el('button'), power: el('button') };

    return put(node, bits.pic, put(el('div', 'ex-two pm-wrap'), bits.name, bits.note), bits.low, bits.power);
  }

  // Why the device is as it is, when there is something to say.
  function deviceNote(dev) {
    if (dev.managed) return ['managed', ''];
    if (dev.shed) return ['shed', 'ex-warn'];
    if (dev.cut) return ['noPower', 'ex-bad'];
    if (dev.use && !dev.on) return ['onlyInUse', ''];

    return null;
  }

  function drawDevice(node, dev) {
    var bits = node.pmBits;
    var note = deviceNote(dev);

    look().cls(node, 'ex-row pm-dev' + (dev.on ? '' : ' off'));
    drawPic(bits.pic, dev);
    write(bits.name, dev.name);
    drawNotes(bits.note, [say('perTick', dev.w), note ? say(note[0]) : ''], note ? note[1] : '');
    look().cls(bits.low, 'ex-chip pm-low' + (dev.low ? ' on' : ''));
    write(bits.low, say('low'));
    act(bits.low, 'low', dev.id + '|' + (dev.low ? '0' : '1'));
    // Defense Manager runs its devices' power, and the game ignores a switch while it holds them.
    look().off(bits.low, dev.managed);
    drawSwitch(bits.power, dev.on);
    act(bits.power, 'device', dev.id + '|' + (dev.on ? '0' : '1'));
    look().off(bits.power, dev.managed || isLocked());
  }

  // ===== The fuel tab =====

  function buildOrder() {
    ui.order = el('div', 'ex-scroll pm-order');
    ui.noOrder = word(el('div', 'ex-note'), 'emptyOrder');

    return ui.orderSide = put(el('div', 'ex-main pm-fuel'), ui.orderHead = heading('fuelOrder'), word(el('div', 'ex-soft'), 'fuelNote'), ui.noOrder, ui.order);
  }

  function buildSpare() {
    ui.spare = el('div', 'ex-scroll pm-spare');
    ui.noSpare = el('div', 'ex-note');
    ui.spareSide = put(el('div', 'ex-main pm-fuel pm-add'), ui.spareHead = heading('otherFuel'), searchBox('findfuel', 'findFuel', 'clearfuel'), ui.noSpare, ui.spare);
    ui.growSpare = look().grow(ui.spare, function () {
      if (state.fuelShown >= (ui.foundFuel || 0)) return;

      state.fuelShown += FUEL_STEP;
      drawSpare();
      ui.growSpare.again();
    });

    return ui.spareSide;
  }

  // How many of it storage holds and its burn value; an item the game does not burn shows only the count.
  function fuelInfo(line) {
    return line.burn > 0 ? say('fuelInfo', line.n, line.burn) : say('inStorage', line.n);
  }

  function cfgOf(line) {
    return line.cfg;
  }

  function drawOrder() {
    var order = state.data.order;
    var rate = burnRate().value;
    var next = order.filter(function (line) { return line.n > 0 && line.burn > 0; })[0];

    write(ui.orderHead.pmCount, order.length || '');
    look().show(ui.noOrder, order.length === 0);
    look().list(ui.order, order, cfgOf, function () {
      var node = el('div', 'ex-row');
      var bits = node.pmBits = {
        num: el('span', 'pm-num'), pic: pic('p38'), name: el('b'), info: el('small'), next: el('span'), lasts: el('span', 'ex-soft'),
        up: el('button', 'ex-btn'), down: el('button', 'ex-btn'), remove: el('button', 'ex-btn danger')
      };

      return put(node, bits.num, bits.pic, put(el('div', 'ex-two pm-wrap'), bits.name, bits.info), put(el('div', 'pm-when'), bits.next, bits.lasts), bits.up, bits.down, bits.remove);
    }, function (node, line, i) {
      var bits = node.pmBits;

      look().cls(node, 'ex-row' + (line.n > 0 ? '' : ' pm-out'));
      write(bits.num, i + 1);
      drawPic(bits.pic, line);
      write(bits.name, line.name);
      write(bits.info, fuelInfo(line));
      drawPill(bits.next, line === next ? say('usedNext') : '', 'good');
      write(bits.lasts, line.n > 0 && line.burn > 0 && rate > 0 ? duration(line.n * line.burn / rate * 10) : '');
      drawStep(write(bits.up, say('up')), 'fuelup', line.cfg, i > 0);
      drawStep(write(bits.down, say('down')), 'fueldown', line.cfg, i < order.length - 1);
      act(write(bits.remove, say('removeFuel')), 'fueloff', line.cfg);
    });
  }

  function drawSpare() {
    var spare = state.data.spare;
    var find = finding('findfuel');
    var found = spare.filter(function (line) { return matches(line.name, find); });

    ui.foundFuel = found.length;
    write(ui.spareHead.pmCount, spare.length || '');
    look().show(ui.noSpare, found.length === 0);
    write(ui.noSpare, say(spare.length === 0 ? 'noOtherFuel' : 'noMatch'));
    look().list(ui.spare, found.slice(0, state.fuelShown), cfgOf, function () {
      var node = el('div', 'ex-row');
      var bits = node.pmBits = { pic: pic('p38'), name: el('b'), info: el('small'), add: el('button', 'ex-btn') };

      return put(node, bits.pic, put(el('div', 'ex-two pm-wrap'), bits.name, bits.info), bits.add);
    }, function (node, line) {
      var bits = node.pmBits;

      look().cls(node, 'ex-row' + (line.n > 0 ? '' : ' pm-out'));
      drawPic(bits.pic, line);
      write(bits.name, line.name);
      write(bits.info, fuelInfo(line));
      act(write(bits.add, say('addFuel')), 'fueladd', line.cfg);
    });
  }

  // ===== The settings tab =====

  function buildSettings() {
    ui.setKey = el('b', 'pm-key');
    ui.setAuto = el('button');

    return ui.settings = put(el('div', 'ex-main'), put(el('div', 'ex-scroll'), put(el('div', 'pm-set'),
      word(el('div', 'ex-h'), 'setGenerators'),
      settingRow('setAutoRefuel', 'setAutoRefuelDesc', ui.setAuto),
      settingRow('setAutoMinutes', 'setAutoMinutesDesc', ui.setMinutes = stepper()),
      word(el('div', 'ex-h'), 'setShedding'),
      settingRow('setShedBelow', 'setShedBelowDesc', ui.setShed = stepper()),
      word(el('div', 'ex-h'), 'setControls'),
      settingRow('setKey', 'setKeyDesc', ui.setKey))));
  }

  function stepper() {
    var node = el('div', 'ex-step');

    node.pmLess = el('button', 'ex-btn', '-');
    node.pmSay = el('b');
    node.pmMore = el('button', 'ex-btn', '+');

    return put(node, node.pmLess, node.pmSay, node.pmMore);
  }

  // Minus and plus send the value one step along; the plugin keeps it in range and sends back what it saved.
  function drawStepper(node, name, value, words) {
    var range = STEPS[name];

    write(node.pmSay, words);
    drawStep(node.pmLess, 'set', name + '|' + (value - range.step), value > range.min);
    drawStep(node.pmMore, 'set', name + '|' + (value + range.step), value < range.max);
  }

  function drawSettings() {
    var set = state.data.set;

    if (!set) return;

    drawSwitch(ui.setAuto, set.autoRefuel);
    act(ui.setAuto, 'set', 'autorefuel|' + (set.autoRefuel ? '0' : '1'));
    drawStepper(ui.setMinutes, 'autominutes', set.autoMinutes, duration(set.autoMinutes));
    drawStepper(ui.setShed, 'shedbelow', set.shedBelow, set.shedBelow > 0 ? say('percent', set.shedBelow) : say('off'));
    write(ui.setKey, set.key || say('keyNone'));
  }

  function drawKeys() {
    write(ui.keys, state.key ? say('keyClose', state.key) : say('escClose'));
  }

  // ===== What the plugin calls =====

  function take(changes) {
    Object.keys(changes || {}).forEach(function (part) { state.data[part] = changes[part]; });
  }

  // The whole view.
  function open(data) {
    build();
    take(data);
    state.isOpen = true;
    look().text(ui.status, '');
    render();
    ui.root.style.display = '';
  }

  // The parts of the view that changed. A game that came or went, or new words, draws everything again.
  function setData(changes) {
    take(changes);

    if (!state.isOpen || !changes) return;
    if (changes.game !== undefined || ui.seenWords !== window.__slpowerWords) render();
    else drawParts(changes);
  }

  function close() {
    state.isOpen = false;

    if (!ui) return;
    if (state.typing) state.typing.blur();

    ui.root.style.display = 'none';
  }

  function status(text) {
    build();
    clearBusy();

    // With the window closed the plugin shows the line as an Exiled's Toolkit toast instead.
    if (state.isOpen) write(ui.status, text);
  }

  // Whether a game is loaded, and the key that opens the window ('' when none): the HUD button is only shown in a game,
  // and both it and the window name the key.
  function live(isLive, key) {
    state.isLive = !!isLive;
    state.key = key || '';

    if (ui && state.isOpen) drawKeys();

    showHudState();
  }

  // Shown only in a game, with the panel key and the tip in the game's language. The Toolkit puts the button first in
  // the tool column, where the game's buttons do not move, and puts it back whenever the HUD page is rebuilt.
  function showHudState() {
    if (!hudButton) return;

    hudButton.update({ shown: state.isLive, key: state.key, tip: say('tip') });
  }

  function noteHudPlaced() {
    if (!hasReportedHudPlaced) send('diag|HUD button placed in the tool column');
    hasReportedHudPlaced = true;
  }

  // Runs once the Toolkit's page API is there: at once when its script ran first, else when it runs.
  function startWithToolkit(api) {
    etk = api;

    if (ui) dressWindow();

    hudButton = etk.addHudButton({
      id: HUD_CLASS, order: DOCK_ORDER, icon: BOLT_PATH, title: 'Power Manager', tip: say('tip'), key: state.key, shown: state.isLive,
      onClick: function () { send('toggle'); },
      onPlace: noteHudPlaced
    });
    send('ready');
  }

  window.__slpower = { open: open, setData: setData, close: close, status: status, live: live };
  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(startWithToolkit);
})();
