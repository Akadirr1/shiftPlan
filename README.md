# ShiftPlan

Güvenlik ekipleri için haftalık vardiya planlama ve personel açığı yönetimi. Yönetici planı hazırlar ve yayımlar, görevli kendi vardiyasını görür, izin veya takas ister. Sistem her kararın planda nasıl bir açık oluşturacağını ve kimin kapatabileceğini gösterir.

Kocaeli Üniversitesi Yazılım Mühendisliği, Yazılım Tasarım Örüntüleri dersi projesi.

## Belgeler

| Belge | Yer |
| --- | --- |
| Yazılım gereksinimleri (SRS) | [docs/srs.md](docs/srs.md) |
| Yol haritası, mimari ve iş bölümü | [docs/yol-haritasi.md](docs/yol-haritasi.md) |
| Teknolojileri neden seçtik | [docs/teknoloji-kararlari.md](docs/teknoloji-kararlari.md) |
| API sözleşmesi | [docs/api.md](docs/api.md) |
| Kullanım kılavuzu | [docs/kullanim-kilavuzu.md](docs/kullanim-kilavuzu.md) |
| Use-case diyagramı | [docs/use-case.md](docs/use-case.md) |
| Katkı kuralları | [AGENTS.md](AGENTS.md) |

## Teknoloji

- **İstemci:** Expo SDK 58, Expo Router, TypeScript, NativeWind, TanStack Query
- **Sunucu:** .NET 10, ASP.NET Core Web API, EF Core, SQLite
- **Giriş:** JWT ve Argon2id
- **Test:** xUnit

## Gerekenler

Windows ve macOS'ta çalışır.

- .NET 10 SDK
- Node.js 22.13 veya üstü
- Telefonda denemek için Expo Go. Telefon ve bilgisayar aynı ağda olmalı

## Kurulum

### Sunucu

1. `server/.env.example` dosyasını aynı klasöre `.env` adıyla kopyala ve içindeki değerleri doldur. `.env` repoya girmez.
   `.env` içinde `JWT_KEY` en az 32 karakterlik rastgele bir metin olmalı. Anahtar yoksa veya kısaysa sunucu başlamaz. Üretmek için `openssl rand -base64 48` kullanılabilir.
2. Sunucuyu başlat:

   ```
   cd server
   dotnet watch --project ShiftPlan.Api
   ```

   `dotnet watch`, Node'daki nodemon gibi çalışır: kod kaydedilince değişikliği çalışan sunucuya uygular, uygulayamazsa sunucuyu yeniden başlatır. Elle yeniden başlatmak için `Ctrl+R`. İzlemeden tek seferlik çalıştırmak için `dotnet run --project ShiftPlan.Api`.

3. Tarayıcıda http://localhost:5080/scalar adresini aç. Bütün uçlar bu sayfada listelenir ve oradan denenebilir.

Sunucu ilk açılışta `server/ShiftPlan.Api/shiftplan.db` veritabanını oluşturur ve örnek veriyi yükler: yönetici `Y001`, çalışanlar `G001`–`G008`, A ve B görevleri. Veritabanını sıfırlamak için sunucuyu kapatıp bu dosyayı sil.

Örnek hesapların hepsinin parolası `Parola123!`. Daha önce oluşmuş `shiftplan.db` dosyasında parolalar boştur; sunucuyu kapatıp dosyayı sil, açılınca yeniden oluşur.

Uçları denemek için sunucu açıkken `http://localhost:5080/scalar` adresine git. `POST /api/auth/login` ile token al, sağ üstteki Authentication alanına token'ı yapıştır, sonra diğer uçları çağır.

Migration eklemek için önce `server` klasöründe bir kez `dotnet tool restore` çalıştır, sonra `dotnet ef migrations add <Ad> --project ShiftPlan.Api --output-dir Data/Migrations` yaz.

Testleri çalıştırmak için `server` klasöründe `dotnet test` yaz.

### İstemci (web ve telefon)

Web sitesi ve telefon uygulaması `client/` klasöründeki tek Expo projesinden çıkar.

1. Paketleri kur:

   ```
   cd client
   npm install
   ```

2. Sunucu adresini seç. `client/.env.example` dosyasını aynı klasöre `.env` adıyla kopyala.
   - `EXPO_PUBLIC_API_URL` boş kalırsa uygulama `docs/api.md` örneklerine uyan örnek veriyle çalışır, sunucu gerekmez. Veri uygulama yeniden yüklenince sıfırlanır.
   - Gerçek sunucu için `EXPO_PUBLIC_API_URL=http://localhost:5080/api` yaz. Telefonda denerken `localhost` yerine bilgisayarın ağ adresini yaz, örneğin `http://192.168.1.20:5080/api`.
   - `.env` değişince Expo'yu kapatıp `npx expo start --clear` ile yeniden başlat.

3. Uygulamayı başlat:

   ```
   npx expo start
   ```

   - Tarayıcıda açmak için terminalde `w` tuşuna bas veya `npx expo start --web` yaz. Adres: http://localhost:8081
   - Telefonda açmak için Expo Go uygulamasıyla terminaldeki QR kodu okut. Telefon ve bilgisayar aynı ağda olmalı.

Örnek hesaplar sunucudakiyle aynıdır: yönetici `Y001`, çalışanlar `G001`–`G008`, parola `Parola123!`.

Kod denetimi için `client` klasöründe `npm run typecheck` yaz.

## Ekip

Abdülkadir İvenç, Cenk Aktaş, Bekir Baki Dereli
