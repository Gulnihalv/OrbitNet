import { useId } from 'react';
import styles from './Horizon.module.css';

// Özgün SVG sahne: gezegen kıvrımı, bulut fırçaları, yıldızlar. Dış görsel yok.
const CLOUDS = [
    ['M402 318c28-12 48 2 76-4', 18, 'krem-100', 0.95],
    ['M520 278c24-10 42 2 66-4', 14, 'krem-100', 0.95],
    ['M636 250c22-8 38 2 60-4', 12, 'kum-sarisi', 0.85],
    ['M752 238c20-8 34 2 54-4', 11, 'krem-100', 0.9],
    ['M854 274c18-6 30 2 48-2', 9, 'krem-100', 0.85],
    ['M470 364c22-8 36 2 56-2', 10, 'kum-sarisi', 0.8],
    ['M884 196c16-6 26 2 42-2', 8, 'krem-100', 0.7],
] as const;

const STARS = [
    [58, 58, 1.6, 0.65, 'krem-100'],
    [196, 36, 1.2, 0.5, 'krem-100'],
    [312, 96, 1.5, 0.6, 'krem-100'],
    [508, 44, 1.2, 0.5, 'krem-100'],
    [672, 80, 1.6, 0.6, 'krem-100'],
    [884, 40, 1.3, 0.5, 'krem-100'],
    [128, 126, 1.8, 0.7, 'kum-sarisi'],
    [604, 158, 1.5, 0.6, 'kum-sarisi'],
    [812, 126, 1.4, 0.55, 'kum-sarisi'],
    [86, 196, 1.3, 0.45, 'krem-100'],
    [930, 180, 1.2, 0.45, 'krem-100'],
    [352, 164, 1, 0.4, 'krem-100'],
] as const;

export function Horizon() {
    const id = useId();
    const grain = `${id}-grain`;
    const sphere = `${id}-sphere`;

    return (
        <svg
            className={styles.horizon}
            viewBox="0 0 960 420"
            preserveAspectRatio="xMidYMax slice"
            aria-hidden="true"
            focusable="false"
        >
            <defs>
                <filter id={grain}>
                    <feTurbulence type="fractalNoise" baseFrequency="0.85" numOctaves="2" />
                    <feColorMatrix type="saturate" values="0" />
                    <feComponentTransfer>
                        <feFuncA type="linear" slope="0.3" />
                    </feComponentTransfer>
                    <feComposite in2="SourceGraphic" operator="in" />
                </filter>
                <clipPath id={sphere}>
                    <circle cx={480} cy={2030} r={1700} />
                </clipPath>
            </defs>
            {STARS.map(([cx, cy, r, opacity, color]) => (
                <circle
                    key={`${cx}-${cy}`}
                    cx={cx}
                    cy={cy}
                    r={r}
                    fill={`var(--${color})`}
                    opacity={opacity}
                />
            ))}
            <g clipPath={`url(#${sphere})`}>
                <circle cx={480} cy={2030} r={1700} fill="var(--gezegen-verdant-taban)" />
                <path
                    d="M-40 392c90-30 170-6 260-26s170-40 260-22 180 26 260 6 190-16 300-2v160H-40z"
                    fill="var(--gezegen-verdant-kara)"
                />
                <path
                    d="M40 424c74-20 132-4 204-18s142-16 224-4 150 16 240 2"
                    fill="none"
                    stroke="var(--gezegen-verdant-tepe)"
                    strokeWidth={20}
                    strokeLinecap="round"
                    opacity={0.7}
                />
                <path
                    d="M690 408c44-16 92-12 126 2l-22 34H680z"
                    fill="var(--gezegen-verdant-kutup)"
                    opacity={0.8}
                />
                <circle cx={480} cy={2030} r={1700} fill="var(--ak)" filter={`url(#${grain})`} />
            </g>
            {CLOUDS.map(([d, width, color, opacity]) => (
                <path
                    key={d}
                    d={d}
                    fill="none"
                    stroke={`var(--${color})`}
                    strokeWidth={width}
                    strokeLinecap="round"
                    opacity={opacity}
                />
            ))}
        </svg>
    );
}
