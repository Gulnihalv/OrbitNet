import { useQuery } from '@tanstack/react-query';
import type { components } from './schema';

export type Schemas = components['schemas'];

export class ApiError extends Error {
    constructor(readonly status: number) {
        super(`API ${status}`);
    }
}

async function request(path: string, init?: RequestInit): Promise<Response> {
    const response = await fetch(path, init);
    if (!response.ok) throw new ApiError(response.status);
    return response;
}

async function getJson<T>(path: string, signal?: AbortSignal): Promise<T> {
    return (await (await request(path, { signal })).json()) as T;
}

/** Girişsizde <c>null</c>. */
export function useMe() {
    return useQuery({
        queryKey: ['me'],
        queryFn: async ({ signal }) => {
            try {
                return await getJson<Schemas['MeResponse']>('/api/me', signal);
            } catch (error) {
                if (error instanceof ApiError && error.status === 401) return null;
                throw error;
            }
        },
    });
}

/** Girişsiz ziyaretçi de kalan hakkını görür. Soru sorulunca ya da quiz açılınca tazelenir. */
export function useLimits() {
    return useQuery({
        queryKey: ['limits'],
        queryFn: ({ signal }) => getJson<Schemas['LimitsResponse']>('/api/limits', signal),
    });
}

/** Giriş GitHub'a yönlendiren tam sayfa gezinmesidir; döndüğü yol yalnızca bu alan adındaki bir yol olabilir. */
export const loginUrl = (returnUrl: string) =>
    `/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`;

export async function signOut() {
    await request('/auth/logout', { method: 'POST' });
}

export function useChapters() {
    return useQuery({
        queryKey: ['chapters'],
        queryFn: ({ signal }) => getJson<Schemas['ChapterSummary'][]>('/api/chapters', signal),
    });
}

export function useChapter(slug: string | null) {
    return useQuery({
        queryKey: ['chapter', slug],
        enabled: slug !== null,
        queryFn: ({ signal }) =>
            getJson<Schemas['ChapterDetail']>(`/api/chapters/${encodeURIComponent(slug!)}`, signal),
    });
}

export function useStats() {
    return useQuery({
        queryKey: ['stats'],
        queryFn: ({ signal }) => getJson<Schemas['StatsResponse']>('/api/stats', signal),
    });
}

export function useConversations(enabled: boolean) {
    return useQuery({
        queryKey: ['conversations'],
        enabled,
        queryFn: ({ signal }) =>
            getJson<Schemas['ConversationSummary'][]>('/api/conversations', signal),
    });
}

export function useConversation(id: string | undefined, enabled: boolean) {
    return useQuery({
        queryKey: ['conversation', id],
        enabled: enabled && id !== undefined,
        staleTime: 0,
        gcTime: 0,
        queryFn: ({ signal }) =>
            getJson<Schemas['ConversationResponse']>(
                `/api/conversations/${encodeURIComponent(id!)}`,
                signal,
            ),
    });
}

export async function sendFeedback(messageId: string, body: Schemas['FeedbackRequest']) {
    await request(`/api/messages/${encodeURIComponent(messageId)}/feedback`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
    });
}

async function postJson<T>(path: string, body: unknown): Promise<T> {
    const response = await request(path, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
    });
    return (await response.json()) as T;
}

/** Yalnızca giriş yapmış kullanıcıda istenir. */
export function useProgress(enabled: boolean) {
    return useQuery({
        queryKey: ['progress'],
        enabled,
        queryFn: ({ signal }) => getJson<Schemas['ProgressResponse']>('/api/me/progress', signal),
    });
}

const taskPath = (slug: string, key: string) =>
    `/api/chapters/${encodeURIComponent(slug)}/tasks/${encodeURIComponent(key)}`;

export const checkTask = (slug: string, key: string, answer: string) =>
    postJson<Schemas['TaskCheckResponse']>(`${taskPath(slug, key)}/check`, { answer });

export const requestHint = (slug: string, key: string, index: number) =>
    postJson<Schemas['TaskHintResponse']>(`${taskPath(slug, key)}/hints`, { index });

export const createQuiz = (slug: string) =>
    postJson<Schemas['QuizResponse']>('/api/quizzes', { chapterId: slug });

export const answerQuiz = (quizId: string, body: Schemas['QuizAnswerRequest']) =>
    postJson<Schemas['QuizAnswerResponse']>(
        `/api/quizzes/${encodeURIComponent(quizId)}/answers`,
        body,
    );
