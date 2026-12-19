import { useCallback, useEffect, useRef, useState } from 'react';
import type { Schemas } from '../api/client';
import { toChatEvent, type ChatEvent } from './chatEvents';
import { createSseParser } from './sse';

/** İstemcinin ürettiği hata kodları: <c>network</c>, <c>limit</c> (429) ve <c>budget</c> (503, günlük bütçe). */
const failure = (code: 'network' | 'limit' | 'budget'): ChatEvent => ({
    type: 'error',
    data: { code, message: '' },
});

/** 503 her zaman bütçe değildir: yalnızca sunucunun <c>daily_budget</c> kodu bütçe sigortasıdır. */
async function failureCode(response: Response): Promise<'network' | 'limit' | 'budget'> {
    if (response.status === 429) return 'limit';
    if (response.status !== 503) return 'network';
    try {
        const problem = (await response.json()) as { code?: string };
        return problem.code === 'daily_budget' ? 'budget' : 'network';
    } catch {
        return 'network';
    }
}

export async function streamChat(
    request: Schemas['ChatRequest'],
    onEvent: (event: ChatEvent) => void,
    signal: AbortSignal,
): Promise<void> {
    let finished = false;
    const emit = (event: ChatEvent) => {
        if (signal.aborted || finished) return;
        finished = event.type === 'done' || event.type === 'error';
        onEvent(event);
    };

    try {
        const response = await fetch('/api/chat', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json', Accept: 'text/event-stream' },
            body: JSON.stringify(request),
            signal,
        });
        if (!response.ok || !response.body) {
            emit(failure(await failureCode(response)));
            return;
        }

        const parser = createSseParser((message) => {
            const event = toChatEvent(message);
            if (event) emit(event);
        });
        const reader = response.body.getReader();
        const decoder = new TextDecoder();
        for (;;) {
            const { value, done } = await reader.read();
            if (done) break;
            parser.push(decoder.decode(value, { stream: true }));
        }
        // "done" ya da "error" gelmeden kapanan akış yarım kalmıştır.
        emit(failure('network'));
    } catch {
        emit(failure('network'));
    }
}

/** Aynı anda tek akış: yeni <c>start</c> öncekini iptal eder. */
export function useChatStream() {
    const current = useRef<AbortController | null>(null);
    const [isStreaming, setStreaming] = useState(false);

    const cancel = useCallback(() => {
        current.current?.abort();
        current.current = null;
        setStreaming(false);
    }, []);

    const start = useCallback(
        async (request: Schemas['ChatRequest'], onEvent: (event: ChatEvent) => void) => {
            current.current?.abort();
            const controller = new AbortController();
            current.current = controller;
            setStreaming(true);

            await streamChat(request, onEvent, controller.signal);

            if (current.current === controller) {
                current.current = null;
                setStreaming(false);
            }
        },
        [],
    );

    useEffect(() => () => current.current?.abort(), []);

    return { start, cancel, isStreaming };
}
