// design/tokens.json → src/styles/tokens.css. Çalıştır: npm run gen:tokens
import { readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

/** Tasarımdaki tema adı → web'deki `data-theme` değeri. */
const THEMES = { dark: 'gece', light: 'aydinlik' };

export function buildTokensCss(tokens) {
    const colors = tokens.color.tokens;
    const shadows = tokens.shadow.tokens;
    const themed = [...colors, ...shadows];
    const themeValue = (token, theme) =>
        typeof token.value === 'string' ? token.value : token.value[theme];

    const base = [
        ...themed.map((t) => [t.name, themeValue(t, THEMES.dark)]),
        ...Object.entries(tokens.type.families).map(([name, value]) => [`font-${name}`, value]),
        ...tokens.spacing.tokens.map((t) => [t.name, t.value]),
        ...tokens.radius.tokens.map((t) => [t.name, t.value]),
    ];
    const light = themed
        .filter((t) => typeof t.value !== 'string')
        .map((t) => [t.name, t.value[THEMES.light]]);

    const block = (selector, scheme, entries) =>
        `${selector} {\n  color-scheme: ${scheme};\n${entries
            .map(([name, value]) => `  --${name}: ${value};\n`)
            .join('')}}\n`;

    return [
        '/* design/tokens.json dosyasından üretilir (npm run gen:tokens). Elle düzenleme. */\n',
        block(':root', 'dark', base),
        block("[data-theme='light']", 'light', light),
    ].join('\n');
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
    const root = resolve(import.meta.dirname, '..');
    const tokens = JSON.parse(readFileSync(resolve(root, '../design/tokens.json'), 'utf8'));
    writeFileSync(resolve(root, 'src/styles/tokens.css'), buildTokensCss(tokens));
}
