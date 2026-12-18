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
    public async Task<IActionResult> Index(string sekme = "program")
    {
        if (User.IsInRole("Admin"))
            return await YoneticiListesi();

        var kimlik = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(kimlik))
            return Forbid();

        var hekim = await context.VeterinerHekimler.AsNoTracking()
            .FirstOrDefaultAsync(h => h.KullaniciId == kimlik);
        if (hekim == null)
            return Forbid();

        var simdi = DateTime.Now;
        var bugun = simdi.Date;
        var yarin = bugun.AddDays(1);
        var tumu = context.Randevular.AsNoTracking().Where(r => r.VeterinerHekimId == hekim.Id);
        var aktif = tumu.Where(r => r.Durum == RandevuDurumu.Bekliyor ||
            r.Durum == RandevuDurumu.Onaylandi);
        var gunluk = aktif.Where(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin);
        var bekleyen = aktif.Where(r => r.Durum == RandevuDurumu.Bekliyor);
        var notBekleyen = aktif.Where(r => r.Durum == RandevuDurumu.Onaylandi &&
            r.BaslangicZamani.AddMinutes(r.SureDk) <= simdi);
        var liste = sekme switch
        {
            "bugun" => gunluk,
            "bekleyen" => bekleyen,
            "notlar" => notBekleyen,
            "gecmis" => tumu.Where(r => r.Durum == RandevuDurumu.Tamamlandi ||
                r.Durum == RandevuDurumu.IptalEdildi || r.Durum == RandevuDurumu.Reddedildi),
            _ => aktif
        };

        var sorgu = from r in liste
                    join h in context.EvcilHayvanlar on r.EvcilHayvanId equals h.Id
                    join hizmet in context.Hizmetler on r.HizmetId equals hizmet.Id
                    select new { r, h, hizmet.Ad };
        var sirali = sekme == "gecmis"
            ? sorgu.OrderByDescending(x => x.r.BaslangicZamani)
            : sorgu.OrderBy(x => x.r.BaslangicZamani);
        var kayitlar = await sirali.Select(x => new HekimRandevusu(
            x.r.Id, x.h.HayvanAd, x.h.HayvanTur, x.h.HayvanIrk, x.h.HayvanKg,
            x.Ad, x.r.BaslangicZamani, x.r.SureDk, x.r.Durum, x.r.MuayeneNotu)).ToListAsync();

        var mesai = await context.HekimMusaitlikler.AsNoTracking()
            .Where(m => m.VeterinerHekimId == hekim.Id)
            .OrderBy(m => m.BaslangicSaat).ToListAsync();

        return View("Hekim", new HekimPaneli(hekim.HekimAdSoyad, simdi, sekme,
            await gunluk.CountAsync(), await bekleyen.CountAsync(), await notBekleyen.CountAsync(),
            mesai, kayitlar));
    }

    private async Task<IActionResult> YoneticiListesi()
    {
        var randevular = await (
            from randevu in ErisilebilirRandevular()
            join hayvan in context.EvcilHayvanlar
                on randevu.EvcilHayvanId equals hayvan.Id
            join hekim in context.VeterinerHekimler
                on randevu.VeterinerHekimId equals hekim.Id
            join hizmet in context.Hizmetler
                on randevu.HizmetId equals hizmet.Id
            where randevu.Durum == RandevuDurumu.Bekliyor
            orderby randevu.BaslangicZamani
            select new RandevuOnaySatiri(
                randevu.Id, hayvan.HayvanAd, hekim.HekimAdSoyad,
                hizmet.Ad, randevu.BaslangicZamani, randevu.Durum)
        ).ToListAsync();

        return View("Index", randevular);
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
            .Where(r => r.Id == id && r.Durum == RandevuDurumu.Bekliyor &&
                        (!onayla.Value || r.BaslangicZamani > DateTime.Now))
            .ExecuteUpdateAsync(guncelle => guncelle
                .SetProperty(r => r.Durum, yeniDurum));

        if (etkilenenSatir == 1)
        {
            TempData["RandevuMesaji"] = onayla.Value ? "Randevu onaylandı." : "Randevu reddedildi.";
        }
        else
        {
            TempData["RandevuMesaji"] =
                "İşlem yapılamadı. Randevu işlenmiş olabilir veya erişim iznin yok. Başlangıç saati geçen talepler onaylanamaz.";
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