namespace VeterinerKlinikRandevuSistemi.Models;

public record HekimPaneli(
    string Ad, DateTime Simdi, string Sekme, int Bugun, int Bekleyen, int NotBekleyen,
    List<HekimMusaitlik> Mesai, List<HekimRandevusu> Kayitlar);

public record HekimRandevusu(
    int Id, string Hayvan, string Tur, string Irk, decimal Kilo, string Hizmet,
    DateTime Baslangic, int Sure, RandevuDurumu Durum, string? Not)
{
    public DateTime Bitis => Baslangic.AddMinutes(Sure);
}
