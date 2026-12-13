import type { Schemas } from '../api/client';
import type { SseMessage } from './sse';

type EventData = Required<Schemas['ChatStreamEvents']>;

export type ChatEvent = {
    [K in keyof EventData]: { type: K; data: EventData[K] };
}[keyof EventData];

// Record olması, sözleşmeye yeni olay eklenince derlemenin kırılmasını sağlar.
const KNOWN: Record<keyof EventData, true> = {
    meta: true,
    citations: true,
    delta: true,
    refusal: true,
    done: true,
    error: true,
};

/** Bilinmeyen olay ya da bozuk veri <c>null</c> döner. */
export function toChatEvent({ event, data }: SseMessage): ChatEvent | null {
    if (!Object.hasOwn(KNOWN, event)) return null;
    try {
        return { type: event, data: JSON.parse(data) } as ChatEvent;
    } catch {
        return null;
    }
}
