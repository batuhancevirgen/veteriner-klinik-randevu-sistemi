using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinikRandevuSistemi.Services;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Üye")]
public class UyeController(ApplicationDbContext context, RandevuUygunlukServisi uygunlukServisi, AsiTakvimiServisi asiTakvimiServisi, RandevuKayitServisi randevuKayitServisi) : Controller
{
    public Task<IActionResult> Index() => PaneliGetirAsync(false);

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> Pati() => PaneliGetirAsync(true);

    private async Task<IActionResult> PaneliGetirAsync(bool asistan)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        var uyeyeAitHayvanlar = PatiSorgular.Hayvanlar(context, uyeId);

        var simdi = DateTime.Now;

        var yaklasanRandevular =
            from randevu in context.Randevular
            join hayvan in uyeyeAitHayvanlar on randevu.EvcilHayvanId equals hayvan.Id
            join hekim in context.VeterinerHekimler on randevu.VeterinerHekimId equals hekim.Id
            join hizmet in context.Hizmetler on randevu.HizmetId equals hizmet.Id
            where randevu.BaslangicZamani >= simdi
                && (randevu.Durum == RandevuDurumu.Bekliyor
                    || randevu.Durum == RandevuDurumu.Onaylandi)
            orderby randevu.BaslangicZamani
            select new UyeRandevuOzeti(
                randevu.Id, randevu.EvcilHayvanId, randevu.HizmetId,
                randevu.VeterinerHekimId, hayvan.HayvanAd,
                hekim.HekimAdSoyad, hizmet.Ad, randevu.SureDk, randevu.Ucret,
                randevu.BaslangicZamani, randevu.Durum);

        var model = new UyePaneliViewModel
        {
            SonrakiAsilar = asistan ? [] : await asiTakvimiServisi.SonrakiAsilarAsync(uyeId, DateOnly.FromDateTime(simdi)),
            Hayvanlar = await uyeyeAitHayvanlar.OrderBy(h => h.HayvanAd).ToListAsync(),
            YaklasanRandevular = await yaklasanRandevular.ToListAsync()
        };

        if (!asistan)
            return View(model);

