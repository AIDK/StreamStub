// Layout registry and the user's layout/palette choice.
// To add a layout: create layouts/<id>.js that calls registerLayout() (plus layouts/<id>.css if it needs one),
// and include both in index.html. The settings panel picks it up from the registry.
// Each layout also styles its own holiday looks, under <html class="xmas"> and <html class="newyear">.
// The snow, confetti and greeting are shared, so the stylesheet only has to make them fit its colours.
const LAYOUTS = [];

// { id, name, palettes: [{ id, name, swatch: [background, accent] }], render(model) -> HTML for #app }
function registerLayout(layout) {
  LAYOUTS.push({ palettes: [], ...layout });
}

const VIEW_KEY = 'streamstub.view';
let savedView = { layout: null, palettes: {} };   // each layout remembers its own palette
try {
  const stored = JSON.parse(localStorage.getItem(VIEW_KEY));
  if (stored) savedView = { layout: stored.layout, palettes: { ...stored.palettes } };
} catch { /* storage blocked or corrupt: start from the defaults */ }

// ?layout= and ?palette= override the saved choice for this page only, until something is picked in the panel.
const urlView = new URLSearchParams(location.search);

const findLayout = id => LAYOUTS.find(l => l.id === id);
const findPalette = (layout, id) => layout.palettes.find(p => p.id === id);

// What the user wants to see, ignoring seasonal themes. Unknown ids fall back to the first registered.
function chosenView() {
  const layout = findLayout(urlView.get('layout')) || findLayout(savedView.layout) || LAYOUTS[0];
  const palette = findPalette(layout, urlView.get('palette')) || findPalette(layout, savedView.palettes[layout.id]) || layout.palettes[0];
  return { layout, palette };
}

// Sets the attributes the layout stylesheets key off.
function markView(view) {
  const root = document.documentElement;
  root.dataset.layout = view.layout.id;
  if (view.palette) root.dataset.palette = view.palette.id;
  else delete root.dataset.palette;
}

function saveChoice(kind, id) {
  const { layout, palette } = chosenView();
  // A pick in the panel must win over the URL, now and after a reload: keep what is on screen, then drop the overrides.
  if (urlView.has('layout') || urlView.has('palette')) {
    savedView.layout = layout.id;
    if (palette) savedView.palettes[layout.id] = palette.id;
    urlView.delete('layout');
    urlView.delete('palette');
    const query = urlView.toString();
    history.replaceState(null, '', location.pathname + (query ? '?' + query : '') + location.hash);
  }
  if (kind === 'layout') savedView.layout = id;
  else savedView.palettes[layout.id] = id;
  try { localStorage.setItem(VIEW_KEY, JSON.stringify(savedView)); } catch { /* the choice just lasts until reload */ }
  reportLayout();
}

// Tells the service which layout is chosen, because it prints slips to match (Aloft has its own). Only a real choice
// counts, not a ?layout= look. One request at a time, each sending the newest choice, so quick changes end up right.
let reporting = Promise.resolve();
function reportLayout() {
  reporting = reporting.then(async () => {
    let layout = savedView.layout;
    try { layout = JSON.parse(localStorage.getItem(VIEW_KEY))?.layout ?? layout; } catch { /* use this page's copy */ }   // another tab may have changed it
    if (!findLayout(layout)) return;
    await fetch('/api/layout/' + layout, { method: 'POST', headers: { 'X-StreamStub': 'layout' } });
  }).catch(() => { /* service is down: sent again when the page reconnects */ });
}
