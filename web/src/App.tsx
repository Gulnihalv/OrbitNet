import { lazy, Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { HowPage } from './pages/HowPage';
import { LoginPage } from './pages/LoginPage';
import { ChapterPage } from './pages/ChapterPage';
import { JournalPage } from './pages/JournalPage';
import { QuizPage } from './pages/QuizPage';
import { SystemPage } from './pages/SystemPage';
import { WelcomePage } from './pages/WelcomePage';

// Markdown ve kod renklendirme yalnızca sohbette gerekir.
const ChatPage = lazy(() => import('./pages/chat/ChatPage').then((m) => ({ default: m.ChatPage })));

export function App() {
    return (
        <Routes>
            <Route path="/" element={<WelcomePage />} />
            <Route
                path="/sohbet/:conversationId?"
                element={
                    <Suspense>
                        <ChatPage />
                    </Suspense>
                }
            />
            <Route path="/bolumler" element={<SystemPage />} />
            <Route path="/bolumler/:slug" element={<ChapterPage />} />
            <Route path="/bolumler/:slug/quiz" element={<QuizPage />} />
            <Route path="/gunluk" element={<JournalPage />} />
            <Route path="/nasil-calisir" element={<HowPage />} />
            <Route path="/giris" element={<LoginPage />} />
            <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
    );
}
