// Pop: sleek cards with a comic touch (halftone bursts, sticker avatars, speech bubbles). Styles are in pop.css.
registerLayout({
  id: 'pop',
  name: 'Pop',
  palettes: [
    { id: 'neon', name: 'Neon', swatch: ['#191631', '#ff3d9a'] },
    { id: 'ember', name: 'Ember', swatch: ['#2a1713', '#ffb02e'] },
    { id: 'mint', name: 'Mint', swatch: ['#0f2c2d', '#2be3b0'] },
    { id: 'candy', name: 'Candy', swatch: ['#f2eeff', '#ff4fa3'] },
  ],
  render({ s, banner, statusTile, tools, emptyLive, liveShown, offShown, isFresh, isFreshEvent }) {
    const link = c => `href="https://twitch.tv/${encodeURIComponent(c.login)}" target="_blank" rel="noopener"`;
    const printed = s.printerEnabled ? 'Slips printed' : 'Go-lives announced';

    // The burst colour follows the channel, so a card keeps it when the list reorders.
    const card = c => `<a class="pp ${isFresh(c) ? 'new' : ''} ${c.lastSlipAt ? 'had' : ''}" style="--k:${COLS[hash(c.login) % COLS.length]}" ${link(c)}>
      <div class="burst"></div><span class="pow">LIVE!</span>
      <div class="face"><div class="ph" style="background:${grad(c.login)}">${avatar(c)}</div></div>
      <div class="n">${esc(c.name)}</div>
      <div class="g">${c.game ? esc(c.game) + ' · ' : ''}live for <span data-since="${esc(c.startedAt)}">${since(c.startedAt)}</span></div>
      <div class="say"><p>${esc(c.title || 'No title')}</p></div>
      ${c.lastSlipAt ? `<div class="slip">${s.printerEnabled ? 'Slip printed' : 'Announced'} ${hhmm(c.lastSlipAt)}</div>` : ''}
      <div class="bot"><div class="vw">${Number(c.viewers).toLocaleString()}<small>watching</small></div>${
        printButton(c, c.lastSlipAt && s.printerEnabled ? 'Print again' : 'Print slip')}</div></a>`;

    const offPill = c => `<a class="po" ${link(c)}><span class="p" style="background:${grad(c.login)}">${avatar(c)}</span>
      <span class="m">${esc(c.name)}${c.lastSlipAt ? `<small>Last slip ${hhmm(c.lastSlipAt)}</small>` : ''}</span></a>`;

    const events = s.events.length
      ? s.events.map((e, i) => `<div class="ev ${i === 0 && isFreshEvent ? 'new' : ''}"><time>${hhmm(e.at)}</time><span><b>${esc(e.name)}</b> went live, ${esc(e.game)} <span class="dim">· ${esc(e.title)} · ${Number(e.viewers).toLocaleString()} viewers</span></span></div>`).join('')
      : `<div class="empty">No go-lives yet. Streamers who go live while StreamStub is running will show up here.</div>`;

    const headline = !s.followedLoaded ? 'Checking who is <em>live</em>…'
      : s.liveCount === 0 ? 'Nobody is <em>live</em> right now'
      : s.liveCount === 1 ? '1 streamer is <em>live</em> right now'
      : `${s.liveCount} streamers are <em>live</em> right now`;

    const offline = offShown.length
      ? `<section><h2>Offline <span>${offShown.length} channel${offShown.length > 1 ? 's' : ''}</span></h2><div class="pos">${offShown.map(offPill).join('')}</div></section>`
      : '';

    return `${banner}
  <div class="counts"><span><b>${s.liveCount}</b>live now</span><span><b>${s.slipsAnnounced}</b>${printed.toLowerCase()}</span><span><b>${s.followedLoaded ? s.followedCount : '…'}</b>followed</span></div>
  <h1>${headline}</h1>
  <section><div class="bar">${tools}</div>${liveShown.length ? `<div class="pps">${liveShown.map(card).join('')}</div>` : `<div class="empty">${emptyLive}</div>`}</section>
  ${offline}
  <section><h2>Go-live log <span>newest first</span></h2><div class="evs">${events}</div></section>
  <footer class="ft">
    <span>Status <b>${statusTile[0]}</b> <span class="${statusTile[1]}">${statusTile[2]}</span></span>
    <span>Printer <b>${s.printerEnabled ? esc(s.printerName || 'File preview') : 'Off'}</b></span>
    <span>Checking Twitch every <b>${s.pollIntervalSeconds}s</b></span>
  </footer>`;
  },
});
