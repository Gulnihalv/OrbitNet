import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { App } from '../../App';
import tr from '../../locales/tr.json';

const sse = (...events: [string, unknown][]) =>
    events.map(([name, data]) => `event: ${name}\ndata: ${JSON.stringify(data)}\n\n`).join('');

const ANSWER = sse(
    ['meta', { conversationId: 'c1', messageId: 'm1' }],
    [
        'citations',
        [
            {
                n: 1,
                chunkId: 'k',
                title: 'DbContext Lifetime',
                headingPath: 'Lifetime',
                url: 'https://learn.microsoft.com/ef',
                snippet: 'A DbContext instance…',
            },
        ],
    ],
    ['delta', { text: 'Bağlam scoped yaşar [1]. Bilinmeyen [9]. `a[1]`' }],
    ['done', { usage: { inputTokens: 0, outputTokens: 0 }, latencyMs: 1 }],
);

const LIMITS = {
    questions: { limit: 30, remaining: 24 },
    quizzes: { limit: 5, remaining: 5 },
    resetsAt: '2030-01-10T21:00:00Z',
};

function stubApi({
    signedIn = false,
    chat = ANSWER,
}: { signedIn?: boolean; chat?: string | Response } = {}) {
    const fetch = vi.fn(async (...[path]: [string, RequestInit?]) => {
        if (path === '/api/chat') return typeof chat === 'string' ? new Response(chat) : chat;
        if (path.endsWith('/feedback')) return new Response(null, { status: 204 });
        if (path === '/api/limits') return Response.json(LIMITS);
        if (path === '/api/me') {
            return signedIn
                ? Response.json({
                      login: 'astronot',
                      avatarUrl: null,
                      communicationLevel: { current: 1, max: 3 },
                      limits: LIMITS,
                  })
                : new Response(null, { status: 401 });
        }
        if (path.startsWith('/api/chapters/')) return new Response(null, { status: 404 });
        return Response.json([]);
    });
    vi.stubGlobal('fetch', fetch);
    return fetch;
}

function open(url = '/sohbet') {
    render(
        <QueryClientProvider
            client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}
        >
            <MemoryRouter initialEntries={[url]}>
                <App />
            </MemoryRouter>
        </QueryClientProvider>,
    );
}

async function ask(question: string) {
    await userEvent.type(await screen.findByLabelText(tr.chat.inputLabel), `${question}{Enter}`);
}

afterEach(() => vi.unstubAllGlobals());

describe('Sohbet', () => {
    it('cevabı Linq satırı, atıf rozeti ve kaynak kartıyla gösterir', async () => {
        const fetch = stubApi();
        open('/sohbet?chapter=ef-core-dbcontext');
        await ask('Ne kadar yaşar?');

        expect(await screen.findByText(tr.chat.voices[0]!)).toBeInTheDocument();
        // Yalnızca kaynağı olan, kod dışındaki [1] rozet olur.
        expect(screen.getAllByRole('link', { name: 'Kaynak 1' })).toHaveLength(1);
        expect(screen.queryByRole('link', { name: 'Kaynak 9' })).not.toBeInTheDocument();
        const sources = screen.getByRole('complementary', { name: tr.chat.sourcesTitle });
        expect(within(sources).getByText('DbContext Lifetime')).toBeInTheDocument();

        const chatCall = fetch.mock.calls.find(([path]) => path === '/api/chat')!;
        expect(JSON.parse(chatCall[1]!.body as string)).toMatchObject({
            message: 'Ne kadar yaşar?',
            chapterId: 'ef-core-dbcontext',
        });
    });

    it('geri bildirimi mesaj kimliğiyle gönderir', async () => {
        const fetch = stubApi();
        open();
        await ask('soru');
        await userEvent.click(await screen.findByRole('button', { name: tr.chat.notHelpful }));

        const call = fetch.mock.calls.find(([path]) => path === '/api/messages/m1/feedback')!;
        expect(JSON.parse(call[1]!.body as string)).toEqual({ rating: -1 });
        expect(await screen.findByText(tr.chat.feedbackThanks)).toBeInTheDocument();
    });

    it.each([
        ['refusal', { reason: 'no_results' }, tr.chat.refusal],
        ['error', { code: 'llm_unavailable', message: '' }, tr.chat.errorLlm],
        ['error', { code: 'limit', message: '' }, tr.chat.limit],
        ['error', { code: 'budget', message: '' }, tr.chat.budget],
    ])('%s olayında uyarı gösterir', async (event, data, text) => {
        // Sunucu "refusal" ardından "done" gönderir.
        stubApi({
            chat: sse(
                [event, data],
                ...(event === 'refusal' ? [['done', {}] as [string, unknown]] : []),
            ),
        });
        open();
        await ask('soru');
        expect(await screen.findByText(text)).toBeInTheDocument();
    });

    it('boş sohbette başlangıç sorusu sunar; tıklayınca gönderir', async () => {
        const fetch = stubApi();
        open();
        await userEvent.click(await screen.findByRole('button', { name: tr.chat.starters[0] }));
        expect(fetch.mock.calls.some(([path]) => path === '/api/chat')).toBe(true);
    });

    it('girişsizde geçmişi gizler ve istemez, girişliyken gösterir', async () => {
        const anonymous = stubApi();
        open();
        await screen.findByRole('link', { name: tr.nav.login });
        expect(
            screen.queryByRole('navigation', { name: tr.chat.historyLabel }),
        ).not.toBeInTheDocument();
        expect(anonymous.mock.calls.some(([path]) => path === '/api/conversations')).toBe(false);
    });

    it('girişliyken geçmiş listesi vardır', async () => {
        stubApi({ signedIn: true });
        open();
        expect(
            await screen.findByRole('navigation', { name: tr.chat.historyLabel }),
        ).toBeInTheDocument();
    });
});
