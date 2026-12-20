import { initSearch } from './search.js';

const article = document.querySelector('article');
const main = document.querySelector('main');
const topics = document.querySelector('#topics');

function navigation() {
  const drawer = document.querySelector('#drawer');
  const menu = document.querySelector('#menu');
  menu.disabled = false;
  menu.onclick = () => {
    drawer.append(topics);
    drawer.showModal();
  };
  drawer.onclose = () => document.querySelector('aside').append(topics);
  drawer.onclick = event => {
    if (event.target === drawer || event.target.closest('a')) drawer.close();
  };

  const theme = document.querySelector('#theme');
  const root = document.documentElement;
  theme.disabled = false;
  theme.setAttribute('aria-pressed', root.dataset.bsTheme === 'dark');
  theme.onclick = () => {
    const dark = root.dataset.bsTheme !== 'dark';
    root.dataset.bsTheme = dark ? 'dark' : 'light';
    theme.setAttribute('aria-pressed', dark);
    localStorage.setItem('theme', root.dataset.bsTheme);
  };
}

function guideNavigation() {
  const links = [...document.querySelectorAll('#guide a')];
  const index = links.findIndex(isCurrent);
  if (index <= 0) return;
  const pager = document.createElement('nav');
  pager.className = 'pager';
  pager.setAttribute('aria-label', 'Adjacent pages');
  const next = links[index + 1] || document.querySelector('header nav a:last-child');
  pager.append(links[index - 1].cloneNode(true), next.cloneNode(true));
  article.append(pager);
}

function isCurrent(link) {
  return link.pathname === location.pathname.replace(/\/$/, '/index.html');
}

function markCurrentPage() {
  const current = [...topics.querySelectorAll('a')].find(link => !link.closest('.mobile') && isCurrent(link));
  if (current) current.setAttribute('aria-current', 'page');
}

// Match the links in the overview to the sample, even if its line numbers change.
function overview(used) {
  const code = article.querySelector('code.lang-csharp');
  const source = code.textContent.split('\n');
  for (const link of used.querySelectorAll('a')) {
    const name = link.textContent.split('.').pop();
    const line = source.findIndex(value => value.includes(name));
    if (line < 0) continue;
    const show = () => code.style.setProperty('--line-number', line);
    const clear = () => code.style.removeProperty('--line-number');
    link.onmouseenter = link.onfocus = show;
    link.onmouseleave = link.onblur = clear;
  }
}

// Extend the grammars bundled with DocFX. Keep the built-in rules for strings,
// comments and declarations, and distinguish calls from other member accesses.
function configureHljs(hljs) {
  const csharp = hljs.getLanguage('csharp');
  csharp.contains.unshift({
    begin: /"""(?=\s*\((?:module|component)\b)/,
    end: /"""/,
    excludeBegin: true,
    excludeEnd: true,
    subLanguage: 'wasm',
  });
  csharp.contains.push(
    { match: [/\./, /\w+(?=\s*(?:<[^;(){}]*>)?\s*\()/], scope: { 2: 'title.function' } },
    { match: [/\./, /[A-Z]\w*/], scope: { 2: 'property' } },
    { match: /\b[A-Z]\w*\b/, scope: 'type' },
    { match: /=>|[-+*/%!=<>?&|]+/, scope: 'operator' },
  );

  const wasm = hljs.getLanguage('wasm');
  wasm.contains.unshift(
    { match: /\$[^\s()]+/, scope: 'variable' },
    { match: /\b(?:i32|i64|f32|f64|local|global|table|memory|ref)\.\w+/, scope: 'built_in' },
    { match: /\b(?:component|instance|core|alias|canon|lift|lower|instantiate|with|declare)\b/, scope: 'keyword' },
    { match: /\b(?:funcref|externref|string)\b/, scope: 'type' },
  );
}

export default {
  configureHljs,
  start() {
    navigation();
    initSearch();
    markCurrentPage();
    if (main.classList.contains('api')) {
      // DocFX otherwise inserts anchor links inside the interactive summaries.
      for (const heading of article.querySelectorAll('h3[data-uid]')) heading.classList.add('no-anchor');
      import('./api.js').then(({ initApi }) => initApi(article));
      return;
    }
    guideNavigation();
    const used = article.querySelector('.used');
    if (used) overview(used);
  },
};
