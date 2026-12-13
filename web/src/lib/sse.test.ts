import { describe, expect, it } from 'vitest';
import { toChatEvent } from './chatEvents';
import { createSseParser, type SseMessage } from './sse';

function parse(...chunks: string[]): SseMessage[] {
    const messages: SseMessage[] = [];
    const parser = createSseParser((m) => messages.push(m));
    chunks.forEach((c) => parser.push(c));
    return messages;
}

const STREAM = 'event: meta\ndata: {"a":1}\n\nevent: delta\ndata: {"text":"ığ 🚀"}\n\n';

describe('createSseParser', () => {
    it('olayları sırayla ayırır', () => {
        expect(parse(STREAM)).toEqual([
            { event: 'meta', data: '{"a":1}' },
            { event: 'delta', data: '{"text":"ığ 🚀"}' },
        ]);
    });

    it('parça sınırı nereye denk gelirse gelsin aynı sonucu verir', () => {
        for (const stream of [STREAM, STREAM.replaceAll('\n', '\r\n')]) {
            for (let i = 0; i <= stream.length; i++) {
                expect(parse(stream.slice(0, i), stream.slice(i))).toEqual(parse(STREAM));
            }
        }
    });

    it('çok satırlı veriyi birleştirir, yorumları ve verisiz olayı atlar', () => {
        expect(parse(': ping\n\nevent: boş\n\ndata: a\ndata:b\n\n')).toEqual([
            { event: 'message', data: 'a\nb' },
        ]);
    });

    it('boş satırla bitmeyen olayı vermez', () => {
        expect(parse('event: done\ndata: {}\n')).toEqual([]);
    });
});

describe('toChatEvent', () => {
    it('bilinen olayı çözer', () => {
        expect(toChatEvent({ event: 'delta', data: '{"text":"a"}' })).toEqual({
            type: 'delta',
            data: { text: 'a' },
        });
    });

    it('bilinmeyen olayı ve bozuk veriyi yok sayar', () => {
        expect(toChatEvent({ event: 'toString', data: '{}' })).toBeNull();
        expect(toChatEvent({ event: 'delta', data: '{' })).toBeNull();
    });
});
