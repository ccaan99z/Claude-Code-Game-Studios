# AIR WARFARE RTS
## Unity Teknik Geliştirme Planı — Codex uygulama rehberi

**Sürüm:** 0.1 · **Tarih:** 19 Aralık 2026

Bu doküman, Air_Warfare_RTS_GDD.md kararlarını uygulanabilir iş paketlerine dönüştürür. Önerilen sınıf adları, sayısal değerler ve klasör yapısı uygulama tercihidir. Henüz Unity projesinde kod yazılmadı veya test çalıştırılmadı.

## 1. Başlangıç ve çalışma yöntemi

- Hedef: Windows PC için oynanabilir 3D RTS sandbox.
- Unity proje sürümü mevcutsa korunur; yeni projede kurulu, desteklenen Unity LTS sürümü seçilir. Önce Editor, proje ayarları ve paket uyumluluğu kontrol edilir.
- Render pipeline önerisi: URP; hedef stil gerçekçi arazi ve sade taktik görsellerdir.
- C#, Unity Terrain, Input System ve uygun Unity Test Framework sürümü önerilir. Paket seçimi kullanılan Editor sürümünün dokümantasyonundan doğrulanır.
- Git kullanılmalı; Assets, Packages, ProjectSettings ve .meta dosyaları izlenmeli. Library, Temp, Obj, Logs ve yerel build çıktıları dışarıda kalmalı.
- Her kilometre taşı bağımsız küçük görevler (tek sistem + test + sahne entegrasyonu) halinde yapılır. Mevcut çalışan davranış korunur. Gereksiz altyapı, erken ağ kodu veya nihai görseller geliştirme ön koşulu değildir.
- GDD ve bu plan kaynak kabul edilir. Belirsiz oyun değerlerini ayarlanabilir veri olarak bırak. Önce gri kutu (placeholder) prototip ile çalış; üçüncü taraf oyunların içeriğini veya istatistiklerini kopyalama.

## 2. Önerilen proje yapısı

```text
Assets/_AirRTS/
  Scenes/
    Bootstrap.unity
    Sandbox_8km.unity
    Tests/
  Scripts/
    Core/
    Data/
    Input/
    Camera/
    Terrain/
    Units/
    Orders/
    Combat/
    Visibility/
    Buildings/
    Economy/
    Sectors/
    Logistics/
    Airfield/
    UI/
    GameModes/
  Data/
    Factions/
    UnitDefinitions/
    BuildingDefinitions/
    Technology/
    Maps/
    Rules/
  Prefabs/
    Units/
    Buildings/
    UI/
    Effects/
  Art/
    Placeholder/
    Terrain/
  Tests/
    EditMode/
    PlayMode/
Docs/
```

Tek bir sahadaki simülasyon durumu ve kuralları ile görüntü katmanlarını ayır. Ekran arayüzü ve girişler emir üretir; kurallar emri doğrular ve sonucu uygular. Görsel GameObject'ler simülasyon durumunu yansıtır. Basit modüler C# servisleriyle başla; ihtiyaç olmadan ECS veya dağıtık mimari kurma.

## 3. Modüller ve veri sözleşmeleri

