// Aloft: painted floating islands, one small wanderer per live streamer, the printer on an island of its own and the
// offline channels as tiles still under the clouds. Clicking anyone opens a storybook. Art is in aloft-art.js,
// styles in aloft.css.
(() => {
  const { rng, SKIES, LANDS, DULL, THINGS, GUYS, HEADROOM, canvas, dot, oval, paintTile, tile, guy, thing, printer, paintSky } = AloftArt;
  const WORDS = ['No', 'One', 'Two', 'Three', 'Four', 'Five', 'Six', 'Seven', 'Eight', 'Nine', 'Ten', 'Eleven', 'Twelve'];
  const words = n => WORDS[n] ?? String(n);
  const root = document.documentElement;
  const still = matchMedia('(prefers-reduced-motion:reduce)');

  const active = () => root.dataset.layout === 'aloft';
  const holiday = () => root.classList.contains('xmas') ? 'xmas' : root.classList.contains('newyear') ? 'newyear' : '';
  const skyKey = () => (SKIES[root.dataset.palette] ? root.dataset.palette : 'sundown');
  const lands = () => holiday() === 'xmas' ? LANDS.map(l => ({ ...l, top: '#e4eef0', hi: '#ffffff', lo: '#8fb4bc' })) : LANDS;
  const seedOf = c => hash(c.login) % 233280;
  const av = c => `<span class="al-av" aria-hidden="true" style="background:${grad(c.login)}">${avatar(c)}</span>`;
  const count = n => Number(n).toLocaleString();
  const lastSlipOf = list => list.filter(c => c.lastSlipAt).sort((a, b) => new Date(b.lastSlipAt) - new Date(a.lastSlipAt))[0];

  /* ---------- who is who ---------- */
  // Each streamer keeps their wanderer for as long as the page is open; two share one only when all are taken.
  const cast = new Map();
  function castOf(live) {
    const used = new Set(), waiting = [];
    for (const c of live) {
      const i = cast.get(c.login);
      if (i === undefined || used.has(i)) waiting.push(c); else used.add(i);
    }
    for (const c of waiting) {
      let i = hash(c.login) % GUYS.length;
      if (used.size < GUYS.length) while (used.has(i)) i = (i + 1) % GUYS.length;
      cast.set(c.login, i);
      used.add(i);
    }
  }

  /* ---------- islands ---------- */
  // The page is rebuilt on every snapshot, so painted islands are kept here and put back rather than repainted.
  const isles = new Map();   // login ('' for the printer) -> { el, sig }
  const lows = new Map();    // offline login -> painted tile
  let seenLive = null;       // who was live last time, to raise only new arrivals
  let seenSlip;              // the newest slip last time, to feed the printer only for a new one
  // Heights of the two painted areas. The rebuilt page holds them open until they are filled again, or a reader who
  // has scrolled down would be thrown back up on every snapshot.
  let worldHeight = 0, offHeight = 0;

  function ground(bob, tw, land, seed, delay, full) {
    const r = rng(seed), skip = full ? [] : [[0, 0], [2, 0], [0, 2]].filter(() => r() > .72).map(String);
    let n = 0;
    for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) {
      if (skip.includes(String([i, j]))) continue;
      const drop = tw * (.42 + (i + j) * .17 - Math.abs(i - j) * .1 + r() * .16);
      const c = tile(tw, land, drop, Math.floor(r() * 9e4));
      c.className = 'al-t';
      c.style.left = (i - j) * tw / 2 - tw / 2 - 4 + 'px';
      c.style.top = (i + j - 2) * tw / 4 - tw / 4 - 5 + 'px';
      c.style.setProperty('--d', delay + n++ * .07 + 's');
      bob.append(c);
    }
    return skip;
  }

  // Positions are measured from the island's middle. c is null for the printer.
  function paintIsle(c, tw, delay) {
    const b = document.createElement('button'), seed = c ? seedOf(c) : 4242;
    const land = c ? lands()[seed % LANDS.length] : lands()[1];
    b.type = 'button';
    b.className = 'al-isle' + (c ? '' : ' al-hub');
    b.dataset.alWho = c ? c.login : '';
    b.style.cssText = `width:${tw * 3.1}px;height:${tw * 3.55}px;--oy:${tw * 1.75}px`;
    const bob = document.createElement('span');
    bob.className = 'al-bob';
    b.append(bob);
    const skip = ground(bob, tw, land, seed, delay, !c);
    const end = delay + .95;
    const put = (el, cx, cy, bx, by, wait, cls = 'al-t') => {
      el.className = cls;
      el.style.left = cx - bx + 'px';
      el.style.top = cy - by + 'px';
      el.style.setProperty('--d', wait + 's');
      return el;
    };
    if (c) {
      const r = rng(seed + 9), kinds = THINGS.map((_, i) => i).sort(() => r() - .5), pw = tw * .82;
      [[2, 0], [0, 2]].forEach(([i, j], n) => {
        if ((n && r() > .8) || skip.includes(String([i, j]))) return;
        bob.append(put(thing(kinds[n], pw), (i - j) * tw / 2, (i + j - 2) * tw / 4, pw / 2, pw * 1.25, delay + .7 + n * .08));
      });
      const ring = document.createElement('i');
      ring.className = 'al-ring';
      ring.style.cssText = `width:${tw * 1.5}px;height:${tw * .8}px;top:${tw * .2}px`;
      bob.append(ring);
      const gw = tw * 1.12, hop = document.createElement('span');
      hop.className = 'al-hop';
      hop.style.setProperty('--d', end + 's');
      const [shadow, sg] = canvas(gw, gw * .3);
      dot(sg, gw / 2, gw * .15, gw * .36, '#2b143660', gw * .12);
      bob.append(put(shadow, 0, tw * .22, gw / 2, gw * .15, end));
      hop.append(put(guy(cast.get(c.login), gw, holiday()), 0, tw * .22, gw / 2, gw * (1.16 + HEADROOM / 100), end, 'al-guy'));
      bob.append(hop);
    } else {
      const pw = tw * 2.1, u = pw / 140;
      bob.append(put(printer(pw), 0, tw * .3, pw / 2, pw * .78, delay + .75));
      const slip = document.createElement('span');
      slip.className = 'al-slip';
      slip.innerHTML = '<i></i>';
      slip.style.cssText = `left:${-20 * u}px;top:${tw * .3 - pw * .78 - 14 * u}px;width:${38 * u}px;height:${56 * u}px;transform:skewY(-24deg)`;
      bob.append(slip);
    }
    const plate = document.createElement('span');
    plate.className = 'al-plate';
    plate.style.setProperty('--d', end + 's');
    b.append(plate);
    return b;
  }

  // Temporary classes are dropped once played: putting the island back in the page would replay them.
  const playOnce = (el, cls, ms) => {
    el.classList.remove(cls);
    void el.offsetWidth;
    el.classList.add(cls);
    clearTimeout(el[cls]);
    el[cls] = setTimeout(() => el.classList.remove(cls), ms);
  };

  function isle(c, tw, delay, rising, s) {
    const key = c ? c.login : '';
    const sig = [tw.toFixed(1), holiday(), c ? cast.get(c.login) : ''].join('|');
    let kept = isles.get(key);
    const rise = rising || !kept && seenLive === null;
    if (!kept || kept.sig !== sig) isles.set(key, kept = { el: paintIsle(c, tw, rise ? delay : 0), sig });
    const el = kept.el;
    if (rise) playOnce(el, 'al-rise', (delay + 1.8) * 1000);

    const plate = el.querySelector('.al-plate');
    const html = c
      ? `${av(c)}<span><b>${esc(c.name)}</b><small>${count(c.viewers)} watching</small></span>`
      : `<span><b>${s.printerEnabled ? 'Printer ready' : 'Printer off'}</b><small>${s.slipsAnnounced} ${s.printerEnabled ? 'slip' : 'go-live'}${s.slipsAnnounced === 1 ? '' : 's'} so far</small></span>`;
    if (plate.alHtml !== html) plate.innerHTML = plate.alHtml = html;   // leave a loaded avatar alone
    el.setAttribute('aria-label', c
      ? `${c.name}, live with ${c.viewers} watching. Open details`
      : `${s.printerEnabled ? 'Printer ready' : 'Printer off'}. Open details`);
    // Bob by the clock, so putting the island back does not make it jump.
    el.style.setProperty('--bd', -((Date.now() / 1000 + seedOf(c || { login: '' }) % 70 / 10) % 14) + 's');
    return el;
  }

  function place(model) {
    const { s, liveShown, offShown } = model;
    const world = document.querySelector('.al-world');
    if (!world) return;
    const up = [...liveShown].sort((a, b) => new Date(a.startedAt) - new Date(b.startedAt));
    const searching = filter.trim() !== '';

    const W = world.clientWidth;
    const cells = [...up];
    const most = Math.max(2, Math.floor(W / 200)), n = up.length + (searching ? 0 : 1);
    const rows = Math.max(1, Math.ceil(n / most)), cols = Math.max(2, Math.ceil(n / rows));
    if (!searching) cells.splice(Math.min(up.length, Math.floor(cols / 2)), 0, null);   // null is the printer
    const cw = Math.min(W / Math.min(cols, Math.max(n, 2)), 300), tw = Math.min(72, cw / 3.12);
    const rowH = tw * 3.75, drop = tw * .95;
    let bottom = 0;
    cells.forEach((c, i) => {
      const row = Math.floor(i / cols), col = i % cols, inRow = Math.min(cols, cells.length - row * cols);
      const x = W / 2 + (col - (inRow - 1) / 2) * cw, y = tw * 2 + row * rowH + (col % 2 ? 0 : drop);
      const el = isle(c, tw, i * .16, !!c && seenLive !== null && !seenLive.has(c.login), s);
      el.style.left = x - tw * 1.55 + 'px';
      el.style.top = y - tw * 1.75 + 'px';
      el.style.zIndex = Math.round(y);
      world.append(el);
      bottom = Math.max(bottom, y + tw * 1.95);
      if (col < inRow - 1) {   // a stepping stone to the next island
        const stone = tile(tw * .42, lands()[1], tw * .3, 500 + i * 37);
        stone.style.cssText += `;position:absolute;left:${x + cw / 2 - tw * .23}px;top:${tw * 2 + row * rowH + drop / 2 - tw * .02}px;pointer-events:none`;
        world.append(stone);
      }
    });
    if (!up.length) {
      const p = document.createElement('p');
      p.className = 'al-none';
      p.textContent = model.emptyLive;
      p.style.paddingTop = bottom + 'px';
      world.append(p);
    }
    world.style.height = up.length ? bottom + 34 + 'px' : 'auto';

    const newest = lastSlipOf(s.channels)?.lastSlipAt || null;
    const hub = isles.get('')?.el;
    if (hub?.isConnected && seenSlip !== undefined && newest && newest !== seenSlip) playOnce(hub, 'al-printing', 2000);
    seenSlip = newest;
    seenLive = new Set(s.channels.filter(c => c.live).map(c => c.login));

    const offGrid = document.querySelector('.al-off');
    offGrid?.append(...offShown.map(c => {
      const key = c.login + '|' + holiday();
      let painted = lows.get(key);
      if (!painted) lows.set(key, painted = tile(92, DULL, 58, seedOf(c), 1.5));
      const b = document.createElement('button');
      b.type = 'button';
      b.className = 'al-low';
      b.dataset.alWho = c.login;
      b.append(painted);
      b.insertAdjacentHTML('beforeend', `${av(c)}<b>${esc(c.name)}</b>`);
      return b;
    }));
    worldHeight = world.offsetHeight;
    if (offGrid) offGrid.style.minHeight = '';
    offHeight = offGrid?.offsetHeight || 0;
  }

  /* ---------- sky ---------- */
  const sky = document.createElement('canvas');
  sky.id = 'al-sky';
  sky.setAttribute('aria-hidden', 'true');
  let skySig = '';
  // Painting a full-page sky takes long enough to feel, so each one is painted once per page size and copied from here.
  const skies = new Map();   // sky id -> { cv, sig }
  let size = null;           // what the sky was last measured as
  let ahead = 0;

  function skyCanvas(id) {
    const { W, H, horizon } = size, sig = [W, H, Math.round(horizon), holiday()].join('|');
    let kept = skies.get(id);
    if (kept?.sig !== sig) {
      const cv = kept?.cv || document.createElement('canvas');
      paintSky(cv, W, H, SKIES[id], [0, horizon * .32, horizon * .68, horizon * .97, horizon + 72, Math.max(H, horizon + 400)], horizon, holiday());
      skies.set(id, kept = { cv, sig });
    }
    return kept.cv;
  }

  // While the settings are open, paint the skies that could be picked next, one per turn so the panel stays usable.
  function paintAhead() {
    clearTimeout(ahead);
    ahead = setTimeout(() => {
      if (!active() || !size || document.querySelector('#settings').hidden) return;
      const sig = [size.W, size.H, Math.round(size.horizon), holiday()].join('|');
      const next = Object.keys(SKIES).find(id => skies.get(id)?.sig !== sig);
      if (!next) return;
      skyCanvas(next);
      paintAhead();
    }, 60);
  }
  document.addEventListener('click', e => { if (e.target.closest('#gear')) paintAhead(); });

  function backdrop() {
    const world = document.querySelector('.al-world');
    if (!world) return;
    sky.style.height = '0';   // so it does not hold the page open while measuring
    const W = document.body.clientWidth, H = Math.max(document.body.scrollHeight, innerHeight);
    const horizon = Math.max(420, world.getBoundingClientRect().bottom + scrollY + 6);
    const sig = [W, H, Math.round(horizon), skyKey(), holiday()].join('|');
    sky.style.width = W + 'px';
    sky.style.height = H + 'px';
    if (sig === skySig) return;
    skySig = sig;
    size = { W, H, horizon };
    const painted = skyCanvas(skyKey());
    sky.width = painted.width;
    sky.height = painted.height;
    sky.getContext('2d').drawImage(painted, 0, 0);
    paintAhead();
  }

  /* ---------- the book ---------- */
  const book = document.createElement('dialog');
  book.id = 'al-book';
  book.setAttribute('aria-labelledby', 'al-title');
  book.innerHTML = `<div class="al-receipt" aria-hidden="true"></div>
    <div class="al-book"><div class="al-pic"><canvas aria-hidden="true"></canvas></div><div class="al-page"></div></div>`;
  let who = null;        // login of the open story, '' for the printer
  let picSig = '';

  // The wanderers that can be paged through, in the order they went live.
  const livelist = () => snap.channels.filter(c => c.live).sort((a, b) => new Date(a.startedAt) - new Date(b.startedAt));

  function paintPic(c) {
    const cv = book.querySelector('canvas'), box = cv.parentElement, W = box.clientWidth, H = box.clientHeight;
    const sig = [who, c?.live, c ? cast.get(c.login) : '', skyKey(), holiday(), W, H].join('|');
    if (sig === picSig || !W) return;
    picSig = sig;
    const s = Math.min(W / 3.3, H / 3.4);
    paintSky(cv, W, H, SKIES[skyKey()], [0, H * .3, H * .6, H * .85, H, H * 1.3], H * .84, holiday());
    const g = cv.getContext('2d'), k = cv.width / W;
    g.lineJoin = g.lineCap = 'round';
    const draw = (el, x, y) => g.drawImage(el, x, y, el.width / 2, el.height / 2);
    const seed = c ? seedOf(c) : 4242, r = rng(seed), cx = W / 2, cy = H * .66;
    const land = c && !c.live ? DULL : lands()[c ? seed % LANDS.length : 1];
    for (let i = 0; i < 2; i++) for (let j = 0; j < 2; j++) {
      g.save();
      g.translate(cx + (i - j) * s * .7, cy + (i + j - 1) * s * .35);
      paintTile(g, s * 1.4, land, s * (.7 + (i + j) * .25), Math.floor(r() * 9e4));
      g.restore();
    }
    if (!c) { const w = s * 2.3; draw(printer(w), cx - w / 2, cy - w * .72); return; }
    if (!c.live) return;
    const w = s * 1.05, u = s * 1.9;
    draw(thing(seed % THINGS.length, w), cx - s * 1.2, cy - w * 1.25);
    dot(g, cx + s * .12, cy + s * .2, s * .62, '#2b143660', s * .2);
    draw(guy(cast.get(c.login), u, holiday()), cx + s * .12 - u / 2, cy + s * .2 - u * (1.16 + HEADROOM / 100));
  }

  function fillBook() {
    const s = snap, c = who ? s.channels.find(x => x.login === who) : null;
    if (who && !c) { book.close(); return; }
    const list = livelist(), i = list.indexOf(c);
    const rows = facts => `<dl>${facts.map(([k, v]) => `<dt>${k}</dt><dd>${v}</dd>`).join('')}</dl>`;
    let head, title, facts, acts = '', receipt = '';
    if (!c) {
      const last = lastSlipOf(s.channels);
      head = 'The printer';
      title = s.printerEnabled ? 'Warm, loaded and waiting for the next arrival.' : 'No printer is set up, so arrivals are only announced.';
      facts = [
        ['Printer', s.printerEnabled ? esc(s.printerName || 'File preview') : 'Console only'],
        [s.printerEnabled ? 'Slips so far' : 'Go-lives so far', s.slipsAnnounced],
        ['Last slip', last ? `${esc(last.name)}, ${hhmm(last.lastSlipAt)}` : 'None yet'],
      ];
    } else if (c.live) {
      head = `${av(c)}<span>${esc(c.name)}<small>Live since ${hhmm(c.startedAt)}</small></span>`;
      title = c.title || 'No title';
      facts = [
        ['Playing', esc(c.game || 'No category')],
        ['Watching', count(c.viewers)],
        ['Live for', `<span data-since="${esc(c.startedAt)}">${since(c.startedAt)}</span>`],
        ['Last slip', c.lastSlipAt ? hhmm(c.lastSlipAt) : 'Not yet'],
      ];
      acts = printButton(c, c.lastSlipAt && s.printerEnabled ? 'Print again' : 'Print slip');
      const state = printing.get(c.userId)?.state;
      if (state === 'busy' || state === 'done') receipt = `<b>${esc(c.name)}</b>is live, ${esc(c.game || 'no category')}`;
    } else {
      head = `${av(c)}<span>${esc(c.name)}<small>Offline</small></span>`;
      title = 'This tile hasn’t risen yet.';
      facts = [['Next slip', 'Prints when they go live'], ['Last slip', c.lastSlipAt ? hhmm(c.lastSlipAt) : 'None yet']];
    }
    if (c) acts += `<a href="https://twitch.tv/${encodeURIComponent(c.login)}" target="_blank" rel="noopener">Open on Twitch</a>`;
    const turn = i >= 0 && list.length > 1
      ? `<div class="al-turn"><button type="button" data-al-go="-1">Previous</button><span>${i + 1} of ${list.length} live</span><button type="button" data-al-go="1">Next</button></div>` : '';

    const page = book.querySelector('.al-page');
    const html = `<button type="button" class="al-x" aria-label="Close">×</button><div class="al-who">${head}</div><h2 id="al-title">${esc(title)}</h2>${rows(facts)}<div class="al-acts">${acts}</div>${turn}`;
    if (page.alHtml !== html) {
      // Keep the keyboard where it was; a button that is busy cannot hold it, so fall back to Close.
      const had = page.contains(document.activeElement) ? document.activeElement : null;
      const back = had && (had.matches('.pb') ? '.pb' : had.matches('a') ? 'a' : had.dataset.alGo ? `[data-al-go="${had.dataset.alGo}"]` : '.al-x');
      page.innerHTML = page.alHtml = html;
      if (back) (page.querySelector(back + ':not(:disabled)') || page.querySelector('.al-x')).focus({ preventScroll: true });
    }
    const slip = book.querySelector('.al-receipt');
    if (receipt) slip.innerHTML = receipt;
    slip.classList.toggle('out', !!receipt);
    paintPic(c);
  }

  function openBook(login) {
    who = login;
    if (!book.open) book.showModal();
    fillBook();
  }

  book.addEventListener('click', e => {
    if (e.target === book || e.target.closest('.al-x')) { book.close(); return; }
    const print = e.target.closest('button.pb');
    if (print) { if (print.dataset.print) printSlip(print.dataset.print); return; }
    const go = e.target.closest('[data-al-go]');
    if (!go) return;
    const list = livelist(), at = list.findIndex(c => c.login === who);
    openBook(list[(at + Number(go.dataset.alGo) + list.length) % list.length].login);
  });
  book.addEventListener('close', () => {
    document.querySelector(`#app [data-al-who="${CSS.escape(who ?? '')}"]`)?.focus({ preventScroll: true });
    who = null;
    picSig = '';
  });
  document.addEventListener('click', e => {
    const b = e.target.closest('#app [data-al-who]');
    if (b) openBook(b.dataset.alWho);
  });

  /* ---------- the narrator ---------- */
  // The headline types itself out whenever what it says changes, and carries on across re-renders.
  let line = '', typedFrom = 0, typing = 0;
  function headline() {
    const parts = line.split(' ');
    const shown = still.matches ? parts.length : Math.floor((Date.now() - typedFrom) / 110) + 1;
    // Unspoken words are laid out but unseen, so the page does not shift.
    return `${esc(parts.slice(0, shown).join(' '))}<span style="opacity:0"> ${esc(parts.slice(shown).join(' '))}</span>`;
  }
  function say(text) {
    if (text !== line) { line = text; typedFrom = Date.now(); }
    clearInterval(typing);
    const done = () => Date.now() - typedFrom >= line.split(' ').length * 110;
    if (still.matches || done()) return;
    typing = setInterval(() => {
      const el = document.querySelector('.al-line');
      if (el) el.innerHTML = headline();
      if (!el || done()) clearInterval(typing);
    }, 110);
  }

  function narrate(s, state) {
    if (state === 'Offline') return 'The wind has taken StreamStub. Calling it back.';
    if (state === 'Setup') return 'The islands need setting up first.';
    if (state === 'Retrying') return 'Clouds over Twitch. Looking again soon.';
    if (state === 'Starting') return 'Waiting for the first light.';
    const greeting = { xmas: 'Merry Christmas. ', newyear: 'Happy New Year. ' }[holiday()] || '';
    return s.liveCount
      ? `${greeting}${words(s.liveCount)} ${s.liveCount === 1 ? 'wanderer is' : 'wanderers are'} up in the light.`
      : `${greeting}The sky is quiet for now.`;
  }

  registerLayout({
    id: 'aloft',
    name: 'Aloft',
    palettes: ['sundown', 'wildwood', 'nightfall'].map(id => ({
      id, name: SKIES[id].name, swatch: [SKIES[id].sky[0], SKIES[id].sky[4]],
    })),
    render(model) {
      const { s, banner, statusTile, tools, liveShown, offShown, isFreshEvent } = model;
      castOf(s.channels.filter(c => c.live).sort((a, b) => new Date(a.startedAt) - new Date(b.startedAt)));
      say(narrate(s, statusTile[0]));

      const events = s.events.length
        ? `<ol>${s.events.map((e, i) => `<li class="${i === 0 && isFreshEvent ? 'new' : ''}"><time>${hhmm(e.at)}</time><span><b>${esc(e.name)}</b> rose into ${esc(e.game || 'the sky')}: ${esc(e.title)} · ${count(e.viewers)} watching</span></li>`).join('')}</ol>`
        : '<p>No go-lives yet. Streamers who go live while StreamStub is running will show up here.</p>';

      // The islands are painted elements, not markup, so they go in once this HTML is on the page. Rebuilding the page
      // also drops the focus, so note which island or tile had it first.
      const focused = document.activeElement?.closest?.('#app [data-al-who]')?.dataset.alWho;
      queueMicrotask(() => {
        // These scripts load in <head>, so there is no body to hang the sky and the book on until the first render.
        if (!sky.isConnected) document.body.prepend(sky);
        if (!book.isConnected) document.body.append(book);
        place(model);
        backdrop();
        if (focused !== undefined && !book.open) document.querySelector(`#app [data-al-who="${CSS.escape(focused)}"]`)?.focus({ preventScroll: true });
        if (book.open) fillBook();
      });

      const followed = s.followedLoaded ? ` of ${s.followedCount} followed` : '';
      return `${banner}
<div class="al-top">
  <div class="al-say"><h1 class="al-line">${headline()}</h1><p>${s.liveCount} live${followed}. Pick someone to read their story. <span class="al-check">${statusTile[0]}: ${statusTile[2]}</span></p></div>
  ${tools}
</div>
<div class="al-world" style="height:${worldHeight}px"></div>
${offShown.length ? `<section class="al-below"><h2>Offline, still under the clouds (${offShown.length})</h2><div class="al-off" style="min-height:${offHeight}px"></div></section>` : ''}
<section class="al-below al-story"><h2>The story so far</h2>${events}</section>`;
    },
  });

  // Island sizes and the sky both follow the window.
  let resizing, lastWidth = innerWidth;
  addEventListener('resize', () => {
    if (!active() || innerWidth === lastWidth) return;
    lastWidth = innerWidth;
    clearTimeout(resizing);
    resizing = setTimeout(render, 120);
  });
  // The web fonts can change the page's height after the first paint.
  document.fonts?.ready.then(() => { if (active()) backdrop(); });
})();
