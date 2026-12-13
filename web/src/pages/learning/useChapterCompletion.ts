import { useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import type { Schemas } from '../../api/client';

/**
 * Cevap ya da görev kaydından sonra ilerlemeyi tazeler. Bölüm bu istekle tamamlandıysa
 * <c>completed</c> doğru olur.
 */
export function useChapterCompletion(slug: string) {
    const queryClient = useQueryClient();
    const [completed, setCompleted] = useState(false);

    async function refresh() {
        const read = () => queryClient.getQueryData<Schemas['ChapterDetail']>(['chapter', slug]);
        const before = read();
        await Promise.all(
            ['chapter', 'chapters', 'me', 'progress'].map((key) =>
                queryClient.invalidateQueries({ queryKey: [key] }),
            ),
        );
        if (before && !before.progress?.completedAt && read()?.progress?.completedAt) {
            setCompleted(true);
        }
    }

    return { completed, dismiss: () => setCompleted(false), refresh };
}
