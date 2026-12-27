// Badges: live channels hang as lanyard passes. Styles and palette colours are in badges.css.
registerLayout({
  id: 'badges',
  name: 'Badges',
  palettes: [
    { id: 'harbor', name: 'Harbor', swatch: ['#101b33', '#f2a900'] },
    { id: 'blush', name: 'Blush', swatch: ['#f6dfe4', '#3b1738'] },
    { id: 'slate', name: 'Slate', swatch: ['#202327', '#c6f432'] },
    { id: 'sunset', name: 'Sunset', swatch: ['#c8512c', '#0f3a3d'] },
  ],
  render({ s, banner, statusTile, tools, emptyLive, liveShown, offShown, isFresh, isFreshEvent }) {
    const tilts = [-1.6, 1.2, -.8, 1.8];
    const link = c => `href="https://twitch.tv/${encodeURIComponent(c.login)}" target="_blank" rel="noopener"`;

    const badge = (c, i) => `<a class="bd ${isFresh(c) ? 'new' : ''}" style="--r:${tilts[i % tilts.length]}deg" ${link(c)}>
      <div class="ph" style="background:${grad(c.login)}">${avatar(c)}</div>
      <div class="n">${esc(c.name)}</div>
      <div class="g">${esc(c.game || '')}</div>
      <p class="tt">${esc(c.title || '')}</p>
      <span class="on">Live for <span data-since="${esc(c.startedAt)}">${since(c.startedAt)}</span></span>
      <div class="watch"><span>Watching</span><b>${Number(c.viewers).toLocaleString()}</b></div>
      ${c.lastSlipAt ? `<div class="slip">${s.printerEnabled ? 'Slip printed' : 'Announced'} ${hhmm(c.lastSlipAt)}</div>` : ''}
      ${printButton(c, c.lastSlipAt && s.printerEnabled ? 'Print again' : 'Print slip')}</a>`;

    const offRow = c => `<a class="off" ${link(c)}><div class="p" style="background:${grad(c.login)}">${avatar(c)}</div>
      <div>${esc(c.name)}<small>${c.lastSlipAt ? 'Last slip ' + hhmm(c.lastSlipAt) : 'Offline'}</small></div></a>`;

    const events = s.events.length
      ? s.events.map((e, i) => `<div class="go ${i === 0 && isFreshEvent ? 'new' : ''}"><time>${hhmm(e.at)}</time><span><b>${esc(e.name)}</b> went live, ${esc(e.game)} <span class="dim">· ${esc(e.title)} · ${Number(e.viewers).toLocaleString()} viewers</span></span></div>`).join('')
      : `<div class="empty">No go-lives yet. Streamers who go live while StreamStub is running will show up here.</div>`;

    const passes = liveShown.length
      ? `<div class="badges">${liveShown.map(badge).join('')}</div>`
      : `<div class="empty">${emptyLive}</div>`;

    const offline = offShown.length
      ? `<section><h2>Offline <span>${offShown.length} channel${offShown.length > 1 ? 's' : ''}</span></h2><div class="rest">${offShown.map(offRow).join('')}</div></section>`
      : '';

    return `${banner}
  <section class="hang"><h2>Live now ${tools}</h2>${passes}</section>
  ${offline}
  <section><h2>Go-live log <span>newest first</span></h2><div class="golog">${events}</div></section>
  <footer class="strip">
    <span>Status <b>${statusTile[0]}</b> <span class="${statusTile[1]}">${statusTile[2]}</span></span>
    <span>Following <b>${s.followedLoaded ? s.followedCount : '…'}</b></span>
    <span>Live now <b>${s.liveCount}</b></span>
    <span>${s.printerEnabled ? 'Slips printed' : 'Go-lives announced'} <b>${s.slipsAnnounced}</b></span>
    <span>Printer <b>${s.printerEnabled ? esc(s.printerName || 'File preview') : 'Off'}</b></span>
  </footer>`;
  },
});
