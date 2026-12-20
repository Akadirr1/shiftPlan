# ShiftPlan Yazılım Gereksinimleri (SRS)

ShiftPlan, bir tesisin güvenlik ekibi için haftalık vardiya planı hazırlar ve sonradan oluşan personel açıklarını yönetir. Site, AVM, otel, mağaza, depo, kampüs veya yurt gibi tek bir tesiste kullanılabilir. Yönetici, bir izin veya takas kararının hangi vardiyayı etkileyeceğini ve açığı kimin kapatabileceğini karar vermeden önce görür.

**Sürüm 0.2**

## Kullanıcılar ve kapsam

| Kullanıcı | Ne yapar |
| --- | --- |
| Vardiya yöneticisi | Çalışanları, görevleri ve kuralları tanımlar. Haftayı hazırlar, atama yapar, planı yayımlar. Talepleri gerekçe yazarak karara bağlar |
| Güvenlik görevlisi | Kendi yayımlanmış vardiyalarını görür, müsaitliğini girer. İzin veya takas ister, gelemeyeceği vardiyayı bildirir, sonucu izler |

**Kapsamda:** Tek tesis, haftalık plan, atama önerileri, izin, takas, devamsızlık, uygulama içi bildirim.

**Kapsam dışında:** Fiilî mesai takibi, bordro, birden fazla tesis, sağlık belgesi saklama, resmî imza, WhatsApp bağlantısı.

Sistem planlanan süreyi esas alır, gerçekte çalışılan süreyi ölçmez.

## Görüşme bulguları

Bir KYK öğrenci yurdunda çalışan güvenlik görevlisiyle yüz yüze görüşüldü. Görüşme, sahadaki işleyişi öğrenmek için yapıldı; uygulama yurda özel değildir. Güvenlik amiriyle görüşülemediği için yönetici yetkileri proje tanımına dayanır. Katılımcının adı ve kurumun adresi kayda alınmadı.

| Kod | Öğrendiğimiz | Uygulamaya etkisi | FR |
| --- | --- | --- | --- |
| G1 | Yeni dönem ayın 14’ünde başlıyor. Çizelge bir iki gün önce WhatsApp’tan paylaşılıyor ve panoya asılıyor | Dönem başlangıcı ve yayımlanan sürüm ayrı tutulur. Plan yazdırılabilir | 04, 06, 12, 13, 21 |
| G2 | Vardiyalar 12 saat. İki gün çalışma, iki gün tatil. Bazı haftalar dört, bazı haftalar üç gün çalışılıyor | Döngü yeni haftada kaldığı yerden sürer. Gece vardiyasının bitiş tarihi ayrı tutulur | 05, 06 |
| G3 | Haftalık hedef 45 saat. Eksik kalan 12 saatlik tamamlama vardiyasını yerleştirmek zor | Hedefle plan arasındaki fark gösterilir, uygun gün önerilir | 07, 10, 11 |
| G4 | Tamamlama günü çalışma bloğunun önüne veya sonuna ekleniyor. Önceki vardiya geceyse gündüz, gündüzse gece tercih ediliyor | Önerilen günün türü ve nedeni açıklanır | 08, 11 |
| G5 | Hastalık telefonla veya WhatsApp’tan bildiriliyor | Hızlı devamsızlık bildirimi ve yedek önerisi sunulur. Rapor sisteme yüklenmez | 14, 18 |
| G6 | Vardiya değişikliği için imzalı dilekçe veriliyor, müdür onaylıyor | Takas talebi ve yönetici kararı izlenir. Resmî imza kurumda kalır | 16, 17, 19, 20 |

Görüşmede en çok öne çıkan ihtiyaç, tamamlama vardiyasını uygun bir güne yerleştirmekti. Bu yüzden yöneticiye saat farkı, önerilen gün ve gerekçe birlikte gösterilir.

## Planlama kuralları

