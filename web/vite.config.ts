import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
    plugins: [react()],
    // API ile aynı alan adı: geliştirmede proxy, yayında wwwroot (CORS yok).
    server: { proxy: { '/api': 'http://localhost:5005', '/auth': 'http://localhost:5005' } },
    build: { outDir: '../src/OrbitNet.Api/wwwroot', emptyOutDir: true },
    test: { environment: 'jsdom', setupFiles: './src/test/setup.ts' },
});
