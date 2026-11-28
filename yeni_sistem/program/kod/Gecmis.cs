// YENİ SİSTEM · GEÇMİŞ MAÇLAR: programın eski kayıtlarındaki (kalibrasyon_verisi.csv, mac_arsivi.csv) bütün maçlar yeni sistemle hesaplanır.
// Her maç YALNIZ kendinden önceki maçlarla (tablo, ikili maç, çapraz maç saatinden öncesine bakar; geleceği görmez).
// Oran: nesine_tum_oranlar.csv (önce 'son' kayıt), yoksa kayıttaki site oranı. Skor: takım listelerinden (maç kimliğiyle), yoksa kayıttan.
// Sonuç: kayit\gecmis.csv (her güncellemede baştan yazılır). C# 5.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace YeniSistem
{
    public sealed class GecmisKayit
    {
        public string Kod = ""; public DateTime Saat; public int Ev = -1, Dep = -1;
        public Dictionary<string, double> Oran = new Dictionary<string, double>();
    }

    public static class Gecmis
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static string[] Satirlar(string yol)
        {
            if (!File.Exists(yol)) return new string[0];
            using (FileStream fs = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8))
                return sr.ReadToEnd().Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        }

        static double Sayi(string s) { double v; return double.TryParse((s ?? "").Replace(',', '.'), NumberStyles.Float, Inv, out v) ? v : double.NaN; }

        // eski kayıtlardaki maçlar: kod -> saat, skor, site oranı (2,5 Üst / Alt)
        public static Dictionary<string, GecmisKayit> Oku(string veri)
        {
            Dictionary<string, GecmisKayit> d = new Dictionary<string, GecmisKayit>();
            foreach (string ad in new string[] { "kalibrasyon_verisi.csv", "mac_arsivi.csv" })
            {
                string[] L = Satirlar(Path.Combine(veri, ad)); if (L.Length < 2) continue;
                string[] h = L[0].Trim().TrimStart('\uFEFF').Split(';');
                int iK = Array.IndexOf(h, "kod"), iS = Array.IndexOf(h, "mac_saati"), iT = Array.IndexOf(h, "tarih");
                int iE = Array.IndexOf(h, "skor_ev"), iD = Array.IndexOf(h, "skor_dep"); if (iE < 0) { iE = Array.IndexOf(h, "ms_ev"); iD = Array.IndexOf(h, "ms_dep"); }
                int iU = Array.IndexOf(h, "nesine_25U"), iA = Array.IndexOf(h, "nesine_25A");
                string[] ekAd = new string[] { "MS1", "MS2", "KGV", "KGY" }; int[] ekI = new int[4];
                for (int q = 0; q < 4; q++) ekI[q] = Array.IndexOf(h, "nesine_" + ekAd[q]);
                if (iK < 0) continue;
                for (int r = 1; r < L.Length; r++)
                {
                    string[] c = L[r].TrimEnd('\r').Split(';'); if (c.Length < h.Length) continue;
                    string kod = c[iK].Trim(); if (kod.Length == 0 || kod.Length > 12) continue;
                    long tmp; if (!long.TryParse(kod, out tmp)) continue;
                    GecmisKayit g; if (!d.TryGetValue(kod, out g)) { g = new GecmisKayit(); g.Kod = kod; d[kod] = g; }
                    string sa = iS >= 0 ? c[iS] : (iT >= 0 ? c[iT] : "");
                    DateTime z; if (g.Saat == DateTime.MinValue && sa.Length >= 16 && DateTime.TryParseExact(sa.Substring(0, 16).Replace('T', ' '), "yyyy-MM-dd HH:mm", Inv, DateTimeStyles.None, out z)) g.Saat = z;
                    int e, dp; if (g.Ev < 0 && iE >= 0 && iD >= 0 && int.TryParse(c[iE], out e) && int.TryParse(c[iD], out dp) && e >= 0 && dp >= 0) { g.Ev = e; g.Dep = dp; }
                    double u = iU >= 0 ? Sayi(c[iU]) : double.NaN, a = iA >= 0 ? Sayi(c[iA]) : double.NaN;
                    if (!g.Oran.ContainsKey("25U") && u > 1) g.Oran["25U"] = u;
                    if (!g.Oran.ContainsKey("25A") && a > 1) g.Oran["25A"] = a;
                    for (int q = 0; q < 4; q++) { if (ekI[q] < 0 || g.Oran.ContainsKey(ekAd[q])) continue; double v = Sayi(c[ekI[q]]); if (v > 1) g.Oran[ekAd[q]] = v; }
                }
            }
            // sitenin kaydedilen oranları (önce 'son', yoksa en son satır); kayıttaki orandan önce gelir
            string[] O = Satirlar(Path.Combine(veri, "nesine_tum_oranlar.csv"));
            Dictionary<string, bool> son = new Dictionary<string, bool>();
            for (int r = 1; r < O.Length; r++)
            {
                string[] c = O[r].TrimEnd('\r').TrimStart('\uFEFF').Split(';'); if (c.Length < 5) continue;
                GecmisKayit g; if (!d.TryGetValue(c[0], out g)) continue;
                bool s = c[2] == "son"; bool vardi; if (son.TryGetValue(c[0], out vardi) && vardi && !s) continue;
                foreach (string part in c[4].Split('|'))
                {
                    string[] p = part.Split(':'); if (p.Length < 3) continue;
                    string[] ad = null;
                    if (p[0] == "12" && p[1] == "2.50") ad = new string[] { "25A", "25U" };
                    else if (p[0] == "1" && p[1] == "0.00") ad = new string[] { "MS1", "MSX", "MS2" };
                    else if (p[0] == "38" && p[1] == "0.00") ad = new string[] { "KGV", "KGY" };
                    else if (p[0] == "11" && p[1] == "1.50") ad = new string[] { "15A", "15U" };
                    else if (p[0] == "13" && p[1] == "3.50") ad = new string[] { "35A", "35U" };
                    if (ad == null) continue;
                    foreach (string o in p[2].Split('/'))
                    {
                        string[] q = o.Split('='); if (q.Length != 2) continue; double v = Sayi(q[1]); if (!(v > 1)) continue;
                        int ni; if (int.TryParse(q[0], out ni) && ni >= 1 && ni <= ad.Length) g.Oran[ad[ni - 1]] = v;
                    }
                    son[c[0]] = s;
                }
            }
            return d;
        }

        // hesap: maç arşivde (maç kimliğiyle) bulunur, tablo maç saatinden önceki maçlarla kurulur
        public static List<Tahmin> Hesapla(Dictionary<string, GecmisKayit> kayit, Dictionary<string, MacBilgi> bilgi, Dictionary<string, List<Mac>> arsiv, DateTime simdi)
        {
            List<Tahmin> l = new List<Tahmin>();
            foreach (GecmisKayit g in kayit.Values)
            {
                MacBilgi mb; if (!bilgi.TryGetValue(g.Kod, out mb)) continue;
                Tahmin t = new Tahmin(); t.Kod = g.Kod; t.Mid = mb.Mid; t.Ev = mb.EvAd; t.Dep = mb.DepAd; t.Lig = mb.LigAd + " " + mb.Sezon; t.Saat = g.Saat; t.Kayit = "geçmiş";
                foreach (KeyValuePair<string, double> kv in g.Oran) t.Oranlar[kv.Key] = kv.Value;
                string k = SiteVeri.LigAnahtari(arsiv, mb.LigTid, mb.Sezon);
                Mac m = null;
                if (k != null) { foreach (Mac x in arsiv[k]) if (x.Id == mb.Mid) { m = x; break; } }
                if (m == null)
                {
                    if (g.Saat == DateTime.MinValue || g.Saat > simdi || g.Ev < 0) continue;   // oynanmamış / bilinmeyen maç listeye girmez
                    t.SkorEv = g.Ev; t.SkorDep = g.Dep; t.Durum = k == null ? "lig arşivde yok" : "maç arşivde yok"; l.Add(t); continue;
                }
                t.Saat = m.Zaman; t.SkorEv = m.GolEv; t.SkorDep = m.GolDep;
                MsTahmin ms = Adim4.Hesapla(arsiv[k], m.Zaman, m.EvId, m.DepId);
                if (!ms.Gecerli) { t.Durum = ms.Neden; l.Add(t); continue; }
                GolAraligi ga = Adim5.Hesapla(ms); AltUst a = Adim9.Hesapla(ms, ga);
                t.MacEv = ms.MacEv; t.MacDep = ms.MacDep;
                t.Ms1 = ms.P1; t.MsX = ms.PX; t.Ms2 = ms.P2; t.BekEv = ms.LamEv; t.BekDep = ms.LamDep;
                t.G01 = ga.G01; t.G23 = ga.G23; t.G45 = ga.G45; t.G6 = ga.G6;
                t.U15 = a.Ust15; t.U25 = a.Ust25; t.U35 = a.Ust35; t.U45 = a.Ust45; t.Aralik = a.EnOlasiAralik;
                t.Sut = ms.SutKullanildi; t.Ikili = ms.IkiliKullanildi; t.Capraz = ms.CaprazKullanildi;
                KararSonuc kr = Karar.Ver(ms, a, t.Oranlar);
                t.Oyna = kr.Oyna; t.Bahis = kr.Bahis; t.Yuzde = kr.Yuzde; t.Oran = kr.Oran; t.KararNeden = kr.Neden;
                t.Hesaplandi = true; t.Durum = "tamam";
                if (t.Oyna) t.Tuttu = Kayit.BahisTuttu(t.Bahis, t.SkorEv, t.SkorDep) ? "evet" : "hayır";
                l.Add(t);
            }
            l.Sort(delegate (Tahmin a, Tahmin b) { return a.Saat.CompareTo(b.Saat); });
            return l;
        }

        public static string Anahtar(string bahis) { for (int i = 0; i < Karar.Ad.Length; i++) if (Karar.Ad[i] == bahis) return Karar.Anahtar[i]; return bahis; }

        // programın kayıt dosyasına (kalibrasyon_verisi.csv) yeni sistemin yüzdeleri ve kararı yazılır; eski karar karar_eski'de kalır.
        // Dosya yazım anında yeniden okunur (bu arada eklenen satır kaybolmaz); önce .tmp, sonra yerine geçer, eskisi _yedek. Değişen satır sayısı döner.
        public static int KayitYaz(string yol, System.Collections.IDictionary map)
        {
            if (map == null || map.Count == 0 || !File.Exists(yol)) return 0;
            string[] L = File.ReadAllLines(yol, Encoding.UTF8); if (L.Length < 2) return 0;
            string[] h = L[0].TrimStart('\uFEFF').Split(';');
            Dictionary<string, int> ix = new Dictionary<string, int>(); for (int i = 0; i < h.Length; i++) ix[h[i]] = i;
            foreach (string need in new string[] { "kod", "url", "karar", "karar_bahis", "karar_yuzde", "karar_not", "karar_tuttu", "skor_ev", "skor_dep" }) if (!ix.ContainsKey(need)) return 0;
            // eski hesabın ara yüzdeleri temizlenir (Kayıtlar önce son_* yüzdesini gösterir; eski "son yüzde" yeni sistemin yüzdesinin önüne geçiyordu)
            List<string> biziy = new List<string>();
            foreach (string c in h) if (c.StartsWith("biz_IY", StringComparison.Ordinal) || c.StartsWith("son_", StringComparison.Ordinal) || c.StartsWith("taban_", StringComparison.Ordinal) || c.StartsWith("once_", StringComparison.Ordinal) || c == "bagli_ms") biziy.Add(c);
            System.Text.RegularExpressions.Regex rk = new System.Text.RegularExpressions.Regex(@"(?i)(?:istatistik\.nesine\.com/|mac-merkezi/\d{8}/)(\d+)");
            StringBuilder sb = new StringBuilder(); sb.Append(L[0].TrimStart('\uFEFF')).Append("\r\n"); int n = 0;
            for (int r = 1; r < L.Length; r++)
            {
                if (L[r].Length == 0) continue;
                string[] c = L[r].Split(';');
                string kod = c.Length > ix["kod"] ? c[ix["kod"]] : "";
                if (kod.Length == 0 && c.Length > ix["url"]) { System.Text.RegularExpressions.Match m = rk.Match(c[ix["url"]]); if (m.Success) kod = m.Groups[1].Value; }
                Tahmin t = kod.Length > 0 && map.Contains(kod) ? map[kod] as Tahmin : null;
                if (t == null || c.Length < h.Length) { sb.Append(L[r]).Append("\r\n"); continue; }
                Action<string, string> set = delegate (string col, string v) { int i; if (ix.TryGetValue(col, out i) && i < c.Length) c[i] = v; };
                Func<string, string> get = delegate (string col) { int i; return ix.TryGetValue(col, out i) && i < c.Length ? c[i] : ""; };
                if (get("karar_eski").Length == 0 && get("karar_yol") != "yeni sistem") { set("karar_eski", get("karar")); set("karar_bahis_eski", get("karar_bahis")); set("karar_tuttu_eski", get("karar_tuttu")); }
                bool ok = t.Hesaplandi;
                Func<double, string> f = delegate (double v) { return ok ? v.ToString("0.####", Inv) : ""; };
                set("biz_MS1", f(t.Ms1)); set("biz_MSX", f(t.MsX)); set("biz_MS2", f(t.Ms2)); set("biz_25U", f(t.U25)); set("biz_25A", f(1 - t.U25));
                set("biz_KGV", f(t.KgVar)); set("biz_KGY", f(1 - t.KgVar)); set("biz_01", f(t.G01)); set("biz_23", f(t.G23)); set("biz_45", f(t.G45)); set("biz_6", f(t.G6));
                foreach (string col in biziy) set(col, "");
                set("gol_aralik", "45");
                bool oy = ok && t.Oyna;
                set("karar", oy ? "oyna" : "oynama");
                set("karar_bahis", oy ? Anahtar(t.Bahis) : "");
                set("karar_yuzde", oy ? Math.Round(100 * t.Yuzde).ToString(Inv) : "");
                set("karar_not", (ok ? t.KararNeden : t.Durum).Replace(';', ','));
                set("karar_yol", "yeni sistem"); set("karar_kural", Karar.Surum); set("oranlar_katiliyor", "");
                string kt = "";
                if (oy)
                {
                    int he, ae;
                    if (int.TryParse(get("skor_ev"), out he) && int.TryParse(get("skor_dep"), out ae)) kt = Kayit.BahisTuttu(t.Bahis, he, ae) ? "1" : "0";
                    else if (t.SkorEv >= 0) kt = Kayit.BahisTuttu(t.Bahis, t.SkorEv, t.SkorDep) ? "1" : "0";
                }
                set("karar_tuttu", kt);
                if (get("skor_ev").Length == 0 && t.SkorEv >= 0 && t.Saat < DateTime.UtcNow.AddHours(3)) { set("skor_ev", t.SkorEv.ToString()); set("skor_dep", t.SkorDep.ToString()); if (get("skor_kaynagi").Length == 0) set("skor_kaynagi", "site"); }   // 162
                foreach (string col in new string[] { "deger_bahis", "deger_yuzde", "deger_oran", "deger_tuttu", "xg_onay" }) set(col, "");
                string yeni = string.Join(";", c); if (yeni != L[r]) n++;
                sb.Append(yeni).Append("\r\n");
            }
            if (n == 0) return 0;
            string tmp = yol + ".tmp";
            File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(true));
            string yedek = Path.Combine(Path.GetDirectoryName(yol), Path.GetFileNameWithoutExtension(yol) + "_yedek" + Path.GetExtension(yol));
            for (int d = 0; ; d++)
            {
                try { File.Replace(tmp, yol, yedek); break; }
                catch (IOException) { if (d >= 9) throw; System.Threading.Thread.Sleep(1000 * (d + 1)); }   // 162: kayıt o an başka yerden yazılıyorsa bekle
                catch (UnauthorizedAccessException) { if (d >= 9) throw; System.Threading.Thread.Sleep(1000 * (d + 1)); }
            }
            return n;
        }
    }
}
