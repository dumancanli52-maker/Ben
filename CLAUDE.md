# CLAUDE.md · Maç Analiz Merkezi (Ben reposu)

Futbol / basketbol maç öncesi analiz programı. Windows PowerShell 5.1 + gömülü C# 5 + WPF ekran.
Kullanıcı Türkçe konuşur; kısa ve net cevap ister. Bütün cevaplar, dosyalar ve ekran yazıları Türkçe.

## Repo düzeni
- `main` yalnız README içerir. Asıl iş `claude/printguard-repo-sxrhuz` dalındadır; çalışmaya başlamadan o dalı getir
  (`git fetch origin claude/printguard-repo-sxrhuz`).
- `yeni_sistem/` · sıfırdan kurulan yeni sistem (aktif geliştirme):
  - `Adim1_PuanTablosu.cs` … `Adim9_AltUst.cs` · zincir adımları (tablo -> iç/dış -> İY -> MS -> gol aralıkları -> Alt/Üst).
  - `Ek*.cs` · ekler (şut, xG, ikili maç, çapraz). `Karar.cs` · OYNA kararı (dilimler + oran 1,30+).
  - `program/Program.ps1` (WPF ekran), `program/kod/*.cs` (site verisi, motor, kayıt), `program/Baslat.bat` (açılış).
  - `Tahmin.ps1`, `SiteArsivi.ps1` · toplu tahmin ve site maç arşivi (`site_maclari.csv`).
  - `OKUBENI.md` (her adımın sınaması), `KULLANIM.txt`, `DENENENLER.txt`.
- `teslim/` · teslim zipleri. `tahmin/` · günlük tahmin çıktıları (csv / md / xlsx).
- Kökte: `KURALLAR.md` (karar kuralları), `MOTOR_MANTIGI.md` (Excel motoru), `SINAMA_*.md`, `REPOLAR.md`.
- `program/veri/` (önbellek) ve `program/kayit/` (tahminler.csv, gunluk.txt) git'e girmez, zipe de girmez.

## Çalıştırma / derleme / test
- Kullanıcıda açılış: `program\Baslat.bat` ->
  `powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -File Program.ps1` (STA şart, WPF).
- C# kodu PS 5.1 `Add-Type` ile derlenir: **yalnız C# 5** (string interpolasyonu `$""`, `?.`, `nameof`, ifade gövdeli üye, `out var` YOK).
- Teslimden önce (atlanmaz):
  1. Bütün `.cs` dosyaları `-langversion:5` ile derlenir (ad çakışması vb. burada yakalanır). Bu kapta pwsh / mcs yoksa önce kur.
  2. PS statik denetim: ayrıştırma hatası, PS7'ye özgü sözdizimi (`??`, `?.`, `&&`, `||`, ternary, `-Parallel`), salt okunur
     değişkene ($home, $input, $args …) atama yok. Motor kodu (EngineCode) ayrıca denetlenir.
  3. Kullanıcının en son gönderdiği MAM_gonder verisiyle, onun açacağı gibi deneme (ilk açılış, arka plan işleri, düğmeler).
  4. Arka plana giden yeni ayar `KararBfVars`'a, yeni fonksiyon `KararBfFuncs`'a eklenir; ayrı iş parçacığında denenir.
- Sayılar `InvariantCulture` ile okunur / yazılır; ekranda Türkçe biçim (%62,5 · 1,30).

## Kod stili
- Değişken, fonksiyon, sınıf adları Türkçe, ASCII (ör. `Adim1`, `ArsivOku`, `kayitYol`); yorumlar Türkçe.
- C# ad alanı `YeniSistem`; her adım ayrı dosya, statik sınıf.
- Dosyalar UTF-8 (BOM'lu; PS 5.1 Türkçe karakterleri BOM'suz yanlış okur).
- Commit mesajları Türkçe: program düzeltmesi `NNN. duzeltme: kisa aciklama`; diğerleri `Konu: kısa açıklama` (ör. `Karar: ...`, `Yeni sistem: ...`).

