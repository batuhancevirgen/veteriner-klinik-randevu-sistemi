using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin,Veteriner")]
public class RandevuYonetimiController(ApplicationDbContext context) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var simdi = DateTime.Now;
        var muayeneYapabilir = User.IsInRole("Veteriner") && !User.IsInRole("Admin");
        var randevular = await (
            from randevu in ErisilebilirRandevular()
            join hayvan in context.EvcilHayvanlar
                on randevu.EvcilHayvanId equals hayvan.Id
            join hekim in context.VeterinerHekimler
                on randevu.VeterinerHekimId equals hekim.Id
            join hizmet in context.Hizmetler
                on randevu.HizmetId equals hizmet.Id
            where randevu.Durum == RandevuDurumu.Bekliyor
                || (muayeneYapabilir
                    && randevu.Durum == RandevuDurumu.Onaylandi
                    && randevu.BaslangicZamani.AddMinutes(randevu.SureDk) <= simdi)
            orderby randevu.BaslangicZamani
            select new RandevuOnaySatiri(
                randevu.Id, hayvan.HayvanAd, hekim.HekimAdSoyad,
                hizmet.Ad, randevu.BaslangicZamani, randevu.Durum)
        ).ToListAsync();

        return View(randevular);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KararVer(int id, bool? onayla)
    {
        if (!ModelState.IsValid || onayla is null)
        {
            return BadRequest();
        }

        var yeniDurum = onayla.Value
            ? RandevuDurumu.Onaylandi
            : RandevuDurumu.Reddedildi;

        var etkilenenSatir = await ErisilebilirRandevular()
            .Where(r => r.Id == id && r.Durum == RandevuDurumu.Bekliyor)
            .ExecuteUpdateAsync(guncelle => guncelle
                .SetProperty(r => r.Durum, yeniDurum));

        if (etkilenenSatir == 0)
        {
            TempData["RandevuMesaji"] =
                "Bu randevu zaten işlenmiş veya bu randevuya erişimin yok.";
        }

        return RedirectToAction(nameof(Index));
    }

    private IQueryable<Randevu> ErisilebilirRandevular()
    {
        if (User.IsInRole("Admin"))
        {
            return context.Randevular;
        }

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(kullaniciId))
        {
            return context.Randevular.Where(r => false);
        }

        return context.Randevular.Where(r => context.VeterinerHekimler.Any(h =>
            h.Id == r.VeterinerHekimId && h.KullaniciId == kullaniciId));
    }
    [HttpPost]
    [Authorize(Roles = "Veteriner")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneyiTamamla(int id, string? muayeneNotu)
    {
        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(kullaniciId))
        {
            return Forbid();
        }

        var not = muayeneNotu?.Trim();

        if (string.IsNullOrEmpty(not) || not.Length > 1000)
        {
            TempData["RandevuMesaji"] = "Muayene notu 1 ile 1000 karakter arasında olmalı.";
            return RedirectToAction(nameof(Index));
        }

        var simdi = DateTime.Now;

        var etkilenenSatir = await context.Randevular
            .Where(r => r.Id == id
                && r.Durum == RandevuDurumu.Onaylandi
                && r.BaslangicZamani.AddMinutes(r.SureDk) <= simdi
                && context.VeterinerHekimler.Any(h =>
                    h.Id == r.VeterinerHekimId && h.KullaniciId == kullaniciId))
            .ExecuteUpdateAsync(guncelle => guncelle
                .SetProperty(r => r.MuayeneNotu, not)
                .SetProperty(r => r.Durum, RandevuDurumu.Tamamlandi));

        TempData["RandevuMesaji"] = etkilenenSatir == 1
            ? "Muayene tamamlandı ve not kaydedildi."
            : "Bu randevu tamamlanamadı.";

        return RedirectToAction(nameof(Index));
    }
}