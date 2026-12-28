// Just enough of Root.html and the game's HUD page (UI/CoreUI/CoreUI1.html) for page.js and Exiled's Toolkit's page
// API (api.js) to run in Jint: the root document with its page iframes, the vuplex bridge, and clicks and other events
// that bubble. Test code only; nothing here ships.
var window = this;

var location = { protocol: 'https:' };

var intervals = [];

function setInterval(callback) {
  intervals.push(callback);

  return intervals.length;
}

// One run of every interval the scripts set, which is how the Toolkit's 250 ms page check runs.
function poll() {
  intervals.slice().forEach(function (callback) { callback(); });
}

// Held and never fired: the tests answer every press themselves, as the plugin does.
var timers = {};
var nextTimer = 1;

function setTimeout(callback) {
  timers[nextTimer] = callback;

  return nextTimer++;
}

function clearTimeout(id) {
  delete timers[id];
}

var FakeElement = class {
  constructor(tagName) {
    var element = this;

    // Browsers report HTML tag names in capitals, and page.js checks them that way.
    this.tagName = tagName.charAt(0) === '#' ? tagName : tagName.toUpperCase();
    this.id = '';
    this.parentElement = null;
    this.children = [];
    this.text = '';
    this.attrs = {};
    this.classes = [];
    this.listeners = {};
    this.style = {};
    this.value = '';
    this.disabled = false;
    this.scrollTop = 0;
    this.classList = {
      contains: function (name) { return element.classes.indexOf(name) >= 0; },
      add: function (name) { if (element.classes.indexOf(name) < 0) element.classes.push(name); }
    };
  }

  get parentNode() { return this.parentElement; }

  get firstChild() { return this.children.length ? this.children[0] : null; }

  get lastChild() { return this.children.length ? this.children[this.children.length - 1] : null; }

  get nextSibling() {
    var siblings = this.parentElement ? this.parentElement.children : [];

    return siblings[siblings.indexOf(this) + 1] || null;
  }

  get ownerDocument() { return document; }

  // In the page while some ancestor is a document's head or body.
  get isConnected() {
    for (var element = this; element; element = element.parentElement) {
      if (element.isRoot) return true;
    }

    return false;
  }

  get nextElementSibling() {
    var siblings = this.parentElement ? this.parentElement.children : [];

    for (var i = siblings.indexOf(this) + 1; i > 0 && i < siblings.length; i++) {
      if (siblings[i].tagName !== '#text') return siblings[i];
    }

    return null;
  }

  get className() { return this.classes.join(' '); }

  set className(value) { this.classes = String(value).split(' ').filter(function (name) { return name !== ''; }); }

  // As in a browser: an element's text is all of its descendants' text, and setting it replaces the children.
  get textContent() {
    return this.text + this.children.map(function (child) { return child.textContent; }).join('');
  }

  set textContent(value) {
    this.children.slice().forEach(function (child) { this.removeChild(child); }, this);
    this.text = value == null ? '' : String(value);
  }

  hasAttribute(name) { return Object.prototype.hasOwnProperty.call(this.attrs, name); }

  getAttribute(name) { return this.hasAttribute(name) ? this.attrs[name] : null; }

  setAttribute(name, value) { this.attrs[name] = String(value); }

  blur() { fire(this, 'focusout'); }

  removeAttribute(name) { delete this.attrs[name]; }

  addEventListener(type, listener) {
    (this.listeners[type] = this.listeners[type] || []).push(listener);
  }

  // A fragment's children move into the parent, as in a browser.
  appendChild(child) {
    if (child.tagName === '#fragment') {
      child.children.slice().forEach(function (moved) { this.appendChild(moved); }, this);

      return child;
    }

    if (child.parentElement) child.parentElement.removeChild(child);

    child.parentElement = this;
    this.children.push(child);

    return child;
  }

  insertBefore(child, before) {
    if (!before) return this.appendChild(child);

    if (child.parentElement) child.parentElement.removeChild(child);

    child.parentElement = this;
    this.children.splice(this.children.indexOf(before), 0, child);

    return child;
  }

  replaceChild(child, old) {
    if (child.parentElement) child.parentElement.removeChild(child);

    this.children[this.children.indexOf(old)] = child;
    child.parentElement = this;
    old.parentElement = null;

    return old;
  }

  removeChild(child) {
    this.children = this.children.filter(function (c) { return c !== child; });
    child.parentElement = null;

    return child;
  }

  remove() {
    if (this.parentElement) this.parentElement.removeChild(this);
  }

  contains(other) {
    for (var element = other; element; element = element.parentElement) {
      if (element === this) return true;
    }

    return false;
  }

  matches(selector) {
    var element = this;

    return selectorSteps(selector).every(function (step) { return matchesStep(element, step); });
  }

  closest(selector) {
    for (var element = this; element; element = element.parentElement) {
      if (element.matches(selector)) return element;
    }

    return null;
  }

  querySelectorAll(selector) {
    searches++;

    return descendantsOf([this]).filter(function (element) { return element.matches(selector); });
  }

  querySelector(selector) {
    return this.querySelectorAll(selector)[0] || null;
  }
};

// Every querySelector, querySelectorAll and getElementById the script runs, so a test can see that a poll where nothing
// changed searched nothing.
var searches = 0;

