import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useLocation } from 'react-router';
import { useStats } from '../api/client';
import { StatTile } from '../components/StatTile/StatTile';
import { StepFlow } from '../components/StepFlow/StepFlow';
import { Shell } from './Shell';
import styles from './pages.module.css';

const STEPS = ['question', 'rewrite', 'search', 'rerank', 'answer', 'sources'] as const;
const LICENSE_URL = 'https://creativecommons.org/licenses/by/4.0/';
const GITHUB_URL = 'https://github.com/Gulnihalv/OrbitNet';

const score = (value: number | null | undefined) =>
    value?.toLocaleString('tr', { minimumFractionDigits: 2, maximumFractionDigits: 2 }) ?? '—';

// Bu sayfada hikâye dili yoktur: maskot, gezegen ve yıldız katmanı kullanılmaz.
export function HowPage() {
    const { t } = useTranslation();
    const { hash } = useLocation();
    const stats = useStats();
    const run = stats.data?.latestEvalRun;
    const index = stats.data?.index;

    useEffect(() => {
        if (hash) document.getElementById(hash.slice(1))?.scrollIntoView?.();
    }, [hash]);

    return (
        <Shell>
            <div className={styles.page}>
                <div className={styles.intro}>
                    <h1 className={styles.h1}>{t('how.title')}</h1>
                    <p className={styles.body}>{t('how.lead')}</p>
                </div>
                <StepFlow
                    label={t('how.flowLabel')}
                    steps={STEPS.map((key) => ({
                        title: t(`how.steps.${key}.title`),
                        note: t(`how.steps.${key}.note`),
                        accent: key === 'sources',
                    }))}
                />
                <section className={styles.measure}>
                    <h2 className={styles.h2}>{t('how.measureTitle')}</h2>
                    <p className={styles.body}>{t('how.measureLead')}</p>
                    <div className={styles.metrics}>
                        <StatTile
                            label={t('how.metrics.recall')}
                            value={score(run?.recallAt5)}
                            tone="mono"
                        />
                        <StatTile
                            label={t('how.metrics.mrr')}
                            value={score(run?.mrr)}
                            tone="mono"
                        />
                        <StatTile
                            label={t('how.metrics.groundedness')}
                            value={score(run?.groundedness)}
                            tone="mono"
                        />
                        <StatTile
                            label={t('how.metrics.correctness')}
                            value={score(run?.answerCorrectness)}
                            tone="mono"
                        />
                    </div>
                    <p className={styles.footnote} role="status">
                        {stats.isError && t('how.statsFailed')}
                        {index &&
                            (index.indexVersion === null
                                ? t('how.noIndex')
                                : t('how.index', {
                                      documents: index.documents.toLocaleString('tr'),
                                      chunks: index.chunks.toLocaleString('tr'),
                                  }))}{' '}
                        {stats.data && !run && t('how.notMeasured')}
                    </p>
                </section>
                <section className={styles.notes}>
                    <p>
                        {t('how.sourceBefore')}
                        <a href={LICENSE_URL} target="_blank" rel="noreferrer">
                            {t('how.license')}
                        </a>
                        {t('how.sourceAfter')}
                    </p>
                    <p id="kvkk">{t('how.kvkk')}</p>
                    <p>
                        <a href={GITHUB_URL} target="_blank" rel="noreferrer">
                            {t('how.github')}
                        </a>
                    </p>
                </section>
            </div>
        </Shell>
    );
}