| Modül | Önerilen sınıflar | Sorumluluk |
|---|---|---|
| Core | GameSession, SimulationClock, EntityRegistry | Maç, zaman ve kimlikler |
| Data | UnitDefinition, BuildingDefinition, FactionDefinition, GameRules | Tasarım verileri |
| Orders | GameCommand, CommandExecutor, SelectionController | Emir ve seçim yönetimi |
| World | MapDefinition, TerrainQuery, SectorGraph | Ortak dünya, yükselti, sektörler |
| Camera | RTSCameraController, StrategicViewController | Kamera ve görünüm geçişi |
| Units | UnitState, UnitGroup, GroundMovement, FixedWingMovement, HelicopterMovement | Birim ve hareket |
| Combat | CombatSystem, HealthState, AmmoState | Saldırı, HP, mühimmat |
| Visibility | VisibilityService, RadarService, RadarContact | Görüş ve anonim ping |
| Buildings | BuildingState, ConstructionService, PlacementValidator, ProductionQueue | İnşa ve üretim |
| Economy | ResourceLedger, CapacityLedger, TechnologyService | Para, limit, seviye |
| Sectors | SectorControlSystem, SectorIncomeSystem | Sahiplik, gelir |
| Logistics | SupplyNetwork, Inventory, SupplyRoute, ReinforcementService | Stok, rotalar, takviye |
| Airfield | AirfieldLayout, AirTrafficController, ParkingSlot, TaxiGraph | Pist ve tesis akışı |
| UI | HUDPresenter, MapOverlayPresenter, UnitPanelPresenter | Durum gösterimi ve komut |
| GameModes | SandboxMode, VictoryEvaluator | Test ve maç bitişi |

### 3.1 Sabit ve çalışma zamanı verileri

ScriptableObject varlıklarında sabit tasarım tanımları (ID, kategori, prefab referansı, ayarlanabilir maliyet, HP, hareket parametreleri, kapasite, teknoloji koşulu, saldırı, mühimmat) tutulur. Anlık HP, mevcut stok, sahiplik, komut kuyruğu ve pozisyon ayrı çalışma zamanı nesneleridir. ScriptableObject'ler oturum sırasında ortak veri kaynağı olarak korunur.

EntityId, FactionId, SectorId, AirfieldId kullan. Emirler konum ve ID taşısın. Grup başlangıç bileşimi (hedef araç sayısı) ile yaşayan araçlar ayrı tutulur. İki fraksiyon aynı birim tanımlarına işaret edebilir.

Örnek sözleşmeler (alan isimleri öneridir):

```text
UnitDefinition: id, category, movementKind, maxHp, ammoCapacity,
                capacityCost, price, techLevel, abstractAttackConfig
UnitState: entityId, factionId, definitionId, hp, ammo, position, status
UnitGroup: groupId, factionId, targetComposition, memberIds
Sector: id, polygon, capturePoint, type, owner, neighborIds
Facility: id, owner, sectorId, capabilities, stock, stockCapacity
SupplyRoute: id, sourceId, destinationId, assignedVehicleIds, status
Airfield: id, owner, isMain, layouts, parking, runway, taxiGraph
```

Menzil, hasar ve hızlar yalnızca özgün oyun içi parametrelerdir; kaynak CSV'nin eski oyun istatistikleri içe aktarılmaz. Denge dosyaları ve kurallar oyun motoru kodundan bağımsız ayarlanabilir olmalıdır.

## 4. Harita ve kamera uygulaması

### 4.1 Terrain

1 Unity unit = 1 oyun metresi yaklaşımıyla 8000 × 8000 world unit harita önerilir. Terrain, dört adet 4000 × 4000 unit karodan oluşabilir. 1025×1025 yükseklik örneği/karo ile yaklaşık 3.90625 m örnek aralığı elde edilir. Kullanıcının ~3 m referansı birebir zorunlu değildir. Unity TerrainData yükseklik çözünürlüğünü desteklenen değerlere sınırlar; 1025 başlangıç için uyumlu bir örnektir.

Orijinal, simetrik bir yükseklik düzeni oluştur. 16 bit RAW yükseklik importu/üretimi yap, karo kenarlarında ortak örnekleri eşitle. Boyut, origin, dikey ölçek ve su seviyesi MapDefinition'da saklansın. Tasarım verisi bir kez oluşturulsun, her maçta yeniden rastgele üretilmesin. Başlangıçta düz vadiler ve iki üs alanı, tepeler, nehir ve bağlantı yollarını yerleştir. Derin su geçilmez; köprüler geçilebilir bağlantı sağlar. Hareket ve görüş aynı TerrainQuery üzerinden yükseklik/engel verisini kullanmalı. Yol, orman ve yapılaşma maskeleri ayrı katmanlar olarak işlenmeli.

