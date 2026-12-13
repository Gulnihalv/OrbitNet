import type { MouseEvent } from 'react';
import { useTranslation } from 'react-i18next';
import styles from './CiteChip.module.css';

interface CiteChipProps {
    n: number;
    href: string;
    onClick?: (event: MouseEvent<HTMLAnchorElement>) => void;
}

export function CiteChip({ n, href, onClick }: CiteChipProps) {
    const { t } = useTranslation();
    return (
        <a className={styles.cite} href={href} aria-label={t('cite', { n })} onClick={onClick}>
            {n}
        </a>
    );
}
