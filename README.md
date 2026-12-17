# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci numarası: G221210078  
- Ad soyad: Batuhan Çevirgen
- Ders grubu: 2A
- GitHub: https://github.com/batuhancevirgen/veteriner-klinik-randevu-sistemi

## Proje Tanıtımı

Hayvan sahipleri evcil hayvanlarını kaydeder, aşı ve muayene geçmişlerini inceler, hizmet ve tarih seçerek uygun veteriner hekimlerden randevu alır. Üye, onay bekleyen randevusunun saatini değiştirebilir veya randevuyu iptal edebilir.

Hekimler kendi programlarını ve haftalık çalışma saatlerini görür. Yönetici veya ilgili hekim randevu taleplerini onaylar ya da reddeder. Muayene süresi dolduğunda ilgili hekim muayene notunu kaydeder. Yönetici günlük programı, hekimleri, hizmetleri, çalışma saatlerini ve aşı kayıtlarını yönetir.

Üye oturumu açıldığında Pati Asistan, Türkçe anahtar kelimeler ve hazır seçeneklerle aşı tarihlerini, yaklaşan randevuları ve uygun saatleri sorgular. Harici asistanlar aşağıdaki MCP sunucusu üzerinden uygulamanın servislerini çağırabilir.

## Veritabanı ER Diyagramı

![Klinik tabloları ve aralarındaki ilişkiler](docs/veritabani-er.svg)

Diyagram klinik tablolarını ve bunların `AspNetUsers` ile ilişkisini gösterir. Her çizginin çatal ucu çok olan tarafı (sıfır veya daha fazla kaydı) gösterir. `HekimHizmetler` ve `HekimlikUzmanlikAlanlari` çoktan çoğa ilişkileri iki sütunlu birincil anahtarla kurar.

Düz çizgiler migration’da tanımlı yabancı anahtarlardır. Kesikli çizgiler, uygulamanın `Randevular` tablosundaki kimlikler üzerinden kurduğu mantıksal ilişkilerdir; mevcut migration’da bu üç alan için yabancı anahtar kısıtı tanımlı değildir. `KlinikCalismaSaatler` ayrı bir tablodur.

[Diyagram kaynağı](docs/veritabani-er.dot) · Yeniden üretmek için: `dot -Tsvg docs/veritabani-er.dot -o docs/veritabani-er.svg`.

## REST API

`GET /api/randevular/uygun-saatler` ucu, seçilen hizmet ve tarih için uygun veteriner hekimleri ve boş randevu başlangıç saatlerini döndürür. İstek, oturum açmış bir kullanıcı tarafından gönderilir.

### Örnek istek

```http
GET /api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-21
```

### Örnek yanıt

Örnekte saat listesi kısaltılmıştır.

```json
[
  {
    "hekimId": 2,
    "hekimAdi": "Batu",
    "saatler": ["09:00", "09:15", "09:30", "10:30"]
  }
]
```

Geçerli bir sorguda boş saat yoksa `200 OK` ile `[]` döner. Geçersiz tarih veya hizmet kimliği için `400 Bad Request`, veritabanında bulunmayan pozitif hizmet kimliği için `404 Not Found` döner.

## MCP sunucusu

HTTP üzerinden çalışan `/mcp` uç noktası oturum gerektirir. İstemci `initialize` ve `notifications/initialized` adımlarından sonra `tools/list` ile araçları keşfeder ve `tools/call` ile çağırır.

| Araç | Parametreler | İşlev ve yetki |
| --- | --- | --- |
| `uygun_saatler` | `hekimId`, `hizmetId`, `tarih` | Üye, veteriner ve yönetici seçilen hekimin boş başlangıç saatlerini sorgulayabilir. Tarih bugünden itibaren 14 günlük aralıkta olmalıdır. |
| `asi_takvimi` | `hayvanId` | Üye kendi hayvanının aşı adlarını, uygulama tarihlerini ve kayıtlı sonraki doz tarihlerini görür. |
| `randevu_olustur` | `hayvanId`, `hizmetId`, `hekimId`, `tarih`, `saat` | Üye kendi hayvanı için bekleyen bir randevu oluşturur. Başarılı işlemde randevu kimliği ve durum, çakışmada hata açıklaması döner. |

Tarih biçimi `yyyy-MM-dd`, saat biçimi `HH:mm` şeklindedir. Test sırasında oturum açan üyeye ait hayvan kimliği ve güncel bir tarih kullanılmalıdır. Randevu oluşturma çağrısı veritabanına kayıt ekler.

### MCP araç çağrısı örneği

Tarayıcı tabanlı MCP test istemcisiyle `uygun_saatler` aracı çağrıldı.
İstekte veteriner hekim kimliği `2`, hizmet kimliği `1` ve tarih
`2026-12-21` olarak gönderildi. Sunucu uygun randevu saatlerini döndürdü.

![MCP uygun_saatler çağrısı ve dönen saatler](docs/mcp-uygun-saatler.PNG)
