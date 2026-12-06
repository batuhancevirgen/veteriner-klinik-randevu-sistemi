using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class KlinikSaatleriController(ApplicationDbContext context) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var saatler = await context.KlinikCalismaSaatler
            .OrderBy(kayit => kayit.Gun)
            .ThenBy(kayit => kayit.AcilisSaat)
            .ToListAsync();

        return View(saatler);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        DayOfWeek? gun, TimeOnly? acilisSaat, TimeOnly? kapanisSaat)
    {
        if (!ModelState.IsValid ||
            gun is not DayOfWeek secilenGun || !Enum.IsDefined(secilenGun) ||
            acilisSaat is not TimeOnly acilis ||
            kapanisSaat is not TimeOnly kapanis || acilis >= kapanis)
        {
            TempData["KlinikSaatHatasi"] =
                "Geçerli bir gün seç ve kapanış saatini açılıştan sonra gir.";

            return RedirectToAction(nameof(Index));
        }

        var cakisiyor = await context.KlinikCalismaSaatler.AnyAsync(kayit =>
            kayit.Gun == secilenGun &&
            acilis < kayit.KapanisSaat &&
            kapanis > kayit.AcilisSaat);

        if (cakisiyor)
        {
            TempData["KlinikSaatHatasi"] = "Bu aralık mevcut çalışma saatiyle çakışıyor.";
            return RedirectToAction(nameof(Index));
        }

        context.KlinikCalismaSaatler.Add(new KlinikCalismaSaat
        {
            Gun = secilenGun,
            AcilisSaat = acilis,
            KapanisSaat = kapanis
        });

        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}