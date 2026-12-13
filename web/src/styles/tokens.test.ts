import { readdirSync, readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { buildTokensCss } from '../../scripts/gen-tokens.mjs';

describe('token dosyası', () => {
    it('design/tokens.json ile günceldir', () => {
        const tokens = JSON.parse(readFileSync('../design/tokens.json', 'utf8'));
        expect(readFileSync('src/styles/tokens.css', 'utf8')).toBe(buildTokensCss(tokens));
    });

    it('başka hiçbir stil ya da bileşende sabit renk yoktur', () => {
        const files = readdirSync('src', { recursive: true, encoding: 'utf8' }).filter(
            (f) => /\.(css|tsx)$/.test(f) && !/tokens\.css$|\.test\.tsx$/.test(f),
        );
        const offenders = files.filter((f) =>
            /#[0-9a-f]{3,8}\b(?![-_])|\brgba?\(|\bhsla?\(/i.test(readFileSync(`src/${f}`, 'utf8')),
        );
        expect(offenders).toEqual([]);
    });
});
