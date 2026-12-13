import { describe, expect, it } from 'vitest';
import { emptyExercise, exerciseReducer, exerciseView, type ExerciseAction } from './exercise';

const run = (...actions: ExerciseAction[]) => actions.reduce(exerciseReducer, emptyExercise);

describe('alıştırma durumları', () => {
    it.each<[string, ExerciseAction[]]>([
        ['bos', []],
        ['yanlis', [{ type: 'checked', correct: false }]],
        ['bos', [{ type: 'checked', correct: false }, { type: 'retried' }]],
        ['ipucu1', [{ type: 'hinted', text: 'bir' }]],
        [
            'ipucu1',
            [
                { type: 'hinted', text: 'bir' },
                { type: 'checked', correct: false },
                { type: 'retried' },
            ],
        ],
        [
            'ipucu2',
            [
                { type: 'hinted', text: 'bir' },
                { type: 'hinted', text: 'iki' },
            ],
        ],
        ['cozum', [{ type: 'solved', text: 'çözüm', answer: 'using' }]],
        ['dogru', [{ type: 'checked', correct: true, award: 15 }]],
    ])('%s', (view, actions) => {
        expect(exerciseView(run(...actions))).toBe(view);
    });

    it('bitince değişmez', () => {
        const solved = run({ type: 'solved', text: 'çözüm', answer: 'using' });
        expect(exerciseReducer(solved, { type: 'typed', value: 'x' })).toBe(solved);
        expect(solved.value).toBe('using');
    });

    it('yeniden yazmak yanlış işaretini kaldırır', () => {
        const state = run({ type: 'checked', correct: false }, { type: 'typed', value: 'u' });
        expect(state.phase).toBe('bos');
    });
});
