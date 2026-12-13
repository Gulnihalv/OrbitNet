/* @ds-bundle: {"format":4,"namespace":"OrbitNet","components":[{"name":"TopBar"},{"name":"Button"},{"name":"CiteChip"},{"name":"SourceCard"},{"name":"SourceQuote"},{"name":"LinqMessage"},{"name":"UserBubble"},{"name":"Composer"},{"name":"StarterQuestions"},{"name":"ChatList"},{"name":"Notice"},{"name":"ChapterMeter"},{"name":"Planet"},{"name":"ChapterCard"},{"name":"TaskCard"},{"name":"TaskSteps"},{"name":"Exercise"},{"name":"QuizOption"},{"name":"QuizResult"},{"name":"StatTile"},{"name":"Badge"},{"name":"Toast"},{"name":"ChapterComplete"},{"name":"Horizon"},{"name":"StarField"},{"name":"StepFlow"},{"name":"LoginPanel"}]} */
(function (global) {
  'use strict';

  // React, önizleme çerçevesi tarafından önce yüklenir; yine de geç okuyoruz ki
  // yükleme sırası değişirse paket çökmesin.
  function h() {
    var R = global.React;
    if (!R) throw new Error('OrbitNet: React yüklenmeden bileşen çizilemez.');
    return R.createElement.apply(null, arguments);
  }
  function cx() {
    var out = [];
    for (var i = 0; i < arguments.length; i++) { if (arguments[i]) out.push(arguments[i]); }
    return out.join(' ');
  }

  var VARLIK = {
    linqAvatar: '/_blob/2bc69a234f44419be780fe4139022f79',
    linqKutlama: '/_blob/6b21ddd1368882935d989308c0f7d3c0',
    linqSinyal: '/_blob/b9ad4fe4c451be6c72a3603b0d3fb503',
    rozetIlkInis: '/_blob/3aa7b895ded7b6259d653b1be38f9da9',
    rozetTamQuiz: '/_blob/34f4dfa0d54b3fa79e5dcb1315d86e12',
    rozetGizli: '/_blob/7cd326e28bfbbf691e9490f0b1243fe6',
    isaret: '/_blob/ad1b72cf956f79a1672e8024f6749258'
  };

  // ---------- ikonlar: tek kutu (24), tek kalınlık ----------
  function ikon(d, p) {
    p = p || {};
    return h('svg', { width: p.size || 22, height: p.size || 22, viewBox: '0 0 24 24', fill: 'none',
      stroke: p.stroke || 'currentColor', strokeWidth: p.strokeWidth || 2.4, strokeLinecap: 'round',
      strokeLinejoin: 'round', 'aria-hidden': 'true' },
      d.map(function (yol, i) { return h('path', { key: i, d: yol }); }));
  }
  var Tik = function (p) { return ikon(['M5 12l5 5L20 7'], p); };
  var Carpi = function (p) { return ikon(['M6 6l12 12', 'M18 6L6 18'], p); };
  var Ok = function (p) { return ikon(['M5 12h14', 'M13 6l6 6-6 6'], p); };
  var Ampul = function (p) { return ikon(['M9 18h6', 'M10 21h4', 'M12 3a6 6 0 0 1 4 10.5V16H8v-2.5A6 6 0 0 1 12 3z'], p); };
  var Yenile = function (p) { return ikon(['M20 11a8 8 0 1 0-2.3 5.7', 'M20 5v6h-6'], p); };
  function Kilit(p) {
    p = p || {};
    return h('svg', { width: p.size || 22, height: p.size || 22, viewBox: '0 0 24 24', fill: 'none',
      stroke: 'currentColor', strokeWidth: 2, strokeLinecap: 'round', 'aria-hidden': 'true' },
      h('rect', { x: 5, y: 11, width: 14, height: 9, rx: 2 }),
      h('path', { d: 'M8 11V8a4 4 0 0 1 8 0v3' }));
  }

  // ---------- Piksel gezegen: tohum + palet ----------
  // Gezegen görselleri koddan üretilir. Girdi yalnızca bir tohum (tamsayı) ve
  // beş renkli bir palettir; aynı tohum her zaman aynı gezegeni verir.
  var IZGARA = 40;            // gezegenin piksel ızgarası
  var KUTU = 52;              // halkalara yer bırakan viewBox
  var KAYMA = (KUTU - IZGARA) / 2;

  function tohumluRastgele(tohum) {           // mulberry32
    var a = (tohum >>> 0) || 1;
    return function () {
      a |= 0; a = (a + 0x6D2B79F5) | 0;
      var t = Math.imul(a ^ (a >>> 15), 1 | a);
      t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
      return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
  }

  var PALETLER = {
    verdant: ['gezegen-verdant-taban', 'gezegen-verdant-kara', 'gezegen-verdant-tepe', 'gezegen-verdant-kutup', 'gezegen-verdant-vurgu'],
    desert:  ['gezegen-desert-taban', 'gezegen-desert-kara', 'gezegen-desert-tepe', 'gezegen-desert-kutup', 'gezegen-desert-vurgu'],
    ice:     ['gezegen-ice-taban', 'gezegen-ice-kara', 'gezegen-ice-tepe', 'gezegen-ice-kutup', 'gezegen-ice-vurgu'],
    ember:   ['gezegen-ember-taban', 'gezegen-ember-kara', 'gezegen-ember-tepe', 'gezegen-ember-kutup', 'gezegen-ember-vurgu'],
    ocean:   ['gezegen-ocean-taban', 'gezegen-ocean-kara', 'gezegen-ocean-tepe', 'gezegen-ocean-kutup', 'gezegen-ocean-vurgu']
  };

  function gezegenHucreleri(tohum) {
    var rnd = tohumluRastgele(tohum), G = 12, grid = [], y, x;
    for (y = 0; y <= G; y++) { grid[y] = []; for (x = 0; x <= G; x++) { grid[y][x] = rnd(); } }
    function yumusat(t) { return t * t * (3 - 2 * t); }
    function gurultu(px, py) {
      var fx = px * (G / IZGARA), fy = py * (G / IZGARA);
      var x0 = Math.floor(fx), y0 = Math.floor(fy);
      var tx = yumusat(fx - x0), ty = yumusat(fy - y0);
      var a = grid[y0][x0] * (1 - tx) + grid[y0][x0 + 1] * tx;
      var b = grid[y0 + 1][x0] * (1 - tx) + grid[y0 + 1][x0 + 1] * tx;
      return a * (1 - ty) + b * ty;
    }
    var merkez = IZGARA / 2 - 0.5, yaricap = IZGARA / 2 - 1.5, satirlar = [];
    for (y = 0; y < IZGARA; y++) {
      var satir = [];
      for (x = 0; x < IZGARA; x++) {
        if (Math.hypot(x - merkez, y - merkez) > yaricap) { satir.push(-1); continue; }
        var n = gurultu(x, y) + 0.22 * gurultu((x * 2) % IZGARA, (y * 2) % IZGARA);
        var kutup = Math.abs(y - merkez) / yaricap;
        satir.push(kutup > 0.80 ? 3 : n > 1.02 ? 2 : n > 0.86 ? (kutup > 0.55 ? 4 : 1) : n > 0.66 ? 1 : 0);
      }
      satirlar.push(satir);
    }
    return { satirlar: satirlar, merkez: merkez, yaricap: yaricap };
  }

  function Planet(props) {
    props = props || {};
    var palet = PALETLER[props.palette] || PALETLER.verdant;
    var durum = props.state || 'acik';
    var boy = props.size || 96;
    var veri = gezegenHucreleri(props.seed == null ? 7 : props.seed);
    var satirlar = veri.satirlar, parcalar = [], golge = [], y, x;

    for (y = 0; y < IZGARA; y++) {                       // yatay koşuları birleştir
      x = 0;
      while (x < IZGARA) {
        var c = satirlar[y][x];
        if (c < 0) { x++; continue; }
        var w = 1;
        while (x + w < IZGARA && satirlar[y][x + w] === c) { w++; }
        parcalar.push(h('rect', { key: 'c' + y + '-' + x, x: x + KAYMA, y: y + KAYMA, width: w, height: 1,
          fill: 'var(--' + palet[c] + ')' }));
        x += w;
      }
    }
    for (y = 0; y < IZGARA; y++) {                       // ışık sol üstten: sağ alt limb koyulaşır
      for (x = 0; x < IZGARA; x++) {
        if (satirlar[y][x] < 0) { continue; }
        var t = ((x - veri.merkez) / veri.yaricap) * 0.82 + ((y - veri.merkez) / veri.yaricap) * 0.57;
        if (t > 0.18) {
          golge.push(h('rect', { key: 'g' + y + '-' + x, x: x + KAYMA, y: y + KAYMA, width: 1, height: 1,
            fill: 'var(--uzay-900)', opacity: t > 0.62 ? 0.5 : 0.25 }));
        }
      }
    }

    var halkalar = [];
    if (durum === 'bitti') {
      halkalar.push(h('circle', { key: 'r', cx: KUTU / 2, cy: KUTU / 2, r: 23.5, fill: 'none',
        stroke: 'var(--yaprak-yesil)', strokeWidth: 1 }));
    }
    if (durum === 'devam') {
      halkalar.push(h('circle', { key: 'y', cx: KUTU / 2, cy: KUTU / 2, r: 23.5, fill: 'none',
        stroke: 'var(--kum-sarisi)', strokeWidth: 1, strokeDasharray: '1 3', opacity: 0.9 }));
      halkalar.push(h('g', { key: 'l', transform: 'translate(' + (KUTU / 2 + 16.6) + ',' + (KUTU / 2 - 16.6) + ')' },
        h('rect', { x: -3, y: -2.5, width: 6, height: 5, rx: 1.8, fill: 'var(--krem-100)' }),
        h('rect', { x: -1.8, y: -1.2, width: 3.6, height: 2.2, rx: 1, fill: 'var(--uzay-900)' }),
        h('rect', { x: -0.4, y: -5, width: 0.8, height: 2, fill: 'var(--krem-100)' }),
        h('circle', { cx: 0, cy: -5.4, r: 1, fill: 'var(--sinyal-turuncu)' })));
    }
    if (durum === 'kilit') {
      halkalar.push(h('circle', { key: 'k', cx: KUTU / 2, cy: KUTU / 2, r: 23.5, fill: 'none',
        stroke: 'var(--cizgi-200)', strokeWidth: 1, strokeDasharray: '2 3' }));
    }

    return h('svg', {
      className: cx('ob-gezegen', 'ob-gezegen--' + durum, props.className),
      width: boy, height: boy, viewBox: '0 0 ' + KUTU + ' ' + KUTU,
      shapeRendering: 'crispEdges', role: props.alt ? 'img' : 'presentation',
      'aria-label': props.alt || undefined, 'aria-hidden': props.alt ? undefined : 'true'
    },
      h('g', { className: 'ob-gezegen__govde' }, parcalar, golge),
      halkalar);
  }

  // ---------- Ufuk: özgün SVG sahne (gezegen kıvrımı, bulut fırçaları, yıldızlar) ----------
  // Hiçbir dış görsel kullanılmaz; sahne tamamen bu dosyada çizilir ve renkleri token'lardan alır.
  var BULUTLAR = [
    ['M402 318c28-12 48 2 76-4', 18, 'krem-100', 0.95],
    ['M520 278c24-10 42 2 66-4', 14, 'krem-100', 0.95],
    ['M636 250c22-8 38 2 60-4', 12, 'kum-sarisi', 0.85],
    ['M752 238c20-8 34 2 54-4', 11, 'krem-100', 0.9],
    ['M854 274c18-6 30 2 48-2', 9, 'krem-100', 0.85],
    ['M470 364c22-8 36 2 56-2', 10, 'kum-sarisi', 0.8],
    ['M884 196c16-6 26 2 42-2', 8, 'krem-100', 0.7]
  ];
  var UFUK_YILDIZ = [
    [58, 58, 1.6, 0.65, 'krem-100'], [196, 36, 1.2, 0.5, 'krem-100'], [312, 96, 1.5, 0.6, 'krem-100'],
    [508, 44, 1.2, 0.5, 'krem-100'], [672, 80, 1.6, 0.6, 'krem-100'], [884, 40, 1.3, 0.5, 'krem-100'],
    [128, 126, 1.8, 0.7, 'kum-sarisi'], [604, 158, 1.5, 0.6, 'kum-sarisi'], [812, 126, 1.4, 0.55, 'kum-sarisi'],
    [86, 196, 1.3, 0.45, 'krem-100'], [930, 180, 1.2, 0.45, 'krem-100'], [352, 164, 1, 0.4, 'krem-100']
  ];

  function Horizon(props) {
    props = props || {};
    var ek = 'ufuk' + (props.idSuffix || '');
    return h('svg', { className: cx('ob-ufuk', props.className), viewBox: '0 0 960 420',
      preserveAspectRatio: 'xMidYMax slice', 'aria-hidden': 'true', focusable: 'false' },
      h('defs', null,
        h('filter', { id: 'grain-' + ek },
          h('feTurbulence', { type: 'fractalNoise', baseFrequency: '0.85', numOctaves: '2' }),
          h('feColorMatrix', { type: 'saturate', values: '0' }),
          h('feComponentTransfer', null, h('feFuncA', { type: 'linear', slope: '0.3' })),
          h('feComposite', { in2: 'SourceGraphic', operator: 'in' })),
        h('clipPath', { id: 'kure-' + ek }, h('circle', { cx: 480, cy: 2030, r: 1700 }))),
      UFUK_YILDIZ.map(function (s, i) {
        return h('circle', { key: i, cx: s[0], cy: s[1], r: s[2], fill: 'var(--' + s[4] + ')', opacity: s[3] });
      }),
      h('g', { clipPath: 'url(#kure-' + ek + ')' },
        h('circle', { cx: 480, cy: 2030, r: 1700, fill: 'var(--gezegen-verdant-taban)' }),
        h('path', { d: 'M-40 392c90-30 170-6 260-26s170-40 260-22 180 26 260 6 190-16 300-2v160H-40z',
          fill: 'var(--gezegen-verdant-kara)' }),
        h('path', { d: 'M40 424c74-20 132-4 204-18s142-16 224-4 150 16 240 2', fill: 'none',
          stroke: 'var(--gezegen-verdant-tepe)', strokeWidth: 20, strokeLinecap: 'round', opacity: 0.7 }),
        h('path', { d: 'M690 408c44-16 92-12 126 2l-22 34H680z', fill: 'var(--gezegen-verdant-kutup)', opacity: 0.8 }),
        h('circle', { cx: 480, cy: 2030, r: 1700, fill: 'var(--ak)', filter: 'url(#grain-' + ek + ')' })),
      BULUTLAR.map(function (b, i) {
        return h('path', { key: i, d: b[0], fill: 'none', stroke: 'var(--' + b[2] + ')',
          strokeWidth: b[1], strokeLinecap: 'round', opacity: b[3] });
      }));
  }

  function StarField(props) {
    props = props || {};
    var yildizlar = props.stars || [
      [6, 18, 1.2, 0.6, 'krem-100'], [22, 9, 1, 0.5, 'krem-100'], [41, 14, 1.4, 0.6, 'kum-sarisi'],
      [63, 7, 1, 0.5, 'krem-100'], [88, 12, 1.3, 0.6, 'krem-100'], [12, 62, 1, 0.4, 'krem-100'],
      [3, 88, 1.3, 0.5, 'kum-sarisi'], [95, 44, 1, 0.4, 'krem-100']
    ];
    return h('svg', { className: 'ob-yildiz', 'aria-hidden': 'true', preserveAspectRatio: 'none' },
      yildizlar.map(function (s, i) {
        return h('circle', { key: i, cx: s[0] + '%', cy: s[1] + '%', r: s[2],
          fill: 'var(--' + s[4] + ')', opacity: s[3] });
      }));
  }

  // ---------- Çatı ----------
  function TopBar(props) {
    props = props || {};
    var menu = props.items || [
      { id: 'sohbet', label: 'Sohbet' }, { id: 'bolumler', label: 'Bölümler' },
      { id: 'gunluk', label: 'Keşif günlüğü' }, { id: 'nasil', label: 'Nasıl çalışır' }
    ];
    return h('header', { className: cx('ob-ust', props.compact ? 'ob-ust--dar' : null) },
      h('a', { className: 'ob-ust__marka', href: props.homeHref || '#' },
        h('img', { src: props.mark || VARLIK.isaret, width: 30, height: 30, alt: '' }),
        h('span', { className: 'ob-ust__ad' }, 'OrbitNet')),
      props.compact ? null : h('nav', { className: 'ob-ust__menu', 'aria-label': 'Ana menü' },
        menu.map(function (m) {
          return h('a', { key: m.id, href: m.href || '#',
            'aria-current': m.id === props.active ? 'page' : null }, m.label);
        })),
      h('div', { className: 'ob-ust__sag' },
        props.compact ? null : h(ChapterMeter, { done: props.chaptersDone, total: props.chaptersTotal }),
        props.remaining != null
          ? h('span', { className: 'ob-ust__hak' },
              props.compact ? props.remaining + ' soru' : props.remaining + ' soru hakkın var')
          : null,
        props.signedIn
          ? h('button', { className: 'ob-ust__profil', 'aria-label': 'Profil' }, props.initial || 'G')
          : h(Button, { variant: 'ikincil', href: props.loginHref || '#' }, 'Giriş yap'),
        props.compact
          ? h('button', { className: 'ob-ust__menubtn', 'aria-label': 'Menü', 'aria-expanded': 'false' },
              ikon(['M4 7h16', 'M4 12h16', 'M4 17h16'], { size: 22 }))
          : null));
  }

  function Button(props) {
    props = props || {};
    var cls = cx('ob-btn', 'ob-btn--' + (props.variant || 'birincil'), props.className);
    var icerik = [props.children];
    if (props.trailingIcon) { icerik.push(h(Ok, { key: 'ok', size: 20 })); }
    if (props.leadingIcon) { icerik.unshift(h(props.leadingIcon, { key: 'ic', size: 18 })); }
    var ortak = { className: cls, style: props.style, 'aria-label': props['aria-label'] };
    if (props.href) { ortak.href = props.href; return h('a', ortak, icerik); }
    ortak.type = props.type || 'button';
    ortak.onClick = props.onClick;
    ortak.disabled = props.disabled;
    return h('button', ortak, icerik);
  }

  function ChapterMeter(props) {
    props = props || {};
    var toplam = props.total || 3, biten = props.done || 0, dilimler = [], i;
    for (i = 0; i < toplam; i++) {
      dilimler.push(h('span', { key: i, className: cx('ob-olcer__dilim',
        i < biten ? 'ob-olcer__dilim--dolu' : null,
        props.current != null && i === props.current ? 'ob-olcer__dilim--simdi' : null) }));
    }
    return h('div', { className: cx('ob-olcer', props.className), style: props.style },
      props.bare ? null : h('div', { className: 'ob-olcer__ust' },
        h('span', null, props.label || 'BÖLÜM İLERLEMESİ'),
        h('span', { className: 'ob-olcer__deger' }, biten + ' / ' + toplam)),
      h('div', { className: 'ob-olcer__cubuk', role: 'img',
        'aria-label': (props.label || 'Bölüm ilerlemesi') + ': ' + toplam + ' bölümden ' + biten + ' tamam',
        style: { gridTemplateColumns: 'repeat(' + toplam + ', minmax(0, 1fr))' } }, dilimler),
      props.note ? h('p', { className: 'ob-olcer__not' }, props.note) : null);
  }

  // ---------- Sohbet ----------
  function CiteChip(props) {
    props = props || {};
    return h('a', { className: 'ob-cite', href: props.href || '#', 'aria-label': 'Kaynak ' + props.n },
      String(props.n));
  }
  function SourceCard(props) {
    props = props || {};
    return h('a', { className: 'ob-kart ob-kaynak', href: props.href || '#', id: props.id },
      h('span', { className: 'ob-kaynak__ust' },
        h('span', { className: 'ob-cite', 'aria-hidden': 'true' }, String(props.n)),
        h('span', { className: 'ob-kaynak__ad' }, props.title)),
      h('span', { className: 'ob-kaynak__yol' }, props.path),
      props.quote ? h('span', { className: 'ob-kaynak__alinti' }, props.quote) : null);
  }
  function SourceQuote(props) {
    props = props || {};
    return h('div', { className: 'ob-alinti' },
      h('span', { className: 'ob-alinti__yol' }, props.path),
      h('p', { className: 'ob-alinti__metin' }, props.children));
  }
  function UserBubble(props) {
    return h('div', { className: 'ob-balon' }, (props || {}).children);
  }
  function LinqMessage(props) {
    props = props || {};
    return h('div', { className: 'ob-linq' },
      h('img', { src: props.avatar || VARLIK.linqAvatar, width: 44, height: 44, alt: 'Linq',
        style: { flex: 'none' } }),
      h('div', { className: 'ob-linq__govde' },
        props.voice ? h('p', { className: 'ob-linq__ses' }, props.voice) : null,
        h('div', { className: 'ob-linq__kart', 'data-streaming': props.streaming ? 'true' : null },
          props.children),
        props.actions && props.actions.length
          ? h('div', { className: 'ob-linq__eylem' }, props.actions.map(function (a, i) {
              return h(Button, { key: i, variant: 'sessiz', onClick: a.onClick }, a.label);
            }))
          : null));
  }
  function Composer(props) {
    props = props || {};
    var id = props.id || 'ob-soru';
    return h('div', { className: 'ob-yazim' },
      h('form', { className: 'ob-yazim__kutu', onSubmit: props.onSubmit },
        h('label', { className: 'ob-gizli-etiket', htmlFor: id }, props.label || 'Sorunu yaz'),
        h('textarea', { id: id, rows: props.rows || 2, className: 'ob-yazim__alan',
          placeholder: props.placeholder, defaultValue: props.defaultValue, disabled: props.disabled }),
        h('button', { type: 'submit', className: 'ob-yazim__gonder',
          'aria-label': props.sendLabel || 'Gönder', disabled: props.disabled }, h(Ok, { size: 20 }))),
      props.note ? h('p', { className: 'ob-yazim__not' }, props.note) : null);
  }
  function StarterQuestions(props) {
    props = props || {};
    return h('div', { className: 'ob-baslangic' },
      props.title ? h('h3', { className: 'ob-baslangic__baslik' }, props.title) : null,
      h('ul', { className: 'ob-baslangic__liste' }, (props.questions || []).map(function (q, i) {
        return h('li', { key: i },
          h('button', { type: 'button', className: 'ob-baslangic__soru', onClick: props.onPick },
            h('span', null, q), h(Ok, { size: 18 })));
      })));
  }
  function ChatList(props) {
    props = props || {};
    return h('nav', { className: 'ob-gecmis', 'aria-label': 'Sohbet geçmişi' },
      h('h2', { className: 'ob-gecmis__baslik' }, props.title || 'SOHBETLER'),
      h('ul', null, (props.items || []).map(function (s, i) {
        return h('li', { key: i },
          h('a', { href: s.href || '#', className: cx('ob-gecmis__satir', s.active ? 'ob-gecmis__satir--aktif' : null),
            'aria-current': s.active ? 'page' : null },
            h('span', { className: 'ob-gecmis__ad' }, s.title),
            h('span', { className: 'ob-gecmis__zaman' }, s.time)));
      })),
      props.action ? h(Button, { variant: 'ikincil', onClick: props.action.onClick,
        className: 'ob-gecmis__yeni' }, props.action.label) : null);
  }

  var NOT_TONU = { sinyal: 'SİNYAL ZAYIF', hata: 'BAĞLANTI YOK', limit: 'GÜNLÜK HAK DOLDU', bilgi: 'BİLGİ' };
  function Notice(props) {
    props = props || {};
    var ton = props.tone || 'sinyal';
    return h('div', { className: cx('ob-uyari', 'ob-uyari--' + ton), role: props.live ? 'status' : 'note' },
      h('span', { className: 'ob-uyari__etiket' }, props.label || NOT_TONU[ton]),
      h('p', { className: 'ob-uyari__metin' }, props.children),
      props.actions && props.actions.length
        ? h('div', { className: 'ob-uyari__eylem' }, props.actions.map(function (a, i) {
            return h(Button, { key: i, variant: a.variant || 'ikincil', href: a.href, onClick: a.onClick,
              leadingIcon: a.icon }, a.label);
          }))
        : null);
  }

  // ---------- Öğrenme akışı ----------
  var BOLUM_DURUM = { kilit: 'KİLİTLİ', acik: 'AÇIK', devam: 'DEVAM EDİYOR', bitti: 'TAMAMLANDI' };

  function ChapterCard(props) {
    props = props || {};
    var durum = props.state || 'acik';
    return h('article', { className: cx('ob-bolum', 'ob-bolum--' + durum, props.className), style: props.style },
      h(Planet, { palette: props.palette, seed: props.seed, state: durum, size: props.planetSize || 120 }),
      h('div', { className: 'ob-bolum__metin' },
        h('span', { className: cx('ob-bolum__durum', 'ob-bolum__durum--' + durum) },
          'BÖLÜM ' + props.number + ' · ' + (props.stateLabel || BOLUM_DURUM[durum])),
        h('h3', { className: 'ob-bolum__ad' }, props.name),
        props.intro ? h('p', { className: 'ob-bolum__giris' }, props.intro) : null,
        h('p', { className: 'ob-bolum__ilerleme' }, props.progress),
        props.action
          ? h(Button, { href: props.action.href, variant: props.action.variant || 'birincil',
              disabled: props.action.disabled }, props.action.label)
          : null));
  }

  var GOREV_DURUM = { baslamadi: 'BAŞLAMADI', devam: 'DEVAM', tamamlandi: 'TAMAMLANDI' };
  function TaskCard(props) {
    props = props || {};
    var durum = props.state || 'baslamadi';
    return h('button', { type: 'button',
      className: cx('ob-gorev', 'ob-gorev--' + durum, props.selected ? 'ob-gorev--secili' : null),
      'aria-pressed': props.selected ? 'true' : 'false', onClick: props.onClick },
      h('span', { className: 'ob-gorev__ust' },
        h('span', { className: 'ob-gorev__no' }, 'GÖREV ' + props.number),
        durum === 'tamamlandi' ? h(Tik, { size: 18, stroke: 'var(--yaprak-yesil)' }) : null),
      h('span', { className: 'ob-gorev__hedef' }, props.goal),
      h('span', { className: cx('ob-gorev__durum', 'ob-gorev__durum--' + durum) },
        props.stateLabel || GOREV_DURUM[durum]));
  }

  function TaskSteps(props) {
    props = props || {};
    var adimlar = props.steps || [
      { id: 'oku', label: 'Oku' }, { id: 'sor', label: 'Sor' }, { id: 'uygula', label: 'Uygula' }
    ];
    return h('div', { className: 'ob-adimlar', role: 'tablist', 'aria-label': props.label || 'Görev adımları' },
      adimlar.map(function (a) {
        return h('button', { key: a.id, type: 'button', role: 'tab',
          'aria-selected': a.id === props.active ? 'true' : 'false',
          className: cx('ob-adimlar__sekme', a.id === props.active ? 'ob-adimlar__sekme--aktif' : null),
          onClick: props.onPick },
          a.label,
          a.done ? h(Tik, { size: 16, stroke: 'var(--yaprak-yesil)' }) : null);
      }));
  }

  // Alıştırma: kod bloğunda tek bir boşluk. Durumlar:
  // bos · yanlis · ipucu1 · ipucu2 · cozum · dogru
  function Exercise(props) {
    props = props || {};
    var durum = props.state || 'bos';
    var id = props.id || 'ob-bosluk';
    var cozumdeMi = durum === 'cozum';
    var deger = cozumdeMi ? props.solution : props.value;
    var alanSinif = cx('ob-bosluk',
      durum === 'yanlis' ? 'ob-bosluk--yanlis' : null,
      durum === 'dogru' || cozumdeMi ? 'ob-bosluk--dogru' : null);

    var alt = [];
    if (durum === 'bos' || durum === 'ipucu1' || durum === 'ipucu2') {
      alt.push(h(Button, { key: 'k', onClick: props.onCheck }, 'Kontrol et'));
      if (durum === 'bos') { alt.push(h(Button, { key: 'i', variant: 'sessiz', leadingIcon: Ampul, onClick: props.onHint }, 'İpucu al')); }
      if (durum === 'ipucu1') { alt.push(h(Button, { key: 'i2', variant: 'sessiz', leadingIcon: Ampul, onClick: props.onHint }, 'İkinci ipucu')); }
      if (durum === 'ipucu2') { alt.push(h(Button, { key: 'c', variant: 'sessiz', onClick: props.onSolution }, 'Çözümü göster')); }
    }
    if (durum === 'yanlis') {
      alt.push(h(Button, { key: 'y', leadingIcon: Yenile, onClick: props.onRetry }, 'Bir daha dene'));
      alt.push(h(Button, { key: 'i', variant: 'sessiz', leadingIcon: Ampul, onClick: props.onHint }, 'İpucu al'));
    }

    return h('section', { className: 'ob-alistirma' },
      props.title ? h('h4', { className: 'ob-alistirma__baslik' }, props.title) : null,
      h('div', { className: 'ob-alistirma__kod' },
        h('label', { className: 'ob-gizli-etiket', htmlFor: id }, props.blankLabel || 'Eksik kodu yaz'),
        h('pre', { className: 'ob-pre ob-pre--alistirma' },
          props.before,
          h('input', { id: id, className: alanSinif, type: 'text', spellCheck: 'false',
            size: props.size || 14, defaultValue: deger, readOnly: cozumdeMi,
            'aria-invalid': durum === 'yanlis' ? 'true' : null,
            placeholder: props.placeholder || '…' }),
          props.after)),
      durum === 'yanlis'
        ? h('p', { className: 'ob-alistirma__sonuc ob-alistirma__sonuc--yanlis' },
            h(Carpi, { size: 18 }), h('span', null, props.wrongText || 'Olmadı. Bir daha dene.'))
        : null,
      durum === 'dogru'
        ? h('p', { className: 'ob-alistirma__sonuc ob-alistirma__sonuc--dogru', role: 'status' },
            h(Tik, { size: 18 }), h('span', null, (props.correctText || 'Doğru.') + ' +' + (props.award == null ? 15 : props.award)))
        : null,
      cozumdeMi
        ? h('p', { className: 'ob-alistirma__sonuc ob-alistirma__sonuc--cozum', role: 'status' },
            h(Tik, { size: 18 }), h('span', null, 'Çözümü gördün, görev tamamlandı · +0'))
        : null,
      durum === 'ipucu1' || durum === 'ipucu2'
        ? h('div', { className: 'ob-ipucu' },
            h('span', { className: 'ob-ipucu__etiket' }, h(Ampul, { size: 16 }), 'İPUCU 1'),
            h('p', null, props.hint1))
        : null,
      durum === 'ipucu2'
        ? h('div', { className: 'ob-ipucu' },
            h('span', { className: 'ob-ipucu__etiket' }, h(Ampul, { size: 16 }), 'İPUCU 2'),
            h('p', null, props.hint2))
        : null,
      alt.length ? h('div', { className: 'ob-alistirma__eylem' }, alt) : null);
  }

  function QuizOption(props) {
    props = props || {};
    var durum = props.state || 'bos';
    return h('button', {
      className: cx('ob-sik', durum === 'dogru' ? 'ob-sik--dogru' : null,
        durum === 'yanlis' ? 'ob-sik--yanlis' : null, props.className),
      type: 'button', role: 'radio', 'aria-checked': durum !== 'bos' ? 'true' : 'false',
      disabled: props.locked, onClick: props.onClick },
      durum === 'dogru' ? h(Tik, { size: 22, stroke: 'var(--yaprak-yesil)' })
        : durum === 'yanlis' ? h(Carpi, { size: 22, stroke: 'var(--sinyal-turuncu)' }) : null,
      h('span', null, props.children));
  }

  function QuizResult(props) {
    props = props || {};
    var durum = props.state || 'gecti';
    var basliklar = { gecti: 'Quiz geçildi', kaldi: 'Bu sefer olmadı', kesildi: 'Bu quiz’e devam edilemiyor' };
    return h('section', { className: cx('ob-sonuc', 'ob-sonuc--' + durum), role: 'status' },
      durum === 'kesildi' ? null
        : h(Planet, { palette: props.palette, seed: props.seed, size: 112,
            state: durum === 'gecti' ? 'bitti' : 'acik' }),
      h('div', { className: 'ob-sonuc__metin' },
        h('span', { className: 'ob-sonuc__etiket' }, durum === 'gecti' ? 'EN AZ 3 / 5 GEREKİYORDU' : 'GEÇME EŞİĞİ 3 / 5'),
        h('h2', { className: 'ob-sonuc__baslik' }, props.title || basliklar[durum]),
        durum === 'kesildi'
          ? h('p', { className: 'ob-sonuc__not' }, props.note || 'Oturum kapandı. Soruların sırası korunmuyor, yeni bir quiz başlatman gerekiyor.')
          : h('p', { className: 'ob-sonuc__not' },
              props.score + ' / ' + (props.total || 5) + ' doğru' + (durum === 'gecti' ? ' · +' + (props.points || 40) + ' puan' : '')),
        h('div', { className: 'ob-sonuc__eylem' },
          durum === 'gecti'
            ? h(Button, { href: props.continueHref || '#' }, props.continueLabel || 'Bölüme dön')
            : h(Button, { onClick: props.onRetry, leadingIcon: Yenile }, 'Yeni quiz dene'),
          h(Button, { variant: 'sessiz', onClick: props.onSkip }, 'Geç'))));
  }

  function ChapterComplete(props) {
    props = props || {};
    return h('section', { className: 'ob-kapanis', role: 'status' },
      h(Planet, { palette: props.palette, seed: props.seed, state: 'bitti', size: 160 }),
      h('span', { className: 'ob-kapanis__etiket' }, 'BÖLÜM ' + props.number + ' TAMAMLANDI'),
      h('h2', { className: 'ob-kapanis__baslik' }, props.name),
      h('p', { className: 'ob-kapanis__metin' }, props.children),
      h('p', { className: 'ob-kapanis__puan' }, '+' + (props.points || 50) + ' puan'),
      h(ChapterMeter, { done: props.chaptersDone, total: props.chaptersTotal,
        note: props.meterNote }),
      h('div', { className: 'ob-kapanis__eylem' },
        h(Button, { href: props.nextHref || '#' }, props.nextLabel || 'Sıradaki bölüm'),
        h(Button, { variant: 'sessiz', onClick: props.onSkip }, 'Geç')));
  }

  function StatTile(props) {
    props = props || {};
    return h('div', { className: 'ob-stat', style: props.style },
      h('span', { className: 'ob-stat__etiket' }, props.label),
      h('span', { className: 'ob-stat__deger' + (props.tone ? ' ob-stat__deger--' + props.tone : '') }, props.value));
  }
  function Badge(props) {
    props = props || {};
    var kaynak = props.src || (props.kind === 'tam-quiz' ? VARLIK.rozetTamQuiz
      : props.kind === 'gizli' ? VARLIK.rozetGizli : VARLIK.rozetIlkInis);
    return h('div', { className: 'ob-rozet' },
      h('img', { src: kaynak, width: 48, height: 48, alt: '' }),
      h('span', null, props.label));
  }
  function Toast(props) {
    props = props || {};
    return h('div', { className: 'ob-bildirim', role: 'status', style: props.style },
      h('img', { src: props.art || VARLIK.linqKutlama, width: 120, height: 96, alt: '' }),
      h('span', { className: 'ob-bildirim__baslik' }, props.title),
      props.note ? h('span', { className: 'ob-bildirim__not' }, props.note) : null,
      h(Button, { variant: 'sessiz', onClick: props.onDismiss }, props.dismissLabel || 'Geç'));
  }

  function StepFlow(props) {
    props = props || {};
    return h('ol', { className: 'ob-akis', 'aria-label': props.label || 'İşlem adımları' },
      (props.steps || []).map(function (s, i) {
        return h('li', { key: i, className: cx('ob-akis__adim', s.accent ? 'ob-akis__adim--vurgu' : null) },
          h('span', { className: 'ob-akis__no' }, ('0' + (i + 1)).slice(-2)),
          h('span', { className: 'ob-akis__ad' }, s.title),
          h('span', { className: 'ob-akis__not' }, s.note));
      }));
  }

  function LoginPanel(props) {
    props = props || {};
    return h('section', { className: 'ob-giris' },
      h('h1', { className: 'ob-giris__baslik' }, props.title || 'Giriş yap'),
      h('p', { className: 'ob-giris__metin' }, props.children),
      h(Button, { href: props.href || '#', className: 'ob-giris__btn' },
        h('svg', { width: 20, height: 20, viewBox: '0 0 16 16', fill: 'currentColor', 'aria-hidden': 'true' },
          h('path', { d: 'M8 0C3.58 0 0 3.58 0 8a8 8 0 0 0 5.47 7.59c.4.07.55-.17.55-.38v-1.33c-2.23.48-2.7-1.07-2.7-1.07-.36-.93-.89-1.18-.89-1.18-.73-.5.05-.49.05-.49.81.06 1.23.83 1.23.83.72 1.23 1.89.87 2.35.67.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82a7.6 7.6 0 0 1 4 0c1.53-1.03 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.28.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48v2.2c0 .21.15.46.55.38A8 8 0 0 0 16 8c0-4.42-3.58-8-8-8z' })),
        props.buttonLabel || 'GitHub ile giriş'),
      h('p', { className: 'ob-giris__kvkk' },
        props.noteBefore || 'Devam ederek ',
        h('a', { href: props.kvkkHref || '#' }, props.kvkkLabel || 'KVKK aydınlatma metnini'),
        props.noteAfter || ' okuduğunu kabul edersin.'));
  }

  global.OrbitNet = {
    TopBar: TopBar, Button: Button, CiteChip: CiteChip, SourceCard: SourceCard, SourceQuote: SourceQuote,
    LinqMessage: LinqMessage, UserBubble: UserBubble, Composer: Composer,
    StarterQuestions: StarterQuestions, ChatList: ChatList, Notice: Notice, ChapterMeter: ChapterMeter,
    Planet: Planet, ChapterCard: ChapterCard, TaskCard: TaskCard, TaskSteps: TaskSteps, Exercise: Exercise,
    QuizOption: QuizOption, QuizResult: QuizResult, StatTile: StatTile, Badge: Badge, Toast: Toast,
    ChapterComplete: ChapterComplete, Horizon: Horizon, StarField: StarField, StepFlow: StepFlow,
    LoginPanel: LoginPanel,
    ikonlar: { Tik: Tik, Carpi: Carpi, Ok: Ok, Ampul: Ampul, Yenile: Yenile, Kilit: Kilit },
    paletler: Object.keys(PALETLER),
    varliklar: VARLIK
  };
})(window);
