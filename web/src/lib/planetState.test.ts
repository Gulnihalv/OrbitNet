import { describe, expect, it } from 'vitest';
import { summary } from '../test/app';
import { planetState } from './planetState';

const started = { status: 'in_progress', bestScore: 0, quizPassed: false, completedAt: null };
const completed = { ...started, status: 'completed', completedAt: '2026-12-14T00:00:00Z' };

describe('planetState', () => {
    it.each([
        ['açık', summary(2), 'acik'],
        ['görev başlamış', summary(2, { progress: started }), 'devam'],
        ['görev bitmiş', summary(2, { tasksCompleted: 1 }), 'devam'],
        ['tamamlanmış', summary(2, { progress: completed }), 'bitti'],
    ])('girişli: %s', (_, chapter, expected) => {
        expect(planetState(chapter, true)).toBe(expected);
    });

    it('girişsizde yalnızca 1. bölüm açıktır', () => {
        expect(planetState(summary(1), false)).toBe('acik');
        expect(planetState(summary(2), false)).toBe('kilit');
        expect(planetState(summary(3), false)).toBe('kilit');
    });
});
