// Nostromo: a ship's computer console. The channels are on a CRT, with monitors for the counts and the printer,
// and a shelf with a keyboard and a motion scanner. Styles are in nostromo.css.
(() => {
  const WORDS = ['No', 'One', 'Two', 'Three', 'Four', 'Five', 'Six', 'Seven', 'Eight', 'Nine', 'Ten', 'Eleven', 'Twelve'];
  const words = n => WORDS[n] ?? String(n);

  // Small repeatable random numbers, so lights and blips stay put from one render to the next.
  const random = seed => () => (seed = (seed * 9301 + 49297) % 233280) / 233280;
  const times = (n, fn) => Array.from({ length: n }, (_, i) => fn(i)).join('');

  const lights = (n, seed) => {
    const r = random(seed);
    return times(n, () => { const v = r(); return `<i class="nt-led ${v > .62 ? 'on' : ''} ${v > .8 ? 'b' : v < .12 ? 'b2' : ''}"></i>`; });
  };
  const keyBlock = seed => { const r = random(seed); return times(12, () => `<i class="${r() > .7 ? 'on' : ''}"></i>`); };
  const lamps = seed => { const r = random(seed); return times(9, () => `<i class="${r() > .55 ? 'on' : ''}"></i>`); };

  // Each row: runs of letter keys [chars], wide modifier keys [label, width] and the space bar.
  const KEYS = [
    [['1234567890-='], ['BKSP', 1.7]],
    [['TAB', 1.5], ['QWERTYUIOP[]']],
    [['CTRL', 1.8], ['ASDFGHJKL;\''], ['RET', 1.8]],
    [['SHIFT', 2.3], ['ZXCVBNM,./'], ['SHIFT', 2.3]],
    [['ALT', 1.5], [' ', 9], ['ALT', 1.5]],
  ];
  // Held keys are remembered, because printing or changing colour rebuilds the keyboard under your finger.
  const held = new Set();
  const down = key => held.has(key) ? ' down' : '';
  const keyboard = () => KEYS.map(row => `<div class="nt-row">${row.map(([label, width]) => {
    if (label === ' ') return `<span class="nt-k${down(' ')}" data-k=" " style="flex:${width}"></span>`;
    if (width) return `<span class="nt-k mod" style="flex:${width}">${label}</span>`;
    return [...label].map(c => `<span class="nt-k${down(c)}" data-k="${c}">${c}</span>`).join('');
  }).join('')}</div>`).join('');

  // A heartbeat line, drawn twice so it can scroll forever.
  function trace(seed) {
    const r = random(seed % 233280);
    let path = 'M0 17';
    for (let x = 0; x < 200; x += 4) {
      const y = x % 52 === 20 ? 4 : x % 52 === 24 ? 30 : 17 + (r() - .5) * 5;
      path += ` L${x} ${y.toFixed(1)}`;
    }
    return `<svg viewBox="0 0 400 34" preserveAspectRatio="none" fill="none" stroke="currentColor" stroke-width="1.5"><path d="${path}"/><path transform="translate(200 0)" d="${path}"/></svg>`;
  }

  // One blip per live channel, placed by its login so it does not jump about. The busiest one is drawn larger.
  const blips = live => live.map((c, i) => {
    const r = random(hash(c.login) % 233280);
    r();
    const angle = (r() * 84 - 42) * Math.PI / 180, distance = 28 + r() * 78;
    return `<circle cx="${(100 + distance * Math.sin(angle)).toFixed(1)}" cy="${(165 - distance * Math.cos(angle)).toFixed(1)}" r="${i ? 3.4 : 5}"/>`;
  }).join('');

  const scanner = live => `<div class="nt-tbay"><div class="nt-trk">
    <div class="nt-tl">${lamps(3)}</div><div class="nt-tl r">${lamps(8)}</div>
    <div class="nt-tcap top">-CN</div>
    <div class="nt-tscreen">
      <svg viewBox="0 0 200 180">
        <g fill="none" stroke="#eaffee" stroke-linecap="round">
          <path d="M12 91A115 115 0 0 1 188 91" stroke-width="3"/><path d="M16 85A121 121 0 0 1 184 85" stroke-width="1.5" opacity=".8"/>
          <path d="M38.7 113.6A80 80 0 0 1 161.3 113.6M61.7 132.9A50 50 0 0 1 138.3 132.9" stroke-width="1.4" stroke-dasharray="7 5"/>
          <path d="M100 165L12 91M100 165L188 91" stroke-width="2.6"/>
          <path d="M100 165L51.4 60.8M100 165L100 50M100 165L148.6 60.8" stroke-width="1.2"/>
        </g>
        <g class="nt-sweep"><path d="M100 165L100 52" stroke="#bfffc8" stroke-width="1.6" opacity=".9"/><path d="M100 165L100 52L120 56Z" fill="#bfffc8" opacity=".14"/></g>
        <g class="nt-blips" fill="#f2fff2">${blips(live)}</g>
      </svg>
      <div class="nt-tnum"><i>1</i><i>2</i><span>0.60</span></div>
      <div class="nt-tmode"><span>ATT</span><span>SUS</span><span>DEC</span></div>
    </div>
    <div class="nt-tcap bot"><span>7-772</span><span>47-CLN</span></div>
    <div class="nt-tsw"><i></i><i></i></div>
  </div></div>`;

  // The MOTHER line types itself out whenever what it says changes, and carries on across re-renders.
  let message = '', typedFrom = 0, typing = 0;
  const still = matchMedia('(prefers-reduced-motion:reduce)');
  const motherText = () => {
    const shown = still.matches ? message.length : Math.floor((Date.now() - typedFrom) / 28);
    return `<b>MOTHER&gt;</b> ${esc(message.slice(0, shown))}${shown < message.length || !still.matches ? '<span class="nt-cur"></span>' : ''}`;
  };
  function say(text) {
    if (text !== message) { message = text; typedFrom = Date.now(); }
    clearInterval(typing);
    if (still.matches || Date.now() - typedFrom >= message.length * 28) return;
    typing = setInterval(() => {
      const el = document.querySelector('.nt-mother');
      if (el) el.innerHTML = motherText();
      if (!el || Date.now() - typedFrom >= message.length * 28) clearInterval(typing);
    }, 40);
  }

  function report(s, state) {
    const root = document.documentElement.classList;
    const greeting = root.contains('xmas') ? 'Merry Christmas, crew. ' : root.contains('newyear') ? 'Happy New Year, crew. ' : '';
    if (state === 'Offline') return 'Signal to StreamStub lost. Attempting to reconnect.';
    if (state === 'Setup') return 'Setup required. See the warning below.';
    if (state === 'Retrying') return 'Twitch is not responding. Retrying.';
    if (state === 'Starting') return 'Initialising. Waiting for the first check.';
    const following = s.followedLoaded ? ` of ${words(s.followedCount).toLowerCase()} followed channels` : ' followed channels';
    return `${greeting}${s.liveCount ? words(s.liveCount) : 'None'}${following} ${s.liveCount === 1 ? 'is' : 'are'} transmitting. ${
      s.printerEnabled ? 'Printer is ready.' : 'Printer is off.'} Awaiting orders.`;
  }

  const colourButtons = () => chosenView().layout.palettes.map(p =>
    `<button type="button" data-nt-colour="${p.id}" aria-pressed="${p.id === chosenView().palette.id}"><i></i>${p.name}</button>`).join('');

  registerLayout({
    id: 'nostromo',
    name: 'Nostromo',
    palettes: [
      { id: 'green', name: 'Green', swatch: ['#176d44', '#f2fff8'] },
      { id: 'night', name: 'Night', swatch: ['#03080a', '#58e8d8'] },
    ],
    render({ s, banner, statusTile, tools, emptyLive, liveShown, offShown, isFresh, isFreshEvent }) {
      const link = c => `href="https://twitch.tv/${encodeURIComponent(c.login)}" target="_blank" rel="noopener"`;
      const printed = s.printerEnabled ? 'Slip printed' : 'Announced';
      const live = s.channels.filter(c => c.live);
      // Each signal bar is relative to the busiest live stream, whatever the search box shows.
      const most = Math.max(1, ...live.map(c => Number(c.viewers)));
      const lastSlip = s.channels.map(c => c.lastSlipAt).filter(Boolean).sort((a, b) => new Date(b) - new Date(a))[0];

      const card = c => {
        const bars = Math.max(1, Math.round(Number(c.viewers) / most * 20));
        const slip = c.lastSlipAt && s.printerEnabled ? `Print again · ${hhmm(c.lastSlipAt)}` : 'Print slip';
        return `<a class="nt-sig ${c.lastSlipAt ? 'printed' : ''} ${isFresh(c) ? 'new' : ''}" ${link(c)}>
          <div class="nt-face"><div class="nt-av" style="background:${grad(c.login)}">${avatar(c)}</div></div>
          <div class="nt-name">${esc(c.name)}</div>
          <div class="nt-game">${esc(c.game || 'No category')}</div>
          <div class="nt-title">${esc(c.title || 'No title')}</div>
          <div class="nt-vit"><span>Watching</span><b>${Number(c.viewers).toLocaleString()}</b>
            <span>Signal</span><div class="nt-bar" aria-hidden="true">${times(20, i => `<i class="${i < bars ? 'on' : ''}"></i>`)}</div>
            <span>Live for</span><b data-since="${esc(c.startedAt)}">${since(c.startedAt)}</b>
            <span>${printed}</span><b>${c.lastSlipAt ? hhmm(c.lastSlipAt) : 'not yet'}</b></div>
          <div class="nt-trace" aria-hidden="true">${trace(hash(c.login))}</div>
          ${printButton(c, slip)}</a>`;
      };

      const offline = c => `<li><a ${link(c)}><span>${esc(c.name)}</span><span>${c.lastSlipAt ? 'Last slip ' + hhmm(c.lastSlipAt) : ''}</span></a></li>`;

      const events = s.events.length
        ? s.events.map((e, i) => `<p class="${i === 0 && isFreshEvent ? 'new' : ''}"><b><time>${hhmm(e.at)}</time> ${esc(e.name)}</b> is live. ${esc(e.game)} · ${esc(e.title)} · ${Number(e.viewers).toLocaleString()} watching</p>`).join('')
        : '<p>No go-lives yet. Streamers who go live while StreamStub is running will show up here.</p>';

      say(report(s, statusTile[0]));

      // The page is rebuilt on every snapshot: put the screen back where the reader had scrolled it to.
      const scrolled = document.querySelector('.nt-scroll')?.scrollTop || 0;
      queueMicrotask(() => { const el = document.querySelector('.nt-scroll'); if (el) el.scrollTop = scrolled; });

      // Rebuilding restarts CSS animations, so start them all part way through, by the clock.
      // 27720s is a whole number of cycles for every animation in the stylesheet.
      const clock = -(Date.now() / 1000 % 27720);

      return `<div class="nt-console" style="--clock:${clock}s">
  <div class="nt-plate">Nostromo</div>
  <div class="nt-deck">
    <section class="nt-mod">
      <div class="nt-panel"><div class="nt-bezel small"><div class="nt-tube"><div class="nt-screen"><div class="nt-frame">
        <div class="nt-stat"><span>Live now</span><b>${s.liveCount}</b></div>
        <div class="nt-stat"><span>Offline</span><b>${s.followedLoaded ? s.channels.length - live.length : '…'}</b></div>
        <div class="nt-stat"><span>Followed</span><b>${s.followedLoaded ? s.followedCount : '…'}</b></div>
        <div class="nt-stat"><span>${s.printerEnabled ? 'Slips' : 'Go-lives'}</span><b>${s.slipsAnnounced}</b></div>
      </div></div></div></div></div>
      <div class="nt-panel" aria-hidden="true"><div class="nt-leds">${lights(12, 5)}</div></div>
      <div class="nt-panel" aria-hidden="true"><div class="nt-blocks">${keyBlock(9)}</div>
        <div class="nt-toggles">${[-16, 12, -8, 18, -14, 6].map(r => `<i style="--r:${r}deg"></i>`).join('')}</div></div>
    </section>

    <section class="nt-main">
      <div class="nt-bezel"><div class="nt-tube"><div class="nt-screen">
        <div class="nt-roll" aria-hidden="true"></div>
        <div class="nt-frame nt-scroll">
          <div class="nt-band"><b>StreamStub</b><span>Live channel monitor</span></div>
          <p class="nt-mother">${motherText()}</p>
          ${banner}
          <div class="nt-head"><h2>Life signs</h2>${tools}</div>
          ${liveShown.length ? `<div class="nt-live">${liveShown.map(card).join('')}</div>` : `<div class="nt-none">${emptyLive}</div>`}
          ${offShown.length ? `<h2>Not transmitting</h2><ul class="nt-off">${offShown.map(offline).join('')}</ul>` : ''}
          <h2>Transmission log</h2><div class="nt-log">${events}</div>
          <div class="nt-fkeys" aria-label="Keyboard shortcuts"><span><kbd>P</kbd>Print next slip</span><span><kbd>G</kbd>Green</span><span><kbd>N</kbd>Night</span></div>
        </div>
      </div></div></div>
      <div class="nt-cap" aria-hidden="true">System monitoring A</div>
    </section>

    <section class="nt-mod">
      <div class="nt-panel"><div class="nt-bezel small"><div class="nt-tube"><div class="nt-screen"><div class="nt-frame">
        <div class="nt-sm">Printer</div><div class="nt-big">${s.printerEnabled ? 'READY' : 'OFF'}</div>
        <div class="nt-sm">${s.printerEnabled ? esc(s.printerName || 'File preview') : 'Console only'}</div>
        <div class="nt-sm">${lastSlip ? 'Last slip ' + hhmm(lastSlip) : 'No slip yet'}</div>
        <div class="nt-sm nt-state">${statusTile[0]}: ${statusTile[2]}</div>
      </div></div></div></div></div>
      <div class="nt-panel nt-emblem" aria-hidden="true"><svg width="54" height="34" viewBox="0 0 54 34"><path d="M2 32 24 3h6l22 29z" fill="#2b2b28"/><path d="M15 32 26 10l12 22" stroke="#c8bfa6" stroke-width="2" fill="none"/></svg><div class="nt-slot"></div></div>
      <div class="nt-panel"><div class="nt-label">Screen colour</div><div class="nt-colours" role="group" aria-label="Screen colour">${colourButtons()}</div></div>
      <div class="nt-panel" aria-hidden="true"><div class="nt-leds">${lights(12, 41)}</div></div>
    </section>

    <div class="nt-shelfw" aria-hidden="true"><div class="nt-shelf">
      <div class="nt-under"><div class="nt-leds">${lights(8, 11)}</div><div class="nt-vent"></div><div class="nt-leds">${lights(8, 23)}</div></div>
      <div class="nt-kbrow"><div><div class="nt-grille"></div><div class="nt-pocket"><div class="nt-kb">${keyboard()}</div></div></div>${scanner(live)}</div>
    </div></div>
  </div>
</div>`;
    },
  });

  function pickColour(id) {
    saveChoice('palette', id);
    applyView();
  }

  const active = () => document.documentElement.dataset.layout === 'nostromo';

  document.addEventListener('click', e => {
    const b = e.target.closest('[data-nt-colour]');
    if (!b) return;
    pickColour(b.dataset.ntColour);
    document.querySelector(`[data-nt-colour="${b.dataset.ntColour}"]`).focus();   // the console was rebuilt
  });

  // The drawn keys sink with the real ones; G and N change the screen colour and P prints the next slip.
  const press = (e, isDown) => {
    const key = e.key.toUpperCase();
    if (isDown) held.add(key); else held.delete(key);
    document.querySelector(`.nt-k[data-k="${CSS.escape(key)}"]`)?.classList.toggle('down', isDown);
  };
  document.addEventListener('keyup', e => press(e, false));
  // A key released while another window has focus never reports it.
  window.addEventListener('blur', () => { held.clear(); document.querySelectorAll('.nt-k.down').forEach(k => k.classList.remove('down')); });
  document.addEventListener('keydown', e => {
    if (!active() || e.ctrlKey || e.metaKey || e.altKey) return;
    press(e, true);
    if (e.repeat || e.target.closest('input:not([type=checkbox]):not([type=radio]), textarea, select')) return;
    const key = e.key.toLowerCase();
    if (key === 'g') pickColour('green');
    else if (key === 'n') pickColour('night');
    // The next slip: the first live channel on screen that has not had one.
    else if (key === 'p') document.querySelector('.nt-sig:not(.printed) button[data-print]:not(:disabled)')?.click();
  });
})();
