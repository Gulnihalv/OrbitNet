import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useChapter, useChapters, useMe } from '../api/client';
import { Button } from '../components/Button/Button';
import { ChapterCard } from '../components/ChapterCard/ChapterCard';
import { Notice } from '../components/Notice/Notice';
import { Planet } from '../components/Planet/Planet';
import { StarField } from '../components/StarField/StarField';
import { cx } from '../lib/cx';
import { planetState } from '../lib/planetState';
import { usePhone } from '../lib/useMediaQuery';
import { chapterProgressText } from './learning/chapterCard';
import { Shell } from './Shell';
import shared from './pages.module.css';
import styles from './learning/learning.module.css';

/** Netera sistemi: bölüm haritası ve seçili bölümün kartı. */
export function SystemPage() {
    const { t } = useTranslation();
    const phone = usePhone();
    const me = useMe();
    const chapters = useChapters();
    const [picked, setPicked] = useState<string>();

    // Giriş durumu bilinmeden kilit gösterilmez.
    const ready = !me.isPending && chapters.data;
    const stops = ready
        ? chapters.data.map((chapter) => ({ chapter, state: planetState(chapter, !!me.data) }))
        : [];
    const selected =
        stops.find((s) => s.chapter.slug === picked) ??
        stops.find((s) => s.state === 'devam') ??
        stops.find((s) => s.state === 'acik') ??
        stops[0];
    const detail = useChapter(selected?.chapter.slug ?? null);

    const locked = selected?.state === 'kilit';
    const path = selected && `/bolumler/${selected.chapter.slug}`;

    return (
        <Shell>
            <div className={cx(shared.page, styles.layer)}>
                <StarField />
                <header className={styles.header}>
                    <div className={styles.headerText}>
                        <span className={shared.eyebrow}>
                            {t('chapters.eyebrow', { count: chapters.data?.length ?? 0 })}
                        </span>
                        <h1 className={shared.h1}>{t('chapters.title')}</h1>
                    </div>
                    <Button variant="ikincil" to="/gunluk">
                        {t('chapters.journal')}
                    </Button>
                </header>
                {(me.isPending || chapters.isPending) && (
                    <p className={styles.muted}>{t('app.loading')}</p>
                )}
                {chapters.isError && <Notice tone="hata">{t('chapters.loadFailed')}</Notice>}
                {selected && (
                    <>
                        <div className={styles.orbit}>
                            <svg
                                className={styles.route}
                                viewBox="0 0 1200 420"
                                preserveAspectRatio="none"
                                aria-hidden="true"
                            >
                                <path d="M160 300 C 420 120, 700 340, 1040 150" />
                            </svg>
                            <ul className={styles.stops} aria-label={t('chapters.planets')}>
                                {stops.map(({ chapter, state }) => (
                                    <li key={chapter.slug}>
                                        <button
                                            type="button"
                                            className={cx(styles.stop, styles[state])}
                                            aria-pressed={chapter === selected.chapter}
                                            onClick={() => setPicked(chapter.slug)}
                                        >
                                            <Planet
                                                palette={chapter.planet.palette}
                                                seed={chapter.planet.seed}
                                                state={state}
                                                size={state === 'devam' ? 132 : phone ? 88 : 104}
                                            />
                                            <span className={styles.stopName}>
                                                {t('chapters.stop', {
                                                    number: chapter.ordinal,
                                                    name: chapter.title,
                                                })}
                                            </span>
                                            <span className={styles.stopState}>
                                                {t(`planetState.${state}`)}
                                            </span>
                                        </button>
                                    </li>
                                ))}
                            </ul>
                        </div>
                        <ChapterCard
                            number={selected.chapter.ordinal}
                            name={selected.chapter.title}
                            intro={detail.data?.introText}
                            progress={chapterProgressText(t, selected.chapter)}
                            state={selected.state}
                            palette={selected.chapter.planet.palette}
                            seed={selected.chapter.planet.seed}
                            planetSize={140}
                            note={locked ? t('chapters.lockedNote') : undefined}
                            action={
                                locked
                                    ? { label: t('nav.login'), to: '/giris' }
                                    : {
                                          label: t(
                                              selected.state === 'bitti'
                                                  ? 'chapters.review'
                                                  : 'chapters.continue',
                                          ),
                                          to: path,
                                      }
                            }
                            secondary={
                                locked
                                    ? undefined
                                    : { label: t('chapters.quiz'), to: `${path}/quiz` }
                            }
                        />
                    </>
                )}
            </div>
        </Shell>
    );
}
