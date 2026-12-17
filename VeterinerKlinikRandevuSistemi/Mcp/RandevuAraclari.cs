using System.ComponentModel;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinikRandevuSistemi.Mcp;

[McpServerToolType]
public static class RandevuAraclari
{
    [McpServerTool(Name = "hekimleri_listele")]
    [Description("Klinik hekimlerinin adlarını, uzmanlıklarını ve verdikleri hizmetleri listeler.")]
    public static Task<List<KlinikHekimKart>> HekimleriListele(ApplicationDbContext context)
        => HekimRehberi.ListeleAsync(context);

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hekim, hizmet ve tarih için boş randevu başlangıç saatlerini getirir.")]
    public static async Task<string[]> UygunSaatler(
        ApplicationDbContext context,
        RandevuUygunlukServisi uygunlukServisi,
        [Description("Veteriner hekimin kimliği")] int hekimId,
        [Description("Klinik hizmetinin kimliği")] int hizmetId,
        [Description("Randevu tarihi, yyyy-MM-dd biçiminde")] string tarih)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun)
            || gun < bugun || gun >= bugun.AddDays(14))
        {
            throw new ArgumentException(
                "Bugün dahil önümüzdeki 14 gün içinde bir tarih gir.");
        }

        var eslesme = await context.HekimHizmetler
            .AsNoTracking()
            .Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x =>
                x.VeterinerHekimId == hekimId && x.HizmetId == hizmetId);

        if (eslesme?.Hizmet is null)
        {
            throw new ArgumentException("Bu hekim seçilen hizmeti vermiyor.");
        }

        var uygunGunler = await uygunlukServisi.UygunGunleriGetirAsync(
            hekimId, eslesme.Hizmet.MuayeneSure, tarih: gun);

        return uygunGunler.TryGetValue(gun, out var saatler)
            ? saatler.Select(s => s.ToString("HH:mm", CultureInfo.InvariantCulture)).ToArray()
            : [];
    }
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Üyenin kendi evcil hayvanı için Bekliyor durumunda bir randevu kaydeder.")]
    public static async Task<object> RandevuOlustur(
    IHttpContextAccessor httpContextAccessor,
    RandevuKayitServisi randevuKayitServisi,
    [Description("Üyeye ait evcil hayvanın kimliği")] int hayvanId,
    [Description("Klinik hizmetinin kimliği")] int hizmetId,
    [Description("Veteriner hekimin kimliği")] int hekimId,
    [Description("Randevu tarihi, yyyy-MM-dd biçiminde")] string tarih,
    [Description("Başlangıç saati, HH:mm biçiminde")] string saat)
    {
        var kullanici = httpContextAccessor.HttpContext?.User;
        var uyeId = kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (kullanici?.IsInRole("Üye") != true || string.IsNullOrEmpty(uyeId))
        {
            throw new InvalidOperationException("Bu araç için üye oturumu gerekli.");
        }

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var secilenTarih) ||
            !TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var secilenSaat))
        {
            throw new ArgumentException(
                "Tarihi yyyy-MM-dd, saati HH:mm biçiminde gir.");
        }

        var sonuc = await randevuKayitServisi.KaydetAsync(
            uyeId, hayvanId, hizmetId, hekimId, secilenTarih, secilenSaat);

        if (sonuc.RandevuId is not int yeniRandevuId)
        {
            return new
            {
                basarili = false,
                mesaj = sonuc.Hata ?? "Randevu oluşturulamadı."
            };
        }

        return new
        {
            basarili = true,
            randevuId = yeniRandevuId,
            durum = "Bekliyor"
        };
    }
}