### 4.2 Kamera

- WASD/ok tuşları, ekran kenarı kaydırma, fare tekerleği, kontrollü döndürme.
- Yüksekliğe bağlı kaydırma hızı, pitch sınırı ve yakınlaştırma eğrisi.
- Başlangıç ayarları: 6 m yakın kamera yüksekliği, FOV 45°, isteğe bağlı 54°, 2800 m civarında stratejik geçiş, 3000 m normal görünüm sınırı. Bunlar ayar dosyasında değişebilir değerlerdir.
- Yüksekliği dünya deniz seviyesinden değil yerel arazi referansından değerlendirmek önerilir. Arazi ve model içine girme engellenir.
- Stratejik mod, tüm 8 km haritayı sığdırabilecek daha yüksek kamera veya ortografik görünüm kullanabilir. Seçili alan ve hedef odak korunur. Geçişte yumuşatma ve histerezis kullan.
- Kontur shader/mesh, grid ve sade sektör/birim simgeleri. Aynı dünya koordinatları, aynı görünürlük bilgisi; harita değişimi simülasyonu yeniden başlatmaz.
- Normal görünümde detay meshleri, stratejik görünümde LOD/simgeler; gereksiz yüksek detay kapatılır.

### 4.3 Oyun içi görüş

Başlangıçta düşman görünürlüğünü per-faction hücre ızgarası veya uzamsal indeks ile yönet. TerrainQuery üzerindeki soyut yükselti/engel sorgusunu kullanarak görüş ve radar kapsamasını ayrı hesapla. Her render karesinde tüm birim çiftlerini tarama. Birim/tesis algısını kamera değil simülasyon belirler.

Radar kontak kaydı yalnızca anonim konum, gösterim süresi ve kaynak fraksiyon bilgisini UI'ya döndürür. Normal görüş yoksa model, isim, tip, HP, hareket yönü veya seçilebilir düşman nesnesi gösterilmez. Model gizlemenin yanında minimap ve stratejik katmanlar da aynı filtreyi kullanır.

## 5. Hareket, üretim ve savaş kuralları

- Kara birimleri için ilk testte Unity navigasyonu veya basit hareket yolu. Yol hız bonusu, geçilmez alan ve köprü bağlantısı ayrı maliyet/geçiş verisiyle desteklenir. Büyük haritada uzun mesafe hareketi için ihtiyaç görülürse kaba rota + yerel hareket ayrımı yapılır.
- Uçaklarda hedefe yönelen kinematik hareket, min/max hız ve dönüş sınırı; havada sabit durma/ani teleport yok. HelicopterMovement sabit kalabilme davranışı sağlar. Fiziksel uçuş simülatörü kurulmaz.
- Dur emri uçakta havada durmak yerine mevcut hareket komutunu iptal edip güvenli bir seyir/bekleme davranışı başlatır (öneri; oyun parametreleriyle sınırlı).
- CombatSystem, görünür ve kategorisi geçerli hedef için menzil, bekleme süresi, mühimmat ve HP kurallarını değerlendirir. Kamera ve animasyon sonucu belirlemez. Mühimmat sıfırda saldırı başarısız olur. Pilot ve alt sistem hasarı yok.
- İnşaat: önizleme → yerleştirme doğrulaması → para rezervasyonu → inşaat birimi görevi → ilerleme → tamamlanan yapı.
- Ana hava üssünde tanımlı yerler ve modüler genişleme kilitleri; destek yapılarında uygun arazi/çakışma/sahiplik kontrolü. Üs dışı inşaat fiziksel inşaat birimiyle yürütülür.
- Üretim: para ve kapasite kontrolü/rezervasyonu → süre → birim oluşturma. Kuyruk iptali, yıkım ve limit kaybı için tek bir açık rezervasyon politikası belirle. Test için iptalde kullanılmamış rezervasyonları iade etme önerilir.
- CapacityLedger hava ve kara kapasitesini ayrı hesaplar. Hangar, lojistik tesis ve teknoloji seviyesi kaynaklı limit değişikliklerini uygular. Limit düşerse yaşayan birimleri silme; yeni üretimi sınırla (öneri).