## Kullanıcının ana kuralı
- Denenen her şey bir yere katkı yapıp bir yeri bozabilir: katkı yaptığı yere eklenir, bozduğu yere eklenmez.
  Bu ölçü programın içinde, arka planda, her hücre için çalışır (hücre denetimi). Elle seçip koyma.
- Kullanıcının kuralına kendi eşiğini / durma şartını ekleme; eklersen en başta açıkça söyle.
- "Karara girmedi" derken nedenini sayıyla göster (kaç bahis, yüzde kaç tuttu, sınır, rastgele sapma).
- Kararı kullanıcıya geri yollama.

## Yeni sistemin şartları (28.11.2026)
- Adım adım: her adım yazılır, sınanır, kullanıcı onaylayınca sonrakine geçilir. Mevcut (eski) programa dokunulmaz.
- Hiçbir yüzde kendi başına hesaplanmaz; zincirde öncekinden destek alır. Ekrandaki her yazı sistemin sonucundan üretilir.
- Her maçın tablosu yalnız o maçtan önceki maçlarla kurulur (geçmişte sınanan = canlıda çalışan).
- Oynanan bahis yalnız 2,5 Üst ve 2,5 Alt; MS, gol aralıkları, 1,5 Üst, 3,5 Alt yalnız bilgi. Ayrıntı: `OKUBENI.md`.

## Sınama
- Öğren / sına ayrımı: tek günlerden öğren, çift günlerde sına (ve tersi); görülmemiş günler; iki yarıda da bakılır.
- Ölçüler: log-kayıp, kalibrasyon (dedi / gerçek), tuttu %, site oranıyla kâr.
- "Bu veri yok" demeden önce Excel motorunun sorgularına (DataMashup / Section1.m), programın sorgularına ve gönderilen dosyalara bak.

## Kullanıcının bilgisayarı
- Toshiba dizüstü, Windows, PowerShell 5.1; bu kaptan ~5 kat yavaş. Süre tahminini buna göre ver.
- Uzun süren her arka plan işi ekranda sayaçla ilerler; başı / sonu süresiyle günlüğe yazılır.
- "Bekliyor" yazan yer neyi beklediğini ve ne kadar kaldığını gösterir.
- Kararı değiştirmeyen sürüm kayıtların kararını baştan yazdırmaz.

## Teslim
- Zip: `teslim/MacAnalizMerkezi_Futbol_Basketbol_duzeltmeNNN.zip` (bir önceki paket + değişen dosyalar); alt yazıda "62. sürüm (NNN. düzeltme)".
  Yeni sistem: `teslim/MacAnaliz_YeniSistem_surumN.zip`. Kullanıcı "zip yok" dediyse zip yapılmaz.
- Her değişiklik `KULLANIM.txt`'ye (numaralı madde) ve `DENENENLER.txt`'ye yazılır. Hiçbir şey silinmez.
- Zip'i açmadan önce programı kapatmasını hatırlat (açıkken dosyalar kilitli).
- Cevapta yapılanı değil sonucu yaz: ne değişti, ekranda ne görecek, ne yapması gerekiyor.

## Ekran
- "Nesine" kelimesi ekranda geçmez ("site" denir).
- Sarı renk yalnız uyarı içindir. OYNA satırları yeşil.
- Oranı 1,30'un altındaki bahis hiçbir listede gösterilmez (Bugün, telefon, Telegram).

## Güvenlik (dokunulmaz)
- OddsPapi ve Telegram anahtarları yalnız Ayarlar'da şifreli durur: zipe, günlüğe, repoya yazılmaz; kimseyle paylaşılmaz.
- Engeller IP / VPN ile aşılmaz (Flashscore TR kalır, Forebet'e otomatik erişilmez).
- Yabancı bahis siteleri yalnız karşılaştırma içindir. Kullanıcının e-postası ilgisiz servislere gönderilmez.
