import type { TFunction } from 'i18next';
import type { Schemas } from '../../api/client';

/** "2/3 görev · quiz geçildi" */
export function chapterProgressText(t: TFunction, chapter: Schemas['ChapterSummary']): string {
    const tasks = t('chapters.progress', {
        done: chapter.tasksCompleted,
        total: chapter.taskCount,
    });
    const quiz = t(chapter.progress?.quizPassed ? 'chapters.quizPassed' : 'chapters.quizWaiting');
    return `${tasks} · ${quiz}`;
}
