import { useTranslation } from 'react-i18next';
import { Button } from '../components/Button/Button';
import { Shell } from './Shell';
import styles from './pages.module.css';

/** 0.6.1'de dolacak sayfaların yer tutucusu. */
export function PlaceholderPage({ page }: { page: 'chapters' | 'chapter' | 'quiz' | 'journal' }) {
    const { t } = useTranslation();

    return (
        <Shell>
            <div className={styles.page}>
                <h1 className={styles.h1}>{t(`placeholder.${page}`)}</h1>
                <p className={styles.body}>{t('placeholder.text')}</p>
                <div>
                    <Button variant="ikincil" to="/sohbet">
                        {t('placeholder.back')}
                    </Button>
                </div>
            </div>
        </Shell>
    );
}
