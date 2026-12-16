// Exercise the loader lifecycle with a simulated Unity boundary, not a simulated game.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");

const html = fs.readFileSync("Assets/WebGLTemplates/PocketArcade/index.html", "utf8");
const source = [...html.matchAll(/<script>([\s\S]*?)<\/script>/g)][0][1];

function fixture({ wasm = true, mobile = false } = {}) {
  function element() {
    return { hidden: false, disabled: false, textContent: "", dataset: {}, events: {},
      addEventListener(type, action) { this.events[type] = action; } };
  }
  const ids = Object.fromEntries(["unity-canvas", "loading-screen", "loading-description",
    "load-progress", "load-percent", "game-status", "fullscreen", "retry"].map(id => [id, element()]));
  ids.retry.hidden = true;
  const controls = ["Spin", "ResetGame", "ToggleSound", "ToggleMotion"].map(method => {
    const button = element();
    button.dataset.method = method;
    button.disabled = true;
    return button;
  });
  const details = element();
  const events = {};
  let script, progress, resolve, reject, reloaded = false;
  const calls = [];
  const context = {
    document: {
      getElementById: id => ids[id],
      querySelectorAll: () => controls,
      querySelector: () => details,
      createElement: () => (script = element()),
      body: { appendChild() {} }
    },
    window: { WebAssembly: wasm ? {} : undefined, devicePixelRatio: 3,
      matchMedia: () => ({ matches: mobile }),
      addEventListener(type, action) { events[type] = action; } },
    location: { reload() { reloaded = true; } },
    console: { error() {} },
    createUnityInstance(canvas, config, update) {
      assert.equal(config.devicePixelRatio, 1.5);
      progress = update;
      return new Promise((yes, no) => { resolve = yes; reject = no; });
    }
  };
  vm.runInNewContext(source, context);
  const instance = {
    SendMessage(...args) { calls.push(args); },
    SetFullscreen(value) { calls.push(["fullscreen", value]); }
  };
  return {
    ids, controls, details, events, calls, instance,
    script: () => script,
    progress: value => progress(value),
    resolve: () => resolve(instance),
    reject: () => reject(new Error("load failed")),
    reloaded: () => reloaded
  };
}

async function flush() { await new Promise(resolve => setImmediate(resolve)); }

(async () => {
  for (const readyFirst of [true, false]) {
    const f = fixture();
    f.script().onload();
    f.progress(0.95);
    assert.equal(f.ids["load-progress"].value, 95);
    if (readyFirst) f.events["arcade-ready"]();
    assert.equal(f.ids["loading-screen"].hidden, false);
    f.resolve();
    await flush();
    if (!readyFirst) {
      assert.equal(f.ids["loading-screen"].hidden, false);
      f.events["arcade-ready"]();
    }
    assert.equal(f.ids["loading-screen"].hidden, true);
    assert.ok(f.controls.every(button => !button.disabled));
    f.controls[0].events.click();
    assert.deepEqual(f.calls[0], ["Slot Game", "Spin"]);
    f.ids.fullscreen.events.click();
    assert.deepEqual(f.calls[1], ["fullscreen", 1]);
  }

  const offline = fixture();
  offline.script().onerror();
  assert.equal(offline.ids.retry.hidden, false);
  assert.ok(offline.controls.every(button => button.disabled));
  offline.ids.retry.events.click();
  assert.equal(offline.reloaded(), true);

  const rejected = fixture();
  rejected.script().onload();
  rejected.reject();
  await flush();
  assert.equal(rejected.ids.retry.hidden, false);
  assert.equal(rejected.ids["load-progress"].hidden, true);

  const unsupported = fixture({ wasm: false });
  assert.equal(unsupported.script(), undefined);
  assert.match(unsupported.ids["loading-description"].textContent, /cannot run/);

  const mobile = fixture({ mobile: true });
  assert.equal(mobile.details.open, true);
  console.log("PASS: Web loader readiness ordering, progress, bridge, failures, retry, and mobile controls.");
})().catch(error => { console.error(error); process.exitCode = 1; });
