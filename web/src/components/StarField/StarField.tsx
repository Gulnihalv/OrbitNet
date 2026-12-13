import styles from './StarField.module.css';

/** [x%, y%, yarıçap, opaklık, renk] */
type Star = readonly [number, number, number, number, 'krem-100' | 'kum-sarisi'];

const STARS: readonly Star[] = [
    [6, 18, 1.2, 0.6, 'krem-100'],
    [22, 9, 1, 0.5, 'krem-100'],
    [41, 14, 1.4, 0.6, 'kum-sarisi'],
    [63, 7, 1, 0.5, 'krem-100'],
    [88, 12, 1.3, 0.6, 'krem-100'],
    [12, 62, 1, 0.4, 'krem-100'],
    [3, 88, 1.3, 0.5, 'kum-sarisi'],
    [95, 44, 1, 0.4, 'krem-100'],
];

/** Konumlandırılmış bir ebeveyn ister. */
export function StarField({ stars = STARS }: { stars?: readonly Star[] }) {
    return (
        <svg className={styles.stars} aria-hidden="true" preserveAspectRatio="none">
            {stars.map(([x, y, r, opacity, color]) => (
                <circle
                    key={`${x}-${y}`}
                    cx={`${x}%`}
                    cy={`${y}%`}
                    r={r}
                    fill={`var(--${color})`}
                    opacity={opacity}
                />
            ))}
        </svg>
    );
}
