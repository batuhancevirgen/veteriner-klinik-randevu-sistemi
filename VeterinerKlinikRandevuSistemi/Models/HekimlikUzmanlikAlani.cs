namespace VeterinerKlinikRandevuSistemi.Models
{
    public class HekimlikUzmanlikAlani
    {
        public int VeterinerHekimId { get; set; }
        public int UzmanlikId { get; set; }
        public VeterinerHekim? VeterinerHekim { get; set; }
        public Uzmanlik? Uzmanlik { get; set; }

    }
}
