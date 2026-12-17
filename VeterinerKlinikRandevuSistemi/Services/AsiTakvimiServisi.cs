using VeterinerKlinikRandevuSistemi.Models;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;

namespace VeterinerKlinikRandevuSistemi.Services;

public record AsiTakvimiSatiri(
    string AsiAdi,
    DateOnly AsiTarih,
    DateOnly? BirdahakiDozTarih);

public record AsiTakvimiSonucu(
    string HayvanAdi,
    List<AsiTakvimiSatiri> Kayitlar)
{
    public IEnumerable<AsiTakvimiSatiri> Yaklasan =>
        AsiTakvimiServisi.YaklasanDozlar(Kayitlar, DateOnly.FromDateTime(DateTime.Today));
}

public class AsiTakvimiServisi(ApplicationDbContext context)
{
    public static IEnumerable<AsiTakvimiSatiri> YaklasanDozlar(
        IEnumerable<AsiTakvimiSatiri> kayitlar, DateOnly bugun)
    {
        // Kayıtlar en yeniden eskiye sıralı. Aynı aşının son kaydı geçerlidir.
        return kayitlar.DistinctBy(k => k.AsiAdi.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(k => k.BirdahakiDozTarih >= bugun)
            .OrderBy(k => k.BirdahakiDozTarih);
    }

    public async Task<Dictionary<int, SonrakiAsi>> SonrakiAsilarAsync(string uyeId, DateOnly bugun)
    {
        var kayitlar = await (
            from a in context.AsiKayitlar
            join h in context.EvcilHayvanlar on a.EvcilHayvanId equals h.Id
            where h.SahipID == uyeId
            orderby a.AsiTarih descending, a.Id descending
            select new { h.Id, Satir = new AsiTakvimiSatiri(a.AsiAdi, a.AsiTarih, a.BirdahakiDozTarih) }
        ).ToListAsync();

        var sonuc = new Dictionary<int, SonrakiAsi>();
        foreach (var grup in kayitlar.GroupBy(k => k.Id, k => k.Satir))
        {
            var doz = YaklasanDozlar(grup, bugun).FirstOrDefault();
            if (doz?.BirdahakiDozTarih is DateOnly tarih)
                sonuc.Add(grup.Key, new SonrakiAsi(doz.AsiAdi, tarih));
        }
        return sonuc;
    }

    public async Task<AsiTakvimiSonucu?> GetirAsync(string uyeId, int hayvanId)
    {
        var hayvan = await context.EvcilHayvanlar
            .AsNoTracking()
            .Where(h => h.Id == hayvanId && h.SahipID == uyeId)
            .Select(h => new { h.Id, h.HayvanAd })
            .SingleOrDefaultAsync();

        if (hayvan is null)
        {
            return null;
        }

        var kayitlar = await context.AsiKayitlar
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == hayvan.Id)
            .OrderByDescending(a => a.AsiTarih)
            .ThenByDescending(a => a.Id)
            .Select(a => new AsiTakvimiSatiri(
                a.AsiAdi, a.AsiTarih, a.BirdahakiDozTarih))
            .ToListAsync();

        return new AsiTakvimiSonucu(hayvan.HayvanAd, kayitlar);
    }
}