# ShiftPlan

Güvenlik ekipleri için haftalık vardiya planlama ve personel açığı yönetimi. Yönetici planı hazırlar ve yayımlar, görevli kendi vardiyasını görür, izin veya takas ister. Sistem her kararın planda nasıl bir açık oluşturacağını ve kimin kapatabileceğini gösterir.

Kocaeli Üniversitesi Yazılım Mühendisliği, Yazılım Tasarım Örüntüleri dersi projesi.

## Belgeler

| Belge | Yer |
| --- | --- |
| Yazılım gereksinimleri (SRS) | [ShiftPlan SRS](https://claude.ai/artifact/T2DvwJaCYhrAjW8cRfuCqJ) |
| Yol haritası, mimari ve iş bölümü | [ShiftPlan yol haritası](https://claude.ai/artifact/1tjqaaemngUoLc7mYyMHzA) |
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

Kod iskeleti ilk PR'larla eklenecek. Çalıştırma komutları o PR'larda bu bölüme yazılacak.

## Ekip

Abdülkadir İvenç, Cenk Aktaş, Baki
