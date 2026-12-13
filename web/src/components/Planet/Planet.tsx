import { useMemo, type ReactNode } from 'react';
import type { components } from '../../api/schema';
import { cx } from '../../lib/cx';
import { GRID, planetCells } from './planetCells';
import styles from './Planet.module.css';

export type PlanetPalette = components['schemas']['Planet']['palette'];
export type PlanetState = 'kilit' | 'acik' | 'devam' | 'bitti';

const ROLES = ['taban', 'kara', 'tepe', 'kutup', 'vurgu'] as const;
/** Halkalara yer bırakan viewBox. */
const BOX = 52;
const OFFSET = (BOX - GRID) / 2;
const MID = BOX / 2;

interface PlanetProps {
    palette: PlanetPalette;
    seed: number;
    state?: PlanetState;
    size?: number;
    /** Gezegen tek başına bilgi taşıyorsa verilir; yoksa dekoratiftir. */
    alt?: string;
}

export function Planet({ palette, seed, state = 'acik', size = 96, alt }: PlanetProps) {
    const body = useMemo(() => drawBody(seed, palette), [seed, palette]);
    const ring = { cx: MID, cy: MID, r: 23.5, fill: 'none', strokeWidth: 1 };

    return (
        <svg
            className={cx(styles.planet, state === 'kilit' && styles.locked)}
            width={size}
            height={size}
            viewBox={`0 0 ${BOX} ${BOX}`}
            shapeRendering="crispEdges"
            role={alt ? 'img' : 'presentation'}
            aria-label={alt}
            aria-hidden={alt ? undefined : true}
            data-state={state}
        >
            <g className={styles.body}>{body}</g>
            {state === 'bitti' && <circle {...ring} stroke="var(--yaprak-yesil)" />}
            {state === 'kilit' && (
                <circle {...ring} stroke="var(--cizgi-200)" strokeDasharray="2 3" />
            )}
            {state === 'devam' && (
                <>
                    <circle
                        {...ring}
                        stroke="var(--kum-sarisi)"
                        strokeDasharray="1 3"
                        opacity={0.9}
                    />
                    <g transform={`translate(${MID + 16.6},${MID - 16.6})`}>
                        <rect
                            x={-3}
                            y={-2.5}
                            width={6}
                            height={5}
                            rx={1.8}
                            fill="var(--krem-100)"
                        />
                        <rect
                            x={-1.8}
                            y={-1.2}
                            width={3.6}
                            height={2.2}
                            rx={1}
                            fill="var(--uzay-900)"
                        />
                        <rect x={-0.4} y={-5} width={0.8} height={2} fill="var(--krem-100)" />
                        <circle cx={0} cy={-5.4} r={1} fill="var(--sinyal-turuncu)" />
                    </g>
                </>
            )}
        </svg>
    );
}

function drawBody(seed: number, palette: PlanetPalette): ReactNode[] {
    const { rows, center, radius } = planetCells(seed);
    const nodes: ReactNode[] = [];

    // Yatay koşular birleştirilir.
    rows.forEach((row, y) => {
        for (let x = 0; x < GRID;) {
            const cell = row[x]!;
            let width = 1;
            while (x + width < GRID && row[x + width] === cell) width++;
            if (cell >= 0) {
                nodes.push(
                    <rect
                        key={`c${y}-${x}`}
                        x={x + OFFSET}
                        y={y + OFFSET}
                        width={width}
                        height={1}
                        fill={`var(--gezegen-${palette}-${ROLES[cell]})`}
                    />,
                );
            }
            x += width;
        }
    });

    // Işık sol üstten: sağ alt limb koyulaşır.
    rows.forEach((row, y) => {
        row.forEach((cell, x) => {
            if (cell < 0) return;
            const t = ((x - center) / radius) * 0.82 + ((y - center) / radius) * 0.57;
            if (t > 0.18) {
                nodes.push(
                    <rect
                        key={`g${y}-${x}`}
                        x={x + OFFSET}
                        y={y + OFFSET}
                        width={1}
                        height={1}
                        fill="var(--uzay-900)"
                        opacity={t > 0.62 ? 0.5 : 0.25}
                    />,
                );
            }
        });
    });

    return nodes;
}
