/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./app/**/*.{ts,tsx}', './src/**/*.{ts,tsx}'],
  presets: [require('nativewind/preset')],
  // Uygulama yalnızca açık temayı kullanır; 'class' seçimi web'deki renk şeması hatasını önler.
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        // Yeşil ana renk ve nötr griler. Lacivert ve krem paletinden kaçınıldı (AGENTS.md, Üslup).
        brand: {
          50: '#ecf7f1',
          100: '#d2ecdd',
          200: '#a6d8bc',
          500: '#2e8a5a',
          600: '#237249',
          700: '#1c5c3b',
          800: '#16482e',
        },
        ink: {
          900: '#18181b',
          700: '#3f3f46',
          500: '#71717a',
          300: '#d4d4d8',
          200: '#e4e4e7',
          100: '#f4f4f5',
        },
      },
    },
  },
  plugins: [],
};
