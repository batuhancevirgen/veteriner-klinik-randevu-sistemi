namespace VeterinerKlinikRandevuSistemi.Models;

public record UyeRandevuGecmisiSatiri(
    string HayvanAdi,
    DateTime BaslangicZamani,
    RandevuDurumu Durum,
    string? MuayeneNotu);