namespace VeterinerKlinikRandevuSistemi.Models
{
    public class Randevu
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public int VeterinerHekimId { get; set; }
        public int HizmetId { get; set; }
        public DateTime BaslangicZamani { get; set; }
        public int SureDk { get; set; }
        public Decimal Ucret { get; set; }
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
        public string? MuayeneNotu { get; set; }

    }
}
