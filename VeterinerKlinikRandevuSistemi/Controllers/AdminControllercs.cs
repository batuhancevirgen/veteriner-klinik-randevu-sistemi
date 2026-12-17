using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext context) : Controller
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Pati()
    {
        ViewBag.PatiHizmetler = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            await Services.PatiSorgular.Hizmetler(context).Select(h => new { h.Id, h.Ad }).ToListAsync(), "Id", "Ad");
        return PartialView("_Pati");
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PatiOzet(DateOnly? tarih)
    {
        var gun = tarih?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        if (!ModelState.IsValid || gun == DateTime.MinValue || gun == DateTime.MaxValue.Date)
            return BadRequest();
        var sayilar = await GunKayitlari(gun)
            .GroupBy(r => r.Durum)
            .Select(g => new { Durum = g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(g => g.Durum, g => g.Sayi);
        int Sayi(RandevuDurumu durum) => sayilar.GetValueOrDefault(durum);
        return Json(new
        {
            randevu = sayilar.Where(x => !ProgramDisi.Contains(x.Key)).Sum(x => x.Value),
            gunBekleyen = Sayi(RandevuDurumu.Bekliyor),
            onaylanan = Sayi(RandevuDurumu.Onaylandi),
            tamamlanan = Sayi(RandevuDurumu.Tamamlandi),
            iptaller = Sayi(RandevuDurumu.IptalEdildi),
            retler = Sayi(RandevuDurumu.Reddedildi),
            bekleyen = await BekleyenSayisi(),
            hekim = await context.VeterinerHekimler.CountAsync(),
            hayvan = await context.EvcilHayvanlar.CountAsync()
        });
    }

    private Task<int> BekleyenSayisi() =>
        context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);

    private static readonly RandevuDurumu[] ProgramDisi =
        [RandevuDurumu.IptalEdildi, RandevuDurumu.Reddedildi];

    private IQueryable<Randevu> GunlukRandevular(DateTime gun) =>
        GunKayitlari(gun).Where(r => !ProgramDisi.Contains(r.Durum));

    private IQueryable<Randevu> GunKayitlari(DateTime gun)
    {
        var son = gun.AddDays(1);
        return context.Randevular.Where(r => r.BaslangicZamani >= gun && r.BaslangicZamani < son);
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? tarih)
    {
        var gun = tarih?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
        if (!ModelState.IsValid || gun == DateTime.MinValue || gun == DateTime.MaxValue.Date)
            return BadRequest("Geçerli bir gün seç.");

        var program = await (
            from r in GunlukRandevular(gun)
            join hayvan in context.EvcilHayvanlar on r.EvcilHayvanId equals hayvan.Id
            join hekim in context.VeterinerHekimler on r.VeterinerHekimId equals hekim.Id
            join hizmet in context.Hizmetler on r.HizmetId equals hizmet.Id
            orderby r.BaslangicZamani, hekim.HekimAdSoyad
            select new RandevuOnaySatiri(r.Id, hayvan.HayvanAd, hekim.HekimAdSoyad,
                hizmet.Ad, r.BaslangicZamani, r.Durum)
        ).ToListAsync();

        return View(new AdminPaneli(gun,
            await BekleyenSayisi(),
            await context.VeterinerHekimler.CountAsync(),
            await context.EvcilHayvanlar.CountAsync(), program));
    }
}
