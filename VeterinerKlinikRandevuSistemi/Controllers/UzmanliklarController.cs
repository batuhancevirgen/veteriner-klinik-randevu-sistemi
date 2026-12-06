using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class UzmanliklarController(ApplicationDbContext context) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var uzmanliklar = await context.Uzmanliklar
            .OrderBy(uzmanlik => uzmanlik.Ad)
            .ToListAsync();

        return View(uzmanliklar);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? ad)
    {
        if (string.IsNullOrWhiteSpace(ad))
        {
            TempData["UzmanlikHatasi"] = "Uzmanlık adı zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var uzmanlikAdi = ad.Trim();

        if (await context.Uzmanliklar.AnyAsync(u => u.Ad == uzmanlikAdi))
        {
            TempData["UzmanlikHatasi"] = "Bu uzmanlık zaten kayıtlı.";
            return RedirectToAction(nameof(Index));
        }

        context.Uzmanliklar.Add(new Uzmanlik { Ad = uzmanlikAdi });
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}