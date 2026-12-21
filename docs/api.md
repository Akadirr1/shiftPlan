# API sözleşmesi

Frontend ve backend bu dosyaya göre aynı anda yazılır. Değişiklik gerekiyorsa önce bu dosyayı değiştiren küçük bir PR açılır.

## Genel kurallar

- Sunucu 5080 portunda çalışır, kök adres `/api`: `http://<bilgisayarın ağ adresi>:5080/api`. Gövdeler JSON, alan adları camelCase.
- Giriş dışındaki her istekte `Authorization: Bearer <token>` başlığı bulunur.
- Vardiya, izin ve müsaitlik saatleri yereldir ve saat dilimi taşımaz: `2026-12-21T20:00:00`.
- İşlem zamanları (`createdAt`, `decidedAt`, `publishedAt`, `expiresAt`) UTC'dir: `2026-12-20T09:15:00Z`.
- `weekStart` her zaman pazartesidir: `2026-12-21`. Pazartesi değilse 400 döner.
- `shiftKey` bir vardiyanın sürümler arasında değişmeyen kimliğidir. `id` ise yalnızca o sürüme aittir.

| Alan | Değerler |
| --- | --- |
| `role` | `Manager`, `Employee` |
| `shiftType` | `Day`, `Night` |
| `requestType` | `Leave`, `Swap` |
| `requestStatus` | `Pending`, `Approved`, `Rejected` |
| `absenceStatus` | `Reported`, `Verified` |

### Hata gövdesi

```json
{
  "code": "RULE_VIOLATION",
  "message": "Atama yapılamadı.",
  "fields": { "employeeId": "Çalışanın bu saatte başka vardiyası var." },
  "reasons": [
    { "code": "OVERLAP", "message": "21.12 20.00 vardiyasıyla çakışıyor." }
  ]
}
```

`fields` ve `reasons` yalnızca gerektiğinde dolar, diğer durumda boş gelir.

| Durum | Ne zaman | `code` |
| --- | --- | --- |
| 400 | Eksik veya geçersiz girdi | `VALIDATION` |
| 401 | Token yok, süresi dolmuş veya giriş hatalı | `UNAUTHORIZED`, `INVALID_CREDENTIALS` |
| 403 | Rol veya kayıt sahipliği uygun değil | `FORBIDDEN` |
| 404 | Kayıt yok | `NOT_FOUND` |
| 409 | Kural engeli veya güncel olmayan kayıt | Aşağıda, ilgili uçta |
| 500 | Beklenmeyen hata | `INTERNAL` |

Engel nedenleri (`reasons[].code`): `OVERLAP`, `NOT_AVAILABLE`, `NO_AVAILABILITY_RECORD`, `MISSING_SKILL`, `ON_LEAVE`, `WEEKLY_LIMIT`, `ABSENT` (o saatlerde doğrulanmış devamsızlığı var).

---

## 1. Giriş

### POST /api/auth/login — herkes

İstek:

```json
{ "code": "G001", "password": "ornek-parola" }
```

Cevap 200:

```json
{
  "token": "eyJhbGciOi...",
  "expiresAt": "2026-12-20T17:15:00Z",
  "user": { "id": 7, "code": "G001", "fullName": "Deniz Kaya", "role": "Employee" }
}
```

Hatalı kod veya parolada aynı cevap döner: 401 `INVALID_CREDENTIALS`.

### GET /api/me — giriş yapmış kullanıcı

```json
{ "id": 7, "code": "G001", "fullName": "Deniz Kaya", "role": "Employee", "duties": ["A"] }
```

---

## 2. Çalışan ekranları

### GET /api/me/schedule?weekStart=2026-12-21 — çalışan

```json
{
  "weekStart": "2026-12-21",
  "version": 3,
  "publishedAt": "2026-12-20T09:15:00Z",
  "shifts": [
    {
      "shiftKey": "5f0c7a52-0c51-4c1e-9a7e-2f4a4d0a9b11",
      "start": "2026-12-21T20:00:00",
      "end": "2026-12-22T08:00:00",
      "shiftType": "Night",
      "duty": "A"
    }
  ],
  "changes": [
    {
      "kind": "Removed",
      "start": "2026-12-23T08:00:00",
      "end": "2026-12-23T20:00:00",
      "shiftType": "Day",
      "duty": "A"
    }
  ]
}
```

