using VeterinerKlinikRandevuSistemi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using Microsoft.AspNetCore.Identity;
using VeterinerKlinikRandevuSistemi.Models;
using Microsoft.AspNetCore.Mvc.Rendering;


namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerHekimlerController(ApplicationDbContext context,UserManager<IdentityUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var hekimler = await context.VeterinerHekimler
            .OrderBy(hekim => hekim.HekimAdSoyad)
            .ToListAsync();

        return View(hekimler);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string? adSoyad, string? eposta)
    {
        if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(eposta))
        {
            ModelState.AddModelError(string.Empty, "Ad soyad ve e-posta zorunludur.");
            return View();
        }

        var kullanici = await userManager.FindByEmailAsync(eposta.Trim());

        if (kullanici is null)
        {
            ModelState.AddModelError(string.Empty, "Bu e-postaya ait bir kullanıcı hesabı bulunamadı.");
            return View();
        }

        if (await context.VeterinerHekimler.AnyAsync(h => h.KullaniciId == kullanici.Id))
        {
            ModelState.AddModelError(string.Empty, "Bu hesaba bağlı bir hekim profili zaten var.");
            return View();
        }

        await using var transaction = await context.Database.BeginTransactionAsync();

        if (!await userManager.IsInRoleAsync(kullanici, "Veteriner"))
        {
            var sonuc = await userManager.AddToRoleAsync(kullanici, "Veteriner");

            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }

                return View();
            }
        }

        context.VeterinerHekimler.Add(new VeterinerHekim
        {
            HekimAdSoyad = adSoyad.Trim(),
            KullaniciId = kullanici.Id
        });

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hekim = await context.VeterinerHekimler.FindAsync(id);

        if (hekim is null)
        {
            return NotFound();
        }

        return View(hekim);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, [Bind("HekimAdSoyad")] VeterinerHekim form)
    {
        var hekim = await context.VeterinerHekimler.FindAsync(id);

        if (hekim is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(form.HekimAdSoyad))
        {
            ModelState.AddModelError(
                nameof(form.HekimAdSoyad), "Ad soyad zorunludur.");
        }

        if (!ModelState.IsValid)
        {
            return View(hekim);
        }

        hekim.HekimAdSoyad = form.HekimAdSoyad.Trim();
        await context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var hekim = await context.VeterinerHekimler.FindAsync(id);

        if (hekim is null)
        {
            return NotFound();
        }

        return View(hekim);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hekim = await context.VeterinerHekimler.FindAsync(id);

        if (hekim is null)
        {
            return NotFound();
        }

        if (await context.Randevular.AnyAsync(r => r.VeterinerHekimId == id))
        {
            ModelState.AddModelError(
                string.Empty, "Randevu kaydı bulunan hekim silinemez.");

            return View("Delete", hekim);
        }

        await using var transaction = await context.Database.BeginTransactionAsync();

        var kullanici = await userManager.FindByIdAsync(hekim.KullaniciId);

        if (kullanici is not null && await userManager.IsInRoleAsync(kullanici, "Veteriner"))
        {
            var sonuc = await userManager.RemoveFromRoleAsync(kullanici, "Veteriner");

            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                {
                    ModelState.AddModelError(string.Empty, hata.Description);
                }

                return View("Delete", hekim);
            }

            await userManager.UpdateSecurityStampAsync(kullanici);
        }

        context.VeterinerHekimler.Remove(hekim);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> HizmetAta(int id)
    {
        var hekim = await context.VeterinerHekimler.FindAsync(id);

        if (hekim is null)
        {
            return NotFound();
        }

        var atanmisHizmetIdleri = context.HekimHizmetler
            .Where(kayit => kayit.VeterinerHekimId == id)
            .Select(kayit => kayit.HizmetId);

        var uygunHizmetler = await context.Hizmetler
            .Where(hizmet => !atanmisHizmetIdleri.Contains(hizmet.Id))
            .OrderBy(hizmet => hizmet.Ad)
            .ToListAsync();

        ViewBag.Atamalar = new SelectList(await context.Hizmetler
            .Where(k => atanmisHizmetIdleri.Contains(k.Id))
            .OrderBy(k => k.Ad)
            .ToListAsync(), "Id", "Ad");

        ViewBag.HizmetSecenekleri = new SelectList(uygunHizmetler, "Id", "Ad");

        return View(hekim);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetAta(int id, int hizmetId)
    {
        var hekimVar = await context.VeterinerHekimler.AnyAsync(hekim => hekim.Id == id);
        var hizmetVar = await context.Hizmetler.AnyAsync(hizmet => hizmet.Id == hizmetId);

        if (!hekimVar || !hizmetVar)
        {
            return NotFound();
        }

        var zatenAtanmis = await context.HekimHizmetler.FindAsync(id, hizmetId);

        if (zatenAtanmis is null)
        {
            context.HekimHizmetler.Add(new HekimHizmet
            {
                VeterinerHekimId = id,
                HizmetId = hizmetId
            });

            await context.SaveChangesAsync();
        }

        TempData["HizmetAtamaMesaji"] = "Hizmet hekime atandı.";
        return RedirectToAction(nameof(HizmetAta), new { id });
    }
    [HttpGet]
    public async Task<IActionResult> UzmanlikAta(int id)
    {
        var hekim = await context.VeterinerHekimler.FindAsync(id);

        if (hekim is null)
        {
            return NotFound();
        }

        var atanmisUzmanlikIdleri = context.HekimlikUzmanlikAlanlari
            .Where(kayit => kayit.VeterinerHekimId == id)
            .Select(kayit => kayit.UzmanlikId);

        var uzmanliklar = await context.Uzmanliklar
            .Where(uzmanlik => !atanmisUzmanlikIdleri.Contains(uzmanlik.Id))
            .OrderBy(uzmanlik => uzmanlik.Ad)
            .ToListAsync();

        ViewBag.Atamalar = new SelectList(await context.Uzmanliklar
            .Where(k => atanmisUzmanlikIdleri.Contains(k.Id))
            .OrderBy(k => k.Ad)
            .ToListAsync(), "Id", "Ad");

        ViewBag.UzmanlikSecenekleri = new SelectList(uzmanliklar, "Id", "Ad");

        return View(hekim);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UzmanlikAta(int id, int uzmanlikId)
    {
        var hekimVar = await context.VeterinerHekimler.AnyAsync(hekim => hekim.Id == id);
        var uzmanlikVar = await context.Uzmanliklar.AnyAsync(u => u.Id == uzmanlikId);

        if (!hekimVar || !uzmanlikVar)
        {
            return NotFound();
        }

        var eslesme = await context.HekimlikUzmanlikAlanlari.FindAsync(id, uzmanlikId);

        if (eslesme is null)
        {
            context.HekimlikUzmanlikAlanlari.Add(new HekimlikUzmanlikAlani
            {
                VeterinerHekimId = id,
                UzmanlikId = uzmanlikId
            });

            await context.SaveChangesAsync();
        }

        TempData["UzmanlikAtamaMesaji"] = "Uzmanlık hekime atandı.";
        return RedirectToAction(nameof(UzmanlikAta), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Musaitlik(int id)
    {
        var hekim = await context.VeterinerHekimler.FindAsync(id);

        if (hekim is null)
        {
            return NotFound();
        }

        ViewBag.HekimId = hekim.Id;
        ViewBag.HekimAdi = hekim.HekimAdSoyad;

        var saatler = await context.HekimMusaitlikler
            .Where(kayit => kayit.VeterinerHekimId == id)
            .OrderBy(kayit => kayit.Gun)
            .ThenBy(kayit => kayit.BaslangicSaat)
            .ToListAsync();

        return View(saatler);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Musaitlik(
        int id, DayOfWeek? gun, TimeOnly? baslangicSaat, TimeOnly? bitisSaat, int? kayitId = null)
    {
        if (!await context.VeterinerHekimler.AnyAsync(hekim => hekim.Id == id))
        {
            return NotFound();
        }

        if (!ModelState.IsValid ||
            gun is not DayOfWeek secilenGun || !Enum.IsDefined(secilenGun) ||
            baslangicSaat is not TimeOnly baslangic ||
            bitisSaat is not TimeOnly bitis || baslangic >= bitis)
        {
            TempData["MusaitlikHatasi"] = "Geçerli bir gün seç ve bitiş saatini başlangıçtan sonra gir.";
            return RedirectToAction(nameof(Musaitlik), new { id });
        }

        await using var islem = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);
        var cakisiyor = await context.HekimMusaitlikler.AnyAsync(kayit =>
            kayit.VeterinerHekimId == id &&
            kayit.Id != kayitId && kayit.Gun == secilenGun &&
            baslangic < kayit.BitisSaat &&
            bitis > kayit.BaslangicSaat);

        if (cakisiyor)
        {
            TempData["MusaitlikHatasi"] = "Bu saat aralığı mevcut bir kayıtla çakışıyor.";
            return RedirectToAction(nameof(Musaitlik), new { id });
        }

        HekimMusaitlik aralik;
        if (kayitId.HasValue)
        {
            var mevcut = await context.HekimMusaitlikler
                .SingleOrDefaultAsync(k => k.Id == kayitId && k.VeterinerHekimId == id);
            if (mevcut is null)
                return NotFound();

            aralik = mevcut;
            if (await SaatKontrolu.RandevuEtkilenirMiAsync(
                context.Randevular.Where(r => r.VeterinerHekimId == id),
                aralik.Gun, aralik.BaslangicSaat, aralik.BitisSaat, secilenGun, baslangic, bitis))
            {
                TempData["MusaitlikHatasi"] = "Bu saat aralığında aktif bir randevu var. Önce randevuyu düzenle.";
                return RedirectToAction(nameof(Musaitlik), new { id });
            }
        }
        else
        {
            aralik = new HekimMusaitlik { VeterinerHekimId = id };
            context.HekimMusaitlikler.Add(aralik);
        }

        aralik.Gun = secilenGun;
        aralik.BaslangicSaat = baslangic;
        aralik.BitisSaat = bitis;
        await context.SaveChangesAsync();
        await islem.CommitAsync();
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaatSil(int id, int kayitId)
    {
        await using var islem = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);
        var aralik = await context.HekimMusaitlikler
            .SingleOrDefaultAsync(k => k.Id == kayitId && k.VeterinerHekimId == id);
        if (aralik is null)
            return NotFound();

        if (await SaatKontrolu.RandevuEtkilenirMiAsync(
            context.Randevular.Where(r => r.VeterinerHekimId == id),
            aralik.Gun, aralik.BaslangicSaat, aralik.BitisSaat))
        {
            TempData["MusaitlikHatasi"] = "Bu saat aralığında aktif bir randevu var. Önce randevuyu düzenle.";
            return RedirectToAction(nameof(Musaitlik), new { id });
        }

        context.HekimMusaitlikler.Remove(aralik);
        await context.SaveChangesAsync();
        await islem.CommitAsync();
        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetKaldir(int id, int hizmetId)
    {
        await using var islem = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);
        var simdi = DateTime.Now;
        if (await context.Randevular.AnyAsync(r =>
            r.VeterinerHekimId == id && r.HizmetId == hizmetId &&
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi) &&
            r.BaslangicZamani.AddMinutes(r.SureDk) > simdi))
        {
            TempData["AtamaHatasi"] = "Bu hizmete ait aktif randevu bulunduğu için atama kaldırılamadı.";
            return RedirectToAction(nameof(HizmetAta), new { id });
        }

        var adet = await context.HekimHizmetler
            .Where(k => k.VeterinerHekimId == id && k.HizmetId == hizmetId)
            .ExecuteDeleteAsync();
        await islem.CommitAsync();
        TempData["HizmetAtamaMesaji"] = adet == 0 ? "Atama zaten kaldırılmış." : "Hizmet ataması kaldırıldı.";
        return RedirectToAction(nameof(HizmetAta), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UzmanlikKaldir(int id, int uzmanlikId)
    {
        var adet = await context.HekimlikUzmanlikAlanlari
            .Where(k => k.VeterinerHekimId == id && k.UzmanlikId == uzmanlikId)
            .ExecuteDeleteAsync();
        TempData["UzmanlikAtamaMesaji"] = adet == 0 ? "Atama zaten kaldırılmış." : "Uzmanlık ataması kaldırıldı.";
        return RedirectToAction(nameof(UzmanlikAta), new { id });
    }
}
