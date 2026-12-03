namespace VeterinerKlinikRandevuSistemi.Models
{
    public class KlinikCalismaSaat
    {
        public int Id { get; set; }
        public DayOfWeek Gun { get; set; }
        public TimeOnly AcilisSaat { get; set;}
        public TimeOnly KapanisSaat { get; set;}
    }
}
