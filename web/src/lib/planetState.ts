import type { Schemas } from '../api/client';
import type { PlanetState } from '../components/Planet/Planet';

/** Kilit yalnızca girişsiz kullanıcıda, 1. bölüm dışındakilerde görünür. */
export function planetState(chapter: Schemas['ChapterSummary'], signedIn: boolean): PlanetState {
    if (!signedIn) return chapter.ordinal === 1 ? 'acik' : 'kilit';
    if (chapter.progress?.completedAt) return 'bitti';
    return chapter.progress || chapter.tasksCompleted > 0 ? 'devam' : 'acik';
}