Hafta yayımlanmadıysa `version` ve `publishedAt` `null`, listeler boş gelir. `changes` bir önceki sürüme göre farktır, `kind` değeri `Added` veya `Removed` olur.

### GET /api/me/availability?from=2026-12-21&to=2026-12-28 — çalışan

```json
[
  { "id": 41, "start": "2026-12-21T08:00:00", "end": "2026-12-21T20:00:00" }
]
```

### POST /api/me/availability — çalışan

```json
{ "start": "2026-12-22T08:00:00", "end": "2026-12-22T20:00:00" }
```

Cevap 201: oluşan kayıt, GET ile aynı biçimde. Ters aralık 400. Var olan kayıtla çakışırsa 409 `AVAILABILITY_OVERLAP`.

### DELETE /api/me/availability/{id} — çalışan

Cevap 204. Başkasının kaydı 404 döner.

### POST /api/requests/leave — çalışan

```json
{ "start": "2026-12-24T00:00:00", "end": "2026-12-25T00:00:00" }
```

Cevap 201: aşağıdaki talep kaydı. Aynı aralıkta bekleyen talep varsa 409 `DUPLICATE_REQUEST`.

### GET /api/weeks/{weekStart}/swap-options — çalışan

Yayımlanmış haftada takas önerilebilecek diğer çalışan vardiyaları.

```json
[
  {
    "shiftKey": "a1f2b9b0-52b8-4b39-9f3b-9d8b5e1f7c20",
    "employeeId": 9,
    "employeeCode": "G003",
    "start": "2026-12-24T08:00:00",
    "end": "2026-12-24T20:00:00",
    "shiftType": "Day",
    "duty": "A"
  }
]
```

### POST /api/requests/swap — çalışan

```json
{
  "weekStart": "2026-12-21",
  "myShiftKey": "5f0c7a52-0c51-4c1e-9a7e-2f4a4d0a9b11",
  "otherEmployeeId": 9,
  "otherShiftKey": "a1f2b9b0-52b8-4b39-9f3b-9d8b5e1f7c20"
}
```

Cevap 201: talep kaydı. Vardiya isteği yapan kişiye ait değilse 403. Aynı takas zaten bekliyorsa 409 `DUPLICATE_REQUEST`.

### GET /api/me/requests — çalışan

En yeni talep önce gelir. Talep kaydı:

```json
[
  {
    "id": 18,
    "requestType": "Leave",
    "status": "Rejected",
    "createdAt": "2026-12-20T10:02:00Z",
    "start": "2026-12-24T00:00:00",
    "end": "2026-12-25T00:00:00",
    "swap": null,
    "decision": { "decidedAt": "2026-12-20T11:30:00Z", "reason": "O gün yedek bulunamadı." }
  },
  {
    "id": 19,
    "requestType": "Swap",
    "status": "Pending",
    "createdAt": "2026-12-20T12:00:00Z",
    "start": null,
    "end": null,
    "swap": {
      "weekStart": "2026-12-21",
      "myShift": { "shiftKey": "5f0c7a52-0c51-4c1e-9a7e-2f4a4d0a9b11", "start": "2026-12-21T20:00:00", "end": "2026-12-22T08:00:00", "shiftType": "Night", "duty": "A" },
      "otherEmployeeCode": "G003",
      "otherShift": { "shiftKey": "a1f2b9b0-52b8-4b39-9f3b-9d8b5e1f7c20", "start": "2026-12-24T08:00:00", "end": "2026-12-24T20:00:00", "shiftType": "Day", "duty": "A" }
    },
    "decision": null
  }
]
```

### POST /api/absences — çalışan

```json
{ "weekStart": "2026-12-21", "shiftKey": "5f0c7a52-0c51-4c1e-9a7e-2f4a4d0a9b11" }
```

Cevap 201:

```json
{ "id": 5, "status": "Reported", "reportedAt": "2026-12-21T06:10:00Z" }
```

Aynı vardiya için ikinci bildirim 409 `DUPLICATE_REQUEST`.

