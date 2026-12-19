import { useTranslation } from 'react-i18next';
import { useSearchParams } from 'react-router';
import { useChapters } from '../api/client';
import { LoginPanel } from '../components/LoginPanel/LoginPanel';
import { Planet } from '../components/Planet/Planet';
import { StarField } from '../components/StarField/StarField';
import { planetState } from '../lib/planetState';
import { Shell } from './Shell';
import styles from './pages.module.css';

export function LoginPage() {
    const { t } = useTranslation();
    const chapters = useChapters();
    const [params] = useSearchParams();
    // Girişten sonra sohbete dönülür; girişsiz başlanan sohbet orada görünür.
    const returnUrl = params.get('returnUrl') ?? '/sohbet';

    return (
        <Shell>
            <div className={styles.login}>
                <StarField />
                <div className={styles.loginSide}>
                    <h1 className={styles.sideTitle}>{t('login.sideTitle')}</h1>
                    <p className={styles.narrative}>{t('login.sideText')}</p>
                    <ul className={styles.planets}>
                        {chapters.data?.map((chapter) => {
                            // Bu ekran girişsiz durumu anlatır.
                            const state = planetState(chapter, false);
                            return (
                                <li key={chapter.slug} className={styles.planet}>
                                    <Planet
                                        palette={chapter.planet.palette}
                                        seed={chapter.planet.seed}
                                        state={state}
                                        size={76}
                                    />
                                    <span className={styles.planetState}>
                                        {t(`planetState.${state}`)}
                                    </span>
                                </li>
                            );
                        })}
                    </ul>
                </div>
                <LoginPanel returnUrl={returnUrl} />
            </div>
        </Shell>
    );
}
