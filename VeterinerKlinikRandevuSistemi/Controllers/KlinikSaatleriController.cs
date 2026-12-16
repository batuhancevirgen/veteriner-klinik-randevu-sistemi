using VeterinerKlinikRandevuSistemi.Services;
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
        DayOfWeek? gun, TimeOnly? acilisSaat, TimeOnly? kapanisSaat, int? kayitId = null)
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

        await using var islem = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);
        var cakisiyor = await context.KlinikCalismaSaatler.AnyAsync(kayit =>
            kayit.Id != kayitId && kayit.Gun == secilenGun &&
            acilis < kayit.KapanisSaat &&
            kapanis > kayit.AcilisSaat);

        if (cakisiyor)
        {
            TempData["KlinikSaatHatasi"] = "Bu aralık mevcut çalışma saatiyle çakışıyor.";
            return RedirectToAction(nameof(Index));
        }

        KlinikCalismaSaat aralik;
        if (kayitId.HasValue)
        {
            var mevcut = await context.KlinikCalismaSaatler
                .SingleOrDefaultAsync(k => k.Id == kayitId);
            if (mevcut is null)
                return NotFound();

            aralik = mevcut;
            if (await SaatKontrolu.RandevuEtkilenirMiAsync(
                context.Randevular,
                aralik.Gun, aralik.AcilisSaat, aralik.KapanisSaat, secilenGun, acilis, kapanis))
            {
                TempData["KlinikSaatHatasi"] = "Bu saat aralığında aktif bir randevu var. Önce randevuyu düzenle.";
                return RedirectToAction(nameof(Index));
            }
        }
        else
        {
            aralik = new KlinikCalismaSaat();
            context.KlinikCalismaSaatler.Add(aralik);
        }

        aralik.Gun = secilenGun;
        aralik.AcilisSaat = acilis;
        aralik.KapanisSaat = kapanis;
        await context.SaveChangesAsync();
        await islem.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaatSil(int kayitId)
    {
        await using var islem = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);
        var aralik = await context.KlinikCalismaSaatler
            .SingleOrDefaultAsync(k => k.Id == kayitId);
        if (aralik is null)
            return NotFound();

        if (await SaatKontrolu.RandevuEtkilenirMiAsync(
            context.Randevular,
            aralik.Gun, aralik.AcilisSaat, aralik.KapanisSaat))
        {
            TempData["KlinikSaatHatasi"] = "Bu saat aralığında aktif bir randevu var. Önce randevuyu düzenle.";
            return RedirectToAction(nameof(Index));
        }

        context.KlinikCalismaSaatler.Remove(aralik);
        await context.SaveChangesAsync();
        await islem.CommitAsync();
        return RedirectToAction(nameof(Index));
    }
}
