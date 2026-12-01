
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerMusaitlikController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinerMusaitlikController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: VeterinerMusaitlik?veterinerId=1
        // Veterinerin haftalık çalışma saatleri + ekleme formu
        [HttpGet]
        public async Task<IActionResult> Index(int veterinerId)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
                return NotFound();

            await SayfaBilgileriniYukle(veteriner);

            return View(new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = DayOfWeek.Monday,
                BaslangicSaati = new TimeOnly(9, 0),
                BitisSaati = new TimeOnly(17, 0)
            });
        }

        // POST: VeterinerMusaitlik/Create
        // Yeni çalışma aralığı ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")]
            VeterinerMusaitlik model)
        {
            var veteriner = await _context.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == model.VeterinerId);

            if (veteriner == null)
                return NotFound();

            // Veteriner nesnesi formdan gelmiyor.
            ModelState.Remove(nameof(VeterinerMusaitlik.Veteriner));

            if (!Enum.IsDefined(model.Gun))
            {
                ModelState.AddModelError(
                    nameof(VeterinerMusaitlik.Gun),
                    "Geçerli bir gün seçiniz.");
            }

            if (model.BitisSaati <= model.BaslangicSaati)
            {
                ModelState.AddModelError(
                    nameof(VeterinerMusaitlik.BitisSaati),
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            }

            // Aynı gün için çakışan bir aralık var mı?
            // İki aralık çakışır: yeniBaslangic < eskiBitis && eskiBaslangic < yeniBitis
            bool cakisiyor = await _context.VeterinerMusaitlikleri
                .AnyAsync(m =>
                    m.VeterinerId == model.VeterinerId &&
                    m.Gun == model.Gun &&
                    model.BaslangicSaati < m.BitisSaati &&
                    m.BaslangicSaati < model.BitisSaati);

            if (cakisiyor)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Bu gün için girilen saatler mevcut bir çalışma aralığıyla çakışıyor.");
            }

            if (!ModelState.IsValid)
            {
                await SayfaBilgileriniYukle(veteriner);
                return View(nameof(Index), model);
            }

            _context.VeterinerMusaitlikleri.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Çalışma saati eklendi.";

            return RedirectToAction(nameof(Index),
                new { veterinerId = model.VeterinerId });
        }

        // POST: VeterinerMusaitlik/Delete/5
        // Çalışma aralığını sil
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var musaitlik = await _context.VeterinerMusaitlikleri
                .FindAsync(id);

            if (musaitlik == null)
                return NotFound();

            int veterinerId = musaitlik.VeterinerId;

            _context.VeterinerMusaitlikleri.Remove(musaitlik);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Çalışma saati silindi.";

            return RedirectToAction(nameof(Index),
                new { veterinerId });
        }

        // Liste ve başlık bilgileri hem GET hem hatalı POST'ta lazım
        private async Task SayfaBilgileriniYukle(Veteriner veteriner)
        {
            var araliklar = await _context.VeterinerMusaitlikleri
                .AsNoTracking()
                .Where(m => m.VeterinerId == veteriner.Id)
                .ToListAsync();

            // Pazartesi ilk, Pazar son olacak şekilde sırala
            ViewBag.Musaitlikler = araliklar
                .OrderBy(m => ((int)m.Gun + 6) % 7)
                .ThenBy(m => m.BaslangicSaati)
                .ToList();

            ViewBag.VeterinerAdi = $"{veteriner.Ad} {veteriner.Soyad}";
        }

        // Görünümlerde gün adlarını Türkçe yazmak için
        public static string GunAdi(DayOfWeek gun) => gun switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            _ => "Pazar"
        };
    }
}
