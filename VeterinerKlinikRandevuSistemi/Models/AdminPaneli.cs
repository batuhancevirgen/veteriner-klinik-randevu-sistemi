namespace VeterinerKlinikRandevuSistemi.Models;

public record AdminPaneli(
    DateTime Gun, int Bekleyen, int HekimSayisi, int HayvanSayisi,
    List<RandevuOnaySatiri> Program);
