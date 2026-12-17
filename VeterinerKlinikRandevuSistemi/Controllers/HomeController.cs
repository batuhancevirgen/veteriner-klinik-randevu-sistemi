using System.Diagnostics;
using VeterinerKlinikRandevuSistemi.Services;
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

        var hizmetler = await PatiSorgular.Hizmetler(context).ToListAsync();

        var hekimler = await HekimRehberi.ListeleAsync(context, hizmetId);

        var saatler = await PatiSorgular.Saatler(context).ToListAsync();

        var turkce = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        var gorunenHizmetler = string.IsNullOrEmpty(arama)
            ? hizmetler
            : hizmetler.Where(hizmet => turkce.CompareInfo.IndexOf(
                hizmet.Ad, arama, System.Globalization.CompareOptions.IgnoreCase) >= 0).ToList();

        return View(new KlinikAnaSayfaModel(
            arama, hizmetId, hizmetler, gorunenHizmetler,
            hekimler,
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

public record KlinikAnaSayfaModel(
    string? Arama,
    int? HizmetId,
    IReadOnlyList<Hizmetler> HizmetSecenekleri,
    IReadOnlyList<Hizmetler> Hizmetler,
    IReadOnlyList<KlinikHekimKart> Hekimler,
    IReadOnlyList<KlinikCalismaSaat> Saatler);
