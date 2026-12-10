namespace VeterinerKlinikRandevuSistemi.Models;

public record RandevuOnaySatiri(
    int Id,
    string HayvanAdi,
    string HekimAdi,
    string HizmetAdi,
    DateTime BaslangicZamani,
    RandevuDurumu Durum);
