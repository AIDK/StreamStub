// Desktop: a Windows XP style desktop. Live channels are app windows, offline ones are desktop icons,
// and the taskbar carries the status, the printer and the clock. Styles are in desktop.css.
registerLayout({
  id: 'desktop',
  name: 'Desktop',
  render({ s, banner, statusTile, tools, emptyLive, liveShown, offShown, isFresh, isFreshEvent }) {
    const link = c => `href="https://twitch.tv/${encodeURIComponent(c.login)}" target="_blank" rel="noopener"`;
    const bar = title => `<div class="xp-tb"><i class="xp-ico"></i><span>${title}</span><span class="xp-ctl" aria-hidden="true"><u>_</u><u>□</u><u>✕</u></span></div>`;
    const printed = s.printerEnabled ? 'Slip printed' : 'Announced';

    // Each viewer bar is relative to the busiest live stream, whatever the search box shows.
    const most = Math.max(1, ...s.channels.filter(c => c.live).map(c => Number(c.viewers)));

    const win = c => `<a class="xp-win xp-live ${isFresh(c) ? 'new' : ''}" ${link(c)}>${bar(esc(c.name) + '.exe')}
      <div class="xp-body">
        <div class="xp-top">
          <div class="xp-face"><div class="xp-ph" style="background:${grad(c.login)}">${avatar(c)}</div></div>
          <div class="xp-who"><div class="xp-name">${esc(c.name)}</div>
            <div>${c.game ? 'Playing ' + esc(c.game) : 'No category'}</div>
            <div>Live for <span data-since="${esc(c.startedAt)}">${since(c.startedAt)}</span></div></div>
        </div>
        <div class="xp-box"><p>${esc(c.title || 'No title')}</p></div>
        <div>Viewers: <b>${Number(c.viewers).toLocaleString()}</b></div>
        <div class="xp-prog" aria-hidden="true"><i style="width:${Math.max(4, Math.round(Number(c.viewers) / most * 100))}%"></i></div>
        <div class="xp-btns"><span>${c.lastSlipAt ? printed + ' ' + hhmm(c.lastSlipAt) : 'No slip yet'}</span>${
          printButton(c, c.lastSlipAt && s.printerEnabled ? 'Print again' : 'Print slip')}</div>
      </div></a>`;

    const icon = c => `<a class="xp-icon" ${link(c)}><span class="p" style="background:${grad(c.login)}">${avatar(c)}</span>
      <span class="m">${esc(c.name)}${c.lastSlipAt ? `<small>Last slip ${hhmm(c.lastSlipAt)}</small>` : ''}</span></a>`;

    const events = s.events.length
      ? s.events.map((e, i) => `<div class="xp-ev ${i === 0 && isFreshEvent ? 'new' : ''}"><time>${hhmm(e.at)}</time><span><b>${esc(e.name)}</b> went live, ${esc(e.game)} <span class="dim">· ${esc(e.title)} · ${Number(e.viewers).toLocaleString()} viewers</span></span></div>`).join('')
      : `<div class="xp-none">No go-lives yet. Streamers who go live while StreamStub is running will show up here.</div>`;

    const windows = liveShown.length
      ? `<div class="xp-wins">${liveShown.map(win).join('')}</div>`
      : `<div class="xp-win">${bar('StreamStub')}<div class="xp-body xp-none">${emptyLive}</div></div>`;

    const icons = offShown.length
      ? `<section class="xp-off" aria-label="Offline channels"><h2>Offline <span>${offShown.length}</span></h2><div class="xp-icons">${offShown.map(icon).join('')}</div></section>`
      : '';

    return `${banner}
  <div class="xp-desk ${icons ? '' : 'wide'}">
    <div class="xp-main">
      <div class="xp-find"><h2>Live now <span>${s.liveCount} of ${s.followedLoaded ? s.followedCount : '…'} followed</span></h2>${tools}</div>
      ${windows}
      <section class="xp-win">${bar('Go-live log - Notepad')}<div class="xp-log">${events}</div></section>
    </div>
    ${icons}
  </div>
  <footer class="xp-task">
    <span class="xp-start"><i class="xp-ico" aria-hidden="true"></i>start</span>
    <span class="xp-tk">${s.slipsAnnounced} ${s.printerEnabled ? 'slips printed' : 'go-lives announced'}</span>
    <span class="xp-tk">Checks every ${s.pollIntervalSeconds}s</span>
    <span class="xp-tray">
      <span><b>${statusTile[0]}</b> <span class="${statusTile[1]}">${statusTile[2]}</span></span>
      <span>Printer: <b>${s.printerEnabled ? esc(s.printerName || 'File preview') : 'Off'}</b></span>
      <b data-clock>${hhmm(new Date())}</b>
    </span>
  </footer>`;
  },
});
