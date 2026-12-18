# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci numarası: G221210078  
- Ad soyad: Batuhan Çevirgen
- Ders grubu: 2A
- GitHub: https://github.com/batuhancevirgen/veteriner-klinik-randevu-sistemi

## Proje Tanıtımı

Hayvan sahipleri evcil hayvanlarını kaydeder, aşı ve muayene geçmişlerini inceler, hizmet ve tarih seçerek uygun veteriner hekimlerden randevu alır. Üye, onay bekleyen randevusunun saatini değiştirebilir veya randevuyu iptal edebilir.

Hekimler kendi programlarını ve haftalık çalışma saatlerini görür. Yönetici veya ilgili hekim randevu taleplerini onaylar ya da reddeder. Muayene süresi dolduğunda ilgili hekim muayene notunu kaydeder. Yönetici günlük programı, hekimleri, hizmetleri, çalışma saatlerini ve aşı kayıtlarını yönetir.

## Yetkiler ve randevu akışı

| Rol | İşlemler |
| --- | --- |
| Ziyaretçi | Hizmet arama, ücretleri, hekimleri ve çalışma saatlerini inceleme |
| Üye | Kendi hayvanlarını yönetme, aşı ve muayene geçmişini inceleme, randevu alma, bekleyen randevuyu değiştirme veya iptal etme |
| Veteriner | Kendi randevularını onaylama veya reddetme, tamamlanan muayeneye not girme |
| Admin | Klinik, hekim, uzmanlık, hizmet, çalışma saati ve aşı kayıtlarını yönetme, günlük programı izleme, talepleri değerlendirme |

Randevu araması bugün dahil 14 günü kapsar. Başlangıç saatleri 15 dakikalık aralıklarla sunulur. Hizmetin tamamı hem kliniğin hem hekimin çalışma aralığına sığmalıdır. Kayıt sırasında sahiplik ve çakışma tekrar kontrol edilir. Randevu alındığı andaki ücret ve süre saklanır. İptal edilen kayıt geçmişte görünür ve saati yeniden açılır.

## Uygulama ekranları

![Ana sayfa ve hizmet ücretleri](docs/ekranlar/ana-sayfa.webp)

<details>
<summary>Hizmetler ve veteriner hekimler</summary>

![Hizmete göre hekim filtreleme](docs/ekranlar/hekimler.webp)

</details>

<details>
<summary>Üye paneli, aşı takibi ve muayene geçmişi</summary>

![Üyenin evcil hayvanları ve yaklaşan randevuları](docs/ekranlar/uye-paneli.webp)

![Atlas’ın aşı geçmişi ve sonraki dozları](docs/ekranlar/asi-gecmisi.webp)

![Randevu durumları ve muayene notları](docs/ekranlar/randevu-gecmisi.webp)

</details>

<details>
<summary>Randevu alma • Pamuk için diş temizliği ve saat seçimi</summary>

![Randevu arama formu](docs/ekranlar/randevu-arama.webp)

![Pamuk için uygun hekim ve saatler](docs/ekranlar/uygun-hekim.webp)

![Emre Yalçın için 21 başlangıç saati](docs/ekranlar/saat-secimi.webp)

</details>

<details>
<summary>Hekim ve yönetici panelleri</summary>

![Hekimin randevu kararları ve haftalık mesaisi](docs/ekranlar/hekim-paneli.webp)

![Yönetim panelinde günlük program ve bekleyen talepler](docs/ekranlar/admin-paneli.webp)

</details>

<details>
<summary>Pati Asistan • Hayvan seçimi ve yerel sorgular</summary>

![Pati Asistan ve isteğe bağlı Gemini seçeneği](docs/ekranlar/pati-asistan.webp)

![Pati Asistan yardım menüsü ve yerel sorgu](docs/ekranlar/pati-yardim.webp)

</details>

## Windows üzerinde yerel kurulum

.NET 10 SDK, SQL Server Express LocalDB ve EF Core 10 komut satırı aracı gerekir. Daha yeni bir SDK kullanılıyorsa ASP.NET Core 10 çalışma zamanı da kurulu olmalıdır. PowerShell'de depo kökünden başlayın.

```powershell
dotnet --list-sdks
dotnet ef --version
```

EF aracı kurulu değilse `dotnet tool install --global dotnet-ef --version 10.0.13` komutunu çalıştırın. Sonra aşağıdaki komutlarla önce ön koşulları kontrol edin, ardından uygulamayı başlatın.

```powershell
.\YerelBaslat.ps1 -Kontrol
.\YerelBaslat.ps1
```

Başlatıcı, Windows kimlik doğrulamasıyla `(localdb)\MSSQLLocalDB` üzerindeki `VeterinerKlinikSunum` veritabanını kullanır. Migration'ları uygular ve yönetici parolasını gizli olarak ister. Yerel değerlendirmede ödev yönergesindeki parolayı girin. Yönetici adresi `g221210078@sakarya.edu.tr` olarak ayarlanır. Mevcut bir hesabın parolası değiştirilmez. Ayarlar yalnızca o çalıştırma için geçerlidir. Sonraki açılışlarda aynı betiği kullanın.

