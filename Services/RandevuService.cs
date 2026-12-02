using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Services
{
    // Randevu ile ilgili iş kuralları tek yerde durur.
    // MVC ekranları, REST API ve MCP araçları bu servisi kullanacak;
    // böylece aynı kural üç yerde ayrı ayrı yazılmaz.
    public class RandevuService
    {
        // Uygun saatler listelenirken kaç dakikada bir
        // aday başlangıç saati üretileceği
        public const int SaatAdimiDakika = 30;

        private readonly ApplicationDbContext _context;

        public RandevuService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Veteriner bu hizmeti veriyor mu?
        // (Veteriner - Hizmet çoka çok ilişkisi üzerinden bakılır)
        public async Task<bool> HizmetiVeriyorMu(int veterinerId, int hizmetId)
        {
            return await _context.Veterinerler
                .AnyAsync(v =>
                    v.Id == veterinerId &&
                    v.Hizmetler.Any(h => h.Id == hizmetId));
        }

        // Randevunun başlangıcından bitişine kadar olan süre,
        // veterinerin o günkü çalışma aralıklarından birinin
        // TAMAMEN içinde mi? (hizmet süresi dahil)
        public async Task<bool> CalismaSaatiIcindeMi(
            int veterinerId,
            DateTime baslangic,
            int sureDakika)
        {
            var bitis = baslangic.AddMinutes(sureDakika);

            // Randevu gece yarısını geçemez
            if (bitis.Date != baslangic.Date)
                return false;

            var baslangicSaati = TimeOnly.FromDateTime(baslangic);
            var bitisSaati = TimeOnly.FromDateTime(bitis);

            // O günün çalışma aralıklarını çek
            var araliklar = await _context.VeterinerMusaitlikleri
                .AsNoTracking()
                .Where(m =>
                    m.VeterinerId == veterinerId &&
                    m.Gun == baslangic.DayOfWeek)
                .ToListAsync();

            // Örnek: aralık 09:00-12:00, hizmet 45 dk
            // 11:00 -> 11:45 bitiyor, sığar
            // 11:30 -> 12:15 bitiyor, sığmaz
            return araliklar.Any(m =>
                m.BaslangicSaati <= baslangicSaati &&
                bitisSaati <= m.BitisSaati);
        }

        // Randevu alınabilir mi?
        // Uygun değilse kullanıcıya gösterilecek hata mesajını,
        // uygunsa null döner.
        // (Başka randevularla çakışma kontrolü sonraki adımda eklenecek.)
        public async Task<string?> UygunlukHatasi(
            int veterinerId,
            int hizmetId,
            DateTime baslangic)
        {
            if (baslangic <= DateTime.Now)
                return "Geçmiş bir tarih veya saat için randevu alınamaz.";

            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet == null)
                return "Seçilen hizmet bulunamadı.";

            if (!await HizmetiVeriyorMu(veterinerId, hizmetId))
                return "Seçilen veteriner bu hizmeti vermiyor.";

            if (!await CalismaSaatiIcindeMi(
                    veterinerId, baslangic, hizmet.SureDakika))
            {
                return "Seçilen saat, veterinerin çalışma saatleri " +
                       "dışında kalıyor (hizmet süresi dahil).";
            }

            return null;
        }

        // Verilen gün için, hizmet süresinin sığdığı
        // aday başlangıç saatlerini listeler.
        public async Task<List<DateTime>> UygunSaatler(
            int veterinerId,
            int hizmetId,
            DateOnly tarih)
        {
            var sonuc = new List<DateTime>();

            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == hizmetId);

            if (hizmet == null ||
                !await HizmetiVeriyorMu(veterinerId, hizmetId))
            {
                return sonuc;
            }

            var araliklar = await _context.VeterinerMusaitlikleri
                .AsNoTracking()
                .Where(m =>
                    m.VeterinerId == veterinerId &&
                    m.Gun == tarih.DayOfWeek)
                .ToListAsync();

            foreach (var aralik in araliklar.OrderBy(m => m.BaslangicSaati))
            {
                var aday = tarih.ToDateTime(aralik.BaslangicSaati);
                var aralikBitis = tarih.ToDateTime(aralik.BitisSaati);

                // Hizmet bitişi aralığın sonunu geçmediği sürece
                // SaatAdimiDakika aralıklarla ilerle
                while (aday.AddMinutes(hizmet.SureDakika) <= aralikBitis)
                {
                    // Geçmiş saatleri gösterme
                    if (aday > DateTime.Now)
                        sonuc.Add(aday);

                    aday = aday.AddMinutes(SaatAdimiDakika);
                }
            }

            return sonuc;
        }
    }
}