// Compound selectors of a tag, classes, ids and attributes ("iframe", ".pm-hud-btn", "[data-act]"); the script uses
// nothing else.
function selectorSteps(selector) {
  var steps = selector.match(/^[a-z]+|\.[\w-]+|#[\w-]+|\[[\w-]+\]/g) || [];

  if (steps.join('') !== selector) throw new Error('the fake page does not know the selector "' + selector + '"');

  return steps;
}

function matchesStep(element, step) {
  switch (step.charAt(0)) {
    case '.':
      return element.classList.contains(step.slice(1));
    case '#':
      return element.id === step.slice(1);
    case '[':
      return element.hasAttribute(step.slice(1, -1));
    default:
      return element.tagName === step.toUpperCase();
  }
}

function descendantsOf(roots) {
  var found = [];

  roots.forEach(function (root) {
    root.children.forEach(function walk(child) {
      found.push(child);
      child.children.forEach(walk);
    });
  });

  return found;
}

// href is the page's address; the Toolkit's page check skips a document without one, as it skips the about:blank a new
// iframe holds first.
var FakeDocument = class {
  constructor(href) {
    this.head = new FakeElement('head');
    this.body = new FakeElement('body');
    this.head.isRoot = true;
    this.body.isRoot = true;
    this.defaultView = { location: { href: href || 'about:blank' } };
  }

  createElement(tagName) { return new FakeElement(tagName); }

  createElementNS(namespace, tagName) { return new FakeElement(tagName); }

  createTextNode(text) {
    var node = new FakeElement('#text');

    node.textContent = text;

    return node;
  }

  createDocumentFragment() { return new FakeElement('#fragment'); }

  getElementById(id) {
    searches++;

    return descendantsOf([this.head, this.body]).filter(function (element) { return element.id === id; })[0] || null;
  }

  querySelectorAll(selector) {
    searches++;

    return descendantsOf([this.head, this.body]).filter(function (element) { return element.matches(selector); });
  }

  querySelector(selector) {
    return this.querySelectorAll(selector)[0] || null;
  }

  // Not counted as a search: in a browser this is a live list the document keeps up to date, which is what the
  // Toolkit's page check reads each time.
  getElementsByTagName(tagName) {
    var wanted = tagName.toUpperCase();

    return descendantsOf([this.head, this.body]).filter(function (element) { return element.tagName === wanted; });
  }
};

// Root.html's own document, which holds the page iframes.
var document = new FakeDocument();

// What the script posts to the plugin.
var posted = [];

window.vuplex = {
  postMessage: function (message) { posted.push(message); }
};

// The in-game HUD: a CoreUI1 iframe whose tool column already holds the game's bag button.
function openHud() {
  var frame = document.body.appendChild(new FakeElement('iframe'));
  var column = new FakeElement('div');

  frame.src = 'https://game.local/UI/CoreUI1/CoreUI1.html';
  frame.contentDocument = new FakeDocument(frame.src);
  column.className = 'vertical-tools';
  column.appendChild(new FakeElement('button'));
  frame.contentDocument.body.appendChild(column);

  return frame;
}

function hudButton() {
  var frame = document.querySelectorAll('iframe').filter(function (node) { return /CoreUI1/.test(node.src); })[0];

  return frame.contentDocument.querySelector('.pm-hud-btn');
}

function panel() {
  return document.getElementById('pm-root');
}

// Whether the player can see the element: nothing it sits in is hidden.
function isShown(element) {
  for (var node = element; node; node = node.parentElement) {
    if (node.style.display === 'none') return false;
  }

  return true;
}

// The text of the element that the player can see.
function shownText(element) {
  if (element.style.display === 'none') return '';

  return element.text + element.children.map(shownText).join('');
}

// The first button the player can see in the window for an action, or for an action and its arguments.
function panelButton(action, args) {
  return panelButtons(action).filter(function (node) { return args === undefined || node.getAttribute('data-args') === args; })[0];
}

function panelButtons(action) {
  return document.querySelectorAll('[data-act]').filter(function (node) { return node.getAttribute('data-act') === action && isShown(node); });
}

function field(name) {
  return document.querySelectorAll('input').filter(function (node) { return node.getAttribute('data-field') === name; })[0];
}

// An event of any type, bubbling from the target as focusin, focusout and input do in a browser.
function fire(target, type, extra) {
  var isStopped = false;
  var event = { type: type, target: target, stopPropagation: function () { isStopped = true; } };

  Object.keys(extra || {}).forEach(function (key) { event[key] = extra[key]; });

  for (var node = target; node && !isStopped; node = node.parentElement) {
    (node.listeners[type] || []).slice().forEach(function (listener) { listener(event); });
  }
}

// Typing into a text box: it takes focus, its value changes, and the page hears the input.
function type(input, text) {
  fire(input, 'focusin');
  input.value = text;
  fire(input, 'input');
}

// A click as the game's click-through delivers one: dispatched on whatever is under the pointer, greyed buttons
// included, bubbling up until a listener stops it (webui-core.js:33-36).
function click(target) {
  var isStopped = false;
  var event = { target: target, stopPropagation: function () { isStopped = true; } };

  for (var node = target; node && !isStopped; node = node.parentElement) {
    (node.listeners.click || []).slice().forEach(function (listener) { listener(event); });
  }
}

// Everything a node and the nodes inside it show, as one string, so two drawings can be compared whole.
function drawingOf(node) {
  return node.tagName + '#' + node.id + '.' + node.className + JSON.stringify(node.attrs) + JSON.stringify(node.style) + (node.src || '') + (node.disabled ? '!' : '') +
    '[' + node.text + '](' + node.children.map(drawingOf).join(',') + ')';
}

// The game's click-through tells the game only where these are, skipping disabled ones (webui-core.js:126, 140-145); a
// click anywhere else on a page goes on to the world behind it. An element is covered when it or something around it
// is registered.
var REGISTERED = ['.unity-interactive', 'button', 'input', 'select', 'a', '[data-interactive]'];

function isCoveredForClicks(element) {
  for (var node = element; node; node = node.parentElement) {
    if (!node.disabled && REGISTERED.some(function (selector) { return node.matches(selector); })) return true;
  }

  return false;
}
