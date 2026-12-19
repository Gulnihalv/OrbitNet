import { useTranslation } from 'react-i18next';
import { Link, NavLink } from 'react-router';
import mark from '../../assets/orbitnet-isaret.svg';
import { cx } from '../../lib/cx';
import { useTheme } from '../../lib/theme';
import { Button } from '../Button/Button';
import { ChapterMeter } from '../ChapterMeter/ChapterMeter';
import { LogoutIcon, MenuIcon, MoonIcon, SunIcon } from '../Icon/icons';
import styles from './TopBar.module.css';

interface TopBarProps {
    compact?: boolean;
    signedIn: boolean;
    initial?: string;
    avatarUrl?: string | null;
    /** Verilmezse çıkış düğmesi çıkmaz. */
    onLogout?: () => void;
    /** Bölüm sayısı henüz bilinmiyorsa ölçer çizilmez. */
    progress?: { done: number; total: number };
    /** API döndürmüyorsa gösterilmez. */
    remaining?: number;
    /** Yalnızca açılacak bir paneli olan sayfalarda menü düğmesi çıkar. */
    onMenu?: () => void;
    menuOpen?: boolean;
}

export function TopBar({
    compact,
    signedIn,
    initial,
    avatarUrl,
    onLogout,
    progress,
    remaining,
    onMenu,
    menuOpen,
}: TopBarProps) {
    const { t } = useTranslation();
    const { theme, toggle } = useTheme();
    const themeLabel = t(theme === 'dark' ? 'nav.themeLight' : 'nav.themeDark');

    return (
        <header className={cx(styles.bar, compact && styles.compact)}>
            <Link className={styles.brand} to="/">
                <img src={mark} width={30} height={30} alt="" />
                <span className={styles.name}>{t('app.name')}</span>
            </Link>
            {!compact && (
                <nav className={styles.menu} aria-label={t('nav.main')}>
                    <NavLink to="/sohbet">{t('nav.chat')}</NavLink>
                    <NavLink to="/bolumler">{t('nav.chapters')}</NavLink>
                    <NavLink to="/gunluk">{t('nav.journal')}</NavLink>
                    <NavLink to="/nasil-calisir">{t('nav.how')}</NavLink>
                </nav>
            )}
            <div className={styles.right}>
                {!compact && progress && progress.total > 0 && <ChapterMeter {...progress} />}
                {remaining !== undefined && (
                    <span className={styles.remaining}>
                        {t(compact ? 'nav.remainingShort' : 'nav.remaining', { count: remaining })}
                    </span>
                )}
                <button
                    type="button"
                    className={styles.themeButton}
                    aria-label={themeLabel}
                    title={themeLabel}
                    onClick={toggle}
                >
                    {theme === 'dark' ? <SunIcon /> : <MoonIcon />}
                </button>
                {signedIn ? (
                    <>
                        <Link className={styles.profile} to="/gunluk" aria-label={t('nav.profile')}>
                            {avatarUrl ? (
                                <img className={styles.avatar} src={avatarUrl} alt="" />
                            ) : (
                                initial
                            )}
                        </Link>
                        {onLogout && (
                            <button
                                type="button"
                                className={styles.themeButton}
                                aria-label={t('nav.logout')}
                                title={t('nav.logout')}
                                onClick={onLogout}
                            >
                                <LogoutIcon />
                            </button>
                        )}
                    </>
                ) : (
                    <Button variant="ikincil" to="/giris">
                        {t('nav.login')}
                    </Button>
                )}
                {compact && onMenu && (
                    <button
                        type="button"
                        className={styles.menuButton}
                        aria-label={t('chat.panels')}
                        aria-expanded={menuOpen}
                        onClick={onMenu}
                    >
                        <MenuIcon />
                    </button>
                )}
            </div>
        </header>
    );
}
