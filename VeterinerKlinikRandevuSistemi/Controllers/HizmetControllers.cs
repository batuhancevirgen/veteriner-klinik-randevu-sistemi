using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetlerController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hizmetler = await context.Hizmetler
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return View(hizmetler);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
    [Bind("Ad,MuayeneSure,Ucret")] Hizmetler hizmet)
    {
        if (string.IsNullOrWhiteSpace(hizmet.Ad))
            ModelState.AddModelError(nameof(hizmet.Ad), "Hizmet adı zorunludur.");

        if (hizmet.MuayeneSure <= 0)
            ModelState.AddModelError(nameof(hizmet.MuayeneSure), "Süre en az 1 dakika olmalıdır.");

        if (hizmet.Ucret < 0)
            ModelState.AddModelError(nameof(hizmet.Ucret), "Ücret negatif olamaz.");

        if (!ModelState.IsValid)
            return View(hizmet);

        hizmet.Ad = hizmet.Ad.Trim();
        context.Hizmetler.Add(hizmet);
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await context.Hizmetler.FindAsync(id);

        if (hizmet is null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
    [Bind("Id,Ad,MuayeneSure,Ucret")] Hizmetler form)
    {
        var hizmet = await context.Hizmetler.FindAsync(form.Id);

        if (hizmet is null)
        {
            return NotFound();
        }

        HizmetiDogrula(form);

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        hizmet.Ad = form.Ad.Trim();
        hizmet.MuayeneSure = form.MuayeneSure;
        hizmet.Ucret = form.Ucret;

        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    private void HizmetiDogrula(Hizmetler hizmet)
    {
        if (string.IsNullOrWhiteSpace(hizmet.Ad))
        {
            ModelState.AddModelError(nameof(hizmet.Ad), "Hizmet adı zorunludur.");
        }

        if (hizmet.MuayeneSure <= 0)
        {
            ModelState.AddModelError(nameof(hizmet.MuayeneSure), "Süre en az 1 dakika olmalıdır.");
        }

        if (hizmet.Ucret < 0)
        {
            ModelState.AddModelError(nameof(hizmet.Ucret), "Ücret negatif olamaz.");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await context.Hizmetler.FindAsync(id);

        if (hizmet is null)
        {
            return NotFound();
        }

        return View("Delete", hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await context.Hizmetler.FindAsync(id);

        if (hizmet is null)
        {
            return NotFound();
        }

        var randevudaKullaniliyor = await context.Randevular
            .AnyAsync(r => r.HizmetId == id);

        if (randevudaKullaniliyor)
        {
            ModelState.AddModelError(
                string.Empty, "Bu hizmet bir randevuda kullanıldığı için silinemez.");

            return View("Delete", hizmet);
        }

        context.Hizmetler.Remove(hizmet);
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

}