Uygulama [https://localhost:7159](https://localhost:7159) adresinde açılır. Yeni veritabanında klinik verileri boş gelir. Yöneticiyle hizmet ve çalışma saati ekleyin. Hekim için kayıtlı bir hesap kullanarak hekim profilini oluşturun, hizmet atayın ve müsaitlik tanımlayın. Ayrı bir üye hesabıyla e-posta onayını tamamlayın, hayvan ekleyin ve uygun saat arayın.

### Mevcut SQL Server ile çalıştırma

Visual Studio üzerinden çalıştırırken kendi SQL Server bağlantınızı `ConnectionStrings:DefaultConnection` ile tanımlayın. Geliştirme ortamında `AdminHesabi:Eposta` ve `AdminHesabi:Parola` ayarları gereklidir. Bunları Visual Studio'da proje menüsündeki **Kullanıcı Gizli Dizilerini Yönet** bölümünde saklayın. İlk çalıştırmadan önce proje dizininde `dotnet ef database update` çalıştırın. Bağlantı parolalarını ve API anahtarlarını depoya eklemeyin.

## Pati Asistan

Pati, üye panelinde aşı ve muayene kayıtlarını gösterir, boş saat arar ve randevuyu kullanıcı onayından sonra kaydeder. Yönetim panelinde günlük program, durumlara göre randevu sayıları ve klinik bilgileri sorgulanabilir. Örneğin “Bugün kaç randevu bekliyor?” yalnızca bugünkü talepleri getirir. Tarih belirtilmediğinde bekleyen talepler tüm günleri kapsar.

Gemini 3.1 Flash-Lite isteğe bağlıdır. Etkinleştirmek için `Gemini:ApiKey` değerini kullanıcı gizli dizilerine ekleyin ve uygulamayı yeniden başlatın. Kullanıcı onay kutusunu seçtiğinde yazılı soruların sınıflandırılması için Google'a metin gönderilebilir. Kişisel veya hassas bilgi girmeyin. Kısayollar ve model yanıt vermediğinde devreye giren kurallar yerel çalışır. Gemini yalnızca işlem türünü belirler. Uygulama kayıtları kendi servislerinden alır ve kullanıcının rolüne göre erişim denetimi yapar.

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
| `hekimleri_listele` | Parametre yok | Yetkili roller için hekim adı, uzmanlık ve hizmet listesi |
| `klinik_bilgileri` | Parametre yok | Yetkili roller için hizmet süreleri, ücretler ve haftalık çalışma saatleri |
| `hayvan_bilgileri` | `hayvanId`, `muayeneler` (varsayılan `false`) | Üyenin kendi hayvanının profilini veya `true` seçilirse tamamlanan muayenelerini getirir. |

Tarih biçimi `yyyy-MM-dd`, saat biçimi `HH:mm` şeklindedir. Test sırasında oturum açan üyeye ait hayvan kimliği ve güncel bir tarih kullanılmalıdır. Randevu oluşturma çağrısı veritabanına kayıt ekler.

### MCP istemcisiyle deneme

Geliştirme ortamında bir üye hesabıyla giriş yapıp [MCP test ekranını](https://localhost:7159/McpTest) açın. İstemci mevcut tarayıcı oturumuyla sunucudan araç listesini okur. Kendi hayvanınızı seçerek aşı takvimini sorgulayın. Ardından bir hekim, hizmet ve tarih seçerek uygun saatleri alın. Kayıt testinde boş bir saati seçip onaylayın. Üye panelinde aynı tarih ve saatte bekleyen tek bir randevu görünmelidir.

### MCP test sonucu

Üye oturumunda `tools/list` çağrısı altı araç döndürdü. Test istemcisinde Atlas için iki sorgu ve bir kayıt işlemi yapıldı.

| Araç | Girdi | Sonuç |
| --- | --- | --- |
| `asi_takvimi` | Atlas (3) | Sonraki dozlar kuduz için 6 Ocak 2027, karma için 10 Ocak 2027 olarak listelendi. |
| `uygun_saatler` | Aşı uygulaması (3), Derya Aksoy (5), 19 Aralık 2026 | 09:30 ile 16:15 arasında 28 başlangıç saati döndü. |
| `randevu_olustur` | Atlas, aynı hizmet ve hekim, 19 Aralık 2026 saat 09:30 | Üye onayından sonra sunucu 49 numaralı randevuyu `Bekliyor` durumunda oluşturdu. |

Üyenin onayı kayıt isteğini gönderir. Hekim veya yönetici talebi değerlendirdiğinde randevunun durumu değişir.

![49 numaralı randevunun başarılı kayıt yanıtı](docs/ekranlar/mcp-randevu-olustur.webp)

<details>
<summary>Araç listesi, aşı takvimi, uygun saatler ve kayıt onayı</summary>

![MCP istemcisinde altı aracın listelenmesi](docs/ekranlar/mcp-araclar.webp)

![Atlas için aşı takvimi yanıtı](docs/ekranlar/mcp-asi-takvimi.webp)

![Derya Aksoy için uygun saatler](docs/ekranlar/mcp-uygun-saatler.webp)

![Randevu kaydı öncesinde kullanıcı onayı](docs/ekranlar/mcp-onay.webp)

</details>
