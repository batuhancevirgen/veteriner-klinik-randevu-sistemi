namespace VeterinerKlinikRandevuSistemi.Models
{
    public class HekimHizmet
    {
        public int VeterinerHekimId { get; set; }
        public int HizmetId { get; set; }
        public VeterinerHekim? VeterinerHekim { get; set;}
        public Hizmetler? Hizmet { get; set; }
    }
}
