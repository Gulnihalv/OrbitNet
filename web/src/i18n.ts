import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import tr from './locales/tr.json';

void i18n.use(initReactI18next).init({
    lng: 'tr',
    resources: { tr: { translation: tr } },
    interpolation: { escapeValue: false },
    initAsync: false,
});

declare module 'i18next' {
    interface CustomTypeOptions {
        resources: { translation: typeof tr };
    }
}

export default i18n;