## 6. İkmal, sektör ve takviye veri akışı

- Sektör komşuluk grafiği statik, sahiplik dinamik. Ana üs kökünden dost sektörlerde erişilebilirlik hesaplanır; sahiplik değişiminde güncellenir.
- CapturePoint, kontrol emri ve süre üzerinden SectorControlSystem'i tetikler. İlk test için M577 referanslı özel kontrol birimi önerilir. Çatışmalı durum ve ele geçirme süresi GameRules'ta ayarlanır.
- IncomeSystem yalnızca oyunun izin verdiği kontrollü ekonomi/zafer sektörlerini işler. Kontrol binası bonusu ilgili sektörün fonksiyonuna bağlanır. Lojistik bağlantı kesilmesinin geliri etkileyip etkilemeyeceği sonradan ayarlanır.
- Her depoda Inventory vardır. Satın alma işlemi para düşümünü ve uygun depoda stok artışını tek işlem olarak yapar.
- Transfer: kaynak stok rezervasyonu → yükleme → araç yükü → geçerli hedefe hareket → boşaltma. Hedef dolu ise kalan yük taşıyıcıda kalır. Aynı stok iki defa kullanılamaz. Araç kaybedilirse taşınan yük de kaybedilir (prototip önerisi).
- Kara nakliye rotalarıyla hava nakliye rotaları ayrı taşıyıcı özellikleriyle çalışır. Hava rotası ulaşılabilir tesis ve kapasite koşullarını kontrol eder. Hava taşımacılığı izole bölgeye stok ulaştırabilir; fiziksel taşıma ağın kara bağlantısı durumunu kendiliğinden değiştirmez (öneri).
- Rota otomasyonu oyuncu tarafından duraklatılabilir, yeniden başlatılabilir veya manuel emirle iptal edilebilir. Geçersiz hedefte duraklama gerekçesi HUD'da görülür.
- Birim ikmali uygun tesisin stokundan düşerek birim mühimmatına eklenir. Toplam miktar sınırları ve fraksiyon yetkisi doğrulanır.
- Takviye servisi grup eksiklerini hesaplar, uygun tesis yetkisini ve ikmal bağlantısını doğrular; ücret ve kapasiteyi rezerv eder. Süre sonunda eksik araçları gruba ekler. Var olan araçlara dokunmaz. İleri hava üssünün takviye/üretim yetkisi kapalıdır. Bağlantı kesildiğinde kuyruğu duraklatmak önerilir.
- Hava ikmali ile havada yakıt ikmali birbirinden farklıdır; bu sürümde yakıt sistemi yok.

## 7. Havalimanı akış modeli

AirfieldLayout öğeleri park yerleri, taksi düğümleri/kenarları, pist girişleri, pist çıkışları, helikopter pisti ve modüler inşaat soketlerinden oluşur. İleri hava üsleri sabit, küçük layout kullanır.

Uçak trafik durumları:

```mermaid
stateDiagram-v2
  [*] --> Parked
  Parked --> TaxiOut: Kalkış emri
  TaxiOut --> Holding: Pist sırası
  Holding --> Takeoff: Pist rezervasyonu
  Takeoff --> Airborne
  Airborne --> Approach: İniş emri
  Approach --> Landing: Pist ve park rezervasyonu
  Landing --> TaxiIn
  TaxiIn --> Parked
```

