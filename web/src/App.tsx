import { lazy, Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { HowPage } from './pages/HowPage';
import { LoginPage } from './pages/LoginPage';
import { PlaceholderPage } from './pages/PlaceholderPage';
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
            <Route path="/bolumler" element={<PlaceholderPage page="chapters" />} />
            <Route path="/bolumler/:slug" element={<PlaceholderPage page="chapter" />} />
            <Route path="/bolumler/:slug/quiz" element={<PlaceholderPage page="quiz" />} />
            <Route path="/gunluk" element={<PlaceholderPage page="journal" />} />
            <Route path="/nasil-calisir" element={<HowPage />} />
            <Route path="/giris" element={<LoginPage />} />
            <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
    );
}
