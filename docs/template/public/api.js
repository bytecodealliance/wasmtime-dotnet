// Enhance DocFX's reference markup without replacing its signatures or links.
const normalize = value => value.replace(/\s+/g, ' ').trim().toLowerCase();

function element(tag, className, text) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text) node.textContent = text;
  return node;
}

function status() {
  const node = element('p', 'api-status');
  node.setAttribute('role', 'status');
  node.setAttribute('aria-live', 'polite');
  node.setAttribute('aria-atomic', 'true');
  return node;
}

function textFilter(label) {
  const wrapper = element('label', 'api-text-filter');
  const input = element('input');
  input.type = 'search';
  input.setAttribute('aria-label', label);
  input.placeholder = label;
  wrapper.append(input);
  return { wrapper, input };
}

function selectFilter(label, values) {
  const wrapper = element('label', 'api-select-filter', label);
  const select = element('select');
  select.setAttribute('aria-label', label);
  for (const value of values) select.add(new Option(value, value));
  wrapper.append(select);
  return { wrapper, select };
}

function collapseMembers(article) {
  return [...article.querySelectorAll(':scope > h3[data-uid]')].map(heading => {
    // Overload aliases belong to the following member, not the preceding one.
    const alias = heading.previousElementSibling;
    const start = alias?.matches('a[data-overload]') ? alias : heading;
    const nodes = [];
    for (let node = start; node; node = node.nextSibling) {
      if (node !== start && node !== heading && node.nodeType === 1 &&
          node.matches('h2, h3[data-uid], a[data-overload]')) break;
      nodes.push(node);
    }
    const details = element('details', 'api-member');
    const summary = element('summary');
    const body = element('div', 'api-member-body');
    start.before(details);
    // Keep source/permalink actions outside the interactive summary.
    const actions = element('div', 'api-member-actions');
    const permalink = element('a', '', 'Permalink');
    permalink.href = '#' + heading.id;
    actions.append(permalink);
    for (const link of heading.querySelectorAll('a')) {
      link.classList.remove('header-action');
      if (!link.textContent.trim()) link.append(link.title || 'Permalink');
      actions.append(link);
    }
    summary.append(heading);
    body.append(...nodes.filter(node => node !== heading));
    body.prepend(actions);
    details.append(summary, body);
    const name = heading.querySelector('span')?.textContent || heading.textContent;
    return { details, heading, name, text: normalize(details.textContent) };
  });
}

function callbackSignature(member) {
  const parameter = [...member.details.querySelectorAll('dt')]
    .find(term => term.querySelector('code')?.textContent === 'callback');
  const delegate = parameter?.textContent.match(/\b(CallerAction|CallerFunc|Action|Func|UntypedCallbackDelegate)\b/)?.[1];
  if (!delegate) return null;
  // Store and Caller are host context. Only the method's T parameters are Wasm inputs;
  // tuple result overloads expose one TResult parameter per Wasm result.
  const generics = member.name.split('(')[0];
  const untyped = delegate === 'UntypedCallbackDelegate';
  return {
    delegate,
    inputs: untyped ? null : String((generics.match(/\bT\d*\b/g) || []).length),
    results: untyped ? null : String((generics.match(/\bTResult\d*\b/g) || []).length),
  };
}