### GET /api/me/notifications — giriş yapmış kullanıcı

```json
[
  {
    "id": 73,
    "kind": "SchedulePublished",
    "message": "21 Aralık haftasının planı yayımlandı.",
    "createdAt": "2026-12-20T09:15:00Z",
    "isRead": false
  }
]
```

`kind`: `SchedulePublished`, `RequestDecided`, `AbsenceVerified`. Yayımlanmış plan bir kararla değişince vardiyası değişen çalışana da `SchedulePublished` gelir. İstemci listeyi 30 saniyede bir yeniler.

### POST /api/me/notifications/{id}/read — giriş yapmış kullanıcı

Gövde yok. Cevap 204.

---

## 3. Çalışan, görev ve kural yönetimi (yönetici)

### GET /api/employees

```json
[
  {
    "id": 7,
    "code": "G001",
    "fullName": "Deniz Kaya",
    "role": "Employee",
    "isActive": true,
    "duties": ["A"],
    "cycleStart": "2026-12-20"
  }
]
```

### POST /api/employees

```json
{
  "code": "G010",
  "fullName": "Ece Yıldız",
  "password": "ilk-parola",
  "role": "Employee",
  "duties": ["A", "B"],
  "cycleStart": "2026-12-20"
}
```

Cevap 201: çalışan kaydı, parola dönmez. Aynı kod varsa 409 `CODE_EXISTS`. Parola en az 8 karakterdir. `cycleStart` boş olabilir.

### PUT /api/employees/{id}

```json
{ "fullName": "Ece Yıldız", "isActive": true, "duties": ["B"], "cycleStart": "2026-12-20" }
```

Cevap 200: güncel çalışan kaydı.

### GET /api/employees/{id}/availability?from=2026-12-21&to=2026-12-28

```json
{
  "availability": [ { "id": 41, "start": "2026-12-21T08:00:00", "end": "2026-12-21T20:00:00" } ],
  "approvedLeaves": [ { "start": "2026-12-24T00:00:00", "end": "2026-12-25T00:00:00" } ]
}
```

### GET /api/duties, POST /api/duties

```json
{ "code": "A", "name": "Giriş kontrol" }
```

GET bu kayıtların listesini döner. POST cevabı 201, aynı kod 409 `CODE_EXISTS`.

### GET /api/planning-rules, PUT /api/planning-rules

İkisi de aynı gövdeyi kullanır. `weeklyMaxHours` boş olabilir.

```json
{
  "periodStart": "2026-12-14",
  "periodEnd": "2027-01-11",
  "weeklyTargetHours": 45,
  "weeklyMaxHours": 48
}
```

`periodEnd` hariçtir.

---

## 4. Haftalık plan (yönetici)

### GET /api/weeks/{weekStart}/draft

```json
{
  "weekStart": "2026-12-21",
  "status": "Draft",
  "version": null,
  "basedOnVersion": 2,
  "isStale": false,
  "publishedAt": null,
  "totalOpen": 1,
  "shifts": [
    {
      "id": 310,
      "shiftKey": "5f0c7a52-0c51-4c1e-9a7e-2f4a4d0a9b11",
      "start": "2026-12-21T20:00:00",
      "end": "2026-12-22T08:00:00",
      "shiftType": "Night",
      "requirements": [
        {
          "duty": "A",
          "required": 2,
          "assigned": 1,
          "open": 1,
          "assignments": [
            { "id": 902, "employeeId": 7, "employeeCode": "G001", "fullName": "Deniz Kaya" }
          ]
        }
      ]
    }
  ]
}
```

Taslak yoksa 404. `isStale`, taslak oluşturulduktan sonra yeni bir sürüm yayımlandıysa `true` olur.

### POST /api/weeks/{weekStart}/draft

```json
{ "suggestFromCycle": true }
```

Yayımlanmış sürüm varsa ondan, yoksa boş taslak oluşturur. `suggestFromCycle` çalışanların iki gün çalışma, iki gün tatil döngüsüne göre atama önerir. Haftanın ilk taslağıysa vardiyalar önce bir önceki haftanın yayımlanmış planından atamasız kopyalanır, o da yoksa taslak boş kalır. Müsaitliği girilmemiş veya döngü başlangıcı seçilmemiş çalışan önerilmez. Cevap 201: GET taslak gövdesi. Güncel bir taslak zaten varsa 409 `DRAFT_EXISTS`. Eski sürümden türeyen taslak yenisiyle değiştirilir.

