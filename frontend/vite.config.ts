/// <reference types="vitest/config" />
import path from 'path';
import { defineConfig, type Plugin } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';
import { VitePWA } from 'vite-plugin-pwa';

/**
 * The form is what most people come for. Announcing its pieces in the page saves a round trip, which
 * on a slow 3G connection is about two seconds.
 */
const preloadForm = (): Plugin => ({
  name: 'preload-form',
  transformIndexHtml: {
    order: 'post',
    handler(_html, { bundle }) {
      const chunks = Object.values(bundle ?? {}).filter((c) => c.type === 'chunk');
      const form = chunks.find((c) => c.name === 'report-page');
      const pieces = form ? [form.fileName, ...form.imports.filter((i) => !chunks.find((c) => c.fileName === i)?.isEntry)] : [];
      return pieces.map((file) => ({ tag: 'link', attrs: { rel: 'modulepreload', crossorigin: true, href: `/${file}` }, injectTo: 'head' as const }));
    },
  },
});

export default defineConfig(({ command }) => ({
  plugins: [
    react(),
    tailwindcss(),
    preloadForm(),
    VitePWA({
      // A new version waits for the person to accept it.
      registerType: 'prompt',
      injectRegister: null,
      manifest: {
        name: 'Farmacovigilancia · Instituto Finlay de Vacunas',
        short_name: 'Farmacovigilancia',
        description: 'Cuente lo que pasó después de una vacuna.',
        lang: 'es',
        start_url: '/',
        display: 'standalone',
        background_color: '#ffffff',
        theme_color: '#0A4B8F',
        icons: [
          { src: '/icon-192.png', sizes: '192x192', type: 'image/png' },
          { src: '/icon-512.png', sizes: '512x512', type: 'image/png', purpose: 'any maskable' },
        ],
      },
      workbox: {
        // From the first visit: whoever loses the connection before reloading can still open the form.
        clientsClaim: true,
        // Offline: the form of the families and the work of the reviewer. The administration panels
        // (charts, map) need the server anyway, so nobody downloads them in advance.
        globPatterns: ['index.html', 'favicon.svg', 'assets/{app,style,report-page,my-reports,paper-sheet,login,reviewer-list,review,report-view,shared,kit,outbox,drafts,http,session,staff,reporting,labels,cuba-time,municipalities,model,captcha,logo-small}-*.{js,css,webp}'],
        navigateFallback: '/index.html',
        navigateFallbackDenylist: [/^\/api\//, /^\/health/],
        runtimeCaching: [
          { urlPattern: /\/assets\/.*\.(js|css)$/, handler: 'CacheFirst', options: { cacheName: 'otras-paginas', expiration: { maxEntries: 80, maxAgeSeconds: 30 * 24 * 3600 } } },
        ],
      },
    }),
  ],
  // The browser console never receives patient data or server answers in a published build.
  esbuild: command === 'build' ? { drop: ['console', 'debugger'] as ('console' | 'debugger')[] } : undefined,
  build: {
    rollupOptions: {
      output: {
        // Names that say what is inside, because the list above depends on them.
        entryFileNames: 'assets/app-[hash].js',
        assetFileNames: ({ names }) => (names.includes('index.css') ? 'assets/style-[hash][extname]' : 'assets/[name]-[hash][extname]'),
      },
    },
  },
  test: { include: ['src/**/*.test.ts'] },
  resolve: { alias: { '@': path.resolve(__dirname, './src') } },
}));