function enhanceMembers(article) {
  const members = collapseMembers(article);
  if (!members.length) return () => {};
  const filter = textFilter('Filter members');
  const count = status();
  const toolbar = element('div', 'api-member-filter');
  toolbar.append(filter.wrapper, count);
  const firstSection = article.querySelector(':scope > h2.section') || members[0].details;
  firstSection.before(toolbar);

  const callbacks = members.filter(member =>
    member.heading.dataset.uid.startsWith('Wasmtime.Function.FromCallback'));
  for (const member of callbacks) member.callback = callbackSignature(member);
  let callbackControls;
  let callbackCount;
  let callbackEmpty;
  let runtimeNote;

  if (callbacks.length) {
    const section = element('section', 'api-overloads');
    section.setAttribute('aria-labelledby', 'from-callback-overloads');
    const heading = element('h3', '', 'FromCallback overloads');
    heading.id = 'from-callback-overloads';
    const description = element('p', '', 'Choose a delegate and the number of inputs and results in the Wasm signature.');
    const controls = element('div', 'api-overload-filters');
    callbackControls = {
      delegate: selectFilter('Delegate type', ['All', 'Action', 'Func', 'CallerAction', 'CallerFunc', 'UntypedCallbackDelegate']
        .filter(delegate => delegate === 'All' || callbacks.some(member => member.callback?.delegate === delegate))),
      inputs: selectFilter('Wasm inputs', ['Any']),
      results: selectFilter('Results', ['Any']),
    };
    controls.append(...Object.values(callbackControls).map(control => control.wrapper));
    callbackCount = status();
    runtimeNote = element('p', 'api-status', 'Untyped callbacks specify their input and result types at runtime.');
    runtimeNote.hidden = true;
    callbackEmpty = element('p', 'api-empty', 'No overloads match these filters.');
    callbacks[0].details.before(section);
    section.append(heading, description, controls, callbackCount, runtimeNote,
      ...callbacks.map(member => member.details), callbackEmpty);
    const shortcut = element('p', 'api-shortcut');
    const link = element('a', '', 'Find a FromCallback overload');
    link.href = '#from-callback-overloads';
    shortcut.append(link);
    toolbar.before(shortcut);
  }

  function setCounts() {
    if (!callbackControls) return;
    const delegate = callbackControls.delegate.select.value;
    const group = callbacks.filter(member => delegate === 'All' || member.callback?.delegate === delegate);
    for (const key of ['inputs', 'results']) {
      const select = callbackControls[key].select;
      const values = [...new Set(group.map(member => member.callback?.[key]).filter(value => value != null))];
      select.replaceChildren(new Option('Any', 'Any'),
        ...values.sort((a, b) => Number(a) - Number(b)).map(value => new Option(value, value)));
      select.disabled = delegate === 'UntypedCallbackDelegate';
    }
    runtimeNote.hidden = delegate !== 'UntypedCallbackDelegate';
  }

  function update() {
    const query = normalize(filter.input.value);
    for (const member of members) {
      let matches = member.text.includes(query);
      if (member.callback && callbackControls) {
        matches &&= Object.entries(callbackControls).every(([key, control]) =>
          ['All', 'Any'].includes(control.select.value) || member.callback[key] === control.select.value);
      }
      member.details.hidden = !matches;
    }
    const visible = members.filter(member => !member.details.hidden);
    count.textContent = `${visible.length} of ${members.length} members`;
    if (query && visible.length === 1) visible[0].details.open = true;
    if (callbackCount) {
      const visibleCallbacks = callbacks.filter(member => !member.details.hidden);
      callbackCount.textContent = `${visibleCallbacks.length} of ${callbacks.length} overloads`;
      callbackEmpty.hidden = visibleCallbacks.length > 0;
      if (visibleCallbacks.length === 1) visibleCallbacks[0].details.open = true;
    }
  }

  filter.input.addEventListener('input', update);
  if (callbackControls) {
    for (const [key, control] of Object.entries(callbackControls)) {
      control.select.addEventListener('change', () => {
        if (key === 'delegate') setCounts();
        update();
      });
    }
    setCounts();
  }
  update();
  return () => {
    filter.input.value = '';
    if (callbackControls) {
      callbackControls.delegate.select.value = 'All';
      setCounts();
    }
    update();
  };
}

function namespaceEntries(article, namespace) {
  const entries = [];
  let kind = '';
  for (const node of article.children) {
    if (node.matches('h2, h3')) kind = normalize(node.textContent);
    if (!node.matches('dl.jumplist')) continue;
    const link = node.querySelector('dt a[href]');
    if (!link) continue;
    const name = link.textContent.trim();
    entries.push({
      row: node, name, namespace, kind,
      family: `${namespace}/${link.getAttribute('href').replace(/-\d+(?=\.html$)/, '')}`,
      text: normalize(`${namespace}.${name} ${kind} ${node.textContent}`),
    });
  }
  return entries;
}

