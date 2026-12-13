import { useTranslation } from 'react-i18next';
import { useChapters, useMe } from '../api/client';
import { Button } from '../components/Button/Button';
import { Horizon } from '../components/Horizon/Horizon';
import { Planet } from '../components/Planet/Planet';
import { planetState } from '../lib/planetState';
import { Shell } from './Shell';
import styles from './pages.module.css';

const PROMISES = ['cited', 'honest', 'measured'] as const;

export function WelcomePage() {
    const { t } = useTranslation();
    const chapters = useChapters();
    const me = useMe();

    return (
        <Shell>
            <section className={styles.hero}>
                <Horizon />
                <div className={styles.heroText}>
                    <span className={styles.heroEyebrow}>{t('welcome.eyebrow')}</span>
                    <h1 className={styles.heroTitle}>{t('welcome.title')}</h1>
                    <p className={styles.heroLead}>{t('welcome.lead')}</p>
                    <div className={styles.heroActions}>
                        <Button to="/sohbet">{t('welcome.ask')}</Button>
                        <Button variant="ikincil" to="/nasil-calisir">
                            {t('welcome.how')}
                        </Button>
                    </div>
                </div>
            </section>
            <div className={styles.page}>
                <ul className={styles.promises}>
                    {PROMISES.map((key, i) => (
                        <li key={key} className={styles.promise}>
                            <span className={styles.promiseNumber} aria-hidden="true">
                                {String(i + 1).padStart(2, '0')}
                            </span>
                            <h2 className={styles.promiseTitle}>
                                {t(`welcome.promises.${key}.title`)}
                            </h2>
                            <p className={styles.promiseNote}>
                                {t(`welcome.promises.${key}.note`)}
                            </p>
                        </li>
                    ))}
                </ul>
                <section className={styles.system}>
                    <div className={styles.systemText}>
                        <h2 className={styles.eyebrow}>{t('welcome.system.title')}</h2>
                        <p className={styles.narrative}>{t('welcome.system.note')}</p>
                    </div>
                    <ul className={styles.planets}>
                        {chapters.data?.map((chapter) => {
                            const state = planetState(chapter, !!me.data);
                            return (
                                <li key={chapter.slug} className={styles.planet}>
                                    <Planet
                                        palette={chapter.planet.palette}
                                        seed={chapter.planet.seed}
                                        state={state}
                                        size={88}
                                    />
                                    <span className={styles.planetName}>
                                        {t('welcome.system.chapter', { number: chapter.ordinal })}
                                    </span>
                                    <span className={styles.planetState}>
                                        {t(`planetState.${state}`)}
                                    </span>
                                </li>
                            );
                        })}
                    </ul>
                </section>
            </div>
        </Shell>
    );
}