- **Hafta:** Pazartesi 00.00’da başlar, izleyen pazartesi 00.00’da biter. Gece yarısını geçen vardiyanın saatleri ilgili haftalara bölünür.
- **Dönem:** Başlangıcını yönetici seçer. Dönem toplamına yalnızca dönemin içinde kalan saatler girer.
- **Vardiya aralığı:** Başlangıç anı dahil, bitiş anı hariçtir. 08.00’de biten vardiya ile 08.00’de başlayan vardiya çakışmaz.
- **Atama engelleri:** Çakışma, eksik yetkinlik, onaylı izin, müsaitlik dışı saat ve haftalık üst sınırın aşılması.
- **Müsaitlik girilmemişse:** Kişi önerilmez, yöneticiye eksik bilgi gösterilir.
- **Hedef ve üst sınır ayrıdır:** Hedef 45 saat bir amaçtır. Üst sınır 48 saat seçilirse 48 kabul edilir, 49 engellenir. Üst sınır boş bırakılabilir.
- **Açık:** Gereken kişi sayısından atanmış ve uygun kişi sayısı çıkarılır, sonuç sıfırın altına inmez. Her görev ayrı hesaplanır. Bir kişi aynı anda tek görevi karşılar.
- **Aday sırası:** Önce dönemde daha az planlanmış saati olan, eşitse daha az gece vardiyası olan, yine eşitse çalışan kodu küçük olan gelir.
- **Eksik plan:** Yönetici açıkları gördüğünü onaylarsa plan eksik personelle de yayımlanabilir.
- **Yayımdan sonra:** Onaylanan her değişiklik yeni bir plan sürümü oluşturur. Eski sürümden türeyen taslak yeniden incelenmeden yayımlanamaz.

### Tamamlama vardiyası örneği

| Dört haftalık dönem | Vardiya | Planlanan saat | Hedef saat |
| --- | --- | --- | --- |
| Dört gün çalışılan iki hafta | 8 | 96 | 90 |
| Üç gün çalışılan iki hafta | 6 | 72 | 90 |
| Toplam | 14 | 168 | 180 |
| Bir tamamlama vardiyası eklenince | 15 | 180 | 180 |

## İşlevsel gereksinimler

FR-21 ek işlevdir. Diğerlerinin tamamı ilk sürümün kabul kapsamındadır.

### Hesap, çalışan ve kurallar

| Kod | Gereksinim | Kabul ölçütü |
| --- | --- | --- |
| FR-01 | Kullanıcı kod ve parolayla giriş yapar. Sunucu her işlemde rolü denetler | Yanlış parola oturum açmaz. Çalışan, yönetici işlemini doğrudan sunucuya gönderse de işlem yapılmaz |
| FR-02 | Yönetici benzersiz kodla çalışan açar, görev yetkinliklerini tanımlar | Aynı kod ikinci kez kaydedilemez. Yalnızca A görevine yetkin kişi B adayları arasında görünmez |
| FR-03 | Çalışan müsaitlik aralıklarını girer. Yönetici bunları ve onaylı izinleri görür | 08.00–20.00 müsait olan kişinin 14.00–16.00 arası onaylı izni varsa tam vardiya ataması engellenir |
| FR-07 | Yönetici dönem için saat hedefini ve haftalık üst sınırı ayrı ayarlar | Dört hafta ve haftada 45 saat seçilirse hedef 180 saattir. Üst sınır 48 ise dört adet 12 saatlik vardiya sınırı aşmaz |

### Plan hazırlama ve yayım

| Kod | Gereksinim | Kabul ölçütü |
| --- | --- | --- |
| FR-04 | Yönetici bir haftanın taslağını kaydeder, sonra yeniden açar | Pazartesiden pazara yedi gün görünür. Yeniden açılan taslakta tüm vardiyalar aynı tarihtedir |
| FR-05 | Yönetici vardiyanın başlangıcını, bitişini, türünü ve görev başına gereken kişi sayısını girer | Pazartesi 20.00 – salı 08.00 arası 12 saat sayılır. Bitişi başlangıcından önce olan kayıt, sıfır veya kesirli kişi sayısı reddedilir |
| FR-06 | Yönetici çalışanın döngü başlangıcını seçer. Sistem iki gün çalışma, iki gün tatil düzeninde taslak önerir | Döngü pazar başlarsa pazar ve pazartesi çalışma, salı ve çarşamba tatil önerilir. Hafta değişince döngü sıfırlanmaz |
| FR-08 | Sistem her atamada çakışma, müsaitlik, yetkinlik, izin ve saat sınırını denetler, engelin nedenini gösterir | 20.00–08.00 vardiyasındaki kişiye ertesi gün 07.00’de başlayan görev verilemez. 08.00’de başlayan görev çakışmaz |
| FR-09 | Açıklar her vardiya ve görev için ayrı gösterilir, atama değişince güncellenir | A için iki, B için bir kişi gerekirken iki A görevlisi atanmışsa B açığı bir görünür. Fazladan A görevlisi bunu kapatmaz |
| FR-10 | Aday listesi planlanan saati, hedefe kalan süreyi ve gece vardiyası sayısını gösterir | 120 ve 132 saatlik iki adaydan 120 saatlik önce gelir. Saatler eşitse daha az gece vardiyası olan öne geçer |
| FR-11 | Sistem eksik saat için çalışma bloğunun önünde ve sonunda uygun tamamlama vardiyası arar | 168/180 saatte uygun 12 saatlik vardiya seçilirse toplam 180 olur. Önceki vardiya geceyse gündüz öne çıkar. Uygun gün yoksa açık korunur |
| FR-12 | Yönetici açıkları gözden geçirip taslağı yayımlar | Açık varken ek onay verilmeden yayım durur. Yayımda sürüm artar, önceki sürüm geçmişte kalır |
| FR-13 | Çalışan seçtiği haftadaki kendi vardiyalarını ve plan değişikliklerini görür | Yayımdan önce taslak görünmez. Yeni sürümde doğru gün, görev ve saat görünür, eski atama listeden kalkar |
| FR-21 (ek) | Yönetici yayımlanmış haftanın yazdırılabilir çizelgesini alır | Çıktıda hafta, sürüm, çalışan kodu, görev ve saatler bulunur. İzin gerekçesi ve taslak bulunmaz |

