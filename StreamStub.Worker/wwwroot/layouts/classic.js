// Classic: the dark card grid. Its styles are the base styles in index.html.
registerLayout({
  id: 'classic',
  name: 'Classic',
  render({ s, banner, statusTile, tools, emptyLive, liveShown, offShown, isFresh, isFreshEvent }) {
    const liveCard = c => {
      const url = 'https://twitch.tv/' + encodeURIComponent(c.login);
      const slip = c.lastSlipAt
        ? `<div class="pr ok">${s.printerEnabled ? '🧾 Slip printed' : '🔔 Announced'} ${hhmm(c.lastSlipAt)}</div>`
        : `<div class="pr">Live for <span data-since="${esc(c.startedAt)}">${since(c.startedAt)}</span></div>`;
      return `<a class="sc hot ${isFresh(c) ? 'new' : ''}" href="${url}" target="_blank" rel="noopener">
        <div class="thumb" style="background:${grad(c.login)}">${avatar(c)}</div>
        <div class="row"><div><div class="nm">${esc(c.name)}</div><div class="gm">${esc(c.game || '')}${c.title ? ' · ' + esc(c.title) : ''}</div></div><span class="tag live">LIVE</span></div>
        <div class="vw">👁 ${Number(c.viewers).toLocaleString()} viewers</div>${slip}${printButton(c, '🧾 Print slip')}</a>`;
    };

    const miniCard = c => {
      const url = 'https://twitch.tv/' + encodeURIComponent(c.login);
      return `<a class="mini" href="${url}" target="_blank" rel="noopener"><div class="av" style="background:${grad(c.login)}">${avatar(c)}</div>
        <div class="m"><div class="nm">${esc(c.name)}</div><div class="g">${c.lastSlipAt ? 'Last slip ' + hhmm(c.lastSlipAt) : 'Offline'}</div></div></a>`;
    };

    const events = s.events.length
      ? s.events.map((e, i) => `<div class="ln ${i === 0 && isFreshEvent ? 'new' : ''}"><span class="t">${hhmm(e.at)}</span><span class="w"><span class="who">${esc(e.name)}</span> went live <span class="dim">— ${esc(e.game)} · ${esc(e.title)} · ${Number(e.viewers).toLocaleString()} viewers</span></span></div>`).join('')
      : `<div class="empty">No go-lives yet. Streamers who go live while StreamStub is running will show up here.</div>`;

    const grid = liveShown.length
      ? `<div class="cards">${liveShown.map(liveCard).join('')}</div>`
      : `<div class="empty">${emptyLive}</div>`;

    const offline = offShown.length
      ? `<section><h2>Offline <span>${offShown.length} channel${offShown.length > 1 ? 's' : ''}</span></h2><div class="minis">${offShown.map(miniCard).join('')}</div></section>`
      : '';

    return `${banner}
  <div class="tiles">
    <div class="tile"><div class="k">Status</div><div class="v">${statusTile[0]}</div><div class="d ${statusTile[1]}">${statusTile[2]}</div></div>
    <div class="tile"><div class="k">Live now</div><div class="v">${s.liveCount}</div><div class="d mute">${s.followedLoaded ? 'of ' + s.followedCount + ' followed' : 'loading follow list…'}</div></div>
    <div class="tile"><div class="k">${s.printerEnabled ? 'Slips printed' : 'Go-lives announced'}</div><div class="v">${s.slipsAnnounced}</div><div class="d mute">since StreamStub started</div></div>
    <div class="tile"><div class="k">Printer</div><div class="v sm">${s.printerEnabled ? esc(s.printerName || 'File preview') : 'Off'}</div><div class="d mute">checks every ${s.pollIntervalSeconds}s</div></div>
  </div>
  <section><h2>Live now
    ${tools}</h2>
    ${grid}</section>
  ${offline}
  <section><h2>Go-live log <span>newest first</span></h2><div class="log">${events}</div></section>`;
  },
});
