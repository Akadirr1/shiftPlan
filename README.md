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
| Ajan ve katkı kuralları | [AGENTS.md](AGENTS.md) |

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
2. Sunucuyu başlat:

   ```
   cd server
   dotnet watch --project ShiftPlan.Api
   ```

   `dotnet watch`, Node'daki nodemon gibi çalışır: kod kaydedilince değişikliği çalışan sunucuya uygular, uygulayamazsa sunucuyu yeniden başlatır. Elle yeniden başlatmak için `Ctrl+R`. İzlemeden tek seferlik çalıştırmak için `dotnet run --project ShiftPlan.Api`.

3. Tarayıcıda http://localhost:5080/scalar adresini aç. Bütün uçlar bu sayfada listelenir ve oradan denenebilir.

Testleri çalıştırmak için `server` klasöründe `dotnet test` yaz.

## Ekip

Abdülkadir İvenç, Cenk Aktaş, Baki