function enhanceDirectory(container, entries, before) {
  if (!entries.length) return () => {};
  const filter = textFilter('Filter types');
  const count = status();
  const toolbar = element('div', 'api-directory-filter');
  toolbar.append(filter.wrapper, count);
  if (before) before.before(toolbar);
  else container.prepend(toolbar);
  const families = new Map();
  for (const entry of entries) {
    entry.row.classList.add('api-type-row');
    if (entry.kind !== 'delegates') continue;
    if (!families.has(entry.family)) families.set(entry.family, []);
    families.get(entry.family).push(entry);
  }
  const groups = [];
  for (const family of families.values()) {
    if (family.length < 2) continue;
    const details = element('details', 'api-family');
    const summary = element('summary');
    const name = element('code', '', family[0].name.split('<')[0]);
    const size = element('span', 'api-family-count');
    summary.append(name, size);
    family[0].row.before(details);
    details.append(summary, ...family.map(entry => entry.row));
    groups.push({ details, size, entries: family });
  }
  const empty = element('p', 'api-empty', 'No matching types.');
  container.append(empty);
  function update() {
    const query = normalize(filter.input.value);
    for (const entry of entries) entry.row.hidden = !entry.text.includes(query);
    for (const group of groups) {
      const visible = group.entries.filter(entry => !entry.row.hidden).length;
      group.details.hidden = visible === 0;
      group.size.textContent = `${visible} ${visible === 1 ? 'signature' : 'signatures'}`;
      if (query && visible) group.details.open = true;
    }
    const visible = entries.filter(entry => !entry.row.hidden).length;
    count.textContent = `${visible} of ${entries.length} types`;
    empty.hidden = visible > 0;
  }
  filter.input.addEventListener('input', update);
  update();
  return () => { filter.input.value = ''; update(); };
}

async function loadDirectory(container) {
  const namespaces = ['Wasmtime', 'Wasmtime.Components'];
  // The generated namespace pages are the catalogue. No second list of symbols
  // needs maintaining; the namespace links in index.md remain usable without JS.
  const pages = await Promise.all(namespaces.map(async namespace => {
    const response = await fetch(new URL(`${namespace}.html`, location.href));
    if (!response.ok) throw new Error('Namespace page unavailable');
    const page = new DOMParser().parseFromString(await response.text(), 'text/html');
    const article = page.querySelector('article');
    if (!article) throw new Error('Namespace page has no reference content');
    return namespaceEntries(article, namespace);
  }));
  const entries = pages.flat().sort((a, b) =>
    a.name.localeCompare(b.name, undefined, { numeric: true }) || a.namespace.localeCompare(b.namespace));
  for (const entry of entries) {
    const namespace = element('small', 'api-type-namespace', entry.namespace);
    entry.row.querySelector('dt').append(namespace);
    container.append(entry.row);
  }
  return enhanceDirectory(container, entries);
}

export async function initApi(article) {
  const resetMembers = enhanceMembers(article);
  let resetDirectory = () => {};
  const namespace = article.dataset.uid;
  if (article.querySelector(':scope > dl.jumplist')) {
    const entries = namespaceEntries(article, namespace);
    resetDirectory = enhanceDirectory(article, entries, article.querySelector(':scope > h3'));
  }

  function revealHash(hash = location.hash) {
    let id;
    try { id = decodeURIComponent(hash.slice(1)); } catch { return; }
    const target = document.getElementById(id);
    if (!target || !article.contains(target)) return;
    if (target.closest('[hidden]')) { resetMembers(); resetDirectory(); }
    for (let node = target; node && node !== article; node = node.parentElement) {
      if (node.matches('details')) node.open = true;
    }
    requestAnimationFrame(() => (target.closest('details') || target).scrollIntoView({ block: 'start' }));
  }
  window.addEventListener('hashchange', () => revealHash());
  document.addEventListener('click', event => {
    const link = event.target.closest('a[href]');
    if (!link) return;
    const url = new URL(link.href, location.href);
    if (url.origin === location.origin && url.pathname === location.pathname &&
        url.search === location.search && url.hash) revealHash(url.hash);
  });
  revealHash();

  const directory = article.querySelector('[data-api-directory]');
  if (directory) {
    directory.setAttribute('aria-busy', 'true');
    try { resetDirectory = await loadDirectory(directory); }
    catch { /* The static namespace links are the fallback. */ }
    finally { directory.removeAttribute('aria-busy'); }
  }
}
