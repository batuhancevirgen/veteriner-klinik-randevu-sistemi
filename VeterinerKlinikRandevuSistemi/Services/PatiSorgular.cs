using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services;

public static class PatiSorgular
{
    public static IQueryable<Hizmetler> Hizmetler(ApplicationDbContext db) =>
        db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad);

    public static IQueryable<KlinikCalismaSaat> Saatler(ApplicationDbContext db) =>
        db.KlinikCalismaSaatler.AsNoTracking()
            .OrderBy(s => ((int)s.Gun + 6) % 7).ThenBy(s => s.AcilisSaat);

    public static IQueryable<EvcilHayvan> Hayvanlar(ApplicationDbContext db, string uye) =>
        db.EvcilHayvanlar.AsNoTracking().Where(h => h.SahipID == uye);

    public static IQueryable<Randevu> Gecmis(ApplicationDbContext db, string uye)
    {
        var kimlikler = Hayvanlar(db, uye).Select(h => h.Id);
        return db.Randevular.AsNoTracking().Where(r =>
            kimlikler.Contains(r.EvcilHayvanId) &&
            (r.Durum == RandevuDurumu.Tamamlandi || r.Durum == RandevuDurumu.Reddedildi ||
             r.Durum == RandevuDurumu.IptalEdildi));
    }
}
