using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.Mcp;

[McpServerToolType]
public static class AsiAraclari
{
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Üyenin kendi evcil hayvanının aşı geçmişini ve sonraki doz tarihlerini getirir.")]
    public static async Task<AsiTakvimiSonucu> AsiTakvimi(
        IHttpContextAccessor httpContextAccessor,
        AsiTakvimiServisi asiTakvimiServisi,
        [Description("Evcil hayvanın kimliği")] int hayvanId)
    {
        var kullanici = httpContextAccessor.HttpContext?.User;
        var uyeId = kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (kullanici?.IsInRole("Üye") != true || string.IsNullOrEmpty(uyeId))
        {
            throw new InvalidOperationException("Bu araç için üye oturumu gerekli.");
        }

        var takvim = await asiTakvimiServisi.GetirAsync(uyeId, hayvanId);

        return takvim ?? throw new InvalidOperationException("Evcil hayvan bulunamadı.");
    }
}