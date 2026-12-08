namespace VeterinerKlinikRandevuSistemi.Models;

public class UyePaneliViewModel
{
    public List<EvcilHayvan> Hayvanlar { get; init; } = [];
    public List<UyeRandevuOzeti> YaklasanRandevular { get; init; } = [];
}

public record UyeRandevuOzeti(
    string HayvanAdi,
    DateTime BaslangicZamani,
    RandevuDurumu Durum);