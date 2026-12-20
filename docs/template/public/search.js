const root = new URL('../', import.meta.url);

async function loadIndex() {
  const response = await fetch(new URL('index.json', root));
  if (!response.ok) throw new Error('Search index unavailable');
  const pages = Object.values(await response.json());
  return pages.map(({ title, href, summary }) => ({
    name: title.split(' | ')[0],
    href: new URL(href, root),
    text: (title + ' ' + summary).toLowerCase(),
    api: href.startsWith('api/'),
  }));
}

// The search index contains whole pages. For a symbol lookup, also offer direct
// links to the matching signatures, using DocFX's own IDs for overloaded members.
async function members(page, query) {
  const response = await fetch(page.href);
  if (!response.ok) return [];
  const doc = new DOMParser().parseFromString(await response.text(), 'text/html');
  const type = doc.querySelector('article')?.dataset.uid?.split('.').pop();
  const matches = [];
  if (type === 'Function' && 'function.fromcallback'.includes(query)) {
    matches.push({
      name: 'Function.FromCallback overloads',
      href: new URL('#from-callback-overloads', page.href),
      kind: 'Member',
    });
  }
  for (const heading of doc.querySelectorAll('article h3[data-uid], article dt[id]')) {
    const name = type + '.' + heading.textContent.trim();
    if (name.toLowerCase().includes(query)) {
      matches.push({ name, href: new URL('#' + heading.id, page.href), kind: 'Member' });
    }
  }
  return matches;
}

export function initSearch() {
  const button = document.querySelector('#search');
  const dialog = document.querySelector('#lookup');
  const input = dialog.querySelector('input');
  const results = document.querySelector('#results');
  let index;
  let pending;
  let revision = 0;

  function display(hits) {
    results.replaceChildren();
    for (const hit of hits.slice(0, 40)) {
      const link = document.createElement('a');
      link.textContent = hit.name;
      link.href = hit.href;
      const kind = document.createElement('small');
      kind.textContent = hit.kind || (hit.api ? 'API' : 'Guide');
      link.append(kind);
      results.append(link);
    }
    if (!hits.length) results.textContent = 'No matching guide or API entry.';
  }

  async function search() {
    const current = ++revision;
    const query = input.value.toLowerCase().trim();
    const parts = query.split('.');
    const type = parts.at(-2);
    const words = query.split(/[.\s]+/).filter(Boolean);
    let pages;
    try {
      pages = await (index ??= loadIndex());
    } catch {
      index = null;
      results.textContent = 'Search is unavailable. Try again or use the table of contents.';
      return;
    }
    if (revision !== current) return;
    const hits = pages.filter(page => words.every(word => page.text.includes(word)));
    const titles = hits.filter(page => page.name.toLowerCase().includes(query));
    const rest = hits.filter(page => !titles.includes(page));
    display([...titles, ...rest]);

    if (query.length < 3 || query.includes(' ')) return;
    const candidate = hits.find(page => page.api && (type
      ? page.name.toLowerCase().endsWith(' ' + type)
      : page.text.includes(query + '(')));
    if (!candidate) return;
    await new Promise(resolve => setTimeout(resolve, 120));
    if (revision !== current) return;
    const found = await members(candidate, query).catch(() => []);
    if (found.length && revision === current && document.activeElement === input) {
      display([...titles, ...found, ...rest]);
    }
  }

  button.disabled = false;
  button.onclick = () => {
    input.value = '';
    dialog.showModal();
    results.textContent = 'Loading…';
    pending = search();
  };
  document.addEventListener('keydown', event => {
    if (document.querySelector('dialog[open]') || event.target.matches('input, select, textarea')) return;
    if (event.key === '/' || ((event.ctrlKey || event.metaKey) && event.key === 'k')) {
      event.preventDefault();
      button.click();
    }
  });
  input.oninput = () => { pending = search(); };
  results.onclick = () => dialog.close();
  dialog.onclick = event => { if (event.target === dialog) dialog.close(); };
  dialog.onkeydown = async event => {
    if (event.key === 'Enter' && event.target === input) {
      event.preventDefault();
      const current = revision;
      await pending;
      if (dialog.open && revision === current) results.firstElementChild?.click();
    }
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      const next = event.target === input ? results.firstElementChild :
        event.key === 'ArrowDown' ? event.target.nextElementSibling : event.target.previousElementSibling;
      (next || input).focus();
    }
  };
}