### İzin, takas, devamsızlık ve bildirim

İzin ve takas talepleri “Beklemede” olarak açılır. Yönetici gerekçe yazarak “Onaylandı” veya “Reddedildi” durumuna geçirir.

| Kod | Gereksinim | Kabul ölçütü |
| --- | --- | --- |
| FR-14 | Sistem gelemeyen kişinin görevi için uygun yedekleri ve kalan açığı gösterir | Tek uygun aday atanınca bir kişilik açık sıfırlanır. Aday yoksa görev açık kalır ve nedeni görünür |
| FR-15 | Çalışan başlangıç ve bitiş vererek izin ister, durumunu izler | Aynı tarihler için ikinci bekleyen talep oluşmaz. Karara kadar yayımlanan atama korunur |
| FR-16 | Çalışan kendi vardiyasını, aynı yayımlanmış haftada başka bir çalışanın vardiyasıyla takas etmeyi önerir | İki farklı çalışanın geçerli atamaları seçilince tek talep oluşur. Kimse başkasının vardiyasını devredemez |
| FR-17 | Yönetici karardan önce etkilenen vardiyaları, kişi sayılarını ve sorunları görür | İzin bir görevi iki kişiden bire düşürüyorsa önce 2/2, sonra 1/2 gösterilir. Takasta iki tarafın saat ve yetkinliği denetlenir |
| FR-18 | Çalışan kendi vardiyası için devamsızlık bildirir, yönetici doğrular | Doğrulamadan sonra çalışan o vardiyada görevli sayılmaz. Yedek seçilene kadar açık izlenir |
| FR-19 | Yönetici kararı gerekçesiyle kaydedilir. Karar veren hesap ve zaman saklanır | Boş gerekçe reddedilir. Ret hâlinde atamalar korunur. Çalışan sonucu ve gerekçeyi görür |
| FR-20 | Onay anında güncel plan yeniden denetlenir, karar ve plan tek işlemde kaydedilir | İzinde çakışan atama kalkar ve açık hesaplanır. Takasta iki atama birlikte değişir. Hata olursa karar ve plan önceki hâlinde kalır |
| FR-22 | Yayım, karar ve devamsızlık doğrulaması ilgili çalışana uygulama içi bildirim oluşturur | Plan yayımlanınca yalnızca o planda vardiyası olan veya vardiyası değişen çalışanlar bildirim alır. Bildirim okundu işaretlenebilir |

## Kalite gereksinimleri

| Kod | Koşul | Nasıl doğrulanır |
| --- | --- | --- |
| NFR-01 | Kimlik ve erişim | Parolalar Argon2id ile, her parolaya özel salt kullanılarak saklanır. Oturumsuz istek ve başka çalışanın izin ayrıntısına erişim reddedilir |
| NFR-02 | Girdi doğrulama | Eksik tarih, ters aralık ve geçersiz görev kodu doğrudan sunucuya gönderilince hata döner, kayıt eklenmez |
| NFR-03 | Tutarlılık | Aynı talebe iki eşzamanlı karar gelirse yalnızca biri kaydedilir, ikinci kullanıcı güncel durumu görür. Yarım takas oluşmaz |
| NFR-04 | Kalıcılık | Sunucu yeniden başlayınca son yayımlanan sürüm, atamalar, kararlar ve karar veren hesap okunabilir |
| NFR-05 | Kullanılabilirlik | Çalışan 360 piksel genişlikte saatlerini yatay kaydırmadan okur, izin isteyebilir. Uyarılarda yalnızca renk değil metin de bulunur |
| NFR-06 | Yanıt süresi | Yerel ortamda 50 çalışan ve 100 atama içeren hafta art arda 20 kez açılır, en az 19’u iki saniyenin altında tamamlanır |

## Saklanan kayıtlar

