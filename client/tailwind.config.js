/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./app/**/*.{ts,tsx}', './src/**/*.{ts,tsx}'],
  presets: [require('nativewind/preset')],
  // Uygulama yalnızca açık temayı kullanır; 'class' seçimi web'deki renk şeması hatasını önler.
  darkMode: 'class',
  theme: {
    extend: {
      // Telefonda okunabilirlik için yazılar Tailwind varsayılanından bir kademe büyük.
      fontSize: {
        xs: ['13px', '18px'],
        sm: ['15px', '21px'],
        base: ['17px', '24px'],
        lg: ['19px', '26px'],
        xl: ['22px', '29px'],
      },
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
          900: '#0f3322',
        },
        ink: {
          900: '#18181b',
          800: '#27272a',
          700: '#3f3f46',
          // Açıklama metinleri için; telefonda güneşte okunabilsin diye koyu tutuldu.
          500: '#52525b',
          400: '#a1a1aa',
          300: '#d4d4d8',
          200: '#e4e4e7',
          100: '#f4f4f5',
          50: '#fafafa',
        },
      },
    },
  },
  plugins: [],
};
