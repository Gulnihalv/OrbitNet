import { describe, expect, it } from 'vitest';
import { applyEvent, newTurn, turnsFromMessages } from './turns';

describe('turns', () => {
    it('akış olaylarını tek cevaba toplar', () => {
        let turn = newTurn('1', 'soru');
        turn = applyEvent(turn, { type: 'delta', data: { text: 'mer' } });
        turn = applyEvent(turn, { type: 'delta', data: { text: 'haba' } });
        expect(turn).toMatchObject({ answer: 'merhaba', status: 'streaming' });
    });

    it('refusal sonrası gelen done durumu değiştirmez', () => {
        let turn = applyEvent(newTurn('1', 's'), {
            type: 'refusal',
            data: { reason: 'no_results' },
        });
        turn = applyEvent(turn, {
            type: 'done',
            data: { usage: { inputTokens: 0, outputTokens: 0 }, latencyMs: 1 },
        });
        expect(turn.status).toBe('refusal');
    });

    it('geçmişte boş cevap "bulunamadı", cevapsız soru hata olur', () => {
        const message = (id: string, role: string, content: string) => ({
            id,
            role,
            content,
            createdAt: '2026-12-14T00:00:00Z',
            isComplete: true,
            citations: [],
        });
        const turns = turnsFromMessages([
            message('a', 'user', 'bir'),
            message('b', 'assistant', ''),
            message('c', 'user', 'iki'),
            message('d', 'user', 'üç'),
            message('e', 'assistant', 'cevap'),
        ]);
        expect(turns.map((t) => t.status)).toEqual(['refusal', 'error', 'done']);
    });

    it('geçmişte yarım kalan cevap kesildi olarak işaretlenir', () => {
        const turns = turnsFromMessages([
            {
                id: 'a',
                role: 'user',
                content: 'soru',
                createdAt: '2026-12-14T00:00:00Z',
                isComplete: true,
                citations: [],
            },
            {
                id: 'b',
                role: 'assistant',
                content: 'yarım',
                createdAt: '2026-12-14T00:00:01Z',
                isComplete: false,
                citations: [],
            },
        ]);
        expect(turns[0]).toMatchObject({ answer: 'yarım', interrupted: true });
    });

    it('delta sonrası gelen hata cevabı kesildi olarak işaretler; deltasız hata işaretlemez', () => {
        const error = { type: 'error', data: { code: 'rag_unavailable', message: 'x' } } as const;
        const partial = applyEvent(
            applyEvent(newTurn('1', 's'), { type: 'delta', data: { text: 'yarım' } }),
            error,
        );
        expect(partial).toMatchObject({ status: 'error', interrupted: true });
        expect(applyEvent(newTurn('2', 's'), error).interrupted).toBe(false);
    });
});
