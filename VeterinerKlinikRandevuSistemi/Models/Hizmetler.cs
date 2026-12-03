namespace VeterinerKlinikRandevuSistemi.Models
{
    public class Hizmetler
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int MuayeneSure { get; set; }
        public Decimal Ucret { get; set; }
    }
}
