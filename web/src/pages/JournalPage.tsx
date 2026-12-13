import { useTranslation } from 'react-i18next';
import { useChapters, useMe, useProgress, type Schemas } from '../api/client';
import { Badge } from '../components/Badge/Badge';
import { ChapterCard } from '../components/ChapterCard/ChapterCard';
import { ChapterMeter } from '../components/ChapterMeter/ChapterMeter';
import { Notice } from '../components/Notice/Notice';
import { StarField } from '../components/StarField/StarField';
import { StatTile } from '../components/StatTile/StatTile';
import { cx } from '../lib/cx';
import type tr from '../locales/tr.json';
import { planetState } from '../lib/planetState';
import { relativeDay } from '../lib/relativeDay';
import { chapterProgressText } from './learning/chapterCard';
import { Shell } from './Shell';
import shared from './pages.module.css';
import styles from './learning/learning.module.css';

/** API bu alanları düz metin döner; metinleri tr.json'da olanlar. */
type EventType = keyof typeof tr.journal.event;
type BadgeKind = keyof typeof tr.journal.badge;

/** Keşif günlüğü: sayılar, bölümler, rozetler ve son hareketler. */
export function JournalPage() {
    const { t } = useTranslation();
    const me = useMe();
    const chapters = useChapters();
    const progress = useProgress(!!me.data);
    const level = me.data?.communicationLevel;

    let body;
    if (me.data === null) {
        body = (
            <Notice tone="bilgi" action={{ label: t('nav.login'), to: '/giris' }}>
                {t('journal.login')}
            </Notice>
        );
    } else if (progress.isError || me.isError) {
        body = <Notice tone="hata">{t('journal.loadFailed')}</Notice>;
    } else if (!progress.data || !chapters.data) {
        body = <p className={styles.muted}>{t('app.loading')}</p>;
    } else {
        const { stats, badges, recentActivity } = progress.data;
        const eventText = (event: Schemas['ActivityResponse']) => {
            const number = chapters.data.find((c) => c.slug === event.chapterSlug)?.ordinal;
            return t(`journal.event.${event.type as EventType}`, { number, points: event.points });
        };

        const current = chapters.data.find((c) => planetState(c, true) === 'devam');

        body = (
            <>
                <div className={styles.stats}>
                    <StatTile
                        label={t('journal.totalPoints')}
                        value={String(stats.totalPoints)}
                        tone="kum"
                    />
                    <StatTile
                        label={t('journal.streak')}
                        value={t('journal.days', { count: stats.streakDays })}
                        tone="yesil"
                    />
                    <StatTile
                        label={t('journal.tasks')}
                        value={t('journal.ratio', {
                            done: stats.tasksCompleted,
                            total: stats.tasksTotal,
                        })}
                        tone="mono"
                    />
                    <StatTile
                        label={t('journal.accuracy')}
                        value={
                            stats.quizAccuracy === null
                                ? t('journal.none')
                                : t('journal.percent', {
                                      value: Math.round(stats.quizAccuracy * 100),
                                  })
                        }
                        tone="mono"
                    />
                </div>
                <section aria-label={t('journal.chapters')} className={styles.cards}>
                    {chapters.data.map((chapter) => {
                        const state = planetState(chapter, true);
                        return (
                            <ChapterCard
                                key={chapter.slug}
                                number={chapter.ordinal}
                                name={chapter.title}
                                progress={chapterProgressText(t, chapter)}
                                state={state}
                                palette={chapter.planet.palette}
                                seed={chapter.planet.seed}
                                planetSize={96}
                                action={{
                                    label: t(
                                        state === 'bitti' ? 'chapters.review' : 'chapters.continue',
                                    ),
                                    to: `/bolumler/${chapter.slug}`,
                                    variant:
                                        chapter.slug === current?.slug ? 'birincil' : 'ikincil',
                                }}
                            />
                        );
                    })}
                </section>
                <div className={styles.pair}>
                    <section className={styles.badges}>
                        <h2 className={styles.panelTitle}>{t('journal.badges')}</h2>
                        <div className={styles.badgeGrid}>
                            {badges.map((badge) => (
                                <Badge
                                    key={badge.kind}
                                    kind={badge.kind}
                                    label={t(`journal.badge.${badge.kind as BadgeKind}`)}
                                    earned={badge.earned}
                                />
                            ))}
                        </div>
                    </section>
                    <section className={styles.activity}>
                        <h2 className={styles.panelTitle}>{t('journal.activity')}</h2>
                        {recentActivity.length === 0 ? (
                            <p className={styles.muted}>{t('journal.noActivity')}</p>
                        ) : (
                            <ul>
                                {recentActivity.map((event, i) => (
                                    <li key={i}>
                                        <span>{eventText(event)}</span>
                                        <time dateTime={event.createdAt}>
                                            {relativeDay(event.createdAt)}
                                        </time>
                                    </li>
                                ))}
                            </ul>
                        )}
                    </section>
                </div>
            </>
        );
    }

    return (
        <Shell>
            <div className={cx(shared.page, styles.layer)}>
                <StarField />
                <header className={styles.header}>
                    <div className={styles.headerText}>
                        <span className={shared.eyebrow}>{t('journal.eyebrow')}</span>
                        <h1 className={shared.h1}>{t('journal.title')}</h1>
                    </div>
                    {level && <ChapterMeter done={level.current} total={level.max} />}
                </header>
                {body}
            </div>
        </Shell>
    );
}
