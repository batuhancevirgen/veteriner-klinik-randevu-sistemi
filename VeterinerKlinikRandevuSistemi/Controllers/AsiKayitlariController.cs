using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class AsiKayitlariController(ApplicationDbContext context) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var hayvanlar = await context.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .OrderBy(h => h.HayvanAd)
            .ToListAsync();

        return View(hayvanlar);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int evcilHayvanId, string? asiAdi,
        DateOnly? asiTarih, DateOnly? birdahakiDozTarih)
    {
        if (!ModelState.IsValid ||
            string.IsNullOrWhiteSpace(asiAdi) ||
            asiTarih is not DateOnly uygulamaTarihi ||
            uygulamaTarihi > DateOnly.FromDateTime(DateTime.Today) ||
            (birdahakiDozTarih is DateOnly sonrakiDoz && sonrakiDoz <= uygulamaTarihi))
        {
            TempData["AsiHatasi"] =
                "Aşı adını ve geçerli bir uygulama tarihi gir. Sonraki doz, uygulama tarihinden sonra olmalı.";

            return RedirectToAction(nameof(Create));
        }

        if (!await context.EvcilHayvanlar.AnyAsync(h => h.Id == evcilHayvanId))
        {
            TempData["AsiHatasi"] = "Listeden geçerli bir evcil hayvan seç.";
            return RedirectToAction(nameof(Create));
        }

        context.AsiKayitlar.Add(new AsiKayit
        {
            EvcilHayvanId = evcilHayvanId,
            AsiAdi = asiAdi.Trim(),
            AsiTarih = uygulamaTarihi,
            BirdahakiDozTarih = birdahakiDozTarih
        });

        await context.SaveChangesAsync();

        TempData["AsiBasari"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kayitlar = await context.AsiKayitlar
            .AsNoTracking()
            .Include(kayit => kayit.EvcilHayvan)
            .OrderByDescending(kayit => kayit.AsiTarih)
            .ThenByDescending(kayit => kayit.Id)
            .ToListAsync();

        return View(kayitlar);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await context.AsiKayitlar.FindAsync(id);

        if (kayit is null)
        {
            return NotFound();
        }

        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, string? asiAdi, DateOnly? asiTarih, DateOnly? birdahakiDozTarih)
    {
        var kayit = await context.AsiKayitlar.FindAsync(id);

        if (kayit is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(asiAdi))
            ModelState.AddModelError(nameof(asiAdi), "Aşı adı zorunludur.");

        if (asiTarih is null || asiTarih > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(asiTarih), "Geçerli bir uygulama tarihi gir.");

        if (asiTarih.HasValue && birdahakiDozTarih.HasValue &&
            birdahakiDozTarih.Value <= asiTarih.Value)
        {
            ModelState.AddModelError(
                nameof(birdahakiDozTarih), "Sonraki doz, uygulama tarihinden sonra olmalı.");
        }

        if (!ModelState.IsValid)
        {
            return View(kayit);
        }

        kayit.AsiAdi = asiAdi!.Trim();
        kayit.AsiTarih = asiTarih!.Value;
        kayit.BirdahakiDozTarih = birdahakiDozTarih;

        await context.SaveChangesAsync();

        TempData["AsiBasari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await context.AsiKayitlar
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .SingleOrDefaultAsync(a => a.Id == id);

        if (kayit is null)
        {
            return NotFound();
        }

        return View(kayit);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await context.AsiKayitlar.FindAsync(id);

        if (kayit is null)
        {
            return NotFound();
        }

        context.AsiKayitlar.Remove(kayit);
        await context.SaveChangesAsync();

        TempData["AsiBasari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}