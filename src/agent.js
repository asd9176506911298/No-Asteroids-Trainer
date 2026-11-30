// Runs inside the game's MAIN process (via its Node inspector). Nothing is written to disk.
// It attaches to the game window with Electron's debugger API, finds the game objects by their SHAPE
// (not by minified names) and runs small functions on them. Everything lives in memory only.
(async () => {
  const K = Symbol.for('na.trainer');
  if (globalThis[K]) return 'ready';
  const el = process.mainModule.require('electron');
  const bad = c => !c || (c.isDestroyed && c.isDestroyed()) || /^devtools:/i.test(c.getURL());
  // Candidate pages: real windows first (largest visible one first - a tiny splash/overlay window may exist too),
  // then any other web contents. If the game object is not found in one, we move on to the next.
  const area = c => { try { const w = el.BrowserWindow.fromWebContents ? el.BrowserWindow.fromWebContents(c) : null; if (!w) return 0; const b = w.getBounds(); return (w.isVisible() ? 1 : 0.01) * b.width * b.height; } catch (e) { return 0; } };
  const allWc = () => (el.webContents && el.webContents.getAllWebContents) ? el.webContents.getAllWebContents() : el.BrowserWindow.getAllWindows().map(w => w.webContents);
  let wcs = allWc().filter(c => !bad(c) && (!c.getType || c.getType() !== 'webview') && !/^(about:blank)?$/.test(c.getURL()));
  wcs.sort((a, b) => area(b) - area(a));
  if (!wcs.length) throw new Error('no game window yet (' + allWc().map(c => (c.getType ? c.getType() : '?') + ':' + c.getURL().slice(0, 60)).join(' | ') + ')');
  let ci = 0, wc0 = wcs[0], dbg = wc0.debugger;
  if (!dbg.isAttached()) dbg.attach('1.3');
  // every CDP call gets a timeout, so a busy / reloading page can never leave us hanging forever
  const send = (m, p, ms) => { let to; return Promise.race([dbg.sendCommand(m, p || {}), new Promise((_, rej) => { to = setTimeout(() => rej(new Error('cdp timeout: ' + m)), ms || 10000); })]).finally(() => clearTimeout(to)); };
  const A = { inst: null, tools: null, send, last: '', gen: 0, pend: {}, prog: '' };
  const onMsg = (ev, method) => {   // page (re)loaded: everything we found is stale, and a running scan must stop
    if (method === 'Runtime.executionContextsCleared' || method === 'Page.frameNavigated') { A.gen++; A.inst = null; A.tools = null; A.pend = {}; A.prog = ''; }
  };
  if (typeof dbg.on === 'function') dbg.on('message', onMsg);
  const tgt = () => (ci + 1) + '/' + wcs.length + ' ' + String(wc0.getURL()).slice(-50);
  // the game object was not found in this page: try the next candidate (if there is one)
  A.nextCand = () => {
    if (wcs.length < 2) return false;
    try { if (typeof dbg.removeListener === 'function') dbg.removeListener('message', onMsg); dbg.detach(); } catch (e) {}
    for (let k = 1; k <= wcs.length; k++) {
      const n = (ci + k) % wcs.length, c = wcs[n];
      if (bad(c)) continue;
      ci = n; wc0 = c; dbg = c.debugger;
      try { if (!dbg.isAttached()) dbg.attach('1.3'); } catch (e) { continue; }
      if (typeof dbg.on === 'function') dbg.on('message', onMsg);
      A.gen++; A.inst = null; A.tools = null; A.pend = {}; A.prog = '';
      return true;
    }
    return false;
  };

  // ---- Functions below run INSIDE the game page. For GAME ops `this` is the game object. ----
  const OPS = {
    status: function () {
      const s = this.state || {}, r = this.run, t = this[Symbol.for('na.t')], sp = window[Symbol.for('na.sp')];
      const el = s.shipTime && s.shipTime.elapsed;
      return { credits: s.credits, day: s.day, rev: s.rev, phase: this.phase, elapsed: el,
               air: r && r.air, airMax: r && r.airMax, flags: (t && t.f) || {}, speed: sp ? sp.scale : 1,
               found: t && t.found ? t.found.join(', ') : '', runKeys: (t && t.f && (t.f.jet || t.f.cargo) && r) ? Object.keys(r).filter(k => typeof r[k] === 'number' || (r[k] && typeof r[k] === 'object' && !Array.isArray(r[k]))).slice(0, 50).join(',') : '' };
    },
    setCredits: function (v) {
      v = Math.max(0, Math.min(1e12, Math.floor(+v) || 0));
      this.state.credits = v; if (this.changed) this.changed(); return v;
    },
    addOre: function (idx, amt) {
      const b = this.state.bank;
      if (!b || typeof b[idx] !== 'number') return -1;
      b[idx] = Math.max(0, Math.min(1e12, b[idx] + (+amt || 0)));
      if (this.changed) this.changed(); return b[idx];
    },
    setDay: function (d) {
      d = Math.max(1, Math.min(9999, Math.floor(+d) || 1));
      this.state.day = d; if (this.changed) this.changed(); return d;
    },
    setClock: function (h, m) {                       // clock = 07:00 at elapsed 0; 600 s per day, 25 s per game hour
      const s = this.state; if (!s.shipTime) return -1;
      const mins = (((+h || 0) * 60 + (+m || 0)) % 1440 + 1440) % 1440;
      const e = Math.max(0, Math.min(599.99, ((mins - 420 + 1440) % 1440) / 60 * 25));
      s.shipTime.elapsed = e; if (this.changed) this.changed(); return e;
    },
    flag: function (name, on) {
      const K = Symbol.for('na.t'); let S = this[K];
      if (!S) {
        S = this[K] = { f: {}, mx: {}, orig: {}, found: [], player: null };
        const isP = o => o && typeof o === 'object' && typeof o.fuel === 'number' && typeof o.fuelMax === 'number' && typeof o.speedMul === 'number' && 'jetMode' in o;
        S.findPlayer = root => {                       // look for the player object near the game object (bounded breadth-first walk)
          const seen = new Set([root]); let q = [root], n = 0;
          for (let d = 0; d < 3 && q.length; d++) {
            const nq = [];
            for (const o of q) {
              let ks; try { ks = Object.keys(o); } catch (e) { continue; }
              for (const k of ks) {
                if (++n > 4000) return null;
                let v; try { v = o[k]; } catch (e) { continue; }
                if (!v || typeof v !== 'object' || seen.has(v)) continue;
                if (isP(v)) return v;
                seen.add(v); nq.push(v);
              }
            }
            q = nq;
          }
          return null;
        }; const g = this;
        S.h = setInterval(() => {
          try {
            const r = g.run, s = g.state, f = S.f;
            if (f.oxygen && r && typeof r.air === 'number' && typeof r.airMax === 'number' && r.air < r.airMax) r.air = r.airMax;
            if (f.cargo && r && typeof r.cargoCap === 'number') {           // "Unlimited hold": only run.cargoCap (not holdCap = the ship row)
              if (!S.orig.cargoCap && r.cargoCap < 900000) S.orig.cargoCap = [r, r.cargoCap];
              if (r.cargoCap < 999999) r.cargoCap = 999999;
            }
            if (f.jet) {                                                     // "Infinite jetpack fuel": player.fuel = player.fuelMax
              let P = S.player;
              if (!P || typeof P.fuel !== 'number') P = S.player = S.findPlayer(g);
              if (P && typeof P.fuelMax === 'number' && P.fuelMax > 0 && P.fuel < P.fuelMax) P.fuel = P.fuelMax;
            }
            S.found = [];
            if (f.cargo && r && typeof r.cargoCap === 'number') S.found.push('run.cargoCap');
            if (f.jet && S.player) S.found.push('player.fuel');
            if (f.charges && s) {
              for (const k of ['charges', 'shaped', 'quake', 'singularity']) {
                const o = k === 'charges' ? s : s.gear;
                if (!o || typeof o[k] !== 'number') continue;
                if (o[k] > (S.mx[k] || 0)) S.mx[k] = o[k]; else if (o[k] < S.mx[k]) o[k] = S.mx[k];
              }
            }
          } catch (e) {}
        }, 50);
      }
      S.f[name] = !!on; if (name === 'charges') S.mx = {};
      if (name === 'cargo' && !on && S.orig.cargoCap) { try { S.orig.cargoCap[0].cargoCap = S.orig.cargoCap[1]; } catch (e) {} S.orig = {}; }
      return S.f;
    },
    // Global game speed: scales the clock the game reads (performance.now and the rAF timestamp).
    speed: function (scale) {
      const W = window, K = Symbol.for('na.sp'); let S = W[K];
      if (!S) {
        S = { scale: 1, now: performance.now.bind(performance), raf: W.requestAnimationFrame.bind(W) };
        S.r0 = S.now(); S.v0 = S.r0;
        S.vt = function (real) { return S.v0 + (real - S.r0) * S.scale; };
        performance.now = function () { return S.vt(S.now()); };
        W.requestAnimationFrame = function (cb) { return S.raf(function (t) { return cb(S.vt(t)); }); };
        W[K] = S;
      }
      const real = S.now(); S.v0 = S.vt(real); S.r0 = real;
      S.scale = Math.max(0.05, Math.min(20, +scale || 1)); return S.scale;
    },
    maxAll: function (table) {
      let n = 0;
      for (const p in table) {
        const k = p.split('.'); let o = this.state;
        for (let i = 0; i < k.length - 1 && o; i++) o = o[k[i]];
        const l = k[k.length - 1];
        if (o && typeof o[l] === 'number' && o[l] < table[p]) { o[l] = table[p]; n++; }
      }
      if (n && this.changed) this.changed();
      return n;
    },
    unlockTools: function (ids) {
      const ORDER = ['pickaxe', 'hammer', 'drill', 'laser', 'plasma', 'swarm', 'lance', 'slicer'];
      const s = this.state; if (!Array.isArray(s.tools)) return -1;
      let n = 0;
      for (const id of ids) {
        if (!s.tools.includes(id)) { s.tools.push(id); n++; }
        if (Array.isArray(s.toolsHad) && !s.toolsHad.includes(id)) s.toolsHad.push(id);
      }
      s.tools.sort((a, b) => ORDER.indexOf(a) - ORDER.indexOf(b));
      if (this.changed) this.changed(); return n;
    },
    stop: function () {
      const K = Symbol.for('na.t'), S = this[K];
      if (S) { clearInterval(S.h); delete this[K]; }
      const W = window, P = W[Symbol.for('na.sp')]; if (P) P.scale = 1;
      return 1;
    }
  };

  // TOOL ops: `this` is the array of tool definitions (id, radius, power, rate, reach, ...).
  const FIELDS = ['power', 'rate', 'radius', 'reach'];
  const TOPS = {
    list: function () {
      const K = Symbol.for('na.t0'), F = ['power', 'rate', 'radius', 'reach'];
      const cur = this.map(t => { const o = { id: t.id }; F.forEach(f => o[f] = t[f]); return o; });
      if (!this[K]) this[K] = JSON.parse(JSON.stringify(cur));      // original values, taken before our first edit
      return cur;
    },
    set: function (id, vals) {
      const K = Symbol.for('na.t0'), F = ['power', 'rate', 'radius', 'reach'];
      if (!this[K]) this[K] = JSON.parse(JSON.stringify(this.map(t => { const o = { id: t.id }; F.forEach(f => o[f] = t[f]); return o; })));
      const t = this.find(x => x.id === id); if (!t) return false;
      for (const f of F) if (typeof vals[f] === 'number' && isFinite(vals[f])) t[f] = vals[f];
      return true;
    },
    reset: function (id) {                       // no id = all tools, otherwise just that one
      const K = Symbol.for('na.t0'), F = ['power', 'rate', 'radius', 'reach']; if (!this[K]) return 0;
      let n = 0; for (const o of this[K]) { if (id && o.id !== id) continue; const t = this.find(x => x.id === o.id); if (t) { F.forEach(f => t[f] = o[f]); n++; } }
      return n;
    }
  };

  // Walk the closure scopes of window/document event listeners (they reach the bundle's module scope) and return the
  // objectId of the first variable whose value passes the shape test.
  async function scan(shapeDecl, wantArray) {
    const g = A.gen, t0 = Date.now();
    await send('Runtime.enable');
    const lst = await send('Runtime.evaluate', {
      expression: '(()=>{var a=[],t=[window,document];for(var i=0;i<t.length;i++){var o=getEventListeners(t[i]);for(var k in o)for(var j=0;j<o[k].length;j++)a.push(o[k][j].listener)}return a})()',
      includeCommandLineAPI: true, objectGroup: 'na' });
    if (!lst.result || !lst.result.objectId) return null;
    const props = await send('Runtime.getProperties', { objectId: lst.result.objectId, ownProperties: true }, 20000);
    const seen = new Set(); let nL = 0, nS = 0, nO = 0, step = '';
    const prog = () => { A.prog = 'listener ' + nL + '/' + props.result.length + ', scopes ' + nS + ', objects ' + nO + ' ' + step + ', ' + Math.round((Date.now() - t0) / 1000) + 's'; };
    // one call tests a whole batch of candidate objects (a bundle scope holds thousands of variables; one round trip each is far too slow)
    const BATCH = 150;
    const batchFn = 'function(){var f=' + shapeDecl + ';for(var i=0;i<arguments.length;i++){try{if(f.call(arguments[i])===true)return i}catch(e){}}return -1}';
    for (const p of props.result) {
      if (!/^\d+$/.test(p.name) || !p.value || !p.value.objectId) continue;
      nL++; if (A.gen !== g) return null; step = 'scopes'; prog();
      const fp = await send('Runtime.getProperties', { objectId: p.value.objectId, ownProperties: true });
      const sc = (fp.internalProperties || []).find(x => x.name === '[[Scopes]]');
      if (!sc) continue;
      const sp = await send('Runtime.getProperties', { objectId: sc.value.objectId, ownProperties: true });
      for (const e of sp.result) {
        if (!/^\d+$/.test(e.name) || !e.value || /^Global/.test(e.value.description || '')) continue;
        step = 'vars'; prog();
        const vars = await send('Runtime.getProperties', { objectId: e.value.objectId, ownProperties: true }, 20000);
        // the same scope is reachable from many listeners: skip it when its variable names were already tested
        const sig = vars.result.map(v => v.name).join(',');
        if (seen.has(sig)) continue; seen.add(sig); nS++;
        const cands = [];
        for (const v of vars.result) {
          if (!v.value || v.value.type !== 'object' || !v.value.objectId) continue;
          if (wantArray ? v.value.subtype !== 'array' : !!v.value.subtype) continue;
          cands.push(v.value.objectId);
        }
        for (let i = 0; i < cands.length; i += BATCH) {
          if (A.gen !== g) return null;
          const chunk = cands.slice(i, i + BATCH); nO += chunk.length; step = 'test'; prog();
          const r = await send('Runtime.callFunctionOn', { objectId: chunk[0], functionDeclaration: batchFn,
            arguments: chunk.map(id => ({ objectId: id })), returnByValue: true }, 20000);
          const idx = r.result && r.result.value;
          if (typeof idx === 'number' && idx >= 0) return chunk[idx];
        }
      }
    }
    A.last = 'listeners=' + nL + ', scopes=' + nS + ', objects=' + nO;
    return null;
  }
  const GAME_SHAPE = 'function(){var s=this&&this.state;return !!(s&&typeof s.credits==="number"&&typeof this.changed==="function")}';
  const TOOL_SHAPE = 'function(){return Array.isArray(this)&&this.length>=4&&!!this[0]&&this[0].id==="pickaxe"&&typeof this[0].radius==="number"&&typeof this[0].power==="number"}';

  A.run = async (name, args) => {
    const isTool = name.indexOf('tools.') === 0, fn = isTool ? TOPS[name.slice(6)] : OPS[name];
    for (let attempt = 0; attempt < 2; attempt++) {
      const slot = isTool ? 'tools' : 'inst';
      if (!A[slot]) {
        // The scan can take a while on a slow machine. Run it in the background ONCE and answer 'scanning' meanwhile,
        // so the trainer never times out and never starts a second scan on top of the first.
        if (!A.pend[slot]) {
          const g = A.gen; A.miss = '';
          const pr = scan(isTool ? TOOL_SHAPE : GAME_SHAPE, isTool)
            .then(id => { if (A.gen !== g) return; A[slot] = id; A.miss = id ? '' : (isTool ? 'tool table' : 'game object') + ' not found (' + A.last + ') page ' + tgt(); if (!id && !isTool) A.nextCand(); })
            .catch(e => { if (A.gen === g) A.miss = 'scan failed: ' + String(e && e.message || e); })
            .then(() => { if (A.gen === g) A.pend[slot] = null; });
          A.pend[slot] = pr;
        }
        if (A.pend[slot]) return JSON.stringify({ ok: false, err: 'scanning ' + A.prog });
        if (!A[slot]) return JSON.stringify({ ok: false, err: A.miss || 'not found' });
      }
      let r;
      try {
        r = await send('Runtime.callFunctionOn', { objectId: A[slot], functionDeclaration: fn.toString(),
                       arguments: (args || []).map(v => ({ value: v })), returnByValue: true });
      } catch (e) { r = { exceptionDetails: { text: String(e && e.message || e) } }; }
      if (!r.exceptionDetails) {
        if (name === 'flag' && args && args[0] === 'jet' && args[1]) setTimeout(() => A.ensurePlayer(), 400);
        return JSON.stringify({ ok: true, v: r.result.value });
      }
      A[slot] = null;   // stale (page reloaded?) -> look it up again once
      A.lastErr = JSON.stringify(r.exceptionDetails).slice(0, 300);
    }
    return JSON.stringify({ ok: false, err: 'call failed: ' + (A.lastErr || '') });
  };

  A.devtools = () => {
    if (wc0.isDestroyed && wc0.isDestroyed()) return 'gone';
    wc0.openDevTools({ mode: 'detach' }); return 'ok';
  };

  A.detach = async () => {
    try { await A.run('stop'); } catch (e) {}
    try { await send('Runtime.releaseObjectGroup', { objectGroup: 'na' }); } catch (e) {}
    try { dbg.detach(); } catch (e) {}
    delete globalThis[K];
    setTimeout(() => { try { process.mainModule.require('inspector').close(); } catch (e) {} }, 300);
    return 'bye';
  };

  // Fallback for the jetpack: if the player object is not reachable from the game object, find it by shape in the closure scopes.
  const PLAYER_SHAPE = 'function(){return typeof this.fuel==="number"&&typeof this.fuelMax==="number"&&typeof this.speedMul==="number"&&"jetMode" in this}';
  A.ensurePlayer = async () => {
    try {
      if (!A.inst || A.pend.player) return;
      const has = await send('Runtime.callFunctionOn', { objectId: A.inst, returnByValue: true,
        functionDeclaration: 'function(){var S=this[Symbol.for("na.t")];return !!(S&&S.player)}' });
      if (has.result && has.result.value) return;
      A.pend.player = true;
      const id = await scan(PLAYER_SHAPE, false);
      A.pend.player = false;
      if (id) await send('Runtime.callFunctionOn', { objectId: A.inst, functionDeclaration: 'function(p){var S=this[Symbol.for("na.t")];if(S)S.player=p}', arguments: [{ objectId: id }], returnByValue: true });
    } catch (e) { A.pend.player = false; }
  };

  globalThis[K] = A;
  return 'ready';
})()
