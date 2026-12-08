using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Üye")]
public class UyeController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var uyeId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(uyeId))
        {
            return Forbid();
        }

        var uyeyeAitHayvanlar = context.EvcilHayvanlar
            .AsNoTracking()
            .Where(hayvan => hayvan.SahipID == uyeId);

        var simdi = DateTime.Now;

        var yaklasanRandevular =
            from randevu in context.Randevular
            join hayvan in uyeyeAitHayvanlar on randevu.EvcilHayvanId equals hayvan.Id
            where randevu.BaslangicZamani >= simdi
                && (randevu.Durum == RandevuDurumu.Bekliyor
                    || randevu.Durum == RandevuDurumu.Onaylandi)
            orderby randevu.BaslangicZamani
            select new UyeRandevuOzeti(
                hayvan.HayvanAd, randevu.BaslangicZamani, randevu.Durum);

        var model = new UyePaneliViewModel
        {
            Hayvanlar = await uyeyeAitHayvanlar.OrderBy(h => h.HayvanAd).ToListAsync(),
            YaklasanRandevular = await yaklasanRandevular.ToListAsync()
        };

        return View(model);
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
            return Forbid();

        var hayvan = await context.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipID == uyeId);

        if (hayvan is null)
            return NotFound();

        var asiKayitlari = await context.AsiKayitlar
            .Where(kayit => kayit.EvcilHayvanId == hayvan.Id)
            .OrderByDescending(kayit => kayit.AsiTarih)
            .ToListAsync();

        ViewData["HayvanAdi"] = hayvan.HayvanAd;

        return View(asiKayitlari);
    }
}
