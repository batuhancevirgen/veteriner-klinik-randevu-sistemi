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
}