Pist kullanımı ve taksi yolu segmentleri aynı anda çakışan hareketlere izin vermesin. Park yeri inişten önce rezerve edilir. İptal/yıkım/araç kaybında rezervasyonlar serbest bırakılır. İniş için uygun tesis ve oyuncu komutu gereklidir; kalıcı üs atama politikası sonradan tasarlanacaktır. Park etmiş hava birimi stok ile ikmal olabilir. Hangar sayısı ve global kapasite ile yerel park sayısı ayrı denetlenir. Pistler bu prototipte hasarsızdır.

İlk sürümde taksi grafiği editörde elle hazırlanmış basit düğüm yollarından oluşabilir; gerçek hava trafik yönetimi veya dış veri gerekmez.

## 8. Geliştirme kilometre taşları

| Sürüm | İş paketleri | Tamamlanma ölçütü |
|---|---|---|
| P0.1 | Proje kontrol/kurulum, Git, iki başlangıç bölgesi, simetrik 8 km Terrain, kamera, stratejik topografya | Aynı harita yakın ve stratejik görünümde gezinilebilir; kamera geçişi konumu korur. |
| P0.2 | Entity ID/Definition, sahiplik, seçim, grup, emir, örnek kara/uçak/helikopter hareketi; 10 birim tanımı (air_recon dahil) | İki fraksiyonun test birimleri ayrı seçilir ve hareket eder; fixed-wing havada sabit durmaz. |
| P0.3 | İnşaat, yerleştirme, para, kapasite, temel üretim kuyrukları ve bina tanımları | Destek yapı planı ve havaalanı soketi doğru doğrulanır; üretim ücret ve kapasiteyi işler. |
| P0.4 | HP, saldırı/mühimmat, normal görüş, savaş sisi, radar | Görülmeyen düşman yalnız anonim ping; görünür hedef HP ve mühimmat kurallarıyla savaşır. |
| P0.5 | Sektör kontrolü ve geliri, bağlantı grafiği, stok, kara/helikopter rotaları, takviye | Bir sektör alınır, gelir oluşur, fiziksel stok taşınır, tekrarlı transfer/stok ve takviye testleri geçer. |
| P0.6 | Ana hava üssü modüler düzeni, ileri üs, park/pist/taksi, teknoloji 1–3 | Oyuncu ana üssü yükseltir; yeni slot açılır; uçaklar güvenli sırayla kalkar/iner; ileri üs sınırlı kalır. |
| P0.7 | HUD, stratejik overlay, sandbox kontrolleri, zafer, performans ve build | Baştan sona bir maç denenebilir, kazanma koşulları doğru; Windows test build'i açılır. |
| P0.8 | Skirmish AI | Rakip kurallara tabi emirlerle inşa eder, üretir ve temel bölge/lojistik görevlerini yapar. |
| P0.9 | Multiplayer prototipi | İki istemcinin komutları doğrulanır ve sahiplik, kaynak, stok, birlik ve oyun sonucu senkronize edilir. |

P0.1–P0.7 ilk sandbox hedefidir. P0.8 ve P0.9 takip aşamalarıdır. P0.5'te hava nakliyeyi basit hareket noktalarıyla test et; P0.6'da havaalanı akışıyla birleştir. Bu sayede ikmal kural testleri karmaşık havalimanı animasyonuna bağımlı kalmaz. P0.3'te hava alanı soketlerini ilk geometriyle yerleştir; teknoloji kilitlerini P0.6'da bağla.

## 9. İlk Codex geliştirme görevi (P0.1)

Aşağıdaki metni Unity çalışma alanında Codex'e verebilirsin.

