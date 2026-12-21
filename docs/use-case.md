# Use-case diyagramı

ShiftPlan'ın iki aktörü vardır: **Görevli** ve **Yönetici**. İkisi de **Kullanıcı**'dır; giriş yapma ve bildirimleri görme ortaktır. Diyagram GitHub'da Mermaid ile çizilir.

```mermaid
flowchart LR
    kullanici(["Kullanıcı"])
    gorevli(["Görevli"])
    yonetici(["Yönetici"])
    gorevli -. "bir tür" .-> kullanici
    yonetici -. "bir tür" .-> kullanici

    subgraph sistem["ShiftPlan"]
        direction TB
        UC01(["UC01 Giriş yap"])
        UC02(["UC02 Bildirimleri gör"])

        UC03(["UC03 Kendi vardiyalarını gör"])
        UC04(["UC04 Müsaitlik gir"])
        UC05(["UC05 İzin iste"])
        UC06(["UC06 Takas öner"])
        UC07(["UC07 Devamsızlık bildir"])
        UC08(["UC08 Taleplerini izle"])

        UC09(["UC09 Çalışan ve görev tanımla"])
        UC10(["UC10 Saat kurallarını ayarla"])
        UC11(["UC11 Haftalık taslak hazırla"])
        UC12(["UC12 Vardiyaya kişi ata"])
        UC13(["UC13 Planı yayımla"])
        UC14(["UC14 Talebe karar ver"])
        UC15(["UC15 Devamsızlığı doğrula"])
        UC16(["UC16 Yedek ata"])

        UC17(["UC17 Aday listesini gör"])
        UC18(["UC18 Kararın etkisini önizle"])
        UC19(["UC19 Atama kurallarını denetle"])
        UC20(["UC20 Döngüye göre öneri al"])
    end

    kullanici --- UC01
    kullanici --- UC02

    gorevli --- UC03
    gorevli --- UC04
    gorevli --- UC05
    gorevli --- UC06
    gorevli --- UC07
    gorevli --- UC08

    yonetici --- UC09
    yonetici --- UC10
    yonetici --- UC11
    yonetici --- UC12
    yonetici --- UC13
    yonetici --- UC14
    yonetici --- UC15
    yonetici --- UC16

    UC12 -. "«include»" .-> UC17
    UC16 -. "«include»" .-> UC17
    UC17 -. "«include»" .-> UC19
    UC14 -. "«include»" .-> UC18
    UC20 -. "«extend»" .-> UC11
    UC15 -. "«extend»" .-> UC16
```

`«include»`: her seferinde çalışan alt adım. Kişi atarken aday listesi, aday listesinde de atama kuralları her zaman çalışır.
`«extend»`: isteğe bağlı ek adım. Taslak döngü önerisiyle de hazırlanabilir. Doğrulanan devamsızlık açık oluşturursa yedek atamaya geçilir.

## Kullanım durumları

| Kod | Kullanım durumu | Aktör | Kısa akış | Ekran | SRS |
| --- | --- | --- | --- | --- | --- |
| UC01 | Giriş yap | Kullanıcı | Kod ve parola girer, rolüne göre ana sayfaya gider | Giriş | FR-01, NFR-01 |
| UC02 | Bildirimleri gör | Kullanıcı | Yayım, karar ve devamsızlık bildirimlerini okur | Bildirimler | FR-22 |
| UC03 | Kendi vardiyalarını gör | Görevli | Haftayı seçer, vardiyalarını ve plan değişikliklerini görür | Vardiyalarım | FR-13, NFR-05 |
| UC04 | Müsaitlik gir | Görevli | Uygun olduğu aralıkları ekler veya siler | Müsaitlik | FR-03 |
| UC05 | İzin iste | Görevli | Başlangıç ve bitiş verir, talep "Beklemede" açılır | Taleplerim → İzin iste | FR-15 |
| UC06 | Takas öner | Görevli | Kendi vardiyasını ve başka görevlinin vardiyasını seçer | Takas | FR-16 |
| UC07 | Devamsızlık bildir | Görevli | Gelemeyeceği vardiyayı seçer, onaylar | Takas → Gelemeyeceğim | FR-18 |
| UC08 | Taleplerini izle | Görevli | Durumu, kararı ve gerekçeyi görür | Taleplerim | FR-15, FR-19 |
| UC09 | Çalışan ve görev tanımla | Yönetici | Çalışan açar, görev yetkinliklerini ve döngü başlangıcını seçer, yeni görev ekler | Çalışanlar | FR-02, FR-06 |
| UC10 | Saat kurallarını ayarla | Yönetici | Dönem, haftalık hedef ve üst sınırı girer | Saat kuralları | FR-07 |
| UC11 | Haftalık taslak hazırla | Yönetici | Taslak açar, vardiya ekler, düzenler, siler | Haftalık plan → Taslak | FR-04, FR-05 |
| UC12 | Vardiyaya kişi ata | Yönetici | Eksik görev için adaylardan birini seçer veya atamayı kaldırır | Haftalık plan → Kişi ata | FR-08, FR-09 |
| UC13 | Planı yayımla | Yönetici | Eksikleri görür, gerekirse onaylayıp yayımlar | Haftalık plan | FR-12 |
| UC14 | Talebe karar ver | Yönetici | Etkiyi görür, gerekçe yazar, onaylar veya reddeder | Talepler | FR-17, FR-19, FR-20 |
| UC15 | Devamsızlığı doğrula | Yönetici | Bildirilen devamsızlığı doğrular, açık oluşur | Talepler → Devamsızlık | FR-18 |
| UC16 | Yedek ata | Yönetici | Yayımlanmış plandaki açığa uygun kişiyi atar | Haftalık plan → Yayımlanan | FR-14 |
| UC17 | Aday listesini gör | Sistem (UC12, UC16 içinde) | Uygun adayları saat ve gece sayısıyla sıralar | Kişi ata | FR-10 |
| UC18 | Kararın etkisini önizle | Sistem (UC14 içinde) | "Önce 2/2 → Sonra 1/2" ve saat değişimini hesaplar | Etkisini gör | FR-17 |
| UC19 | Atama kurallarını denetle | Sistem (UC17 içinde) | Çakışma, müsaitlik, yetkinlik, izin ve saat sınırını denetler, nedeni yazar | Atanamayanlar | FR-08 |
| UC20 | Döngüye göre öneri al | Sistem (UC11'i genişletir) | İki gün çalışma, iki gün tatil düzenine göre atama önerir | Döngüye göre önerili taslak | FR-06 |

Tamamlama vardiyası önerisinin (FR-11) sunucu ucu hazırdır, istemcide henüz ekranı yoktur. Yazdırılabilir çizelge (FR-21) ek işlevdir ve ilk sürümde yapılmadı.
