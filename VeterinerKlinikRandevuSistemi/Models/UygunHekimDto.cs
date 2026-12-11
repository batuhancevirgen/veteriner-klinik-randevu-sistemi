namespace VeterinerKlinikRandevuSistemi.Models;

public record UygunHekimDto(
    int HekimId,
    string HekimAdi,
    IReadOnlyList<string> Saatler);