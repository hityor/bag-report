import { defineConfig } from 'vite';

export default defineConfig({
  build: { rolldownOptions: { input: ['index.html', 'login.html'] } },
  server: {
    host: '127.0.0.1',
    port: 8000,
    strictPort: true,
    proxy: { '/api': 'http://127.0.0.1:5039' },
  },
});
