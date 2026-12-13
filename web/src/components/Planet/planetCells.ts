// design/components/bundle.js'teki gezegen üretecinin birebir taşınmış hâli.
// Aynı tohum her zaman aynı hücreleri verir.

/** Gezegenin piksel ızgarası. */
export const GRID = 40;

export interface PlanetCells {
    /** -1 boşluk; 0 taban, 1 kara, 2 tepe, 3 kutup, 4 vurgu. */
    rows: number[][];
    center: number;
    radius: number;
}

function seededRandom(seed: number): () => number {
    // mulberry32
    let a = seed >>> 0 || 1;
    return () => {
        a |= 0;
        a = (a + 0x6d2b79f5) | 0;
        let t = Math.imul(a ^ (a >>> 15), 1 | a);
        t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
        return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
}

const smooth = (t: number) => t * t * (3 - 2 * t);

export function planetCells(seed: number): PlanetCells {
    const random = seededRandom(seed);
    const G = 12;
    const grid = Array.from({ length: G + 1 }, () => Array.from({ length: G + 1 }, random));
    const at = (x: number, y: number) => grid[y]![x]!;

    function noise(px: number, py: number): number {
        const fx = px * (G / GRID);
        const fy = py * (G / GRID);
        const x0 = Math.floor(fx);
        const y0 = Math.floor(fy);
        const tx = smooth(fx - x0);
        const ty = smooth(fy - y0);
        const a = at(x0, y0) * (1 - tx) + at(x0 + 1, y0) * tx;
        const b = at(x0, y0 + 1) * (1 - tx) + at(x0 + 1, y0 + 1) * tx;
        return a * (1 - ty) + b * ty;
    }

    const center = GRID / 2 - 0.5;
    const radius = GRID / 2 - 1.5;
    const rows = Array.from({ length: GRID }, (_, y) =>
        Array.from({ length: GRID }, (_, x) => {
            if (Math.hypot(x - center, y - center) > radius) return -1;
            const n = noise(x, y) + 0.22 * noise((x * 2) % GRID, (y * 2) % GRID);
            const polar = Math.abs(y - center) / radius;
            if (polar > 0.8) return 3;
            if (n > 1.02) return 2;
            if (n > 0.86) return polar > 0.55 ? 4 : 1;
            return n > 0.66 ? 1 : 0;
        }),
    );

    return { rows, center, radius };
}
