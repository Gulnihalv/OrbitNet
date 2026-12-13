import { readFileSync } from 'node:fs';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { describe, expect, it } from 'vitest';
import { Planet, type PlanetPalette } from './Planet';
import { planetCells } from './planetCells';

describe('planetCells', () => {
    it('aynı tohum aynı hücreleri verir', () => {
        expect(planetCells(1042).rows).toEqual(planetCells(1042).rows);
    });

    it('farklı tohum farklı gezegen verir', () => {
        expect(planetCells(1042).rows).not.toEqual(planetCells(2318).rows);
    });

    it('40x40 ızgaradır ve köşeler boştur', () => {
        const { rows } = planetCells(7);
        expect(rows).toHaveLength(40);
        expect(rows.every((row) => row.length === 40)).toBe(true);
        expect(rows[0]![0]).toBe(-1);
    });
});

/** Referans implementasyonla piksel piksel aynı olmalı. */
describe('Planet ↔ design/components/bundle.js', () => {
    const source = readFileSync('../design/components/bundle.js', 'utf8');
    const global: { React: unknown; OrbitNet?: Record<string, (p: object) => never> } = {
        React: { createElement },
    };
    new Function('window', source)(global);

    const pixels = (markup: string) => markup.match(/<rect [^>]*>/g);
    const cases: [PlanetPalette, number][] = [
        ['verdant', 1042],
        ['desert', 2318],
        ['ice', 3571],
        ['ember', 7],
        ['ocean', 0],
    ];

    it.each(cases)('%s / %i', (palette, seed) => {
        const reference = renderToStaticMarkup(global.OrbitNet!.Planet!({ palette, seed }));
        const ported = renderToStaticMarkup(<Planet palette={palette} seed={seed} />);
        expect(pixels(ported)).toEqual(pixels(reference));
    });
});
