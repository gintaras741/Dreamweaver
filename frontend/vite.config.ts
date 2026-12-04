import { fileURLToPath, URL } from 'node:url';

import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
    // One React for every library, also in dev.
    dedupe: ['react', 'react-dom'],
  },
  // Pre-bundle every dependency up front, including the ones only lazily loaded pages use
  // (editor, graph, QR code). Discovering them later made the dev optimizer emit a second copy of
  // React ("Invalid hook call") until the cache was rebuilt.
  optimizeDeps: {
    include: [
      'react',
      'react-dom',
      'react-dom/client',
      'react/jsx-runtime',
      'react/jsx-dev-runtime',
      'react-router',
      'radix-ui',
      '@tanstack/react-query',
      '@tanstack/react-query-devtools',
      'react-hook-form',
      '@hookform/resolvers/zod',
      'zod',
      'lucide-react',
      'clsx',
      '@tiptap/react',
      '@tiptap/starter-kit',
      '@tiptap/extensions',
      '@xyflow/react',
      '@dagrejs/dagre',
      'qrcode.react',
    ],
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:5000',
        changeOrigin: false,
      },
    },
  },
});
