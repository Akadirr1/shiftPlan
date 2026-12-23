/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./app/**/*.{ts,tsx}', './src/**/*.{ts,tsx}'],
  presets: [require('nativewind/preset')],
  // Uygulama yalnızca açık temayı kullanır; 'class' seçimi web'deki renk şeması hatasını önler.
  darkMode: 'class',
  theme: {
    // Yazı tipinin her kalınlığı ayrı dosyadır. font-semibold gibi sınıflar kalınlık değil yazı tipi seçer,
    // aksi halde tarayıcı kalın dosyayı bir kez daha kalınlaştırır.
    fontWeight: {},
    extend: {
      // Başlıklar Outfit, metinler Manrope.
      fontFamily: {
        normal: ['Manrope_400Regular'],
        semibold: ['Manrope_600SemiBold'],
        display: ['Outfit_600SemiBold'],
      },
      fontSize: {
        xs: ['12px', '16px'],
        sm: ['14px', '20px'],
        base: ['15px', '22px'],
        lg: ['17px', '24px'],
        xl: ['20px', '26px'],
        '2xl': ['24px', '30px'],
      },
      borderRadius: {
        control: '12px',
        card: '18px',
      },
      // src/lib/theme.ts içindeki COLORS ile aynı değerler.
      colors: {
        page: '#f4f4f6',
        surface: '#ffffff',
        sidebar: { DEFAULT: '#25252b', text: '#a9a9b3' },
        ink: { DEFAULT: '#25252b', hover: '#3a3a42' },
        muted: '#62626d',
        line: { DEFAULT: '#dadadf', strong: '#8c8c96' },
        hover: '#ededf0',
        ok: { DEFAULT: '#2e7449', bg: '#ddefe3' },
        warn: { DEFAULT: '#9c4a06', bg: '#fce6cc' },
        err: { DEFAULT: '#b3362e', bg: '#f7dad6' },
        neutral: { DEFAULT: '#4a4a54', bg: '#e9e9ec' },
      },
    },
  },
  plugins: [],
};
