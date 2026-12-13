/** Alıştırmanın arayüz durumu; API tipi değildir. */
export interface ExerciseState {
    value: string;
    phase: 'bos' | 'yanlis' | 'dogru' | 'cozum';
    /** Sırayla açılan ipuçları. */
    hints: string[];
    solution?: string;
    /** Bu cevapla kazanılan puan; puan yazılmadıysa boş. */
    award?: number;
}

export type ExerciseAction =
    | { type: 'typed'; value: string }
    | { type: 'checked'; correct: boolean; award?: number }
    | { type: 'retried' }
    | { type: 'hinted'; text: string }
    | { type: 'solved'; text: string; answer: string };

export const emptyExercise: ExerciseState = { value: '', phase: 'bos', hints: [] };

const finished = (state: ExerciseState) => state.phase === 'dogru' || state.phase === 'cozum';

export function exerciseReducer(state: ExerciseState, action: ExerciseAction): ExerciseState {
    if (finished(state)) return state;

    switch (action.type) {
        case 'typed':
            return { ...state, value: action.value, phase: 'bos' };
        case 'checked':
            return action.correct
                ? { ...state, phase: 'dogru', award: action.award }
                : { ...state, phase: 'yanlis' };
        case 'retried':
            return { ...state, phase: 'bos' };
        case 'hinted':
            return { ...state, phase: 'bos', hints: [...state.hints, action.text] };
        case 'solved':
            return { ...state, phase: 'cozum', value: action.answer, solution: action.text };
    }
}

/** Tasarımdaki altı durum: bos · yanlis · ipucu1 · ipucu2 · cozum · dogru. */
export function exerciseView({ phase, hints }: ExerciseState): string {
    return phase === 'bos' && hints.length > 0 ? `ipucu${hints.length}` : phase;
}