| Kayıt | İçerik |
| --- | --- |
| Hesap ve çalışan | Benzersiz kod, rol, aktiflik, yetkinlikler, müsaitlik, döngü başlangıcı. Erişim rolü ile vardiyadaki görev ayrı tutulur |
| Plan ve vardiya | Hafta, sürüm, yayım durumu ve zamanı. Vardiyada başlangıç, bitiş, tür, görev ve gereken kişi sayısı |
| Talep ve karar | Talep sahibi, tür, aralık veya iki atama, durum, karar veren, zaman, gerekçe |
| Devamsızlık | Çalışan, vardiya, bildirim ve doğrulama zamanı, doğrulayan |
| Planlama kuralı | Dönem tarihleri, hedef saat, haftalık üst sınır |
| Bildirim | Çalışan, metin, zaman, okundu bilgisi |

## Kabul senaryoları

Testler kurgusal hesaplarla yapılır. Her testte gereksinim kodu, girdi, beklenen sonuç, gerçekleşen sonuç ve varsa hata kaydı tutulur.

| Test | Tür | Beklenen sonuç | İlgili |
| --- | --- | --- | --- |
| T01 | Entegrasyon | Yönetici taslağı kaydeder, çalışan göremez. Yayımdan sonra çalışan yalnızca kendi vardiyalarını görür | FR-01, 02, 04, 12, 13; NFR-01, 04 |
| T02 | Birim | Pazar 20.00 – pazartesi 08.00 vardiyasının 4 saati ilk, 8 saati ikinci haftaya yazılır. Pazartesi 07.00 ataması çakışır | FR-05, 07, 08 |
| T03 | Birim | 168 saatlik plana uygun 12 saat eklenince 180’e ulaşılır. Üst sınırı aşan öneri elenir | FR-06, 07, 10, 11 |
| T04 | Entegrasyon | İzin önizlemesi bir kişilik açık gösterir. Onayla açık oluşur, yedek atanınca kapanır | FR-03, 09, 14, 15, 17, 19, 20 |
| T05 | Entegrasyon | Onaylanan takasta iki yeni atama görünür. Kayıt sırasında yapay hata verilirse iki eski atama korunur | FR-16, 17, 19, 20; NFR-03 |
| T06 | Entegrasyon | Takas beklerken taraflardan biri izin alırsa onay engellenir. Ret atamaları değiştirmez | FR-08, 16, 17, 19, 20 |
| T07 | Entegrasyon | Devamsızlık doğrulanır. Yetkin yedek yoksa görev açık görünür, yetkin olmayan aday atanamaz | FR-02, 03, 08, 09, 14, 18 |
| T08 | Entegrasyon | Boş gerekçe, geçersiz süre ve yetkisiz istek reddedilir. Aynı talebe iki karardan biri kaydedilir | FR-01, 05, 19, 20; NFR-01, 02, 03 |
| T09 | Birim | Plan yayımlanınca ilgili çalışanların her biri tek bildirim alır. Bildirim hatası yayımı geri almaz | FR-12, 22 |

İlk sürüm, ek işlev dışındaki tüm gereksinimler ve NFR-01 – NFR-06 sağlandığında kabul edilir.

## Sahada doğrulanacak kararlar

Yöneticiyle görüşülemediği için aşağıdaki konularda ilk sürüm bir varsayımla ilerler.

| Konu | İlk sürümdeki karar | İlgili |
| --- | --- | --- |
| Eksik haftaların hedefi | Hedef, dönemdeki tam hafta sayısı × haftalık hedef olarak hesaplanır | FR-07, 11 |
| Tamamlama vardiyası sayısı | Sistem önerir, kaç vardiya ekleneceğine yönetici karar verir | FR-11 |
| İki vardiya arası dinlenme | Kural uygulanmaz. Kurum isterse yeni kural olarak eklenir | FR-08 |
| Takasta karşı tarafın onayı | Son kararı yönetici verir, karşı çalışandan ayrıca onay istenmez | FR-16, 19 |
| Görev tipleri | Örnek A ve B görevleri kullanılır. Yönetici kendi görevlerini tanımlar | FR-05, 09 |
| Görüşme kaydı | Görüşme tarihi ve bilgilerin kullanım izni görüşmeyi yapan kişi tarafından eklenir | G1–G6 |

## Sürüm geçmişi

| Sürüm | Tarih | Değişiklik |
| --- | --- | --- |
| 0.2 | 20 Aralık 2026 | Kapsam tüm güvenlik ekiplerini içerecek şekilde genişletildi. FR-22 uygulama içi bildirim ve T09 eklendi. Parola saklama yöntemi Argon2id olarak belirlendi |
| 0.1 | 17 Aralık 2026 | Görüşme ve proje tanımına dayanan ilk taslak |
