using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services;

public class RandevuUygunlukServisi(ApplicationDbContext context)
{
    public const int GunSayisi = 14;
    public const int AdimDk = 15;

    public async Task<SortedDictionary<DateOnly, List<TimeOnly>>> UygunGunleriGetirAsync(
        int hekimId, int hizmetSuresi, int? randevuId = null, DateOnly? tarih = null)
    {
        var simdi = DateTime.Now;
        var ilkGun = tarih?.ToDateTime(TimeOnly.MinValue) ?? simdi.Date;
        var sonGun = ilkGun.AddDays(tarih.HasValue ? 1 : GunSayisi);

        var klinikSaatleri = await context.KlinikCalismaSaatler
     .AsNoTracking()
     .ToListAsync();

        var hekimSaatleri = await context.HekimMusaitlikler
            .AsNoTracking()
            .Where(kayit => kayit.VeterinerHekimId == hekimId)
            .ToListAsync();

        var mevcutRandevular = await context.Randevular
            .AsNoTracking()
            .Where(randevu =>
                randevu.VeterinerHekimId == hekimId &&
                randevu.Durum != RandevuDurumu.Reddedildi &&
                randevu.Durum != RandevuDurumu.IptalEdildi &&
                (!randevuId.HasValue || randevu.Id != randevuId) &&
                randevu.BaslangicZamani >= ilkGun &&
                randevu.BaslangicZamani < sonGun)
            .ToListAsync();

        var uygunGunler = new SortedDictionary<DateOnly, List<TimeOnly>>();

        if (hizmetSuresi > 0 && hizmetSuresi < 24 * 60)
        {
            for (var gun = ilkGun; gun < sonGun; gun = gun.AddDays(1))
            {
                var uygunSaatler = new List<TimeOnly>();

                for (var dakika = 0; dakika < 24 * 60; dakika += AdimDk)
                {
                    var baslangic = gun.AddMinutes(dakika);
                    var bitis = baslangic.AddMinutes(hizmetSuresi);

                    if (baslangic <= simdi || bitis.Date != gun)
                    {
                        continue;
                    }

                    var baslangicSaati = TimeOnly.FromDateTime(baslangic);
                    var bitisSaati = TimeOnly.FromDateTime(bitis);

                    var klinikAcik = klinikSaatleri.Any(kayit =>
                        kayit.Gun == gun.DayOfWeek &&
                        kayit.AcilisSaat <= baslangicSaati &&
                        bitisSaati <= kayit.KapanisSaat);

                    var hekimMusait = hekimSaatleri.Any(kayit =>
                        kayit.Gun == gun.DayOfWeek &&
                        kayit.BaslangicSaat <= baslangicSaati &&
                        bitisSaati <= kayit.BitisSaat);

                    var cakisiyor = mevcutRandevular.Any(randevu =>
                        randevu.BaslangicZamani < bitis &&
                        baslangic < randevu.BaslangicZamani.AddMinutes(randevu.SureDk));

                    if (klinikAcik && hekimMusait && !cakisiyor)
                    {
                        uygunSaatler.Add(baslangicSaati);
                    }
                }

                if (uygunSaatler.Count > 0)
                {
                    uygunGunler.Add(DateOnly.FromDateTime(gun), uygunSaatler);
                }
            }
        }

        return uygunGunler;
    }
}