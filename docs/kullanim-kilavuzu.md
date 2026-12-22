# ShiftPlan kullanım kılavuzu

Bu kılavuz, uygulamayı ilk kez açan bir görevlinin ve yöneticinin hangi ekranda ne yapacağını anlatır. Kurulum için [README](../README.md) dosyasına bak.

Uygulama tarayıcıda ve telefonda (Expo Go) aynı görünür. Telefonda sekmeler altta, geniş ekranda solda durur. **Çıkış** telefonda sağ üstte, geniş ekranda sol menünün altındadır. Alt sayfalarda sol üstte **Geri** düğmesi vardır.

Bütün ekranlarda sarı gündüz vardiyasını, koyu yeşil gece vardiyasını, turuncu ise eksik kişiyi gösterir. Hepsinin yanında yazısı da bulunur.

## Giriş

1. Çalışan kodunu (`G001` gibi) ve parolanı yaz, **Giriş yap**'a bas.
2. Görevliysen **Vardiyalarım**, yöneticiysen **Haftalık plan** açılır.
3. Kod veya parola yanlışsa "Giriş yapılamadı" uyarısı çıkar. Art arda çok deneme yapılırsa bir dakika beklemek gerekir.

Oturum kapatılana kadar açık kalır. Uygulamayı kapatıp açınca yeniden giriş istenmez.

## Görevli ekranları

### Vardiyalarım

- Üstteki resimli kartta sıradaki vardiyan yazar. Gündüz vardiyasında gündüz, gece vardiyasında gece resmi çıkar.
- Altında haftalık toplam saat, vardiya ve gece sayısı, onun altında haftanın yedi günü bulunur. Vardiyası olmayan gün **Boş** yazar.
- En altta o haftaki vardiyaların saat ve görevleriyle listelenir. Planın sürümü listenin başındadır.
- Oklarla önceki ve sonraki haftaya geçilir. **Bu haftaya dön** düğmesi bugüne getirir.
- Yönetici planı değiştirip yeniden yayımladıysa **Planında değişiklik var** uyarısı çıkar. Eklenen ve kaldırılan vardiyalar ayrı ayrı yazar.
- Gece vardiyası "20.00 – ertesi gün 08.00" diye gösterilir.

Yalnızca yayımlanmış plan görünür. Yöneticinin hazırladığı taslak görevliye görünmez.

### Müsaitlik

Yönetici, müsaitliği girilmemiş kişiyi aday listesinde göremez. Bu yüzden her hafta uygun saatleri girmek gerekir.

1. Haftayı seç.
2. Başlangıç tarihini ve saatini, bitiş tarihini ve saatini yaz. Tarih `GG.AA.YYYY`, saat `SS:DD` biçimindedir (`21.12.2026`, `08:00`).
3. **Müsaitlik ekle**'ye bas. Aralık listeye düşer.
4. Silmek için aralığın yanındaki çöp kutusuna bas ve onayla.

Bitiş başlangıçtan önceyse veya var olan bir aralıkla çakışıyorsa uyarı çıkar, kayıt yapılmaz.

### Taleplerim ve izin isteme

1. **Taleplerim** sekmesinde **İzin iste**'ye bas.
2. İzin başlangıcını ve bitişini gir. Bitiş anı izne dahil değildir: tam gün için iki tarihi de `00:00` yap.
3. **İzin talebini gönder**'e bas. Talep listenin başında **Beklemede** olarak görünür.

İzin için neden veya sağlık bilgisi istenmez. Aynı tarihler için ikinci talep gönderilemez. Yönetici karar verene kadar planındaki vardiyalar değişmez.

Listede **Tümü / Beklemede / Sonuçlanan** filtresi vardır. Sonuçlanan talepte yöneticinin kararı, gerekçesi ve karar zamanı yazar.

### Takas

**Takas öner** bölümünde:

1. Haftayı seç, kendi vardiyana dokun.
2. Aşağıda aynı haftadaki diğer görevlilerin vardiyaları çıkar. Takas etmek istediğine dokun.
3. **Takas talebini gönder**'e bas. Talep **Taleplerim**'de "Beklemede" görünür.

Son kararı yönetici verir. Karşı görevliden ayrıca onay istenmez.

**Gelemeyeceğim** bölümünde:

1. Gelemeyeceğin vardiyayı seç.
2. **Bu vardiyaya gelemeyeceğimi bildir**'e bas ve onayla.

