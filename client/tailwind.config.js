/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./app/**/*.{ts,tsx}', './src/**/*.{ts,tsx}'],
  presets: [require('nativewind/preset')],
  // Uygulama yalnızca açık temayı kullanır; 'class' seçimi web'deki renk şeması hatasını önler.
  darkMode: 'class',
  theme: {
    // Barlow'un her kalınlığı ayrı dosyadır. font-bold gibi sınıflar kalınlık değil yazı tipi seçer,
    // aksi halde tarayıcı kalın dosyayı bir kez daha kalınlaştırır.
    fontWeight: {},
    extend: {
      fontFamily: {
        normal: ['Barlow_400Regular'],
        medium: ['Barlow_500Medium'],
        semibold: ['Barlow_600SemiBold'],
        bold: ['Barlow_700Bold'],
        display: ['BarlowCondensed_700Bold'],
      },
      // Telefonda okunabilirlik için yazılar Tailwind varsayılanından bir kademe büyük.
      fontSize: {
        xs: ['13px', '18px'],
        sm: ['15px', '21px'],
        base: ['17px', '24px'],
        lg: ['19px', '26px'],
        xl: ['22px', '28px'],
        '2xl': ['28px', '32px'],
        '3xl': ['36px', '38px'],
        '4xl': ['46px', '46px'],
      },
      // src/lib/theme.ts içindeki COLORS ile aynı değerler. Lacivert ve krem paletinden kaçınıldı (AGENTS.md, Üslup).
      colors: {
        page: '#edf4f0',
        brand: {
          50: '#e8f7ef',
          100: '#cbeedc',
          200: '#98dcba',
          300: '#5fc494',
          500: '#1c9a65',
          600: '#13784e',
          700: '#0f6341',
          800: '#0d4b33',
          900: '#0a3625',
          950: '#06251a',
        },
        // Gündüz vardiyası ve bekleyen işler.
        sun: {
          100: '#fff0b8',
          200: '#ffe28a',
          400: '#ffc935',
          500: '#f5ad12',
          700: '#835300',
          900: '#442b00',
        },
        // Eksik kişi ve dikkat isteyen durumlar.
        flame: {
          50: '#fff0e8',
          100: '#ffd9c6',
          500: '#f0642a',
          600: '#d44c12',
          700: '#a8390a',
          900: '#662206',
        },
        ink: {
          900: '#10201a',
          800: '#1f3129',
          700: '#384a42',
          // Açıklama metinleri için; telefonda güneşte okunabilsin diye koyu tutuldu.
          500: '#52635b',
          400: '#8d9d95',
          300: '#c3cfc9',
          200: '#dbe5e0',
          100: '#ebf1ee',
          50: '#f5f9f7',
        },
      },
    },
  },
  plugins: [],
};
