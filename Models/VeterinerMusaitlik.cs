using System;
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models
{
    // Bir veterinerin haftanın belirli bir gününde
    // randevu kabul ettiği saat aralığı
    public class VeterinerMusaitlik
    {
        public int Id { get; set; }

        [Required]
        public int VeterinerId { get; set; }

        public Veteriner Veteriner { get; set; } = null!;

        [Required(ErrorMessage = "Gün seçimi zorunludur.")]
        public DayOfWeek Gun { get; set; }

        [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
        [DataType(DataType.Time)]
        public TimeOnly BaslangicSaati { get; set; }

        [Required(ErrorMessage = "Bitiş saati zorunludur.")]
        [DataType(DataType.Time)]
        public TimeOnly BitisSaati { get; set; }
    }
}