        ViewBag.PatiHizmetler = new SelectList(await context.Hizmetler
            .AsNoTracking().OrderBy(h => h.Ad).Select(h => new { h.Id, h.Ad }).ToListAsync(), "Id", "Ad");
        return PartialView("_Pati", model);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AsiTakvimi(int id)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(uyeId))
            return Forbid();

        var takvim = await asiTakvimiServisi.GetirAsync(uyeId, id);
        if (takvim is null)
            return NotFound();

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var dozlar = AsiTakvimiServisi.YaklasanDozlar(takvim.Kayitlar, bugun)
            .Select(k => new { ad = k.AsiAdi, tarih = k.BirdahakiDozTarih?.ToString("dd.MM.yyyy") });
        return Json(dozlar);
    }
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("HayvanAd,HayvanTur,HayvanIrk,HayvanDogumTarih,HayvanKg")]
    EvcilHayvan hayvan)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(hayvan.HayvanAd))
            ModelState.AddModelError(nameof(hayvan.HayvanAd), "Hayvan adı zorunludur.");

        if (string.IsNullOrWhiteSpace(hayvan.HayvanTur))
            ModelState.AddModelError(nameof(hayvan.HayvanTur), "Tür zorunludur.");

        if (string.IsNullOrWhiteSpace(hayvan.HayvanIrk))
            ModelState.AddModelError(nameof(hayvan.HayvanIrk), "Irk zorunludur.");

        if (hayvan.HayvanDogumTarih == default ||
            hayvan.HayvanDogumTarih.Date > DateTime.Today)
            ModelState.AddModelError(nameof(hayvan.HayvanDogumTarih), "Geçerli bir doğum tarihi gir.");

        if (hayvan.HayvanKg <= 0)
            ModelState.AddModelError(nameof(hayvan.HayvanKg), "Kilo sıfırdan büyük olmalıdır.");

        if (!ModelState.IsValid)
        {
            return View(hayvan);
        }

        hayvan.SahipID = uyeId;
        context.EvcilHayvanlar.Add(hayvan);
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
    private void HayvaniDogrula(EvcilHayvan hayvan)
    {
        if (string.IsNullOrWhiteSpace(hayvan.HayvanAd))
            ModelState.AddModelError(nameof(hayvan.HayvanAd), "Hayvan adı zorunludur.");

        if (string.IsNullOrWhiteSpace(hayvan.HayvanTur))
            ModelState.AddModelError(nameof(hayvan.HayvanTur), "Tür zorunludur.");

        if (string.IsNullOrWhiteSpace(hayvan.HayvanIrk))
            ModelState.AddModelError(nameof(hayvan.HayvanIrk), "Irk zorunludur.");

        if (hayvan.HayvanDogumTarih == default ||
            hayvan.HayvanDogumTarih.Date > DateTime.Today)
            ModelState.AddModelError(nameof(hayvan.HayvanDogumTarih), "Geçerli bir doğum tarihi gir.");

        if (hayvan.HayvanKg <= 0)
            ModelState.AddModelError(nameof(hayvan.HayvanKg), "Kilo sıfırdan büyük olmalıdır.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
            return Forbid();

        var hayvan = await context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipID == uyeId);

        if (hayvan is null)
            return NotFound();

        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("HayvanAd,HayvanTur,HayvanIrk,HayvanDogumTarih,HayvanKg")]
    EvcilHayvan form)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
            return Forbid();

        var hayvan = await context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipID == uyeId);

        if (hayvan is null)
            return NotFound();

        HayvaniDogrula(form);

        if (!ModelState.IsValid)
            return View(hayvan);

        hayvan.HayvanAd = form.HayvanAd.Trim();
        hayvan.HayvanTur = form.HayvanTur.Trim();
        hayvan.HayvanIrk = form.HayvanIrk.Trim();
        hayvan.HayvanDogumTarih = form.HayvanDogumTarih.Date;
        hayvan.HayvanKg = form.HayvanKg;

        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
            return Forbid();

        var hayvan = await context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipID == uyeId);

        if (hayvan is null)
            return NotFound();

        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
            return Forbid();

        var hayvan = await context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipID == uyeId);

        if (hayvan is null)
            return NotFound();

        var randevusuVar = await context.Randevular
            .AnyAsync(r => r.EvcilHayvanId == id);

        var asiKaydiVar = await context.AsiKayitlar
            .AnyAsync(a => a.EvcilHayvanId == id);

        if (randevusuVar || asiKaydiVar)
        {
            ModelState.AddModelError(
                string.Empty, "Aşı veya randevu kaydı bulunan hayvan silinemez.");

            return View("Delete", hayvan);
        }

        context.EvcilHayvanlar.Remove(hayvan);
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> AsiGecmisi(int id)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        var takvim = await asiTakvimiServisi.GetirAsync(uyeId, id);

        if (takvim is null)
        {
            return NotFound();
        }

        ViewData["HayvanAdi"] = takvim.HayvanAdi;
        return View(takvim.Kayitlar);
    }

    [HttpGet]
    public async Task<IActionResult> RandevuAl(int? hayvanId, int? hizmetId)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        var hayvanlar = await context.EvcilHayvanlar
            .AsNoTracking()
            .Where(hayvan => hayvan.SahipID == uyeId)
            .OrderBy(hayvan => hayvan.HayvanAd)
            .ToListAsync();

        var hizmetler = await context.Hizmetler
            .AsNoTracking()
            .OrderBy(hizmet => hizmet.Ad)
            .ToListAsync();

        if (hayvanId.HasValue && !hayvanlar.Any(hayvan => hayvan.Id == hayvanId.Value))
        {
            return NotFound();
        }

        if (hizmetId.HasValue && !hizmetler.Any(hizmet => hizmet.Id == hizmetId.Value))
        {
            return NotFound();
        }

        ViewBag.HayvanSecenekleri = new SelectList(hayvanlar, "Id", "HayvanAd", hayvanId);
        ViewBag.HizmetSecenekleri = new SelectList(hizmetler, "Id", "Ad", hizmetId);
        ViewBag.HekimlerSorgulandi = hayvanId.HasValue && hizmetId.HasValue;

        var hekimler = new List<VeterinerHekim>();

        if (hayvanId.HasValue && hizmetId.HasValue)
        {
            hekimler = await context.VeterinerHekimler
                .AsNoTracking()
                .Where(hekim => context.HekimHizmetler.Any(eslesme =>
                    eslesme.VeterinerHekimId == hekim.Id &&
                    eslesme.HizmetId == hizmetId.Value))
                .OrderBy(hekim => hekim.HekimAdSoyad)
                .ToListAsync();
        }

        return View(hekimler);
    }
    [HttpGet]
    public async Task<IActionResult> RandevuSaatiSec(
     int hayvanId, int hizmetId, int hekimId, int? randevuId = null)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        var hayvan = await context.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipID == uyeId);

        if (hayvan is null)
        {
            return NotFound();
        }

        Randevu? mevcutRandevu = null;

        if (randevuId is int id)
        {
            mevcutRandevu = await BekleyenRandevuyuBul(id, hayvanId, hizmetId, hekimId);

            if (mevcutRandevu is null)
            {
                return NotFound();
            }
        }

        var eslesme = await context.HekimHizmetler
            .AsNoTracking()
            .Include(x => x.VeterinerHekim)
            .Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x =>
                x.VeterinerHekimId == hekimId && x.HizmetId == hizmetId);

        if (eslesme?.VeterinerHekim is null || eslesme.Hizmet is null)
        {
            return NotFound();
        }

        ViewData["HayvanId"] = hayvan.Id;
        ViewData["HayvanAdi"] = hayvan.HayvanAd;
        ViewData["RandevuId"] = mevcutRandevu?.Id;

        var hizmetSuresi = mevcutRandevu?.SureDk ?? eslesme.Hizmet.MuayeneSure;

        ViewData["UygunGunler"] = await uygunlukServisi.UygunGunleriGetirAsync(
            hekimId, hizmetSuresi, randevuId);
        return View(eslesme);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RandevuSaatiSec(
        int hayvanId, int hizmetId, int hekimId,
        DateOnly? tarih, TimeOnly? saat, int? randevuId = null)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        IActionResult SaatSecimineDon(string mesaj)
        {
            TempData["RandevuHatasi"] = mesaj;

            return RedirectToAction(nameof(RandevuSaatiSec),
                new { hayvanId, hizmetId, hekimId, randevuId });
        }

        if (!ModelState.IsValid || tarih is not DateOnly secilenTarih ||
            saat is not TimeOnly secilenSaat)
        {
            return SaatSecimineDon("Geçerli bir tarih ve saat seç.");
        }

        var sonuc = await randevuKayitServisi.KaydetAsync(
            uyeId, hayvanId, hizmetId, hekimId,
            secilenTarih, secilenSaat, randevuId);

        if (sonuc.Bulunamadi)
        {
            return NotFound();
        }

        if (sonuc.Hata is string hata)
        {
            return SaatSecimineDon(hata);
        }

        return RedirectToAction(nameof(Index));
    }

    private Task<Randevu?> BekleyenRandevuyuBul(
        int randevuId, int hayvanId, int hizmetId, int hekimId)
    {
        var simdi = DateTime.Now;

        return context.Randevular.FirstOrDefaultAsync(randevu =>
            randevu.Id == randevuId &&
            randevu.EvcilHayvanId == hayvanId &&
            randevu.HizmetId == hizmetId &&
            randevu.VeterinerHekimId == hekimId &&
            randevu.Durum == RandevuDurumu.Bekliyor &&
            randevu.BaslangicZamani > simdi);
    }

    [HttpGet]
    public async Task<IActionResult> RandevuGecmisi()
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        var gecmis = await (
            from randevu in PatiSorgular.Gecmis(context, uyeId)
            join hayvan in context.EvcilHayvanlar on randevu.EvcilHayvanId equals hayvan.Id
            orderby randevu.BaslangicZamani descending
            select new UyeRandevuGecmisiSatiri(
                hayvan.HayvanAd,
                randevu.BaslangicZamani,
                randevu.Durum,
                randevu.MuayeneNotu)
        ).ToListAsync();

        return View(gecmis);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RandevuIptalEt(int id)
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        var simdi = DateTime.Now;

        var etkilenenSatir = await context.Randevular
            .Where(randevu =>
                randevu.Id == id &&
                randevu.Durum == RandevuDurumu.Bekliyor &&
                randevu.BaslangicZamani > simdi &&
                context.EvcilHayvanlar.Any(hayvan =>
                    hayvan.Id == randevu.EvcilHayvanId && hayvan.SahipID == uyeId))
            .ExecuteUpdateAsync(guncelle => guncelle
                .SetProperty(randevu => randevu.Durum, RandevuDurumu.IptalEdildi));

        TempData["UyeRandevuMesaji"] = etkilenenSatir == 1
            ? "Randevun iptal edildi."
            : "Bu randevu iptal edilemedi. Güncel durumunu kontrol et.";

        return RedirectToAction(nameof(Index));
    }

}