Bildirim yöneticiye düşer. Yönetici doğrulayınca o vardiyadan çıkarılırsın ve bildirim alırsın. Aynı vardiya için ikinci kez bildirilemez.

### Bildirimler

- Plan yayımlandığında, talebin karara bağlandığında ve devamsızlığın doğrulandığında bildirim gelir.
- Okunmamış bildirim sayısı sekme simgesinde görünür. Bildirime dokununca okundu sayılır.
- **Tümünü okundu işaretle** ile hepsi bir seferde okunur.
- Liste 30 saniyede bir kendiliğinden yenilenir.

## Yönetici ekranları

### Haftalık plan

Üstte hafta seçimi ve **Taslak / Yayımlanan** düğmesi vardır. Yeşil kartta planın yüzde kaçının dolu olduğu, eksik kişi, atanan kişi ve vardiya sayısı yazar. Altındaki panoda haftanın yedi günü yan yana durur, her günde kaç kişinin eksik olduğu görünür. Bir güne dokununca o gün başlayan vardiyalar altta açılır. Her vardiyada görev başına "atanan/gereken" kişi sayısı ve atanan kişiler yazar.

**Taslak hazırlama**

1. **Taslak**'a geç. Taslak yoksa iki seçenek çıkar:
   - **Döngüye göre önerili taslak oluştur:** görevliler iki gün çalışma, iki gün tatil düzenine göre önerilir. Müsaitliği veya döngü başlangıcı olmayan görevli önerilmez.
   - **Öneri olmadan taslak oluştur:** yayımlanmış plan varsa kopyalanır, yoksa önceki haftanın vardiyaları atamasız gelir.
2. Yeni vardiya için **Vardiya ekle**: tarih, Gündüz/Gece, başlangıç ve bitiş saati, her görev için kişi sayısı. Bitiş saati başlangıçtan önceyse vardiya ertesi gün biter.
3. Vardiyadaki kalem simgesi düzenler, çöp kutusu siler.

**Kişi atama**

1. Panodan eksiği olan günü seç, görevdeki turuncu çerçeveli **Kişi ata**'ya bas.
2. **Uygun adaylar** listesinde dönem hedefine en uzak olan üsttedir. Her adayın planlanan saati, hedefi, kalan saati ve gece vardiyası sayısı yazar.
3. Adayın yanındaki **Ata**'ya bas. Plana dönülür, eksik azalır.
4. **Atanamayanlar** listesindeki kişiler seçilemez. Her birinin nedeni yazar: müsait değil, görevine yetkin değil, izinli, başka vardiyada, haftalık saat sınırı aşılıyor.
5. Atanmış birini çıkarmak için adının yanındaki **×** düğmesine bas.

**Yayımlama**

1. **Planı yayımla**'ya bas.
2. Eksik varsa "Planda eksik var" uyarısı çıkar. **Eksiklerle yayımla** dersen eksik yerler açık kalır.
3. Yayımlanınca sürüm numarası artar ve plan görevlilerin ekranına düşer. Planda vardiyası olan herkes bildirim alır.

Taslak hazırlanırken başka bir değişiklikle (onaylanan izin gibi) yeni sürüm yayımlandıysa taslak eski kalır. Bu durumda uyarı çıkar ve taslak **güncel plandan yeniden oluşturulmadan** yayımlanamaz.

**Yayımlanmış plana yedek atama**

1. **Yayımlanan**'a geç. Panodan eksiği olan günü seç, görevdeki **Yedek ata**'ya bas.
2. Aday listesinden birini **Yedek olarak ata** ile seç.
3. Eksik kapanır, plan yeni sürüme geçer, atanan kişiye bildirim gider.

### Talepler

Sekmedeki sayı, karar bekleyen talep ve doğrulanmamış devamsızlık toplamıdır.

**İzin ve takas**

1. **Bekleyenler** listesinde talebin altındaki **Etkisini gör ve karar ver**'e bas.
2. Karar vermeden önce planın nasıl değişeceği görünür: etkilenen vardiya, "Önce 2/2 → Sonra 1/2" gibi kişi sayısı, görevlilerin haftalık saat değişimi ve varsa sorunlar.
3. **Gerekçe** yaz. Gerekçe zorunludur ve görevli bu metni görür.
4. **Onayla** veya **Reddet**'e bas.

