import { useTranslation } from 'react-i18next';
import { Link } from 'react-router';
import { loginUrl } from '../../api/client';
import { Button } from '../Button/Button';
import styles from './LoginPanel.module.css';

const GITHUB_PATH =
    'M8 0C3.58 0 0 3.58 0 8a8 8 0 0 0 5.47 7.59c.4.07.55-.17.55-.38v-1.33c-2.23.48-2.7-1.07-2.7-1.07-.36-.93-.89-1.18-.89-1.18-.73-.5.05-.49.05-.49.81.06 1.23.83 1.23.83.72 1.23 1.89.87 2.35.67.07-.52.28-.87.51-1.07-1.78-.2-3.64-.89-3.64-3.95 0-.87.31-1.59.82-2.15-.08-.2-.36-1.02.08-2.12 0 0 .67-.21 2.2.82a7.6 7.6 0 0 1 4 0c1.53-1.03 2.2-.82 2.2-.82.44 1.1.16 1.92.08 2.12.51.56.82 1.28.82 2.15 0 3.07-1.87 3.75-3.65 3.95.29.25.54.73.54 1.48v2.2c0 .21.15.46.55.38A8 8 0 0 0 16 8c0-4.42-3.58-8-8-8z';

/** Giriş tam sayfa gezinmesidir: GitHub'a gidip döndükten sonra <c>returnUrl</c> yoluna dönülür. */
export function LoginPanel({ returnUrl }: { returnUrl: string }) {
    const { t } = useTranslation();

    return (
        <section className={styles.panel}>
            <h2 className={styles.title}>{t('login.title')}</h2>
            <p className={styles.text}>{t('login.text')}</p>
            <div className={styles.action}>
                <Button
                    href={loginUrl(returnUrl)}
                    leadingIcon={
                        <svg
                            width={20}
                            height={20}
                            viewBox="0 0 16 16"
                            fill="currentColor"
                            aria-hidden="true"
                        >
                            <path d={GITHUB_PATH} />
                        </svg>
                    }
                >
                    {t('login.button')}
                </Button>
            </div>
            <p className={styles.kvkk}>
                {t('login.noteBefore')}
                <Link to="/nasil-calisir#kvkk">{t('login.kvkkLink')}</Link>
                {t('login.noteAfter')}
            </p>
        </section>
    );
}
