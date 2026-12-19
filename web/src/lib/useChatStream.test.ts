import { act, renderHook } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ChatEvent } from './chatEvents';
import { useChatStream } from './useChatStream';

function respondWith(text: string, status = 200) {
    vi.stubGlobal(
        'fetch',
        vi.fn(async () => new Response(text, { status })),
    );
}

async function run(): Promise<ChatEvent[]> {
    const events: ChatEvent[] = [];
    const { result } = renderHook(() => useChatStream());
    await act(() => result.current.start({ message: 'soru' }, (e) => events.push(e)));
    expect(result.current.isStreaming).toBe(false);
    return events;
}

afterEach(() => vi.unstubAllGlobals());

describe('useChatStream', () => {
    it('sunucu olaylarını sırayla iletir', async () => {
        respondWith('event: delta\ndata: {"text":"a"}\n\nevent: done\ndata: {"latencyMs":1}\n\n');
        expect((await run()).map((e) => e.type)).toEqual(['delta', 'done']);
    });

    it('"done" gelmeden kapanan akışı hata sayar', async () => {
        respondWith('event: delta\ndata: {"text":"a"}\n\n');
        expect((await run()).at(-1)).toMatchObject({ type: 'error', data: { code: 'network' } });
    });

    it('429 için limit, diğer hatalar için network verir', async () => {
        respondWith('', 429);
        expect(await run()).toMatchObject([{ data: { code: 'limit' } }]);
        respondWith('', 500);
        expect(await run()).toMatchObject([{ data: { code: 'network' } }]);
    });

    it('503 yalnızca sunucu bütçe sigortası dediyse budget, aksi hâlde network verir', async () => {
        respondWith('{"code":"daily_budget"}', 503);
        expect(await run()).toMatchObject([{ data: { code: 'budget' } }]);
        respondWith('{"code":"baska"}', 503);
        expect(await run()).toMatchObject([{ data: { code: 'network' } }]);
        respondWith('<html>bad gateway</html>', 503);
        expect(await run()).toMatchObject([{ data: { code: 'network' } }]);
    });

    it('iptal edilen akıştan olay gelmez', async () => {
        vi.stubGlobal(
            'fetch',
            vi.fn(
                (_: string, init: RequestInit) =>
                    new Promise((_resolve, reject) =>
                        init.signal!.addEventListener('abort', () =>
                            reject(new DOMException('', 'AbortError')),
                        ),
                    ),
            ),
        );
        const onEvent = vi.fn();
        const { result } = renderHook(() => useChatStream());
        let pending!: Promise<void>;
        act(() => {
            pending = result.current.start({ message: 'soru' }, onEvent);
        });
        expect(result.current.isStreaming).toBe(true);

        await act(async () => {
            result.current.cancel();
            await pending;
        });

        expect(onEvent).not.toHaveBeenCalled();
        expect(result.current.isStreaming).toBe(false);
    });
});