### POST /api/weeks/{weekStart}/shifts

```json
{
  "start": "2026-12-21T20:00:00",
  "end": "2026-12-22T08:00:00",
  "shiftType": "Night",
  "requirements": [ { "duty": "A", "required": 2 }, { "duty": "B", "required": 1 } ]
}
```

Cevap 201: vardiya kaydı. Ters aralık, sıfır veya kesirli `required` ve bilinmeyen görev 400 döner.

### PUT /api/shifts/{id}, DELETE /api/shifts/{id}

PUT gövdesi POST ile aynıdır ve 200 ile vardiya kaydını döner. DELETE 204 döner. Yalnızca taslaktaki vardiya değişir, yayımlanmış vardiya 409 `NOT_DRAFT` döner.

### GET /api/shifts/{id}/candidates?duty=A

Taslak ve yayımlanmış vardiyada çalışır. Adaylar sıralı gelir.

```json
{
  "candidates": [
    {
      "employeeId": 9,
      "employeeCode": "G003",
      "fullName": "Mert Aksoy",
      "plannedHours": 120,
      "targetHours": 180,
      "remainingHours": 60,
      "nightShifts": 3
    }
  ],
  "excluded": [
    {
      "employeeId": 11,
      "employeeCode": "G005",
      "fullName": "Selin Demir",
      "reasons": [ { "code": "MISSING_SKILL", "message": "A görevine yetkin değil." } ]
    }
  ]
}
```

### POST /api/shifts/{id}/assignments

```json
{ "employeeId": 9, "duty": "A" }
```

Cevap 201: `{ "id": 903, "employeeId": 9, "employeeCode": "G003", "fullName": "Mert Aksoy" }`. Kural engeli 409 `RULE_VIOLATION` ve `reasons`. Görev doluysa 409 `REQUIREMENT_FULL`. Yayımlanmış vardiya 409 `NOT_DRAFT`.

### DELETE /api/assignments/{id}

Cevap 204. Yalnızca taslakta çalışır.

### GET /api/employees/{id}/completion-suggestions?weekStart=2026-12-21

```json
{
  "plannedHours": 168,
  "targetHours": 180,
  "missingHours": 12,
  "suggestions": [
    {
      "shiftId": 316,
      "start": "2026-12-25T08:00:00",
      "end": "2026-12-25T20:00:00",
      "shiftType": "Day",
      "duty": "A",
      "position": "After",
      "expectedHours": 180,
      "reason": "Önceki vardiya gece olduğu için gündüz önerildi."
    }
  ]
}
```

`position`: çalışma bloğunun önü `Before`, sonu `After`. Uygun gün yoksa `suggestions` boş gelir. Haftanın taslağı yoksa da boş gelir, saatler son yayımlanan plana göre hesaplanır. En uygun öneri üsttedir. Seçilen öneri normal atama ucuyla kaydedilir.

### POST /api/weeks/{weekStart}/publish

```json
{ "acknowledgeGaps": false }
```

Cevap 200: `{ "version": 3, "publishedAt": "2026-12-20T09:15:00Z" }`. Açık varken onay yoksa 409 `GAPS_NOT_ACKNOWLEDGED`. Eski sürümden türeyen taslakta 409 `STALE_DRAFT`.

### GET /api/weeks/{weekStart}/published

Taslakla aynı gövde. `status` `Published`, `version` ve `publishedAt` dolu gelir. Yazdırma ekranı bu ucu kullanır.

### GET /api/weeks/{weekStart}/versions

```json
[ { "version": 3, "publishedAt": "2026-12-20T09:15:00Z", "publishedBy": "Y001" } ]
```

### POST /api/weeks/{weekStart}/backup

Yayımlanmış plandaki açığa yedek atar ve yeni sürüm oluşturur.

```json
{ "shiftKey": "5f0c7a52-0c51-4c1e-9a7e-2f4a4d0a9b11", "duty": "A", "employeeId": 9 }
```

