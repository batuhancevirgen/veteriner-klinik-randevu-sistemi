using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[ApiController]
[Route("api/randevular")]
[Authorize(Roles = "Üye,Admin,Veteriner")]
public class RandevuApiController(
    ApplicationDbContext context,
    RandevuUygunlukServisi uygunlukServisi) : ControllerBase
{
    [HttpGet("uygun-saatler")]
    public async Task<ActionResult<List<UygunHekimDto>>> UygunSaatler(
        [FromQuery] int hizmetId, [FromQuery] DateOnly? tarih)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (hizmetId <= 0 || tarih is not DateOnly secilenTarih ||
            secilenTarih < bugun || secilenTarih >= bugun.AddDays(14))
        {
            return BadRequest(new
            {
                mesaj = "Geçerli bir hizmet kimliği ve önümüzdeki 14 gün içinde bir tarih gir."
            });
        }

        var hizmet = await context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet is null)
        {
            return NotFound(new { mesaj = "Hizmet bulunamadı." });
        }

        var hekimler = await (
            from eslesme in context.HekimHizmetler
            join hekim in context.VeterinerHekimler
                on eslesme.VeterinerHekimId equals hekim.Id
            where eslesme.HizmetId == hizmetId
            orderby hekim.HekimAdSoyad
            select new { hekim.Id, hekim.HekimAdSoyad }
        ).ToListAsync();

        var sonuc = new List<UygunHekimDto>();

        foreach (var hekim in hekimler)
        {
            var uygunGunler = await uygunlukServisi.UygunGunleriGetirAsync(
                hekim.Id, hizmet.MuayeneSure, tarih: secilenTarih);

            if (uygunGunler.TryGetValue(secilenTarih, out var saatler))
            {
                sonuc.Add(new UygunHekimDto(
                    hekim.Id,
                    hekim.HekimAdSoyad,
                    saatler.Select(saat =>
                        saat.ToString("HH:mm", CultureInfo.InvariantCulture)).ToList()));
            }
        }

        return Ok(sonuc);
    }
}