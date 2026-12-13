import { useTranslation } from 'react-i18next';
import { NavLink } from 'react-router';
import styles from './TopBar.module.css';

/** Telefonda üst menünün yerini tutan alt gezinme çubuğu. */
export function BottomNav() {
    const { t } = useTranslation();
    const items = [
        ['/sohbet', t('nav.chat')],
        ['/bolumler', t('nav.chapters')],
        ['/gunluk', t('nav.journalShort')],
        ['/nasil-calisir', t('nav.howShort')],
    ] as const;

    return (
        <nav className={styles.bottom} aria-label={t('nav.main')}>
            {items.map(([to, label]) => (
                <NavLink key={to} to={to}>
                    <span className={styles.dot} aria-hidden="true" />
                    {label}
                </NavLink>
            ))}
        </nav>
    );
}