> Proje Air Warfare RTS. Air_Warfare_RTS_GDD.md ve Air_Warfare_RTS_Teknik_Gelistirme_Plani.md belgelerini oku. Önce çalışma alanını, varsa AGENTS.md dosyalarını, mevcut Unity projesini, Editor sürümünü, render pipeline'ı ve paketleri tespit et. Çalışan mevcut projeyi koru; proje yoksa mevcut Unity Editor ile uyumlu yeni 3D proje oluşturma imkânını denetle. Mevcut sürüm bilinmeden zorunlu yükseltme yapma. Yalnız P0.1'i uygula: özgün simetrik 8×8 km gri kutu arazi, başlangıç üs alanları, yükselti tabanlı 3D düzen, temel RTS kamera kontrolü ve aynı koordinatlarda stratejik topografik görünüme geçiş. GDD'deki kamera referanslarını ayarlanabilir başlangıç değerleri olarak kullan. Dış oyun asset'i veya hazır harita kopyalama. Sahneyi mümkün olduğunca tekrar üretilebilir bir editor aracı veya açık kurulum adımlarıyla oluştur. İlgili testleri yaz, mümkünse Unity üzerinden çalıştır ve Editor'da açılabilir bir sahne teslim et. Sonuçta değişen dosyaları, uygulanan özellikleri, gerçek test çıktılarını, açık sorunları ve P0.2 için hazır durumu raporla. Unity çalıştırılamıyorsa başarı iddia etme, bağımsız doğrulamaları yap ve teknik engeli bildir.

Görev parçalaması:
1. Proje/çalışma alanı keşfi ve sürüm doğrulama.
2. MapDefinition ve özgün Terrain oluşturma.
3. Kamera girişleri ve ayarlanabilir hareket eğrileri.
4. Stratejik kontur/grid katmanı ve geçiş.
5. P0.1 test sahnesi, temel testler ve dokümantasyon.

Sonraki oturumlarda yalnız sıradaki kilometre taşı için benzer görev aç. Önceki onaylı mekanikleri değiştirmeden devam et.

## 10. Test ve kabul senaryoları

| Test | Beklenen davranış |
|---|---|
| Harita ölçüsü ve simetri | 8 km sınırlar doğru; iki tarafın başlangıç alanları eşdeğer; karo dikişleri görünür boşluk oluşturmaz. |
| Kamera/view | Yakın/uzak komutlar çalışır; geçiş hedef konumu korur; stratejik ekran tam haritayı sığdırabilir. |
| Kontrol | Yanlış fraksiyon emri reddedilir; grup seçimi aynı araçları takip eder. |
| Uçuş/araç | Fixed-wing hava hızının alt sınırını korur; helikopter yerinde kalabilir; kara birimi yolu/geçidi kullanır. |
| Kaynak/kapasite | Yetersiz para veya ilgili kategoride kapasite varsa üretim başlayamaz; çift rezervasyon yoktur. |
| İnşaat | Yanlış slot, çakışan bina ve izin verilmeyen konum reddedilir. |
| Mühimmat/HP | Saldırı stok tüketir; sıfır stokta ateş yok; HP sıfırında birim kaldırılır. |
| Savaş sisi | Görüş-dışı düşman model ve minimap simgesi gizlidir; radar pingi yalnız konum taşır ve süre sonunda kaybolur. |
| Sektör | Ele geçirme kontrolü ve sahipliği günceller; gelir/zafer puanı doğru fraksiyona eklenir. |
| Lojistik | Yükleme, boşaltma, kayıp ve yeniden yönlendirme stok korunumu ile sonuçlanır. |
| Takviye | Uygun tesiste ücret ve süre işler, eksik araçlar eklenir; bağlantı şartı ve ileri üs yasağı korunur. |
| Pist | Çakışan hareketler sıraya alınır; park yerleri iki kez ayrılmaz; iptal/kayıp rezervasyonu temizler. |
| Teknoloji | Ön koşul olmadan yükseltme yok; uygun yükseltme yeni slot/üretim seçeneklerini açar. |
| Zafer | Ana komuta binası kaybı veya puan hedefi doğru sonucu bir kez tetikler. |

