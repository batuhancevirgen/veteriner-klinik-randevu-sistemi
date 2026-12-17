namespace VeterinerKlinikRandevuSistemi.Models;

public class UyePaneliViewModel
{
    public Dictionary<int, SonrakiAsi> SonrakiAsilar { get; init; } = [];
    public List<EvcilHayvan> Hayvanlar { get; init; } = [];
    public List<UyeRandevuOzeti> YaklasanRandevular { get; init; } = [];
}

public record UyeRandevuOzeti(
    int Id,
    int EvcilHayvanId,
    int HizmetId,
    int VeterinerHekimId,
    string HayvanAdi,
    string HekimAdi,
    string HizmetAdi,
    int SureDk,
    decimal Ucret,
    DateTime BaslangicZamani,
    RandevuDurumu Durum);

public record SonrakiAsi(string Ad, DateOnly Tarih);
