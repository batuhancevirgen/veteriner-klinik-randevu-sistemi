using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Models;

namespace VeterinerKlinikRandevuSistemi.Services;

public class RandevuKayitServisi(ApplicationDbContext context)
{
    public async Task<(int? RandevuId, string? Hata, bool Bulunamadi)> KaydetAsync(
        string uyeId, int hayvanId, int hizmetId, int hekimId,
        DateOnly secilenTarih, TimeOnly secilenSaat, int? randevuId = null)
    {
        var baslangic = secilenTarih.ToDateTime(secilenSaat);

        if (baslangic <= DateTime.Now)
        {
            return (null, "Randevu başlangıcı gelecekte olmalı.", false);
        }

        if (baslangic >= DateTime.Today.AddDays(RandevuUygunlukServisi.GunSayisi))
            return (null, "Bugün dahil önümüzdeki 14 gün içinde bir tarih seç.", false);

        if (secilenSaat.Ticks % TimeSpan.FromMinutes(RandevuUygunlukServisi.AdimDk).Ticks != 0)
            return (null, "Başlangıç saatini 15 dakikalık aralıklardan seç.", false);

        await using var transaction = await context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var hayvanUyenin = await context.EvcilHayvanlar
            .AnyAsync(h => h.Id == hayvanId && h.SahipID == uyeId);

        if (!hayvanUyenin)
        {
            return (null, "Randevu için gerekli kayıt bulunamadı.", true);
        }

        Randevu? mevcutRandevu = null;

        if (randevuId is int id)
        {
            mevcutRandevu = await BekleyenRandevuyuBul(id, hayvanId, hizmetId, hekimId);

            if (mevcutRandevu is null)
            {
                return (null, "Randevu için gerekli kayıt bulunamadı.", true);
            }
        }

        var eslesme = await context.HekimHizmetler
            .AsNoTracking()
            .Include(x => x.Hizmet)
            .FirstOrDefaultAsync(x =>
                x.VeterinerHekimId == hekimId && x.HizmetId == hizmetId);

        if (eslesme?.Hizmet is not Hizmetler hizmet)
        {
            return (null, "Randevu için gerekli kayıt bulunamadı.", true);
        }

        var hizmetSuresi = mevcutRandevu?.SureDk ?? hizmet.MuayeneSure;

        if (hizmetSuresi <= 0 || hizmetSuresi >= 24 * 60)
        {
            return (null, "Bu randevu için geçerli bir süre bulunamadı.", false);
        }

        var bitis = baslangic.AddMinutes(hizmetSuresi);

        if (bitis.Date != baslangic.Date)
        {
            return (null, "Randevu başlangıcı ve bitişi aynı gün olmalı.", false);
        }

        var gun = baslangic.DayOfWeek;
        var bitisSaati = TimeOnly.FromDateTime(bitis);

        var klinikAcik = await context.KlinikCalismaSaatler.AnyAsync(kayit =>
            kayit.Gun == gun &&
            kayit.AcilisSaat <= secilenSaat &&
            bitisSaati <= kayit.KapanisSaat);

        var hekimMusait = await context.HekimMusaitlikler.AnyAsync(kayit =>
            kayit.VeterinerHekimId == hekimId &&
            kayit.Gun == gun &&
            kayit.BaslangicSaat <= secilenSaat &&
            bitisSaati <= kayit.BitisSaat);

        if (!klinikAcik || !hekimMusait)
        {
            return (null, "Randevunun tamamı klinik çalışma saatlerine ve hekim müsaitliğine sığmalı.", false);
        }

        var cakisiyor = await context.Randevular.AnyAsync(randevu =>
            randevu.VeterinerHekimId == hekimId &&
            randevu.Durum != RandevuDurumu.Reddedildi &&
            randevu.Durum != RandevuDurumu.IptalEdildi &&
            (!randevuId.HasValue || randevu.Id != randevuId) &&
            randevu.BaslangicZamani < bitis &&
            baslangic < randevu.BaslangicZamani.AddMinutes(randevu.SureDk));

        if (cakisiyor)
        {
            return (null, "Hekimin bu saat aralığında başka bir randevusu var.", false);
        }

        if (mevcutRandevu is null)
        {
            mevcutRandevu = new Randevu
            {
                EvcilHayvanId = hayvanId,
                VeterinerHekimId = hekimId,
                HizmetId = hizmetId,
                BaslangicZamani = baslangic,
                SureDk = hizmetSuresi,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };
            context.Randevular.Add(mevcutRandevu);
        }
        else
        {
            mevcutRandevu.BaslangicZamani = baslangic;
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return (mevcutRandevu.Id, null, false);
    }

    private Task<Randevu?> BekleyenRandevuyuBul(
        int randevuId, int hayvanId, int hizmetId, int hekimId)
    {
        var simdi = DateTime.Now;

        return context.Randevular.FirstOrDefaultAsync(randevu =>
            randevu.Id == randevuId &&
            randevu.EvcilHayvanId == hayvanId &&
            randevu.HizmetId == hizmetId &&
            randevu.VeterinerHekimId == hekimId &&
            randevu.Durum == RandevuDurumu.Bekliyor &&
            randevu.BaslangicZamani > simdi);
    }
}
