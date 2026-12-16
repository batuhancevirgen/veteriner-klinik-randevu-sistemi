using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services;

public static class SaatKontrolu
{
    public static async Task<bool> RandevuEtkilenirMiAsync(
        IQueryable<Randevu> randevular, DayOfWeek gun, TimeOnly ilk, TimeOnly son,
        DayOfWeek? yeniGun = null, TimeOnly? yeniIlk = null, TimeOnly? yeniSon = null)
    {
        var simdi = DateTime.Now;
        var aktif = await randevular
            .Where(r => (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                && r.BaslangicZamani.AddMinutes(r.SureDk) > simdi)
            .Select(r => new { r.BaslangicZamani, r.SureDk })
            .ToListAsync();

        return aktif.Any(r =>
        {
            var saat = TimeOnly.FromDateTime(r.BaslangicZamani);
            var bitis = saat.AddMinutes(r.SureDk);
            return r.BaslangicZamani.DayOfWeek == gun && saat >= ilk && bitis <= son
                && (yeniGun != gun || yeniIlk > saat || yeniSon < bitis);
        });
    }
}
