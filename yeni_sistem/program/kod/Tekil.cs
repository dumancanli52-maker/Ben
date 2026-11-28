// YENİ SİSTEM · TEK MAÇ: programın analiz ekranları (Tek maç, Kupon, toplu analiz) bir maçı buradan hesaplar (Excel motorunun yerine).
// Maç kodu -> sitenin maç bilgisi, lig tablosu, ligdeki takımların maç listeleri (önbellekli) -> zincir -> karar.
// Maç öncesi: tablo maç saatinden önceki maçlarla, tablo kontrolü (site tablosuyla en çok 1 maç fark), oran bültenden.
// Geçmiş maç: tablo maçtan önceki maçlarla (geleceğe bakmaz), skor takım listesinden, oran kayıtlardan (nesine_tum_oranlar / kayıt).
// Arşiv bellekte tutulur, yalnız değişen takım listeleri yeniden okunur. C# 5.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace YeniSistem
{
    public static class Tekil
    {
        static readonly object kilit = new object();
        static Dictionary<string, List<Mac>> arsiv = new Dictionary<string, List<Mac>>();
        static HashSet<string> gorulen = new HashSet<string>();
        static Dictionary<string, DateTime> okunan = new Dictionary<string, DateTime>();
        static List<BultenMac> bulten; static DateTime bultenZaman = DateTime.MinValue;
        static Dictionary<string, GecmisKayit> gecmisOran; static DateTime gecmisZaman = DateTime.MinValue;
        public static int BultenDakika = 15;

        static string Yol(string onbellek, string yol) { return Path.Combine(onbellek, yol.Replace('/', '_') + ".json"); }

        // takım listelerini arşive ekler (yalnız yeni ya da değişmiş dosyalar)
        static void ArsiveAl(string onbellek, IEnumerable<string> takimlar)
        {
            bool degisti = false;
            foreach (string tid in takimlar)
            {
                string f = Yol(onbellek, "Team/" + tid + "/Matches"); if (!File.Exists(f)) continue;
                DateTime z = File.GetLastWriteTimeUtc(f); DateTime eski;
                if (okunan.TryGetValue(f, out eski) && eski == z) continue;
                try { if (SiteVeri.ArsiveEkle(File.ReadAllText(f, Encoding.UTF8), arsiv, gorulen) > 0) degisti = true; } catch { }
                okunan[f] = z;
            }
            if (degisti || !Ek5.Hazir) { SiteVeri.Sirala(arsiv); Ek5.Hazirla(arsiv); Ek7.Hazirla(arsiv); }
        }

        static Dictionary<string, double> BultenOrani(string onbellek, string kod, out DateTime saat)
        {
            saat = DateTime.MinValue;
            if (bulten == null || (DateTime.Now - bultenZaman).TotalMinutes > BultenDakika)
            {
                string f = Path.Combine(onbellek, "bulten.json"); string j = null;
                if (Motor.SadeceOnbellek && File.Exists(f)) j = File.ReadAllText(f, Encoding.UTF8);
                else { try { j = Motor.Indir(Motor.BultenAdres); File.WriteAllText(f, j, new UTF8Encoding(false)); } catch { if (File.Exists(f)) j = File.ReadAllText(f, Encoding.UTF8); } }
                if (j != null) { bulten = SiteVeri.Bulten(j); bultenZaman = DateTime.Now; }
            }
            if (bulten != null) foreach (BultenMac b in bulten) if (b.Kod == kod) { saat = b.Saat; return b.Oran; }
            return null;
        }

        // maç listesinde maçın saati (oynanmamış maç da listede var)
        static DateTime ListedekiSaat(string json, string mid)
        {
            object d = Json.Al(Json.Oku(json), "d");
            foreach (object tl in Json.Liste(d, "TML"))
                foreach (object b in Json.Liste(tl, "TT"))
                    foreach (object tm in Json.Liste(b, "TMS"))
                        foreach (object m in Json.Liste(tm, "ML"))
                        {
                            if (Json.Yazi(m, "MID") != mid) continue;
                            string md = Json.Yazi(m, "MD"); DateTime z;
                            if (md.Length >= 16 && DateTime.TryParseExact(md.Substring(0, 16).Replace('T', ' '), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out z)) return z;
                        }
            return DateTime.MinValue;
        }

        // kok: yeni sistemin veri klasörü (veri\ önbellek); kayitKlasoru: programın kayıt klasörü (geçmiş oranlar için)
        // 160: ekrandan (Tek maç, Kupon) gelen analiz önce gelir: arka plandaki kayıt işi OnBekleyen > 0 iken bekler
        static int onBekleyen;
        public static int OnBekleyen { get { return System.Threading.Thread.VolatileRead(ref onBekleyen); } }
        public static int IkiTakimYasSaat = 6;   // 160: maç öncesinde iki takımın listesi bundan eskiyse yenilenir (önce 1 saat: site istekleri kısıyordu)

        public static Tahmin Analiz(string kok, string kayitKlasoru, string kod, bool gecmis)
        {
            System.Threading.Interlocked.Increment(ref onBekleyen);
            try { return Analiz(kok, kayitKlasoru, kod, gecmis, false); }
            finally { System.Threading.Interlocked.Decrement(ref onBekleyen); }
        }

        // sadeceOnbellek: siteye gidilmez, yalnız bilgisayardaki veriyle (kayıtların toplu hesabı; site isteklerimizi kısarken beklemesin)
        public static Tahmin Analiz(string kok, string kayitKlasoru, string kod, bool gecmis, bool sadeceOnbellek)
        {
            lock (kilit)
            {
                Motor.SadeceOnbellek = sadeceOnbellek;
                try { return AnalizIc(kok, kayitKlasoru, kod, gecmis); }
                finally { Motor.SadeceOnbellek = false; }
            }
        }

        static Tahmin AnalizIc(string kok, string kayitKlasoru, string kod, bool gecmis)
        {
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
            string onbellek = Path.Combine(kok, "veri"); Directory.CreateDirectory(onbellek);
            Tahmin t = new Tahmin(); t.Kod = kod; t.Kayit = DateTime.UtcNow.AddHours(3).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            MacBilgi mb = SiteVeri.Bilgi(Motor.Getir(onbellek, "HeadToHead/" + kod + "/Header", -1));
            if (mb == null) { t.Durum = "site maç bilgisi vermedi"; return t; }
            t.Mid = mb.Mid; t.Ev = mb.EvAd; t.Dep = mb.DepAd; t.Lig = mb.LigAd + " " + mb.Sezon;
            Dictionary<string, int> so = SiteVeri.Tablo(Motor.Getir(onbellek, "HeadToHead/" + kod + "/LeagueTable", gecmis ? -1 : Motor.TabloYasSaat));
            // takım listeleri: iki takım her zaman taze, ligdeki diğerleri 12 saatte bir (geçmiş maçta yalnız eksikse)
            List<string> ikili = new List<string> { "Team/" + mb.EvTid + "/Matches", "Team/" + mb.DepTid + "/Matches" };
            Motor.HepsiniGetir(onbellek, ikili, gecmis ? Motor.ListeYasSaat : IkiTakimYasSaat, "Takım listesi");
            List<string> takim = new List<string> { mb.EvTid, mb.DepTid }; List<string> yol = new List<string>();
            if (so != null) foreach (string k in so.Keys) if (k != mb.EvTid && k != mb.DepTid) { takim.Add(k); yol.Add("Team/" + k + "/Matches"); }
            Motor.HepsiniGetir(onbellek, yol, gecmis ? -1 : Motor.ListeYasSaat, "Takım listesi");
            ArsiveAl(onbellek, takim);

            string lk = SiteVeri.LigAnahtari(arsiv, mb.LigTid, mb.Sezon);
            DateTime bultenSaat; Dictionary<string, double> oran = BultenOrani(onbellek, kod, out bultenSaat);
            DateTime kesim = DateTime.MinValue; Mac oynanan = null;
            if (lk != null) foreach (Mac m in arsiv[lk]) if (m.Id == mb.Mid) { oynanan = m; break; }
            if (gecmis && oynanan == null)
            {
                // biten maç listede yok: iki takımın listesi hemen yenilenir, bir kez daha bakılır
                Motor.HepsiniGetir(onbellek, ikili, 0, "Takım listesi"); ArsiveAl(onbellek, takim);
                lk = SiteVeri.LigAnahtari(arsiv, mb.LigTid, mb.Sezon);
                if (lk != null) foreach (Mac m in arsiv[lk]) if (m.Id == mb.Mid) { oynanan = m; break; }
            }
            if (gecmis)
            {
                if (gecmisOran == null || (DateTime.Now - gecmisZaman).TotalMinutes > 30) { gecmisOran = Gecmis.Oku(kayitKlasoru); gecmisZaman = DateTime.Now; }
                GecmisKayit gk; gecmisOran.TryGetValue(kod, out gk);
                if (gk != null && gk.Oran.Count > 0) oran = gk.Oran;
                if (oynanan != null) { kesim = oynanan.Zaman; t.SkorEv = oynanan.GolEv; t.SkorDep = oynanan.GolDep; t.IyEv = oynanan.IyEv; t.IyDep = oynanan.IyDep; }
                else
                {
                    // site skoru vermemiş (ya da maç listeye henüz düşmemiş): saat sitenin listesinden ya da kayıttan, skor kayıttan
                    string f = Yol(onbellek, "Team/" + mb.EvTid + "/Matches"); if (File.Exists(f)) kesim = ListedekiSaat(File.ReadAllText(f, Encoding.UTF8), mb.Mid);
                    if (kesim == DateTime.MinValue && gk != null) kesim = gk.Saat;
                    if (kesim == DateTime.MinValue) { t.Durum = lk == null ? "lig arşivde yok" : "maçın saati bulunamadı"; return t; }
                    if (gk != null && gk.Ev >= 0) { t.SkorEv = gk.Ev; t.SkorDep = gk.Dep; }
                }
            }
            else
            {
                kesim = bultenSaat;
                if (kesim == DateTime.MinValue) { string f = Yol(onbellek, "Team/" + mb.EvTid + "/Matches"); if (File.Exists(f)) kesim = ListedekiSaat(File.ReadAllText(f, Encoding.UTF8), mb.Mid); }
                if (kesim == DateTime.MinValue) { t.Durum = "maçın saati bulunamadı"; return t; }
                if (oynanan != null) { t.SkorEv = oynanan.GolEv; t.SkorDep = oynanan.GolDep; t.IyEv = oynanan.IyEv; t.IyDep = oynanan.IyDep; }
            }
            t.Saat = kesim;
            if (oran != null) foreach (KeyValuePair<string, double> kv in oran) t.Oranlar[kv.Key] = kv.Value;
            if (lk == null) { t.Durum = "lig arşivde yok"; return t; }
            MsTahmin ms = Adim4.Hesapla(arsiv[lk], kesim, mb.EvTid, mb.DepTid);
            t.MacEv = ms.MacEv; t.MacDep = ms.MacDep;
            if (!ms.Gecerli) { t.Durum = ms.Neden; return t; }
            if (!gecmis)
            {
                if (so == null) { t.Durum = "sitede tablo yok"; return t; }
                if (!so.ContainsKey(mb.EvTid) || !so.ContainsKey(mb.DepTid)) { t.Durum = "takım site tablosunda yok"; return t; }
                t.SiteMacEv = so[mb.EvTid]; t.SiteMacDep = so[mb.DepTid];
                if (Math.Abs(ms.MacEv - t.SiteMacEv) > 1 || Math.Abs(ms.MacDep - t.SiteMacDep) > 1) { t.Durum = "tablo eksik (arşiv " + ms.MacEv + "/" + ms.MacDep + ", site " + t.SiteMacEv + "/" + t.SiteMacDep + ")"; return t; }
            }
            GolAraligi g = Adim5.Hesapla(ms); AltUst a = Adim9.Hesapla(ms, g);
            t.Ms1 = ms.P1; t.MsX = ms.PX; t.Ms2 = ms.P2; t.BekEv = ms.LamEv; t.BekDep = ms.LamDep;
            t.G01 = g.G01; t.G23 = g.G23; t.G45 = g.G45; t.G6 = g.G6;
            t.U15 = a.Ust15; t.U25 = a.Ust25; t.U35 = a.Ust35; t.U45 = a.Ust45; t.Aralik = a.EnOlasiAralik;
            t.Sut = ms.SutKullanildi; t.Ikili = ms.IkiliKullanildi; t.Capraz = ms.CaprazKullanildi;
            int n = ms.Skor.GetLength(0); double kg = 0;
            for (int i = 1; i < n; i++) for (int j = 1; j < n; j++) kg += ms.Skor[i, j];
            t.KgVar = kg;
            // puan tablosu (sıra, puan)
            try
            {
                Tablo tb = Adim1.Kur(arsiv[lk], kesim, mb.EvTid);
                Satir se, sd;
                if (tb.Takim.TryGetValue(mb.EvTid, out se) && tb.Takim.TryGetValue(mb.DepTid, out sd))
                { t.TabloN = tb.Satirlar.Count; t.SiraEv = se.Sira; t.SiraDep = sd.Sira; t.PuanEv = se.P; t.PuanDep = sd.P; }
            }
            catch { }
            KararSonuc kr = Karar.Ver(ms, a, t.Oranlar);
            t.Oyna = kr.Oyna; t.Bahis = kr.Bahis; t.Yuzde = kr.Yuzde; t.Oran = kr.Oran; t.KararNeden = kr.Neden;
            t.Hesaplandi = true; t.Durum = "tamam";
            if (t.Oyna && t.SkorEv >= 0 && gecmis) t.Tuttu = Kayit.BahisTuttu(t.Bahis, t.SkorEv, t.SkorDep) ? "evet" : "hayır";
            return t;
        }
    }
}