EditMode: veri doğrulaması, kapasite/para, stok hareketi, sektör grafiği, oyun sonu, saf kural fonksiyonları. PlayMode: seçim, hareket, kamera, görüş, inşaat, havaalanı kuyrukları ve bütünleşik sandbox.

Unity Profiler ile CPU/GPU süresi, görünürlük sorguları, çizim, bellek tahsisi ve rota maliyetini ölç. Önerilen benchmark 100 aktif araç ve 2–4 lojistik rota; ilk performans hedefi geliştiricinin test bilgisayarında 1080p'de 60 FPS civarıdır, garanti değildir. Ölçülen donanım, ayarlar ve sonuçları rapora yaz. Gecikmeli/dilimli görüş güncellemeleri, pooling ve uzamsal indekslemeyi profil sonucuna göre uygula.

## 11. HUD teslim ölçütleri

HUD verileri GameSession'dan salt okunur durum/sunum modelleriyle alınır. UI doğrudan stok, HP veya pozisyon değiştirmemeli; emir göndermeli. Üst kaynak paneli, alt seçili grup, sol bağlamsal üretim/inşaat/lojistik ve sağ alt minimap, stratejik katman düğmeleri. Klavye/fare girişinin UI üzerine geldiğinde dünyaya geçmemesi sağlanır. Rezerve kapasite ve duraklayan rotalar/takviye için görünür neden. 1920×1080 başlangıç tasarım boyutu olarak önerilir; panel düzeni diğer çözünürlüklere uyarlanır.

## 12. Yapay zekâ ve multiplayer'a hazırlık

Sandbox ilk aşamada iki fraksiyon arasında test kontrolü sağlar. AI daha sonra oyuncuyla aynı CommandExecutor yolunu kullanır; kuralları atlamaz. Multiplayer çerçevesi P0.9 öncesinde seçilmez. O zamana kadar istikrarlı kimlikler, komut doğrulaması, oturum zaman adımı ve çalışma zamanı durum verileri net tutulur. Ağ uygulamasında sahiplik/harcama/üretim/zafer yetkili sunucu tarafından doğrulanır, durum senkronizasyonu ve kopma/yeniden bağlanma test edilir. Başlangıç kodunun ağ uyumlu davranışı kanıtlanana kadar multiplayer hazır olduğu iddia edilmez.

## 13. Riskler ve pratik önlemler

| Risk | İlk yaklaşım |
|---|---|
| 8 km arazi ve görüş hesaplarının maliyeti | Karo/LOD, seyrek güncelleme, ölçüm; gerekirse daha küçük test sahnesi |
| Kamera ölçek geçişi okunabilirliği | Aynı konumda simge ve sade topografya, histerezis |
| Taksi/pist kilitlenmesi | Basit rezervasyon ve kuyruk modeli, kayıp/iptal testleri |
| Lojistikte stok çoğalması | Tekil transfer işlemi, rezervasyon ve stok korunumu testleri |
| Grup takviyesi ile üretim kapasitesi | Ayrı grup bileşimi ve rezervasyon kuralları |
| Kapsam büyümesi | P0.1–P0.7 önceliği, ileri özellikler GDD'deki listede tutulur |
| Eski araç referansları | Özgün birim verisi ve placeholder model; modernizasyon sonra |

## 14. Resmî teknik başvuru bağlantıları

Kullanılacak Unity sürümü belirlendiğinde tam sürüm karşılığını kontrol et:
- Unity TerrainData.heightmapResolution: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/TerrainData-heightmapResolution.html
- Unity ScriptableObject: https://docs.unity3d.com/6000.1/Documentation/Manual/class-ScriptableObject.html
- Unity Test Framework: https://docs.unity3d.com/Manual/com.unity.test-framework.html

Görsel referanslar ve araç CSV'si GDD'nin son bölümünde listelenmiştir. Plan, Unity proje keşfi veya fiili uygulama sonucunu temsil etmez.

**Bir sonraki uygulama görevi P0.1'dir.**
