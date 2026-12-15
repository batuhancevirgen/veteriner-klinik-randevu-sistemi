# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci numarası: G221210078  
- Ad soyad: Batuhan Çevirgen
- Ders grubu: 2A
- GitHub: https://github.com/batuhancevirgen/veteriner-klinik-randevu-sistemi

## Proje Tanıtımı

Bu uygulama, bir veteriner kliniğinde randevuları ve evcil hayvanların aşı ve muayene kayıtlarını tek bir yerden takip etmek için geliştirilecektir. 
Hayvan sahipleri, sisteme giriş yaptıklarında evcil hayvanlarını ve yaklaşan randevularını aynı ekranda görebilecek, aşı geçmişlerini inceleyebilecek ve uygun bir veteriner hekimden randevu alabilecektir.
Yeni randevular ve saati değiştirilen bekleyen randevular, ilgili veteriner hekimin veya yöneticinin onayına sunulacaktır.
Hayvan sahipleri, yapay zekâ asistanı üzerinden evcil hayvanlarının bir sonraki aşı tarihini de sorgulayabilecektir.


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

## MCP Araç Çağrısı Örneği

Tarayıcı tabanlı MCP test istemcisiyle `uygun_saatler` aracı çağrıldı.
İstekte veteriner hekim kimliği `2`, hizmet kimliği `1` ve tarih
`2026-12-21` olarak gönderildi. Sunucu uygun randevu saatlerini döndürdü.

![MCP uygun_saatler çağrısı ve dönen saatler](docs/mcp-uygun-saatler.PNG)
