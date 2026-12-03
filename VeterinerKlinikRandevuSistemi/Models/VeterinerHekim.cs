using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikRandevuSistemi.Models
{
    public class VeterinerHekim
    {
        public int Id { get; set; }
        public string HekimAdSoyad { get; set; } = string.Empty;
        public string KullaniciId { get; set; } = string.Empty;
        public IdentityUser? Kullanici { get; set; }

    }
}
