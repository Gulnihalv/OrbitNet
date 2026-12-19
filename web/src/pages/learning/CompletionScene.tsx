import { useTranslation } from 'react-i18next';
import { useChapters, useMe, type Schemas } from '../../api/client';
import { ChapterComplete } from '../../components/ChapterComplete/ChapterComplete';

/** Bölüm tamamlandı ekranı: kapanış metni, puan ve sıradaki durak. */
export function CompletionScene({
    chapter,
    onSkip,
}: {
    chapter: Schemas['ChapterDetail'];
    onSkip: () => void;
}) {
    const { t } = useTranslation();
    const me = useMe();
    const chapters = useChapters();
    const next = chapters.data?.find((c) => c.ordinal > chapter.ordinal);
    const level = me.data?.communicationLevel;

    return (
        <ChapterComplete
            number={chapter.ordinal}
            name={chapter.title}
            text={chapter.outroText}
            palette={chapter.planet.palette}
            seed={chapter.planet.seed}
            points={chapter.completionPoints ?? 0}
            progress={level && { done: level.current, total: level.max }}
            next={
                next
                    ? { label: t('complete.next'), to: `/bolumler/${next.slug}` }
                    : { label: t('complete.journal'), to: '/gunluk' }
            }
            onSkip={onSkip}
        />
    );
}
