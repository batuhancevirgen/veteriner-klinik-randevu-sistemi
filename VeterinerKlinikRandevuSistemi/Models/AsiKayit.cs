namespace VeterinerKlinikRandevuSistemi.Models
{
    public class AsiKayit
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string AsiAdi { get; set; } =string.Empty;
        public DateOnly AsiTarih { get; set; }
        public DateOnly? BirdahakiDozTarih { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
    }
}
