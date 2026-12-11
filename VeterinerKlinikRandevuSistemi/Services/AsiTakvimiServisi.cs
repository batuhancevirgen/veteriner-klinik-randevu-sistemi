using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;

namespace VeterinerKlinikRandevuSistemi.Services;

public record AsiTakvimiSatiri(
    string AsiAdi,
    DateOnly AsiTarih,
    DateOnly? BirdahakiDozTarih);

public record AsiTakvimiSonucu(
    string HayvanAdi,
    List<AsiTakvimiSatiri> Kayitlar);

public class AsiTakvimiServisi(ApplicationDbContext context)
{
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