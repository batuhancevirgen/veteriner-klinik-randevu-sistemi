using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;

namespace VeterinerKlinikRandevuSistemi.Services;

public record KlinikHekimKart(string AdSoyad, IReadOnlyList<string> Uzmanliklar, IReadOnlyList<string> Hizmetler);

public static class HekimRehberi
{
    public static async Task<List<KlinikHekimKart>> ListeleAsync(ApplicationDbContext context, int? hizmetId = null)
    {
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

        var hekimHizmetleri = await context.HekimHizmetler
            .AsNoTracking()
            .Where(k => k.Hizmet != null)
            .OrderBy(k => k.Hizmet!.Ad)
            .Select(k => new { k.VeterinerHekimId, k.Hizmet!.Ad })
            .ToListAsync();
        var hizmetlerHekimeGore = hekimHizmetleri.ToLookup(k => k.VeterinerHekimId, k => k.Ad);

        return hekimler.Select(hekim => new KlinikHekimKart(
                hekim.HekimAdSoyad, uzmanliklarHekimeGore[hekim.Id].ToArray(),
                hizmetlerHekimeGore[hekim.Id].ToArray())).ToList();
    }
}
