// YENİ SİSTEM · KARAR (kullanıcının 9. şartı: her şart bizim yüzde dilimimize girince OYNA)
// Şartlar: bahsin yüzdesi kendi diliminde + sitenin oranı 1,30 ve üstü + Adım 4 geçerli (tablo kontrolü Tahmin.ps1'de).
// Maç başı tek bahis: birden çok bahis uyarsa yüzdesi kendi dilim başına en uzak olan.
// Dilimler (28.11.2026): 4.610 oranlı geçmiş maçta öğrenildi (en az 60 maç, en az %62 tutmuş dilim; 12+ puan genişlik).
// Kural önce tek / çift gün öğren-sına ile sınandı: aynı maçlarda eski program %59,3, yeni %62,9 (OKUBENI.md, Karar adımı). C# 5.
using System;
using System.Collections.Generic;

namespace YeniSistem
{
    public sealed class KararSonuc
    {
        public bool Oyna; public string Bahis = "", Neden = "", Diger = "";   // Diger: şartı geçen öbür bahisler
        public double Yuzde, Oran;
    }

    public static class Karar
    {
        public const double OranEnAz = 1.30;
        public const string Surum = "yeni sistem 4";   // kayıtlarda karar_kural; değişince kayıtlar yeniden hesaplanır
        // 28.11.2026 (4. hâl), kullanıcının 9. şartı "hepsi tutuyorsa OYNA": her bahis kendi yüzde dilimine bakılır (dilim: geçmişte en az 60 maç, %59+ tutmuş; oran 1,30+).
        // İki sınamanın İKİSİNDE de tutan bahisler OYNA'ya girer: 4.610 oranlı maç ve kullanıcının kayıtlarından 1.496 maç (programın kendi koduyla).
        //   1,5 Üst %67,5 / %66,7 · 2,5 Üst %65,3 / %74,1 · 2,5 Alt %61,8 / %69,0 · MS 1 %61,2 / %62,5. Birlikte 4.610 maçta 515 bahis %63,5 (yarılar %61,1 / %65,7), kâr -%9,6.
        // Girmeyenler (ikinci sınamada %59 altı): MS 2 %57,4, KG Var %55,0, KG Yok %54,2, 3,5 Alt %53,3. Dilimi hiç olmayan: beraberlik, 1,5 Alt, 3,5 Üst, gol aralıkları.
        public static readonly string[] Anahtar = new string[] { "15U", "25U", "25A", "MS1" };
        public static readonly string[] Ad = new string[] { "1,5 Üst", "2,5 Üst", "2,5 Alt", "MS 1" };
        public static readonly double[] Alt = new double[] { 0.60, 0.68, 0.60, 0.64 };
        public static readonly double[] Ust = new double[] { 0.72, 0.86, 0.72, 0.78 };
        public static readonly int[] GecmisMac = new int[] { 80, 98, 272, 85 };
        public static readonly double[] GecmisTuttu = new double[] { 0.675, 0.653, 0.618, 0.612 };

        // ekrandaki "Nasıl karar veriyoruz" yazısı: buradaki sabitlerden üretilir (kullanıcının 6. şartı)
        public static string Anlatim()
        {
            System.Text.StringBuilder s = new System.Text.StringBuilder();
            System.Globalization.CultureInfo tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            s.AppendLine("Zincir (her adım bir öncekinden destek alır):");
            s.AppendLine("  1. Puan tablosu: maçtan önceki bu sezon maçlarından (takımın grubu).");
            s.AppendLine("  2. İç-dış tablo: yalnız iç saha ve yalnız dış saha maçları.");
            s.AppendLine("  3. İlk yarı tablosu.");
            s.AppendLine("  4. Beklenen gol ve maç sonucu (1 / X / 2): tablo atma-yeme oranları x lig ortalaması; az maçlı takım lig ortalamasına çekilir;");
            s.AppendLine("     destekler: isabetli şut (veri varsa), ikili maçlar (son " + Ek5.Son + "), çapraz (son " + Ek7.Genel + " maç ve iç-dış son " + Ek7.IcDis + " maç).");
            s.AppendLine("  5. Gol aralıkları (0-1 / 2-3 / 4-5 / 6+): aynı skor dağılımından.");
            s.AppendLine("  6. Alt / Üst yüzdeleri: aynı skor dağılımından.");
            s.AppendLine("  Tablo kontrolü: iki takımın arşivdeki maç sayısı sitenin tablosuyla en çok 1 farklı olmalı; değilse hesap yapılmaz.");
            s.AppendLine();
            s.AppendLine("OYNA şartı (hepsi birden):");
            for (int i = 0; i < Anahtar.Length; i++)
                s.AppendLine("  " + Ad[i] + ": yüzde %" + Math.Round(Alt[i] * 100) + " ile %" + Math.Round(Ust[i] * 100) + " arasında (geçmişte bu dilimde " + GecmisMac[i] + " maç, %" + (GecmisTuttu[i] * 100).ToString("0.0", tr) + " tuttu)");
            s.AppendLine("  Dilimler: geçmişte o yüzde aralığında en az 60 maç, %59 ve üstü tutmuş; iki ayrı sınamada da tutan bahis.");
            s.AppendLine("  Sitenin oranı " + OranEnAz.ToString("0.00", tr) + " ve üstü (oran yalnız bu süzgeçte kullanılır, yüzdeye karışmaz).");
            s.AppendLine("  Şartı geçen bahislerin hepsi yazılır; OYNA olarak en değerlisi (dilimi geçmişte en çok tutan) verilir.");
            s.AppendLine();
            s.AppendLine("OYNA demeyenler (yüzdesi yine hesaplanır): MS 2, KG Var, KG Yok, 3,5 Alt (ikinci sınamada %59 altı); beraberlik, 1,5 Alt, 3,5 Üst, gol aralıkları (dilimi yok).");
            return s.ToString();
        }

