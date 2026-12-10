namespace VeterinerKlinikRandevuSistemi.Models;

public class UyePaneliViewModel
{
    public List<EvcilHayvan> Hayvanlar { get; init; } = [];
    public List<UyeRandevuOzeti> YaklasanRandevular { get; init; } = [];
}

public record UyeRandevuOzeti(
    int Id,
    int EvcilHayvanId,
    int HizmetId,
    int VeterinerHekimId,
    string HayvanAdi,
    DateTime BaslangicZamani,
    RandevuDurumu Durum);