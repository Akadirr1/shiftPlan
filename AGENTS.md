# ShiftPlan ajan kuralları

ShiftPlan, bir tesisin güvenlik ekibi için haftalık vardiya planı hazırlayan ve personel açıklarını yöneten uygulamadır. Yazılım Tasarım Örüntüleri dersinin projesidir. Ekip: Abdülkadir, Cenk, Baki.

Bu dosya Claude Code, Codex ve diğer ajanlar için tek kaynaktır. `CLAUDE.md` yalnızca buraya yönlendirir.

## Önce oku

- `docs/teknoloji-kararlari.md`: teknolojiler neden seçildi. Seçimi değiştirme önerisi getirmeden önce oku.
- `docs/api.md`: uçlar, istek ve cevap gövdeleri. Frontend ve backend bu sözleşmeye göre yazılır.
- `docs/srs.md`: gereksinimler ve kabul senaryoları.
- `docs/yol-haritasi.md`: mimari, desenler, iş bölümü ve issue listesi.

SRS ve yol haritasının tek kaynağı bu iki dosyadır, değişiklik PR ile yapılır. Gereksinim SRS'de ve issue'da yazmıyorsa tahmin etme, sor.

## Teknoloji

| Alan | Seçim |
| --- | --- |
| İstemci | Expo SDK 58, Expo Router, TypeScript, NativeWind, TanStack Query |
| Sunucu | .NET 10, ASP.NET Core Web API (controller'lı) |
| Veritabanı | SQLite, EF Core |
| Giriş | JWT: `Microsoft.AspNetCore.Authentication.JwtBearer` ve `System.IdentityModel.Tokens.Jwt` |
| Parola | Argon2id: `Isopoh.Cryptography.Argon2` |
| Test | xUnit |

Firebase, Supabase, push bildirimi ve ASP.NET Core Identity kullanılmaz. Yeni paket eklemeden önce PR açıklamasında nedenini yaz.

## Klasörler

```
client/                  Expo uygulaması (web, Android, iOS)
  app/                   Ekranlar: (auth), (employee), (manager)
  src/api/               API istemcisi, tipler, örnek veri
  src/components/        Ortak arayüz parçaları
server/
  ShiftPlan.Api/
    Controllers/         HTTP ve yetki. İş kuralı içermez
    Services/            İş akışı, RequestDecisionFacade
    Rules/               Strategy: atama kuralları
    Events/              Observer: plan olayları ve bildirim
    Repositories/        Veritabanı erişimi
    Interfaces/          Service ve Repository arayüzleri
    Dtos/                İstek ve cevap modelleri
    Models/              Veritabanı kayıtları
    Data/                DataContext, migration, örnek veri
  ShiftPlan.Tests/       Birim ve entegrasyon testleri
docs/                    API sözleşmesi ve ders belgeleri
```

Çağrı yönü: Controller → Service → Repository → DataContext. Controller, Repository'yi veya DataContext'i doğrudan çağırmaz. Katmanlar birbirini `Interfaces/` üzerinden tanır.

## Tasarım desenleri

Üç desen var. Bunların dışında desen ekleme, eklemek gerekiyorsa önce ekibe sor.

- **Strategy:** Her atama kuralı `IAssignmentRule` uygulayan ayrı sınıftır. `AssignmentValidator` kuralları çalıştırır ve bütün engelleri toplar. Yeni kural yeni sınıftır, var olan kural değişmez.
- **Facade:** İzin ve takas kararı `RequestDecisionFacade` üzerinden yürür: `Preview`, `Approve`, `Reject`.
- **Observer:** `ScheduleEvents` olayı duyurur, `IScheduleObserver` uygulayanlar tepki verir. Duyuru kayıt tamamlandıktan sonra yapılır. Bir gözlemcinin hatası kaydı geri almaz ve diğer gözlemcileri durdurmaz.

## Değişmeyecek kurallar

- Sunucu her yazma isteğinde kimliği, rolü ve iş kurallarını yeniden denetler. İstemcideki kontrol yeterli sayılmaz.
- Çalışan yalnızca kendi kaydına erişir. Kullanıcı kimliği token'dan alınır, istek gövdesinden alınmaz.
- Karar, plan değişikliği ve yeni sürüm tek `SaveChangesAsync` çağrısıyla kaydedilir. Repository kendi başına kaydetmez.
- Talepte `Version` alanı eşzamanlılık kontrolüdür. Eski sürümle gelen karar 409 döner.
- Vardiya saatleri saat dilimi taşımayan yerel `DateTime` olarak tutulur. `DateTimeOffset` kullanılmaz.
- Vardiya aralığında başlangıç dahil, bitiş hariçtir.
- Hafta pazartesi 00.00'da başlar. Hafta sınırını geçen vardiyanın saatleri iki haftaya bölünür.
- Parola düz metin olarak kaydedilmez, loglanmaz ve cevapta dönmez. Argon2id en az 19 MiB bellek, 2 tur, 1 paralellik ile çalışır. Kütüphanenin varsayılanı bunun üstündedir, düşürme.
- JWT anahtarı ortam değişkeninden gelir. Anahtar yoksa uygulama başlamaz, kodda yedek anahtar bulunmaz.
- Cevapta veritabanı kaydı değil DTO dönülür.
- İzin talebinde sağlık bilgisi veya gerekçe istenmez.
- `.env`, `*.db` ve anahtarlar repoya girmez.

## Çalışma şekli

- Her iş bir issue, her issue bir dal, her dal bir PR. `main` dalına doğrudan yazma.
- Dal adı: `feature/<issue no>-<kısa ad>`. Commit mesajı ne yapıldığını söyler: `Çakışan vardiyaya atama engellendi`.
- Başka bir üyenin incelemesi zorunlu değildir. İşin sahibi dener, testler geçer, PR'ını kendisi birleştirir.
- Yalnızca issue'daki dosya alanında çalış. Başkasının alanında değişiklik gerekiyorsa PR'a yaz, kendin değiştirme.
- Ortak dosyalar: `docs/api.md`, `docs/srs.md`, `docs/yol-haritasi.md`, `Interfaces/`, `Models/`, `Data/`, `client/package.json`. Bunlardaki değişiklik ayrı ve küçük bir PR olur, önce o birleşir.
- İhtiyacın olan parça henüz yazılmadıysa bekleme. Arayüzüne göre yaz, testte sahte uygulama kullan. İstemcide `docs/api.md` içindeki örnek cevabı kullan.
- Yeni davranış testiyle birlikte gelir. PR açmadan önce testleri çalıştır, sonucu PR'a yaz.
- Testler gerçek SQLite ile çalışır, EF Core InMemory kullanılmaz.

## Anlaşılır yazma

Ekip üçüncü sınıf öğrencilerinden oluşuyor. Issue, PR ve açıklamalar kodu yazmamış bir üyenin tek okumada anlayacağı dilde olur.

- "T04 geçti" veya "FR-17 tamam" tek başına yeterli değildir. Ne yapınca ne görüldüğü yazılır: "İzni onaylayınca kişi vardiyadan düştü, yeri boş göründü."
- Her işin sonunda ekip üyesinin elle deneyebileceği adımlar verilir.
- Gereksinim ve test kodları yalnızca en sonda, SRS ile bağ kurmak için yazılır.

## Commit, PR ve merge kimliği

- Bütün commit, PR ve merge işlemleri işin sahibi olan ekip üyesinin adıyla ve GitHub hesabıyla yapılır. Yazar (author) ve işleyen (committer) aynı kişidir.
- Commit atmadan önce `git config user.name` ve `git config user.email` değerlerine bak. Ekip üyesinin bilgileri değilse commit atma, önce düzelt. Kimin adına çalıştığını bilmiyorsan sor.
- Commit mesajına, PR başlığına, PR açıklamasına ve merge mesajına araç imzası ekleme. `Generated with Claude Code`, `Co-Authored-By: Claude`, `Claude-Session`, Codex veya başka bir ajanın adı, oturum bağlantısı ve robot simgesi yasaktır.
- Yapay zekâ kullanımı yalnızca PR açıklamasındaki **Yapay zekâ** satırında yazılır.
- Herkes kendi bilgisayarında çalışır. Commit, push, PR, issue, yorum ve merge, üyenin kendi GitHub hesabıyla giriş yapılmış `git` ve `gh` ile kendi bilgisayarından yapılır. İlk kurulumda `gh auth login` çalıştırılır, `gh auth status` doğru hesabı göstermelidir.
- Bulut oturumundan (claude.ai/code, Codex web) push yapılmaz, PR, issue veya yorum açılmaz. Claude Code bulut oturumu metnin sonuna kendi imzasını ekler ve bu ayarlardan kapanmaz. Bulutta çalışıyorsan işlemi yapma, kullanıcıya kendi bilgisayarından yapmasını söyle.

## PR açıklaması

Ders için yapay zekâ kullanımını belgeliyoruz. Her PR şu başlıkları içerir:

1. **Ne yapıldı:** herkesin anlayacağı kısa özet.
2. **Nasıl denersin:** elle denenecek adımlar ve otomatik testlerin sonucu.
3. **Yapay zekâ:** kullanılan model ve yaptığı iş, tek satır. Örnek: `Claude Opus 5.5: giriş kodunu ve testlerini yazdı`. Prompt ve ekran görüntüsü eklenmez.
4. **SRS:** ilgili gereksinim kodları.

## Ekranlar

- Çalışan ve yönetici ekranlarının tamamı `client/` altındaki tek Expo projesindedir. Web sitesi ve telefon uygulaması aynı koddan çıkar, web için ayrı proje açılmaz.
- Her ekran hem tarayıcıda hem telefonda çalışır ve ikisinde de denenir. Geniş ekranda alan kullanılır, 360 piksel genişlikte yatay kaydırma olmaz.
- Yalnızca telefonda çalışan bir paket gerekiyorsa web karşılığı da yazılır. Örneğin `expo-secure-store` web'de çalışmaz.

## Windows ve macOS

Geliştirme Windows'ta, sunum büyük ihtimalle macOS'ta yapılır. Her şey ikisinde de çalışmalı.

- Dosya yolları `Path.Combine` ile kurulur, `C:\` gibi sabit yol yazılmaz.
- Komutlar iki sistemde de aynı olan `dotnet`, `npm` ve `npx expo` ile verilir. Yalnızca PowerShell veya yalnızca bash'te çalışan betik eklenmez.
- Dosya adlarında büyük/küçük harf import ile birebir aynı olur.
- Sunucu 5080 portunda çalışır. macOS'ta 5000 portunu AirPlay kullanabilir.

## Üslup

- Kod ve dosya adları İngilizce, arayüz metinleri ve belgeler Türkçe.
- Gereksiz soyutlama, kullanılmayan kod ve açıklaması kendinden belli yorum ekleme.
- Yorum az olur. Yalnızca kodun neden öyle yazıldığı okuyunca anlaşılmıyorsa, üstüne 1–2 satırlık sade bir Türkçe yorum yazılır. Her metoda ve her satıra yorum eklenmez.
- Kod, ekipten birinin kendi eliyle yazacağı gibi düz ve okunur olur. Kısa olsun diye anlaşılmayan kısaltma (`usr`, `cnt`, `tkn`), döngü sayacı dışında tek harfli değişken, iç içe `?:` ve tek satıra sıkıştırılmış zincirler kullanılmaz. Değişken ve metot adları ne yaptığını tam söyler.
- Arayüzde lacivert/mavi ve krem/bej yapay zekâ paletleri kullanılmaz. Uyarılarda renkle birlikte metin de bulunur.
