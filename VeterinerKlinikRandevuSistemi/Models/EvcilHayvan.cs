using Microsoft.AspNetCore.Identity;
namespace VeterinerKlinikRandevuSistemi.Models;

    public class EvcilHayvan
    {
        public int Id { get; set; }
        public string HayvanAd { get; set; } = string.Empty;
        public string HayvanTur { get; set; } = string.Empty;
        public string HayvanIrk { get; set; } = string.Empty;
        public DateTime HayvanDogumTarih { get; set; }
        public decimal HayvanKg { get; set; }
        public string SahipID { get; set; } = string.Empty;
        public IdentityUser? Sahip {  get; set; }
    }

