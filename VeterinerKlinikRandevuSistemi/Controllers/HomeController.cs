using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Controllers;

public class HomeController(ApplicationDbContext context) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? arama, int? hizmetId)
    {
        arama = arama?.Trim();

        var hizmetler = await context.Hizmetler
            .AsNoTracking()
            .OrderBy(hizmet => hizmet.Ad)
            .ToListAsync();

        var hekimler = await context.VeterinerHekimler
            .AsNoTracking()
            .Where(hekim => !hizmetId.HasValue || context.HekimHizmetler.Any(eslesme =>
                eslesme.VeterinerHekimId == hekim.Id && eslesme.HizmetId == hizmetId))
            .OrderBy(hekim => hekim.HekimAdSoyad)
            .Select(hekim => new { hekim.Id, hekim.HekimAdSoyad })
            .ToListAsync();

        var uzmanliklar = await context.HekimlikUzmanlikAlanlari
            .AsNoTracking()
            .Where(eslesme => eslesme.Uzmanlik != null)
            .OrderBy(eslesme => eslesme.Uzmanlik!.Ad)
            .Select(eslesme => new { eslesme.VeterinerHekimId, eslesme.Uzmanlik!.Ad })
            .ToListAsync();

        var uzmanliklarHekimeGore = uzmanliklar.ToLookup(x => x.VeterinerHekimId, x => x.Ad);

        var saatler = await context.KlinikCalismaSaatler
            .AsNoTracking()
            .OrderBy(saat => ((int)saat.Gun + 6) % 7)
            .ThenBy(saat => saat.AcilisSaat)
            .ToListAsync();

        var turkce = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        var gorunenHizmetler = string.IsNullOrEmpty(arama)
            ? hizmetler
            : hizmetler.Where(hizmet => turkce.CompareInfo.IndexOf(
                hizmet.Ad, arama, System.Globalization.CompareOptions.IgnoreCase) >= 0).ToList();

        return View(new KlinikAnaSayfaModel(
            arama, hizmetId, hizmetler, gorunenHizmetler,
            hekimler.Select(hekim => new KlinikHekimKart(
                hekim.HekimAdSoyad, uzmanliklarHekimeGore[hekim.Id].ToArray())).ToList(),
            saatler));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

public record KlinikHekimKart(string AdSoyad, IReadOnlyList<string> Uzmanliklar);

public record KlinikAnaSayfaModel(
    string? Arama,
    int? HizmetId,
    IReadOnlyList<Hizmetler> HizmetSecenekleri,
    IReadOnlyList<Hizmetler> Hizmetler,
    IReadOnlyList<KlinikHekimKart> Hekimler,
    IReadOnlyList<KlinikCalismaSaat> Saatler);
