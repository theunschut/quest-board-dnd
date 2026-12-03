// Per-record DOM facts for the owned admin and platform findings. Runs in the page, read-only (no hover, focus or click),
// so it never changes what the screenshot shows. The sweep stores the result as `facts` on every record.
// opts: { redact: true when the row lists real people (no heading, button or aria text is stored), actionRows: store the
//         action-button geometry of every table row or row card, empty: store the empty-state text }
export function factsInPage(opts) {
  const { redact = false, actionRows = false, empty = false } = opts ?? {};
  const cs = el => getComputedStyle(el);
  const visible = el => { const r = el.getBoundingClientRect(); const s = cs(el); return r.width > 0 && r.height > 0 && s.visibility !== 'hidden' && s.display !== 'none'; };
  const parse = c => {
    const m = /^rgba?\(([^)]+)\)$/.exec(c || '');
    if (!m) return null;
    const p = m[1].split(/[ ,/]+/).filter(Boolean).map(Number);
    return { r: p[0], g: p[1], b: p[2], a: p.length > 3 ? p[3] : 1 };
  };
  const chan = v => { const s = v / 255; return s <= 0.03928 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4; };
  const lum = c => 0.2126 * chan(c.r) + 0.7152 * chan(c.g) + 0.0722 * chan(c.b);
  const ratio = (a, b) => { const la = lum(a), lb = lum(b); return Math.round(((Math.max(la, lb) + 0.05) / (Math.min(la, lb) + 0.05)) * 100) / 100; };
  const text = el => (el.textContent || '').replace(/\s+/g, ' ').trim();
  const uniq = (list, key) => { const seen = new Set(); return list.filter(x => { const k = key(x); if (seen.has(k)) return false; seen.add(k); return true; }); };
  const out = {};

  out.headings = [...document.querySelectorAll('h1, h2, h3, h4, h5, h6')].filter(visible).map(h => ({
    tag: h.tagName.toLowerCase(), text: redact ? null : text(h).slice(0, 80),
    inCardHeader: !!h.closest('.modern-card-header, .card-header'), color: cs(h).color,
  }));
  const h1 = out.headings.filter(h => h.tag === 'h1');
  out.h1Count = h1.length;
  out.h1Duplicate = redact ? null : h1.some(a => out.headings.some(b => b.tag !== 'h1' && b.text && b.text === a.text));

  out.landmarks = {
    main: !!document.querySelector('main, [role=main]'), mainId: document.querySelector('main')?.id || null,
    header: !!document.querySelector('header, [role=banner]'), nav: [...document.querySelectorAll('nav')].map(n => ({ label: n.getAttribute('aria-label') || n.getAttribute('aria-labelledby') || null })),
    skipLink: !!document.querySelector('a.skip-link, a[href="#main-content"]'), footer: !!document.querySelector('footer, [role=contentinfo]'),
  };

  out.badges = uniq([...document.querySelectorAll('.badge')].filter(visible).map(b => {
    const s = cs(b); const fg = parse(s.color); const bg = parse(s.backgroundColor);
    return {
      text: redact ? null : text(b).slice(0, 30), cls: [...b.classList].filter(c => /^(bg-|text-)/.test(c)).join(' '),
      fg: s.color, bg: s.backgroundColor, bgImage: s.backgroundImage !== 'none', ratio: fg && bg && bg.a === 1 ? ratio(fg, bg) : null,
    };
  }), b => `${b.text}|${b.cls}|${b.fg}|${b.bg}`);

  out.buttonLooks = uniq([...document.querySelectorAll('.btn')].filter(visible).map(b => {
    const s = cs(b); const fg = parse(s.color); const bg = parse(s.backgroundColor);
    return {
      cls: [...b.classList].filter(c => /^btn/.test(c)).join(' '), tag: b.tagName.toLowerCase(), submit: b.matches('[type=submit]'),
      text: redact ? null : text(b).slice(0, 30), bg: s.backgroundColor, bgImage: s.backgroundImage !== 'none', fg: s.color,
      weight: s.fontWeight, radius: s.borderRadius, ratio: fg && bg && bg.a === 1 ? ratio(fg, bg) : null,
    };
  }), b => `${b.cls}|${b.text}|${b.bg}|${b.fg}|${b.weight}`);

  let backdrop = 0, transAll = 0;
  for (const el of document.querySelectorAll('body *')) {
    const s = cs(el);
    if (s.backdropFilter && s.backdropFilter !== 'none') backdrop++;
    if (/(^|,\s*)all(\s*,|$)/.test(s.transitionProperty) && s.transitionDuration.split(',').some(d => parseFloat(d) > 0)) transAll++;
  }
  out.backdropFilterNodes = backdrop;
  out.transitionAllNodes = transAll;

  const scripts = [...document.querySelectorAll('script:not([src])')].filter(s => !/application\/(json|ld\+json)/.test(s.type));
  const handlerEls = [...document.querySelectorAll('[onclick], [onsubmit], [onchange], [oninput]')];
  const dialogRe = /\b(confirm|alert)\s*\(/g;
  out.inline = {
    scripts: scripts.length, handlers: handlerEls.length,
    nativeDialogCalls: scripts.reduce((n, s) => n + (s.textContent.match(dialogRe) || []).length, 0)
      + handlerEls.reduce((n, e) => n + (((e.getAttribute('onclick') || '') + (e.getAttribute('onsubmit') || '')).match(dialogRe)?.length ?? 0), 0),
  };

  out.stylesheets = [...document.querySelectorAll('link[rel=stylesheet]')].map(l => (l.getAttribute('href') || '').replace(/[?#].*$/, '')).filter(h => h && !/^https?:/i.test(h));

  out.passwordInputs = [...document.querySelectorAll('input[type=password]')].map(i => ({ name: i.name, autocomplete: i.getAttribute('autocomplete') }));
  out.formControls = [...document.querySelectorAll('main input, main select, main textarea, .modal input, .modal select')].filter(i => i.type !== 'hidden').map(i => ({
    tag: i.tagName.toLowerCase(), type: i.type, name: i.name, autocomplete: i.getAttribute('autocomplete'), required: i.required || i.getAttribute('aria-required') === 'true',
  }));
  out.selects = [...document.querySelectorAll('select')].filter(s => s.name).map(s => ({ name: s.name, options: [...s.options].map(o => text(o)).slice(0, 8) }));
  // Selects on a page that lists real people (the Add role selects) carry only the option wording, which is static.
  out.requiredMarkers = [...document.querySelectorAll('label')].filter(visible).filter(l => /\*|\(required\)/.test(l.textContent)).length;

  const PHRASES = ['No description provided', 'Resend Welcome Email', 'Current Members', 'Available Users', 'Password Management', 'DM:', 'No email provided', 'Administrator', 'Dungeon Master', 'DungeonMaster', 'OneShot', 'One-Shot', 'Campaign'];
  const body = document.body.innerText;
  out.phrases = Object.fromEntries(PHRASES.map(p => [p, body.includes(p)]));

  const th = [...document.querySelectorAll('th')].find(t => /^actions$/i.test(text(t)));
  if (th) {
    const idx = [...th.parentElement.children].indexOf(th);
    const td = th.closest('table')?.querySelector(`tbody tr td:nth-child(${idx + 1})`);
    out.actionsColumn = { thAlign: cs(th).textAlign, tdAlign: td ? cs(td).textAlign : null };
  } else out.actionsColumn = null;

  if (actionRows) {
    const rows = [...document.querySelectorAll('tbody tr, [class*="card-mobile"]')].filter(visible).slice(0, 60);
    out.actionRows = rows.map(r => {
      const rr = r.getBoundingClientRect();
      return [...r.querySelectorAll('.btn')].filter(visible).map(b => { const br = b.getBoundingClientRect(); return [Math.round(br.left - rr.left), Math.round(rr.right - br.right), Math.round(br.width)]; });
    }).filter(a => a.length);
  }

  const gaps = [];
  for (const i of document.querySelectorAll('.btn i[class*="fa-"], a i[class*="fa-"], button i[class*="fa-"]')) {
    if (!visible(i)) continue;
    const next = i.nextSibling;
    if (!next || next.nodeType !== 3 || !next.nodeValue.trim()) continue;
    const idx = next.nodeValue.search(/\S/);
    const range = document.createRange();
    range.setStart(next, idx); range.setEnd(next, idx + 1);
    const rect = range.getBoundingClientRect();
    if (rect.width === 0) continue;
    gaps.push(Math.round((rect.left - i.getBoundingClientRect().right) * 10) / 10);
  }
  out.iconGaps = { n: gaps.length, tight: gaps.filter(g => g < 2).length, min: gaps.length ? Math.min(...gaps) : null };

  const nav = document.querySelector('nav.navbar, .navbar');
  if (nav) {
    let maxRight = 0;
    for (const el of nav.querySelectorAll('*')) { if (!visible(el)) continue; maxRight = Math.max(maxRight, Math.round(el.getBoundingClientRect().right)); }
    const tg = [...nav.querySelectorAll('.navbar-toggler')].find(visible);
    out.navbar = { maxRight, viewport: window.innerWidth, toggler: !!tg, togglerName: tg ? (tg.getAttribute('aria-label') || null) : null, togglerSize: tg ? [Math.round(tg.getBoundingClientRect().width), Math.round(tg.getBoundingClientRect().height)] : null };
  } else out.navbar = null;

  out.modals = [...document.querySelectorAll('.modal')].map(m => ({
    id: m.id, role: m.getAttribute('role'), labelledby: m.getAttribute('aria-labelledby'), ariaModal: m.getAttribute('aria-modal'),
    closeButtons: [...m.querySelectorAll('.btn-close')].map(b => ({ ariaLabel: b.getAttribute('aria-label'), title: b.getAttribute('title') })),
    labelColours: [...m.querySelectorAll('.modal-title, .form-label')].slice(0, 4).map(e => cs(e).color),
  }));

  out.disabledControls = [...document.querySelectorAll('button[disabled], .btn.disabled, [aria-disabled="true"]')].filter(visible).map(b => ({
    tag: b.tagName.toLowerCase(), hasTitle: b.hasAttribute('title'), describedby: b.getAttribute('aria-describedby'),
    reasonText: !!(b.closest('td, .card, form')?.querySelector('.form-text, .reason-line')),
  }));

  const mail = [...document.querySelectorAll('a[href^="mailto:"]')].filter(visible);
  out.mailtos = { n: mail.length, minHeight: mail.length ? Math.round(Math.min(...mail.map(a => a.getBoundingClientRect().height))) : null };

  out.nestedCards = document.querySelectorAll('.modern-card .modern-card').length;
  const hi = document.querySelector('.modern-card-header i[class*="fa-"], .card-header i[class*="fa-"]');
  out.headerIcon = hi ? { cls: [...hi.classList].filter(c => /^(text-|fa-)/.test(c)).join(' '), color: cs(hi).color } : null;
  out.tableCount = document.querySelectorAll('table').length;
  out.rowCount = document.querySelectorAll('tbody tr').length;
  if (empty) out.emptyText = (document.querySelector('.card-body, .modern-card-body')?.innerText ?? '').replace(/\s+/g, ' ').trim().slice(0, 240);
  return out;
}