        public static double KgVar(MsTahmin ms)
        {
            if (ms == null || ms.Skor == null) return double.NaN;
            int n = ms.Skor.GetLength(0); double kg = 0;
            for (int i = 1; i < n; i++) for (int j = 1; j < n; j++) kg += ms.Skor[i, j];
            return kg;
        }

        public static double Yuzde(string anahtar, MsTahmin ms, AltUst a)
        {
            switch (anahtar)
            {
                case "15U": return a.Ust15;
                case "25U": return a.Ust25;
                case "25A": return 1.0 - a.Ust25;
                case "35A": return 1.0 - a.Ust35;
                case "MS1": return ms.P1;
                case "MS2": return ms.P2;
                case "KGV": return KgVar(ms);
                case "KGY": return 1.0 - KgVar(ms);
            }
            return double.NaN;
        }

        // oran: bahis anahtarı -> sitenin oranı (yoksa anahtar yok). Uyanların hepsi Neden'de; en değerli (geçmişte en çok tutan dilim) OYNA.
        public static KararSonuc Ver(MsTahmin ms, AltUst a, Dictionary<string, double> oran)
        {
            KararSonuc k = new KararSonuc();
            if (ms == null || !ms.Gecerli || a == null || !a.Gecerli) { k.Neden = ms == null ? "hesap yok" : ms.Neden; return k; }
            System.Globalization.CultureInfo tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            List<int> uyan = new List<int>(); bool dilimde = false;
            for (int i = 0; i < Anahtar.Length; i++)
            {
                double p = Yuzde(Anahtar[i], ms, a);
                if (double.IsNaN(p) || p < Alt[i] || p >= Ust[i]) continue;
                dilimde = true;
                double o; if (oran == null || !oran.TryGetValue(Anahtar[i], out o) || o < OranEnAz) continue;
                uyan.Add(i);   // dizi geçmiş tutma oranına göre sıralı: ilk uyan en değerli
            }
            if (uyan.Count == 0) { k.Neden = dilimde ? "dilimdeki bahsin oranı 1,30 altı ya da yok" : "hiçbir bahis dilimde değil"; return k; }
            int en = uyan[0];
            k.Oyna = true; k.Bahis = Ad[en]; k.Yuzde = Yuzde(Anahtar[en], ms, a); k.Oran = oran[Anahtar[en]];
            k.Neden = "dilim %" + Math.Round(Alt[en] * 100) + "-" + Math.Round(Ust[en] * 100) + " (geçmişte " + GecmisMac[en] + " maç, %" + (GecmisTuttu[en] * 100).ToString("0.0", tr) + " tuttu)";
            if (uyan.Count > 1)
            {
                List<string> d = new List<string>();
                for (int j = 1; j < uyan.Count; j++) { int i = uyan[j]; d.Add(Ad[i] + " %" + Math.Round(100 * Yuzde(Anahtar[i], ms, a)) + " @" + oran[Anahtar[i]].ToString("0.00", tr)); }
                k.Neden += " · şartı geçen öbür bahisler: " + string.Join(", ", d.ToArray());
                k.Diger = string.Join(", ", d.ToArray());
            }
            return k;
        }
    }
}
