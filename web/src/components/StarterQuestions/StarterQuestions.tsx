import { ArrowIcon } from '../Icon/icons';
import styles from './StarterQuestions.module.css';

interface StarterQuestionsProps {
    title: string;
    questions: string[];
    onPick: (question: string) => void;
}

export function StarterQuestions({ title, questions, onPick }: StarterQuestionsProps) {
    return (
        <section className={styles.starters}>
            <h2 className={styles.title}>{title}</h2>
            <ul className={styles.list}>
                {/* Üçten uzun liste seçim değil kararsızlık getirir. */}
                {questions.slice(0, 3).map((question) => (
                    <li key={question}>
                        <button
                            type="button"
                            className={styles.question}
                            onClick={() => onPick(question)}
                        >
                            <span>{question}</span>
                            <ArrowIcon size={18} />
                        </button>
                    </li>
                ))}
            </ul>
        </section>
    );
}
