# P0.6 — Havaalanı ve teknoloji

Unity'de **AirRTS/P0.1/Build Sandbox Scene** komutu veri geçişlerini uygular ve sahneyi yeniden oluşturur. GameDataBuilder birim verisini sürüm 5'e, GameRules verisini sürüm 2'ye taşır. SandboxSceneBuilder katalogdaki her yapı için aynı kimlikteki Codex prefabını arar.

## Ana üs

| Seviye | Bedel ve süre | Tamamlanmış yapılar | Yeni seçenekler |
|---|---|---|---|
| 1 | Başlangıç | — | İlk iki hangar yuvası, ilk helikopter pisti, keşif uçağı, nakliye helikopteri ve tüm kara birlikleri |
| 2 | 3000, 60 sn | Kontrol kulesi ve kara aracı fabrikası | Avcı, saldırı helikopteri, üçüncü hangar, ikinci helikopter pisti, park modülü ve ileri havaalanı |
| 3 | 6000, 90 sn | Radar istasyonu, lojistik merkezi ve iki hangar | Dördüncü hangar ve korumalı park |

Merkezde üretim veya takviye devam ederken yükseltme başlatılamaz. Yükseltme sıraya girmez. Ön koşullar başlangıçta denetlenir, bedel hemen ödenir. İşlem sırasında merkez üretim veya takviye kabul etmez. Diğer yapılar çalışmaya devam eder. Merkez kaybedilirse süren yükseltme de kaybedilir. Her tamamlanmış seviye merkezin hava kapasitesine 4, kara kapasitesine 8 ekler. GameRules içindeki upgrades tablosunda bir yapı kimliğinin tekrarı gerekli adedi belirtir.

## Uçuş ve park

Senaryo uçakları havada başlar. Üretilen uçaklar ve takviyeler ana pistin boş park yerini bekler. Ücret ve kapasite bu sırada ayrılmış kalır. Hangar iki, park modülü ve korumalı park birer yer sağlar. Korumalı park can bonusu vermez. İleri havaalanı üs içinde de inşaat aracı gerektirir. Dört park yeri ve ayrı bir pisti vardır. Üretim, takviye ve genişletme yapılamaz.

Kalkış, hareket ve saldırı emirleri park yerinden çıkışı başlatır. İniş hedefini oyuncu seçer. İniş emri hemen park yeri ayırır. Her helikopter pistinde tek yer vardır. Park eden uçaklar yakındaki uygun stoktan ikmal yapar.

Her pist kendi istek sırasını tutar. Park bağlantıları o yere ayrılmıştır. Paralel taksi yolu tek ortak segmenttir. Pist giriş ve çıkış bağlantıları ayrı tutulur. Kalkış koşusu başladığında sıradaki uçak taksiye çıkabilir. Sırasını bekleyen iniş trafiği havada tur atar. Varsayılan taksi hızı 12 m/sn, hızlanma ve frenleme süresi 8 saniyedir. İnen uçak fren noktasına ulaşana kadar da pisti kullanır.

Dur emri yaklaşmayı iptal eder veya kalkış öncesi taksideki uçağı parkına döndürür. Pistte koşuya başlayan uçak güvenli çıkışa kadar devam eder. Kalkışta park yeri havalanana kadar tutulur. Uçağın kaybı rezervasyonlarını kaldırır. Pist veya park yapısı kaybedildiğinde bağlı araçlar acil uçuşa geçer. Yeni bir üs otomatik seçilmez.

## Doğrulama

EditMode için AirfieldAndTechTests, PlayMode için AirfieldPlayTests kullanılır. GameEvidenceCapture.CaptureP06 açıkça çalıştırıldığında production/qa/evidence altında p06_tech_upgrade.png ve p06_airfield_traffic.png oluşturur.