Cevap 200: `{ "version": 5, "remainingOpen": 0 }`. `remainingOpen` o görevde kalan açıktır. Kural engeli 409 `RULE_VIOLATION`. Görevde açık yoksa 409 `REQUIREMENT_FULL`. Plan bu sırada başka bir değişiklikle yeni sürüme geçtiyse 409 `STALE_VERSION`.

---

## 5. Talep ve devamsızlık kararı (yönetici)

### GET /api/requests?status=Pending

`status` verilmezse tümü gelir.

```json
[
  {
    "id": 18,
    "version": 1,
    "requestType": "Leave",
    "status": "Pending",
    "createdAt": "2026-12-20T10:02:00Z",
    "employeeId": 7,
    "employeeCode": "G001",
    "fullName": "Deniz Kaya",
    "start": "2026-12-24T00:00:00",
    "end": "2026-12-25T00:00:00",
    "swap": null,
    "decision": null
  }
]
```

`swap` ve `decision` çalışan tarafındaki biçimle aynıdır. `decision` burada `decidedBy` alanını da içerir.

### GET /api/requests/{id}/preview

```json
{
  "requestVersion": 1,
  "canApprove": true,
  "affectedShifts": [
    {
      "shiftKey": "c0b6d1de-3f0e-4c52-8a0f-6a3f5b7a1e90",
      "start": "2026-12-24T08:00:00",
      "end": "2026-12-24T20:00:00",
      "duty": "A",
      "required": 2,
      "assignedBefore": 2,
      "assignedAfter": 1
    }
  ],
  "hours": [ { "employeeCode": "G001", "before": 48, "after": 36 } ],
  "issues": []
}
```

`issues` elemanı: `{ "employeeCode": "G003", "code": "ON_LEAVE", "message": "24 Aralık için onaylı izni var." }`. `issues` doluysa `canApprove` `false` olur. Engel nedenlerine ek olarak takasta `NOT_ASSIGNED` (kişi güncel planda o vardiyada değil) ve `INACTIVE_EMPLOYEE` (çalışan pasif) gelebilir. Karara bağlanmış talepte 409 `ALREADY_DECIDED`.

### POST /api/requests/{id}/approve, POST /api/requests/{id}/reject

```json
{ "version": 1, "reason": "Yedek ayarlandı." }
```

`approve` cevabı 200:

```json
{
  "status": "Approved",
  "newVersions": [ { "weekStart": "2026-12-21", "version": 4 } ],
  "openShifts": [ { "shiftKey": "c0b6d1de-3f0e-4c52-8a0f-6a3f5b7a1e90", "duty": "A", "open": 1 } ]
}
```

`reject` aynı gövdeyi `status: "Rejected"` ve boş listelerle döner. Boş gerekçe 400. Talep karara bağlanmışsa 409 `ALREADY_DECIDED`. Plan artık uygun değilse 409 `RULE_VIOLATION` ve `reasons`. Talep veya plan bu sırada değiştiyse 409 `STALE_VERSION`.

### GET /api/absences?status=Reported

```json
[
  {
    "id": 5,
    "version": 1,
    "status": "Reported",
    "reportedAt": "2026-12-21T06:10:00Z",
    "employeeId": 7,
    "employeeCode": "G001",
    "fullName": "Deniz Kaya",
    "weekStart": "2026-12-21",
    "shiftKey": "5f0c7a52-0c51-4c1e-9a7e-2f4a4d0a9b11",
    "start": "2026-12-21T20:00:00",
    "end": "2026-12-22T08:00:00",
    "duty": "A",
    "openIfVerified": 1
  }
]
```

### POST /api/absences/{id}/verify

```json
{ "version": 1 }
```

Cevap 200: `{ "status": "Verified", "newVersions": [...], "openShifts": [...] }`. Biçim talep onayıyla aynıdır. İkinci doğrulama 409 `ALREADY_DECIDED`. Bildirim veya plan bu sırada değiştiyse 409 `STALE_VERSION`. Kişi o vardiyadan daha önce çıkmışsa plan değişmez, `newVersions` ve `openShifts` boş gelir.
