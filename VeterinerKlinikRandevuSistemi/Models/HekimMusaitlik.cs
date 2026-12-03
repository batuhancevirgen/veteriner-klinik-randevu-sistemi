namespace VeterinerKlinikRandevuSistemi.Models
{
    public class HekimMusaitlik
    {
        public int Id { get; set; }
        public int VeterinerHekimId { get; set; }
        public DayOfWeek Gun { get; set; }
        public TimeOnly BaslangicSaat { get; set; }
        public TimeOnly BitisSaat { get; set; }
        public VeterinerHekim? VeterinerHekim { get; set; }
    }
}
