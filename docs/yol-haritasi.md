# ShiftPlan yol haritası

ShiftPlan, bir tesisin güvenlik ekibi için vardiya planlama uygulamasıdır. Üç kişiyiz: Abdülkadir, Cenk ve Baki. İşler birbirini beklemeden aynı anda yürüyecek şekilde bölündü. Moodle teslimi 22 Aralık 2026, 00.00.

Gereksinimler: [ShiftPlan SRS](srs.md) · Kod: [Akadirr1/shiftPlan](https://github.com/Akadirr1/shiftPlan)

## Çalışma şekli

Kodu yapay zekâ ajanlarıyla, ekibin yönetiminde yazıyoruz. Bu yöntemi hocayla konuştuk ve kullanımı belgeleyip sunacağız.

1. Her iş bir issue olur. Issue’da ne yapılacağı ve bitince neyi deneyeceğimiz düz cümlelerle yazar.
2. İşin sahibi ajanı yönlendirir, çıkan kodu okur ve çalıştırır.
3. İş bir PR ile gelir. İşin sahibi dener, testler geçerse PR’ını kendisi birleştirir. Başkasının incelemesi zorunlu değildir.
4. PR açıklamasına hangi araç ve modelin ne için kullanıldığı yazılır.
5. İşin sahibi, yazılan kodu hocaya anlatabilecek durumda olur.

## Teslim edilecekler

| Teslim | Ne içermeli | Hazırlayan |
| --- | --- | --- |
| SRS ve paydaş bulguları | Görüşmenin gereksinimlere etkisi | Cenk |
| Tasarım belgesi | Mimari, use-case, class ve sequence diyagramı, desen açıklamaları | Abdülkadir; sequence Cenk, use-case Baki |
| Kaynak kod ve Git reposu | Frontend, backend, veritabanı; üyelerin katkısı görünür | Herkes |
| Test raporu | Birim ve entegrasyon testi, normal ve hatalı durumlar | Cenk |
| Yapay zekâ kaydı | Araç, model, tarih, amaç, istem, ekran görüntüsü | Herkes; derleyen Abdülkadir |
| README ve kullanım kılavuzu | Kurulum, yapılandırma, kullanım | Baki |
| Ziyaret özeti | Yalnızca izin verilen kanıt | Cenk |

En az 2–3 tasarım deseni, temel güvenlik ve veri doğrulama da isteniyor. Final sunumundan önce hocanın ofisinde demo var, herkes soru cevaplar.

## Teknoloji

Teknolojileri daha önce geliştirdiğimiz ve yayımladığımız projelerdeki deneyimimize dayanarak seçtik. Kısa açıklama: [teknoloji seçimi](teknoloji-kararlari.md).

| Alan | Seçim |
| --- | --- |
| Web ve mobil | Expo SDK 58, Expo Router, TypeScript, NativeWind, TanStack Query |
| Sunucu | .NET 10, ASP.NET Core Web API |
| Veritabanı | SQLite ve EF Core |
| Giriş | JWT, hazır Microsoft kütüphaneleriyle: `JwtBearer` ve `System.IdentityModel.Tokens.Jwt` |
| Parola | Argon2id, `Isopoh.Cryptography.Argon2` kütüphanesiyle |
| Bildirim | Uygulama içi. İstemci listeyi 30 saniyede bir yeniler |
| Test | xUnit |

Telefonda Expo Go kullanılır. Telefon ile bilgisayar aynı ağda olur, API adresi olarak bilgisayarın ağ adresi yazılır.

Sunum büyük ihtimalle macOS’ta yapılacak, bu yüzden her şey Windows ve macOS’ta çalışır. Sunucu 5080 portunu kullanır, çünkü macOS’ta 5000 portu AirPlay’e ayrılmış olabilir.

### Parola ve giriş

- Parola Argon2id ile saklanır. [OWASP](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) en az 19 MiB bellek, 2 tur ve 1 paralellik öneriyor. Kütüphanenin varsayılanı 64 MiB ve 3 tur, bunu kullanıyoruz.
- Her parolanın salt değeri ayrıdır ve hash metninin içinde durur. Ayrı sütun gerekmez.
- Token’da kullanıcı kimliği ve rol bulunur, süresi 8 saattir.
- JWT anahtarı ortam değişkeninden gelir. Anahtar yoksa uygulama açılmaz.

### SQLite

`webapilearn` projesindeki kullanım aynen geçerli, ek bir ayar gerekmez. İki kural yeterli:

- Tarihler o projedeki gibi `DateTime` tutulur.
- Talepte `Version` sayısı bulunur. Aynı talebe iki yönetici aynı anda karar verirse ikincisi 409 alır.

## Klasör yapısı

Sunucu, `webapilearn` gibi tek projedir: Controllers, Services, Repositories, Interfaces, Dtos, Models ve Data. Desenler için iki klasör eklenir: `Rules` ve `Events`.

```
client/                  Expo uygulaması
  app/                   Ekranlar: (auth), (employee), (manager)
  src/api/               API istemcisi, tipler, örnek veri
  src/components/        Ortak arayüz parçaları
server/
  ShiftPlan.Api/
    Controllers/         HTTP ve yetki
    Services/            İş akışı, RequestDecisionFacade
    Rules/               Strategy: atama kuralları
    Events/              Observer: olaylar ve bildirim
    Repositories/        Veritabanı erişimi
    Interfaces/          Arayüzler
    Dtos/                İstek ve cevap modelleri
    Models/              Veritabanı kayıtları
    Data/                DataContext, migration, örnek veri
  ShiftPlan.Tests/       Testler
docs/                    API sözleşmesi ve ders belgeleri
AGENTS.md                Bütün ajanların okuduğu kurallar
CLAUDE.md                AGENTS.md'ye yönlendirir
```

Çağrı yönü her yerde aynıdır: Controller → Service → Repository → DataContext. Bu, derste geçen katmanlı mimaridir (Software Architecture, PDF s. 18).

`webapilearn`’den iki şeyi değiştiriyoruz. Controller, Repository’yi doğrudan çağırmaz. Repository de kendi başına kaydetmez; kaydı Service tek seferde yapar, böylece yarım takas oluşmaz.

## Tasarım desenleri

Üç desen uyguluyoruz: **Strategy, Facade ve Observer**. Üçü de hocanın ders PDF’lerinde var ve her biri SRS’teki gerçek bir ihtiyaca bağlı.

### 1. Strategy: atama kuralları

**Sorun.** Bir atama çakışma, müsaitlik, yetkinlik, onaylı izin ve saat sınırı açısından denetleniyor. Hepsi tek metotta olursa uzun bir `if` zinciri oluşur ve her yeni kural o metodu değiştirir.

**Çözüm.** Her kural `IAssignmentRule` arayüzünü uygulayan ayrı bir sınıf olur: `OverlapRule`, `AvailabilityRule`, `SkillRule`, `ApprovedLeaveRule`, `WeeklyLimitRule`. `AssignmentValidator` kuralları sırayla çalıştırır ve engel nedenlerini toplar.

**Neden uygun.** Üst sınır tanımlı değilse `WeeklyLimitRule` listeye hiç eklenmez. Kurum dinlenme aralığı isterse yalnızca `RestPeriodRule` yazılır, var olan kod değişmez.

**Ders kaynağı.** Strategy PDF s. 6 (amaç), s. 8 (koşulları ayrı sınıfa taşıma), s. 14–17 (C# örneği).

**Gelebilecek soru:** “Strategy tek algoritma seçer, siz hepsini çalıştırıyorsunuz. Neden?” Kurallar aynı arayüzün birbirinin yerine geçebilen uygulamaları. Hangilerinin çalışacağı ise ayara göre çalışma anında belirleniyor.

### 2. Facade: talep kararı

**Sorun.** Bir izni onaylamak için talep okunur, güncel plan yeniden denetlenir, atama kaldırılır, açık hesaplanır, yeni sürüm oluşur ve karar kaydedilir. Controller bunların hepsini bilmemeli.

**Çözüm.** `RequestDecisionFacade` üç işlem sunar: `Preview`, `Approve`, `Reject`. Controller yalnızca bunu çağırır. Karar ve plan değişikliği tek transaction içinde kaydedilir.

**Neden uygun.** Takasta iki atama birlikte değişir. Hata olursa ikisi de eski hâlinde kalır.

**Ders kaynağı.** Facade PDF s. 6 (amaç), s. 8–9 (katılımcılar ve sonuçlar), s. 14 (Law of Demeter).

### 3. Observer: bildirim

**Sorun.** Plan yayımlanınca veya talep karara bağlanınca çalışan haberdar olmalı. Yayım kodu bildirimin nasıl gittiğini bilirse her yeni kanal o kodu değiştirir.

**Çözüm.** `ScheduleEvents` (subject) olayı duyurur, `IScheduleObserver` uygulayanlar tepki verir. İki gözlemci var: `NotificationObserver` çalışana bildirim oluşturur, `ActivityLogObserver` olayı sunucu günlüğüne yazar. Yeni bir tepki gerekirse yeni gözlemci eklenir, yayım koduna dokunulmaz.

**İki kural:**

- Duyuru, veritabanı kaydı tamamlandıktan sonra yapılır. Bir gözlemcinin hatası kaydı geri almaz, diğer gözlemcileri de durdurmaz.
- Karar kaydı (kim, ne zaman, neden) gözlemciye bırakılmaz. Planla aynı anda kaydedilmesi gerekiyor.

**Ders kaynağı.** Observer PDF s. 7–8 (amaç ve kullanım), s. 24–25 (C# örneği), s. 27 (hata riskleri), s. 28 (nasıl test edilir).

### Kullanmadıklarımız ve nedeni

| Desen | Neden yok |
| --- | --- |
| Singleton | Nesne ömrünü ASP.NET Core yönetiyor. `DbContext` istek başına ayrı olmalı |
| State | Talep beklemeden bir kez onay veya redde geçer, sonra değişmez. Bir enum ve geçiş kontrolü yeterli |
| Factory Method, Abstract Factory | Çalışma anında seçilecek bir nesne ailesi yok |
| Decorator | Üst üste eklenen davranış ihtiyacı yok |

GPT başka desen önerirse üç soru sorun: Hangi ihtiyacımıza bağlı? Onsuz kod nerede bozuluyor? Yazan kişi hocaya anlatabiliyor mu? Birine cevap yoksa eklemeyin.

## Tasarım ilkeleri

Sayfa numaraları PDF sayfasıdır. SOLID satırlarının kaynağı “Principle of Class Design”.

| İlke | Projedeki karşılığı | Kaynak |
| --- | --- | --- |
| SRP | Saat hesabı `WorkHoursCalculator`, açık hesabı `CoverageCalculator` içinde | s. 3–11 |
| OCP | Yeni kural veya yeni gözlemci yeni sınıfla gelir | s. 12–21 |
| LSP | Her kural aynı sonuç tipini döner, hiçbiri beklenmedik hata fırlatmaz | s. 25–34 |
| ISP | Plan ve talep kayıtları için iki ayrı dar arayüz | s. 35–44 |
| DIP | Service, `IScheduleRepository` arayüzünü bilir; EF Core’u bilmez | s. 45–51 |
| Değişeni ayır | Kurallar ve gözlemciler ana akıştan ayrı | Yet Some More, s. 4 |
| Kalıtım yerine bileşim | `AssignmentValidator` kurallardan türemez, onları içerir | Yet Some More, s. 11 |
| Yüksek uyum, düşük bağımlılık | Katmanlar ve Facade | Good Design, s. 6 ve 10 |
| Savunmacı tasarım | Sunucu her yazma isteğini yeniden doğrular | Good Design, s. 25 |

## Veri modeli

| Kayıt | Önemli alanlar |
| --- | --- |
| User | Benzersiz kod, ad, parola hash’i, rol, aktiflik, döngü başlangıcı |
| Duty, UserDuty | Görev kodu (A, B) ve kişinin yetkinlikleri |
| Availability | Çalışan, başlangıç, bitiş |
| PlanningRule | Dönem başlangıcı ve bitişi, haftalık hedef, haftalık üst sınır (boş olabilir) |
| ScheduleVersion | Hafta başlangıcı, sürüm no, taslak veya yayımlandı, yayım zamanı, türediği sürüm |
| Shift, ShiftRequirement | `ShiftKey`, başlangıç, bitiş, tür; görev ve gereken kişi sayısı |
| Assignment | Vardiya, görev, çalışan |
| Request | Tür, durum, aralık veya iki vardiya, karar veren, zaman, gerekçe, `Version` |
| Absence | Çalışan, `ShiftKey`, durum, bildirim ve doğrulama zamanı, `Version` |
| Notification | Çalışan, tür, metin, okundu bilgisi, zaman |

**Takas, atama kimliğine değil `ShiftKey` ve çalışana bağlanır.** Her onay yeni bir plan sürümü oluşturuyor (SRS, Planlama kuralları) ve atama kimlikleri değişiyor. `ShiftKey` sürümler arasında aynı kalır, böylece bekleyen talepler bozulmaz.

**Eski sürümden türeyen taslak yayımlanamaz.** Taslağın türediği sürüm güncel değilse sunucu 409 döner ve yeniden inceleme ister.

## API sözleşmesi

Bütün uçlar, istek ve cevap gövdeleri, hata kodları tek dosyada: [docs/api.md](api.md). Frontend bu dosyadaki örnek cevaplarla, backend aynı gövdelerle çalışır. Değişiklik gerekirse önce bu dosya değişir.

## İşler

**Abdülkadir** iş mantığını ve güvenliği, **Cenk** çalışan ve talep tarafını, **Baki** bütün ekranları yapar. Abdülkadir ve Cenk sunucuda, Baki Expo’da çalışır. Yalnızca iki başlangıç işi (#2 ve #11) önce biter, kalanlar birbirini beklemez.

Her işin yanında, bittiğini elle nasıl deneyeceğimiz yazıyor. Tablolar yapılma sırasına göredir.

### Abdülkadir: iş mantığı, giriş ve güvenlik

| Issue | İş | Ne yapıyor | Bitince şunu dene |
| --- | --- | --- | --- |
| [#2](https://github.com/Akadirr1/shiftPlan/issues/2) | Sunucu başlangıcı | Boş proje, veritabanı tabloları, örnek çalışanlar, ortak arayüzler | Projeyi başlat. Tarayıcıda API sayfası açılıyor, örnek çalışanlar veritabanında duruyor |
| [#3](https://github.com/Akadirr1/shiftPlan/issues/3) | Giriş ve güvenlik | Parolayı Argon2 ile saklar, girişte JWT verir, yönetici ile çalışanı ayırır | Yanlış parolayla girilemiyor. Çalışan hesabıyla yönetici işlemi yapılamıyor |
| [#4](https://github.com/Akadirr1/shiftPlan/issues/4) | Atama kuralları | “Bu kişi bu vardiyaya yazılabilir mi?” sorusunu cevaplar, çalışma saatini hesaplar | Gece 08.00’e kadar çalışan kişiyi 07.00’ye yazamıyorsun, 08.00’e yazabiliyorsun. Engelin nedeni görünüyor |
| [#5](https://github.com/Akadirr1/shiftPlan/issues/5) | Plan ve yayım | Haftalık taslak, atama, eksik kişi sayısı, yayım, eski sürümler | Taslağı çalışan göremiyor, yayımlayınca görüyor. İki kişilik yere bir kişi yazınca “1 eksik” çıkıyor |
| [#6](https://github.com/Akadirr1/shiftPlan/issues/6) | Aday ve yedek listesi | Boş yere kimlerin uygun olduğunu bulur, sıralar | Az çalışan kişi üstte çıkıyor. Uygun olmayanın yanında nedeni yazıyor |

### Cenk: çalışanlar ve talepler

| Issue | İş | Ne yapıyor | Bitince şunu dene |
| --- | --- | --- | --- |
| [#7](https://github.com/Akadirr1/shiftPlan/issues/7) | Çalışan ve müsaitlik | Çalışan kaydı, hangi görevi yapabildiği, hangi saatlerde uygun olduğu | Aynı kodla ikinci çalışan açılamıyor. Girilen müsait saatler geri geliyor |
| [#8](https://github.com/Akadirr1/shiftPlan/issues/8) | İzin ve takas kararı | Talep açılır, yönetici etkisini görür, gerekçeyle onaylar veya reddeder | İzni onaylayınca kişi vardiyadan düşüyor, yeri boş görünüyor. Takası onaylayınca iki kişi yer değiştiriyor. Aynı talep ikinci kez onaylanamıyor |
| [#9](https://github.com/Akadirr1/shiftPlan/issues/9) | Bildirim ve devamsızlık | Plan veya karar değişince ilgili kişiye haber verir. Gelemeyen kişinin yerini boşaltır | Plan yayımlanınca çalışana bildirim düşüyor. Devamsızlık doğrulanınca yer boşalıyor |
| [#10](https://github.com/Akadirr1/shiftPlan/issues/10) | Tamamlama önerisi | Saati eksik kalan kişiye uygun gün bulur. İki gün çalışma, iki gün tatil düzenini önerir | Hedefi 180, planı 168 saat olan kişiye 12 saatlik bir vardiya öneriyor |

### Baki: web ve mobil ekranlar

Tek Expo projesi yazılır, aynı koddan hem web sitesi hem telefon uygulaması çıkar. Her ekran tarayıcıda ve telefonda denenir. Önce çalışan ekranları, sonra yönetici ekranları gelir.

| Issue | İş | Ne yapıyor | Bitince şunu dene |
| --- | --- | --- | --- |
| [#11](https://github.com/Akadirr1/shiftPlan/issues/11) | Expo başlangıcı ve giriş ekranı | Boş uygulama, sayfa geçişleri, giriş ekranı, örnek veri | Uygulama tarayıcıda ve Expo Go’da açılıyor. Yönetici ve çalışan farklı ana sayfaya düşüyor |
| [#12](https://github.com/Akadirr1/shiftPlan/issues/12) | Vardiyalarım | Çalışanın haftalık vardiyaları ve değişiklikler | Hafta değiştirince doğru vardiyalar geliyor |
| [#13](https://github.com/Akadirr1/shiftPlan/issues/13) | Müsaitlik | Uygun saatleri ekleme ve silme | Eklenen saat listede görünüyor, silinince kayboluyor |
| [#14](https://github.com/Akadirr1/shiftPlan/issues/14) | İzin isteme ve taleplerim | İzin formu ve taleplerin durumu | İzin gönderiliyor, “Beklemede” görünüyor, karar gelince gerekçe çıkıyor |
| [#15](https://github.com/Akadirr1/shiftPlan/issues/15) | Bildirimler | Gelen bildirimlerin listesi | Yeni bildirim en üstte, okununca işareti kalkıyor |
| [#16](https://github.com/Akadirr1/shiftPlan/issues/16) | Takas ve devamsızlık | Takas önerme, gelemeyeceğini bildirme | Başka birinin vardiyası seçilip takas gönderiliyor |
| [#17](https://github.com/Akadirr1/shiftPlan/issues/17) | Yönetici: talepler ve çalışanlar | Talepleri karara bağlama, çalışanları ve kuralları düzenleme | Gerekçe yazıp bir izni onaylıyorsun, çalışan sonucu görüyor |
| [#18](https://github.com/Akadirr1/shiftPlan/issues/18) | Yönetici: haftalık plan | Üç adımda yapılır: önce haftayı gösterme, sonra kişi atama, en son yayımlama | Hafta hazırlayıp kişileri atıyor ve yayımlıyorsun |

Sunum haftalık plan ekranıyla başlıyor. Gerekirse Abdülkadir ve Cenk bu ekranda destek olur.

### Abdülkadir ve Cenk’in kodu nerede birleşiyor

İki taraf birbirinin kodunu değil, #2 numaralı işte tanımlanan arayüzü kullanır. Karşı taraf bitene kadar yerine sahte bir sınıf konur, kimse beklemez.

| Yazan | Ne veriyor | Arayüz | Öbür taraf nerede kullanıyor |
| --- | --- | --- | --- |
| Abdülkadir | İsteği kimin gönderdiği | `ICurrentUser` | Her talepte |
| Abdülkadir | Parolayı güvenli saklama | `IPasswordHasher` | Yeni çalışan açarken |
| Abdülkadir | Atama kurallara uyuyor mu | `IAssignmentValidator` | Takas onayında ve tamamlama önerisinde |
| Abdülkadir | Kaç kişi eksik | `ICoverageCalculator` | İzin önizlemesinde |
| Abdülkadir | Toplam çalışma saati | `IWorkHoursCalculator` | Takas önizlemesinde ve tamamlama önerisinde |
| Abdülkadir | Değişiklikten yeni plan sürümü | `IScheduleRevisionService` | İzin, takas ve devamsızlık onayında |
| Cenk | Kişinin yetkinliği, müsaitliği, izinleri | `IEmployeeAvailabilityReader` | Atama kurallarında |
| Cenk | Değişikliği duyurma | `IScheduleEvents` | Plan yayımlanınca |

En kritik nokta izin ve takas onayı: karar Cenk’in kodunda verilir, yeni planı Abdülkadir’in kodu üretir. Bu ikisini birlikte deneyin.

### Ekranlarda çalışma düzeni

- Backend beklenmez. `docs/api.md` içindeki örnek cevaplarla başlanır, sunucu hazır olunca yalnızca adres değişir.
- Vardiyalarım ekranı diğerlerinin örneği olur. Yükleniyor, boş, hata ve dolu durumları aynı yapıyla tekrar kullanılır.
- Ekranlar API’yi doğrudan değil bir arayüz üzerinden çağırır. Örnek veri ile gerçek sunucu, ekran kodu değişmeden yer değiştirir (DIP).

Kim olursa olsun, aynı yerde 30 dakika takılan gruba yazar. Süre daralırsa en sona tamamlama önerisi kalır, sunumdaki akışı etkilemez. Yazdırma çıktısı hepsinden sonra yapılır.

### Sunumda kim neyi anlatır

| Üye | Konu |
| --- | --- |
| Abdülkadir | Teknoloji seçimi, Strategy, katmanlı mimari, giriş ve güvenlik |
| Cenk | Facade, Observer, izin ve takas akışı |
| Baki | Tek koddan web ve mobil, ekranların API’yi arayüz üzerinden kullanması |

## Git kullanımı

Amaç, üç kişinin ve ajanlarının aynı anda çalışabilmesi.

- **Bir iş, bir issue, bir dal, bir PR.** Dal adı `feature/<issue no>-<kısa ad>` biçimindedir ve güncel `main`’den açılır.
- **Herkes kendi dosya alanında kalır.** Çakışmayı en çok bu önler.
- **Ortak dosyalar ayrı PR ile değişir:** `docs/api.md`, `Interfaces`, `Models`, `Data` ve `package.json`. Bu PR’lar küçük olur ve önce birleşir.
- **Migration’ı yalnızca Abdülkadir ekler.** İki dalda birden migration oluşursa birleşmesi zordur.
- **Eksik parça beklenmez.** Arayüze göre yazılır, testte sahte uygulama kullanılır. Örneğin Cenk talep kararını yazarken kuralların bitmesini beklemez.
- **PR küçük olur ve gün içinde birleşir.** Başkasının incelemesi gerekmez, işin sahibi deneyip birleştirir.
- **Aynı anda birden fazla ajan çalışacaksa** her biri ayrı klasörde açılır: `git worktree add ../shiftplan-8 feature/8-talep-karari`.
- **`main` her zaman çalışır durumda kalır.** Testi geçmeyen PR birleşmez.

**Commit, PR ve merge işlemlerini işin sahibi kendi adıyla yapar.** Herkes kendi bilgisayarında, kendi GitHub hesabıyla çalışır; bulut oturumundan PR veya issue açılmaz. Claude Code, Codex veya başka bir aracın imzası eklenmez. Yapay zekâ kullanımı PR açıklamasında anlatılır.

## Testler

Test raporunda her test için üç şey yazılır: ne denedik, ne bekledik, ne oldu. SRS’teki test kodu yalnızca bağ kurmak için yanına eklenir.

| Ne deniyoruz | Ne olmalı |
| --- | --- |
| Pazar 20.00 – pazartesi 08.00 vardiyası | 4 saati bir haftaya, 8 saati öbür haftaya yazılır |
| 08.00’de biten kişiyi 08.00’e ve 07.00’ye yazmak | 08.00 kabul edilir, 07.00 engellenir |
| Üst sınır 48 saatken 48 ve 49 saat yazmak | 48 kabul edilir, 49 reddedilir |
| Takas kaydedilirken hata çıkarmak | İki kişinin eski vardiyası yerinde kalır |
| Aynı talebe iki kişinin aynı anda karar vermesi | Biri kaydedilir, diğeri “zaten karara bağlandı” uyarısı alır |
| Çalışan hesabıyla yönetici işlemi yapmak | Reddedilir |
| Bildirim gönderilirken hata çıkarmak | Plan yine yayımlanmış olur |
| 50 çalışanlı haftayı 20 kez açmak | En az 19’u iki saniyeden kısa sürer |

## Tasarım belgesi

Hocanın “Software Design Documentation” sunumundaki (PDF s. 19–22) 12 başlık kullanılır: giriş, sistem özeti, mimari, ayrıntılı tasarım, dinamik tasarım, arayüzler, hata yönetimi, güvenlik, performans, kalite, ekler ve sürüm geçmişi. Desenler ayrıntılı tasarım bölümünde; sequence diyagramı ve talebin durum diyagramı dinamik tasarım bölümünde yer alır.

## Yapay zekâ kaydı

Kayıt ayrı bir dosyada biriktirilmez, her PR’ın açıklamasına yazılır. Böylece üç kişi aynı dosyada çakışmaz. Teslimden önce Abdülkadir bunları tek belgede toplar.

Her PR’a tek satır yazılır: kullanılan model ve yaptığı iş. Örnek: “Claude Opus 5.5: giriş kodunu ve testlerini yazdı”. Prompt ve ekran görüntüsü PR’a eklenmez.

Belgeye kod dışındaki kullanım da girer: teknoloji kararlarının GPT ile gözden geçirilmesi, Claude Opus 5.5 ile yol haritası ve SRS düzenlemesi, Gemini Neon ile `webapilearn` incelemesi (20 Aralık 2026). Yapay zekânın yanıldığı gerçek bir örnek de eklenir, çünkü yönerge sınırlamaların tartışılmasını istiyor.

## Demo akışı

1. Yönetici haftayı açar, yetkin olmayan birini atamayı dener ve engel nedenini görür.
2. Uygun kişileri atar, planı yayımlar.
3. Çalışan telefonda vardiyasını görür ve izin ister.
4. Yönetici önizlemede görevin 2/2’den 1/2’ye düştüğünü görür, gerekçe yazıp onaylar.
5. Açık kalan görev için aday listesi çıkar. Yönetici yedeği atar, açık kapanır.
6. Çalışanın bildirimi gelir.

Sunum yaklaşık 10 dakika: sorun ve görüşme bulguları, demo, üç desen, testler. Her üye en az bir bölümü anlatır.
