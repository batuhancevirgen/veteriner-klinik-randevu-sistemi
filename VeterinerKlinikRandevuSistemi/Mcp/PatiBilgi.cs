using System.ComponentModel;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.Mcp;

[McpServerToolType]
public static class PatiBilgi
{
    [McpServerTool(Name = "klinik_bilgileri")]
    [Description("Kliniğin hizmetlerini, sürelerini, ücretlerini ve haftalık çalışma saatlerini getirir.")]
    public static async Task<object> KlinikBilgileri(ApplicationDbContext context)
    {
        var hizmetler = await PatiSorgular.Hizmetler(context)
            .Select(h => new { h.Ad, h.MuayeneSure, h.Ucret }).ToListAsync();
        var saatler = await PatiSorgular.Saatler(context)
            .Select(s => new { gun = (int)s.Gun, s.AcilisSaat, s.KapanisSaat }).ToListAsync();
        return new { hizmetler, saatler };
    }

    [McpServerTool(Name = "hayvan_bilgileri")]
    [Description("Üyenin seçtiği kendi hayvanının profilini veya tamamlanmış muayenelerini getirir.")]
    public static async Task<object> HayvanBilgileri(ApplicationDbContext context,
        IHttpContextAccessor erisim, int hayvanId, bool muayeneler = false)
    {
        var kullanici = erisim.HttpContext?.User;
        var uye = kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullanici?.IsInRole("Üye") != true || string.IsNullOrWhiteSpace(uye))
            throw new InvalidOperationException("Üye oturumu gerekli.");

        var hayvan = await PatiSorgular.Hayvanlar(context, uye)
            .Where(h => h.Id == hayvanId)
            .Select(h => new { h.HayvanAd, h.HayvanTur, h.HayvanIrk, h.HayvanKg, h.HayvanDogumTarih })
            .SingleOrDefaultAsync();
        if (hayvan == null) throw new InvalidOperationException("Hayvan bulunamadı.");
        if (!muayeneler) return hayvan;

        var kayitlar = await PatiSorgular.Gecmis(context, uye)
            .Where(r => r.EvcilHayvanId == hayvanId &&
                r.Durum == Models.RandevuDurumu.Tamamlandi)
            .OrderByDescending(r => r.BaslangicZamani).ThenByDescending(r => r.Id)
            .Select(r => new { r.BaslangicZamani, r.MuayeneNotu }).ToListAsync();
        return new { kayitlar };
    }
}
