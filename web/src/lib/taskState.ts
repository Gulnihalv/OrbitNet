import type { Schemas } from '../api/client';
import type { TaskState } from '../components/TaskCard/TaskCard';

export function taskState(progress: Schemas['ChapterTaskResponse']['progress']): TaskState {
    if (!progress) return 'baslamadi';
    return progress.status === 'completed' ? 'tamamlandi' : 'devam';
}
