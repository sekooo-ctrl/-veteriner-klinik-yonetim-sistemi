namespace VeterinerKlinik.Web.ViewModels
{
    // Veterinere hizmet atama ekranı
    public class VeterinerHizmetViewModel
    {
        public int VeterinerId { get; set; }

        public string VeterinerAdi { get; set; } = string.Empty;

        // Formdan işaretlenen hizmetlerin Id'leri
        public List<int> SeciliHizmetIdleri { get; set; } = new();

        // Ekranda gösterilecek tüm hizmetler
        public List<HizmetSecenegi> TumHizmetler { get; set; } = new();
    }

    public class HizmetSecenegi
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }
}
