import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import { StrictMode } from 'react';
import { MemoryRouter } from 'react-router';
import { vi } from 'vitest';
import { App } from '../App';
import type { Schemas } from '../api/client';

type Handler = (body: unknown) => Response | Promise<Response>;

export const summary = (
    ordinal: number,
    extra: Partial<Schemas['ChapterSummary']> = {},
): Schemas['ChapterSummary'] => ({
    ordinal,
    slug: `bolum-${ordinal}`,
    title: `Bölüm adı ${ordinal}`,
    unlockRule: null,
    planet: { seed: ordinal, palette: 'ice' },
    taskCount: 3,
    tasksCompleted: 0,
    progress: null,
    ...extra,
});

export const detail = (
    extra: Partial<Schemas['ChapterDetail']> = {},
): Schemas['ChapterDetail'] => ({
    ordinal: 1,
    slug: 'bolum-1',
    title: 'Bölüm adı 1',
    introText: 'Giriş metni.',
    outroText: 'Kapanış metni.',
    unlockRule: null,
    planet: { seed: 1, palette: 'ice' },
    progress: null,
    quiz: { questionCount: 5, passScore: 3, pointsPerCorrectAnswer: 10 },
    completionPoints: null,
    tasks: [1, 2, 3].map((n) => ({
        key: `gorev-${n}`,
        goal: `Hedef ${n}`,
        summary: `Özet ${n}`,
        url: 'https://learn.microsoft.com/ef',
        sectionAnchor: 'a',
        starterQuestions: [`Soru ${n}?`],
        exercise: { prompt: `Alıştırma ${n}`, code: 'önce {{_}} sonra', hintCount: 2 },
        progress: null,
    })),
    ...extra,
});

const limitsBody: Schemas['LimitsResponse'] = {
    questions: { limit: 30, remaining: 24 },
    quizzes: { limit: 5, remaining: 5 },
    resetsAt: '2030-01-10T21:00:00Z',
};

/** Yol → cevap. Anahtar "YÖNTEM /yol" ya da yalnızca yoldur; eşleşmeyen istek 404 alır. */
export function stubApi(routes: Record<string, Handler>, { signedIn = true } = {}) {
    const fetch = vi.fn(async (...[path, init]: [string, RequestInit?]) => {
        const handler = routes[`${init?.method ?? 'GET'} ${path}`] ?? routes[path];
        if (handler) return handler(init?.body && JSON.parse(init.body as string));
        if (path === '/api/me') {
            return signedIn
                ? Response.json({
                      login: 'astronot',
                      avatarUrl: null,
                      communicationLevel: { current: 0, max: 3 },
                      limits: limitsBody,
                  })
                : new Response(null, { status: 401 });
        }
        if (path === '/api/limits') return Response.json(limitsBody);
        return new Response(null, { status: 404 });
    });
    vi.stubGlobal('fetch', fetch);
    const calls = (path: string) => fetch.mock.calls.filter(([p]) => p === path);
    return { fetch, calls };
}

export function renderApp(url: string) {
    return render(
        <StrictMode>
            <QueryClientProvider
                client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
            >
                <MemoryRouter initialEntries={[url]}>
                    <App />
                </MemoryRouter>
            </QueryClientProvider>
        </StrictMode>,
    );
}