Sorun varsa (görevli artık o vardiyada değil, saat sınırı aşılıyor gibi) **Onayla** kapalıdır, yalnızca reddedilebilir. Onaydan sonra planda eksik kaldıysa **Haftalık plana git ve yedek ata** düğmesi çıkar. Talep bu arada başka bir yönetici tarafından karara bağlandıysa uyarı çıkar ve liste yenilenir.

**Devamsızlık**

1. **Devamsızlık** sekmesinde bildirilen vardiyalar ve doğrulanınca kaç kişilik eksik oluşacağı yazar.
2. **Devamsızlığı doğrula**'ya bas ve onayla. Görevli vardiyadan çıkar, plan yeni sürüme geçer.
3. Eksiği kapatmak için **Haftalık plan → Yayımlanan → Yedek ata** yolunu kullan.

### Çalışanlar

- Liste, görevlilerin kodunu, rolünü, yapabildiği görevleri ve döngü başlangıcını gösterir. Pasif çalışan gri görünür.
- **Yeni çalışan:** kod, ad soyad, ilk parola (en az 8 karakter), rol, görevler ve döngü başlangıcı. Aynı kod ikinci kez kaydedilemez.
- Bir çalışana dokununca düzenleme açılır: ad, aktif/pasif, görevler ve döngü başlangıcı. Altta o haftanın müsaitliği ve onaylı izinleri görünür. Müsaitlik girilmemişse uyarı çıkar.

### Saat kuralları ve görevler

**Çalışanlar** ekranındaki **Saat kuralları → Düzenle** ile açılır.

- **Dönem başlangıcı ve bitişi:** bitiş günü döneme dahil değildir.
- **Haftalık hedef:** dönem hedefi "tam hafta sayısı × haftalık hedef" olarak hesaplanır ve kaydedince yazılır (4 hafta × 45 saat = 180 saat).
- **Haftalık üst sınır:** atamayı engeller. Sınır 48 ise 48 saat kabul edilir, 49 engellenir. Boş bırakılırsa sınır yoktur. Haftalık hedef üst sınırdan büyük girilemez.
- **Görevler:** kod ve ad yazıp **Görev ekle** ile yeni görev tanımlanır.

## Sık görülen uyarılar

| Uyarı | Anlamı | Ne yapmalı |
| --- | --- | --- |
| Giriş yapılamadı | Kod veya parola yanlış | Bilgileri kontrol et |
| Bu aralık daha önce girdiğin bir müsaitlikle çakışıyor | Aynı saatler zaten girilmiş | Var olan aralığı sil veya farklı saat seç |
| Bu tarihler için zaten bekleyen bir izin talebin var / Bu takas zaten bekliyor | Aynı talep karar bekliyor | Yöneticinin kararını bekle |
| Gerekçe yazmadan karar verilemez | Gerekçe alanı boş | Görevlinin göreceği kısa bir gerekçe yaz |
| Planda eksik var | Yayımlanacak planda boş yer var | Kişi ata veya eksiklerle yayımla |
| Taslak eski sürüme dayanıyor | Taslak hazırlanırken plan değişti | Taslağı güncel plandan yeniden oluştur |
| Atanamaz (aday listesinde) | Kurallardan biri engelliyor | Nedeni oku, başka aday seç |

## Örnek senaryo (sunum için)

1. `Y001` ile gir. **Haftalık plan → Taslak → Döngüye göre önerili taslak oluştur**.
2. Eksik bir görevde **Kişi ata**: uygun adayları ve atanamayanların nedenini göster, birini ata.
3. **Planı yayımla** → eksik uyarısı → **Eksiklerle yayımla**.
4. Çıkış yap, `G001` ile gir. **Vardiyalarım**'da yeni vardiyaları ve bildirimi göster. **Taleplerim → İzin iste** ile bir gün izin iste.
5. Çıkış yap, `Y001` ile gir. **Talepler**'de izni aç: "Önce 2/2 → Sonra 1/2" önizlemesini göster, gerekçe yazıp onayla.
6. **Haftalık plan → Yayımlanan**'da açılan eksiğe **Yedek ata**: eksik kapanır, sürüm artar.
7. `G001` ile tekrar gir: **Taleplerim**'de kararı ve gerekçeyi göster.

Örnek hesapların hepsinin parolası `Parola123!`.
