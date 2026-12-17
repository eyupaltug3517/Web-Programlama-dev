using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Servisler
{
    // Aşı sorguları tek yerde dursun diye. Hem sayfa hem MCP aracı bu servisi kullanır.
    public class AsiServisi
    {
        private readonly VetTakipDbContext _context;

        public AsiServisi(VetTakipDbContext context)
        {
            _context = context;
        }

        // Bir hayvanın aşı kayıtları (hayvan detay sayfası).
        // Hayvanın kullanıcıya ait olduğu controller'da önceden denetlenir.
        public async Task<List<AsiKaydi>> HayvaninAsilari(int hayvanId)
        {
            return await _context.AsiKayitlari
                .Where(a => a.EvcilHayvanId == hayvanId)
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToListAsync();
        }

        // Bir kullanıcının bütün hayvanlarının aşı kayıtları (asi_takvimi aracı).
        public async Task<List<AsiKaydi>> KullanicininAsilari(string kullaniciId)
        {
            return await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan!.SahipId == kullaniciId)
                .OrderBy(a => a.EvcilHayvan!.Ad)
                .ThenBy(a => a.UygulamaTarihi)
                .ToListAsync();
        }
    }
}
