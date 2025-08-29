namespace BinaYonetimSistemiAPI.Models.Dtos
{
    public class DashboardDto
    {
        // Tüm roller için ortak
        public int OnayBekleyenDekontSayisi { get; set; }

        // Sadece Sakin için
        public decimal? AylikToplamBorc { get; set; }
        public decimal? AylikOdenenTutar { get; set; }
        public decimal? AylikKalanBorc { get; set; }

        // Sadece Yönetici/Admin için
        public decimal? YonetimdekiToplamBorc { get; set; }
        public decimal? YonetimdekiOdenenTutar { get; set; }
        public decimal? YonetimdekiKalanTutar { get; set; }
        public int OnaylanacakToplamDekont { get; set; }
        public int ToplamAktifSakin { get; set; }
    }   
}