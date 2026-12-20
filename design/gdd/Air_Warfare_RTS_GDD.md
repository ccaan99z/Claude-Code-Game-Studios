# AIR WARFARE RTS
## Game Design Document (GDD)

**Sürüm:** 0.1 · **Tarih:** 19 Aralık 2026 · **Durum:** Prototip tasarım temeli

Air Warfare RTS geçici proje adıdır. Belge, şimdiye kadar onaylanan kararları bir araya getirir. Öneri olarak işaretlenen ayrıntılar uygulama sırasında değiştirilebilir. Nihai ürünün kapsamı prototiple genişletilecektir.

---

## 1. Oyun vizyonu

| Başlık | Tasarım |
|---|---|
| Tür | Gerçek zamanlı strateji (RTS) |
| Motor | Unity |
| Dönem | 2020'li yıllar; prototipte mevcut eski araç listesi referans alınır |
| Ana odak | Hava gücü, üs geliştirme, cephe ve lojistik yönetimi |
| Kara savaşı | Sınırlı; bölge kontrolü, lojistik, savunma ve hafif muharebe |
| Gerçekçilik | Dengeli, oynanabilirlik öncelikli |
| Oyuncu rolü | Üslerini, kuvvetlerini, cephelerini ve ikmal ağını yöneten stratejist |
| Oyun modları | Sandbox → tek oyunculu Skirmish → multiplayer |
| Fraksiyon | İki ayrı fraksiyon; ilk prototipte aynı birim ve bina özellikleri |

Başarı hissi ana üssün fiziksel genişlemesi, yeni teknoloji seviyeleri, büyüyen birlik kapasitesi ve genişleyen lojistik ağ üzerinden sağlanır. Oyun içi gelişim, prototipte deneyim veya birim rütbesi gerektirmez. Klasik üs kurma RTS'lerinin hızlı kontrol mantığı ve modern askeri strateji oyunlarının geniş kamera ölçeği tasarım referanslarıdır; oyun özgün içerik, harita, arayüz ve kurallarla geliştirilecektir.

## 2. Temel oyun döngüsü

1. Ana üs, başlangıç birimleri ve sınırlı kaynaklarla oyuna başla.
2. İnşaat araçlarıyla üs altyapısını geliştir.
3. Hava ve kara birliklerini üret, gruplandır ve doğrudan emir ver.
4. Tarafsız stratejik sektörleri kontrol ederek kaynak üretimini genişlet.
5. İkmal bağlantılarını kur ve kara/hava nakliye rotalarını yönet.
6. Mühimmat stoklarını dağıt, hava birliklerini ikmal et ve uygun tesislerde grup takviyesi yap.
7. Ana üssü yükselt, ek kapasite kazan ve yeni birimlerin kilidini aç.
8. Zafer puanı hedefine ulaş veya rakibin ana üssünü imha et.

## 3. Harita, arazi ve sektörler

### 3.1 Prototip haritası

- Boyut: 8 × 8 km (64 km²).
- Elle tasarlanmış tek harita, iki başlangıç konumu ve simetrik rekabet koşulları.
- Vadiler, tepeler, düz tepeli platolar, ormanlar, yollar, nehirler, köprüler ve geçitler.
- Düz alanlar ana hava üsleri ve diğer yapıların inşasına imkân verir.
- 16 bit yükseklik verisi üzerinden oluşturulan doğal arazi, gerçek bir bölgenin kopyası olmadan tasarlanır.
- Yükselti ve arazi; kara hareketini, görüş hattını ve oyun içi radar kapsamasını etkiler.
- Kara birimleri uygun arazide yol dışı hareket edebilir; yollarda hareket bonusu alır. Su, geçit ve köprüler hareket kurallarına dahil edilir.

Kesin yükseklik aralıkları, eğim sınırları ve sektör sayısı test aşamasında ayarlanacaktır. Birlik, bina ve harita ölçekleri oyun temposuna göre dengelenecektir.

### 3.2 Sektör kontrolü

Harita sabit sınırlı sektörlerden oluşur. Her sektörün bir kontrol noktası ve tek bir temel işlevi vardır. Kontrol noktasını ele geçiren fraksiyon sektörü kontrol eder. Başlangıçta yalnızca ana üs sektörleri oyunculara aittir; diğerleri tarafsızdır.

| Sektör türü | İşlev |
|---|---|
| Ekonomi | Para üretimi |
| Lojistik | İkmal ağına bağlantı ve lojistik faaliyet |
| Zafer | Zafer puanı üretimi |
| Hava üssü | Mevcut ileri hava üssünü kontrol etme, konuşlanma ve ikmal |

Kontrol noktalarına isteğe bağlı bir kontrol binası inşa edilebilir. Bu bina savunma ve sektörün işlevine uygun kaynak üretimi bonusu verir. Geliştirme seçenekleri daha sonraki sürümlere bırakılabilir.

**Açık karar:** Hangi kara birimlerinin noktayı ele geçirebildiği kesinleşmedi. Prototipte M577 referanslı kontrol grubuna yetki vermek ve ele geçirme için kısa süreli kontrol koşulu kullanmak önerilir. Süre, bonus oranı ve çekişmeli bölge kuralları ayarlanabilir oyun verisi olarak tutulmalıdır.

## 4. Ekonomi, kapasite ve teknoloji

### 4.1 Kaynaklar

| Kaynak | Elde etme | Kullanım |
|---|---|---|
| Para | Ekonomi sektörlerinden düzenli gelir | Birim üretimi, inşaat, yükseltme, mühimmat satın alımı, takviye |
| Mühimmat | Para karşılığı satın alma ve depolama | Birliklerin saldırı kapasitesi ve ikmal |

- Her üs veya lojistik tesisi yerel mühimmat stoğuna sahip olur.
- Her birimin kendi mühimmat kapasitesi ve mevcut miktarı bulunur.
- Mühimmat sonsuz değildir. İkmal için gerçek stok ve uygun tesis gerekir.
- Mühimmat üretim fabrikaları ve ana üs üzerinden temel otomatik üretim ileride eklenecektir.
- Başlangıç bütçesi, gelir hızları, fiyatlar, kapasite değerleri ve satın alma süreleri prototip testlerinde belirlenir.

### 4.2 Teknoloji seviyeleri

Ana üs üç teknoloji seviyesine sahiptir (Tier 1–3). Belirli ön koşul binalarının tamamlanması ve para ödenmesi ile yükseltilir. Yeni binalar, birimler ve havalimanı genişleme alanları teknoloji seviyesiyle açılır.

Kesin birim ve bina dağılımları onaylanmadı. İlk prototipte basit, düzenlenebilir bir teknoloji tablosu kullanılacaktır. Özel araştırma ağacı kapsam dışındadır.

### 4.3 Ordu kapasitesi

- Hava ve kara kapasitesi ayrı tutulur.
- Ana üs seviyesi arttıkça kapasite artar.
- Hangarlar hava kapasitesini, lojistik tesisleri kara kapasitesini artırır.
- Birlikler ve üretim kuyruğundaki rezervasyonlar ilgili kategori kapasitesinden pay alır.
- Birim türüne özgü kapasite maliyetleri kesinleştirilmedi; ilk testte düzenlenebilir basit değerler kullanılır.

## 5. Üs kurma ve havalimanı operasyonları

### 5.1 Ana üs

Her oyuncunun geliştirebildiği bir ana üs ve havaalanı bulunur. Havaalanı gerçekçi bir bütün olarak görünür. Pist, taksi yolları, hangarlar, kontrol kulesi ve ilişkili tesislerin yerleri planlıdır. Teknoloji seviyesi yükseldikçe yeni modüler alanlar açılır.

Diğer destek, savunma ve lojistik tesisleri uygun inşaat alanlarında serbestçe yerleştirilebilir. Ana üs içindeki inşaat görevleri ana binadan çıkan inşaat araçlarıyla yürütülür; üs dışındaki tesisler için sahada bir inşaat birimi gerekir. Şimdilik tek inşaat birimi türü her iki görevi yerine getirebilir.

### 5.2 Yapılar (onaylanan prototip listesi)

| Kategori | Yapılar |
|---|---|
| Merkez | 1. Ana komuta binası |
| Havacılık | 2. Pist, 3. Hangar, 4. Helikopter pisti, 5. Kontrol kulesi |
| Üretim | 6. Kara aracı fabrikası |
| Lojistik | 7. Mühimmat deposu, 8. Lojistik merkezi |
| Savunma | 9. Radar istasyonu, 10. Hava savunma tesisi |
| Bölge kontrolü | 11. Stratejik nokta kontrol binası |
| İleri üs | 12. Küçük havalimanı, 13. Lojistik karakolu |

### 5.3 İleri hava üsleri

- Mevcut havalimanları ele geçirilebilir; yeni ileri hava üsleri inşa edilebilir.
- Ana hava üssüne göre daha küçük ve sabit özelliklidir; yükseltilemez veya modüler olarak genişletilemez.
- Konuşlanma, kalkış, iniş ve mühimmat ikmali sağlar.
- Yeni birlik üretmez ve eksik hava araçlarını tamamlamaz.
- Kapasitesi sınırlıdır. Her iniş için kullanılabilir park alanı gereklidir.

### 5.4 Hava trafik simülasyonu

Uçakların park/hangar alanı, taksi yolu ve pist üzerinden kalkış ve iniş yapması hedeflenir. Kalkış ve iniş sıralaması otomatik yönetilir. Pist kapasitesi trafik yoğunluğunu sınırlar; birimlerin oyuncu emirleriyle hareket etmesi korunur. Helikopterler uygun helikopter tesislerini kullanabilir, havada sabit kalabilir.

Prototipte pist hasar almaz. Gelecekte pist hasarı, devre dışı kalma ve inşaat birimiyle onarım eklenmesi kararlaştırılmıştır.

Hava grubunun kalıcı üs ataması ve otomatik üs seçimi ertelendi. İlk aşamada oyuncunun uygun iniş/ikmal hedefini seçebildiği basit komut önerilir.

## 6. Birlikler

### 6.1 Organizasyon ve kontrol

Klasik RTS seçimi, hareket, saldırı, dur/iptal ve grup emirleri. Birlik grupları bir veya daha fazla araç içerebilir. Grup kimliği, içindeki araçlar kaybedildiğinde korunur (son araç yoksa grup sona erer; öneri). Grupların kesin araç sayıları ayarlanabilir olmalıdır.

Uçaklar havadayken sürekli ilerler; minimum/maksimum hız ve dönüş yarıçapı vardır. Helikopterler durabilir ve serbestçe hareket edebilir. İrtifa kontrolü, ayrıntılı uçuş manevraları, yakıt tüketimi ve görev planlama ilk prototipte yoktur.

### 6.2 Prototip birim listesi

Mevcut CSV (Turkiye_prototip_birim_listesi.csv) içindeki dönemsel araçlar görsel ve kategori referansı olarak kullanılır. Liste 2020'li yıllara daha sonra uyarlanacaktır. Gerçek araç performansı veya başka oyunlara ait sayısal değerler buraya aktarılmayacaktır. Her satır özgün, soyut oyun istatistiklerine sahip bir birim tanımıdır.

| ID (öneri) | Birim referansı | Oyun rolü |
|---|---|---|
| air_fighter | F-16C | Hava muharebesi |
| air_attack_helo | AH-1W Süper Kobra | Saldırı helikopteri |
| air_transport_helo | Nakliye helikopteri | Mühimmat nakli |
| air_recon | Kuzgun (Astra görsel paketi modeli) | Keşif uçağı (2026-12-20 eklendi) |
| ground_command | M577 | Bölge kontrolü (öneri) |
| ground_supply | M35 | Kara ikmali |
| ground_builder | İnşaat aracı | Yapı inşası |
| ground_apc | M113A2T | Hafif kara desteği |
| ground_tank | M60A3 | Kara muharebesi |
| ground_aa | M42A1 Duster | Hava savunma rolü |

Piyade timleri, komando, alternatif tanklar, kara keşif araçları ve topçu ileride değerlendirilecektir. Astra paketindeki Pars ve Akrep modelleri de keşif aracı olarak düşünülmüştü; prototipte yalnız biri (Kuzgun, air_recon) yeterli görüldü. İki fraksiyon bu on oyun tanımını paylaşır; ayrım isim, takım rengi ve sahiplik durumundan gelir.

## 7. Savaş, görüş ve radar

- Birimler menzile giren, geçerli ve görünür hedeflere otomatik saldırabilir; oyuncu saldırı emri verebilir.
- HP sıfıra düştüğünde araç kaybedilir. İlk aşamada ayrıntılı zırh, alt sistem hasarı, onarım, pilot deneyimi ve elektronik harp yoktur.
- Saldırılar birimin mühimmatını tüketir. Mühimmat bittiğinde ateş edilemez.
- Normal görüş hattına giren birimler modelleriyle görünür.
- Klasik savaş sisi gerçek konumları ve görsel ayrıntıları gizler.
- Radar belirli aralıklarla tarama yapar ve normal görüş dışındaki algılanan birimlerin konumunu geçici anonim işaret olarak gösterir.
- Radar işaretinde birim türü, hareket yönü, HP veya model gösterilmez.
- Radar kapsaması yükselti ve görüş engellerine bağlı oyun kurallarını kullanır.
- Öneri: Radar pingi görsel temas yerine geçmez; prototipte anonim pinge doğrudan otomatik hedef kilidi oluşmasın.

## 8. İkmal ve takviye

1. Sektörler komşuluk ilişkileri ile ana üsse bağlı bir ağ oluşturur.
2. Dost bölgeler zincirine göre ikmal ağı bağlantısı hesaplanır.
3. Fiziksel ikmal kamyonları ve lojistik helikopterleri yerel depolara mühimmat taşır. Ağ bağlantısı, fiziksel stok transferinin yerine geçmez.
4. Oyuncu rotaları ve hedefleri tanımlar; araçlar görevlerini otomatik yürütür. Gerektiğinde manuel müdahale edilebilir.
5. Kara bağlantısı kesilmiş bölgelere uygun helikopter tesisi ile hava ikmali yapılabilir.
6. Uçaklar hava üslerinde, helikopterler hava üsleri ve uygun lojistik tesislerinde mühimmat ikmali yapar.
7. Uygun ana üs veya ikmal ağına bağlı yetkili takviye tesisine geri dönen gruplar eksik araçlarını para karşılığında belirli üretim süresinde tamamlayabilir. Var olan araçlar korunur.
8. İleri hava üsleri yalnızca konuşlanma ve ikmal sağlar; hava araçlarının takviyesi burada yapılamaz.

Takviyenin ağ kesintisinde nasıl duraklatıldığı, hava ikmalinin ağ bağlantısı olarak sayılıp sayılmadığı ve tesislerin yetkileri henüz kesinleşmedi. Öneri: kara bağlantısı yetkili takviye için gerekli olsun, hava ikmali ise izole tesise stok taşıyabilsin; kurallar veri üzerinden değişebilsin.

## 9. Kamera ve görsel tasarım

Kamera yakın 3D görüntüden uzak stratejik topografik görünüme kesintisiz geçiş sağlayacaktır. Referanslarda verilen kamera yüksekliği ve görüş açıları başlangıç değerleridir; nihai sınırlar değildir.

| Görünüm | Karakter |
|---|---|
| Yakın | Alçak kamera, yavaş gezinme, ayrıntılı modeller |
| Taktik | 3D RTS kontrolü, orta yakınlaştırma ve döndürme |
| Uzak | Geniş ölçekte sektör sınırları ve birlik simgeleri |
| Stratejik | Koyu 3D topografya, kontur çizgileri, koordinat ızgarası, sade askeri semboller |

Kamera yükseldikçe kaydırma hızı ve aşağı bakma açısı artar. Öneri başlangıç değerleri 6 m minimum yükseklik, 45° FOV (geniş seçenek 54°), yaklaşık 2.8 km stratejik geçiş ve 3 km normal görünüm sınırıdır. 8×8 km haritanın bütünü için stratejik görünüm daha uzağa çıkabilmelidir. Kenardan kaydırma ve döndürme ilk aşamada; takip ve alternatif kameralar ihtiyaç halinde eklenir.

Stratejik katmanlar: sektör sahipliği, radar alanları/pingler, ikmal bağlantıları, dost birimler, üsler ve kaynak göstergeleri. Harita ve kamera aynı dünya konumlarını kullanır; savaş sisi her görünümde geçerlidir.

## 10. HUD (tasarım yetkisi asistana bırakıldı)

Özgün, koyu ve okunaklı komuta arayüzü; ekran alanı mümkün olduğunca haritaya ayrılır.

- Üst: para, hava/kara kapasitesi, teknoloji seviyesi, zafer puanı.
- Alt: seçili grup, HP/mühimmat, emirler ve takviye.
- Sol: bağlama göre birlik, üretim, inşaat ve lojistik araçları.
- Sağ alt: minimap, kamera konumu ve katman kontrolleri.
- Stratejik görünümde uygun sektör, ikmal ve radar bilgileri ön plana çıkar.
- Renkler fraksiyon kontrolü için kullanılacak, okunabilirlik simge ve metinle desteklenecektir.
- Prototipte geçici sade modeller ve ikonlar yeterli; nihai görseller özgün veya uygun lisanslı olacak.

## 11. Oyun modları ve kazanma

İlk oynanabilir sürüm sandbox: geliştirici/test oyuncusu iki fraksiyonu da kontrol edebilir, ana mekanikleri çalıştırır. Sonrasında yapay zekâ kontrollü Skirmish, ardından multiplayer.

İki alternatif zafer koşulu: rakibin ana komuta binasının yok edilmesi veya yapılandırılmış zafer puanı hedefine ulaşılması. Sandbox'ta test amacıyla maç sonu sonrası devam/reset seçeneği önerilir. Diğer oyun modları daha sonra.

## 12. İlk oynanabilir prototipin başarı ölçütleri

- Harita, kamera ve stratejik görünüm birlikte çalışır.
- İki fraksiyon üretebilir, inşa edebilir ve emir alabilir.
- Hava ve kara hareketi, otomatik saldırı, mühimmat tüketimi ve HP çalışır.
- Sektör sahipliği, gelir, yerel stoklar, rotalar ve takviye birbirine bağlanır.
- Pist ve park kapasitesi, kalkış/iniş sırası ve modüler havaalanı çalışır.
- Savaş sisi ile anonim radar pingleri bütün kamera seviyelerinde doğru gösterilir.
- Zafer koşulu ve temel HUD ile bir sandbox maçı baştan sona test edilebilir.

## 13. Sonraki sürümlere alınan konular

- Modernize ve birbirinden farklı fraksiyon listeleri
- Ayrıntılı hava görevi planlama, pilotlar ve birlik deneyimi
- Yakıt ve havada yakıt ikmali, gelişmiş uçuş/irtifa kontrolü
- Araç hasar detayları ve onarım
- Pist hasarı, devre dışı kalma ve onarım (özellikle planlandı)
- Mühimmat üretimi ve fabrikalar (özellikle planlandı)
- Kalıcı/otomatik üs atama yönetimi (henüz tasarlanmadı)
- Asimetrik ve ek haritalar, araştırma ağacı, alternatif oyun modları
- Ek birlikler, iyileştirilmiş yapay zekâ, online multiplayer

## 14. Referanslar ve açık kararlar

Kullanıcının paylaştığı kaynaklar:
- image.webp — 3D topografik komuta haritası, kontur ve grid estetiği.
- image(2).webp ve image(3).webp — uçak yakın kamera ve geniş arazi/sektör görünümüne ilişkin Wargame referansları.
- Chongju_yukseklik.webp — gri tonlu yükseklik haritası konsepti.
- Turkiye_prototip_birim_listesi.csv — araç rolü ve görsel kimliği için önceki dönem referans listesi.

Bu kaynaklar ilham ve tasarım analizi için kullanılır. Projede kendi harita geometrisi, varlıkları, arayüzü ve denge verileri geliştirilmelidir.

Açık kalan sayısal/uygulama kararları: sektör adedi, ele geçirme süresi ve yetkisi, gelir ve ücretler, ilk teknoloji seviyelerinin içeriği, grup boyutu, stok kapasiteleri, oyun süresi, kamera hissi, harita yükselti aralığı, uçuş hızlarının oyun ölçeği, performans hedefi ve kesin üs ataması. Bunlar ilk çalışan sistemlerden sonra testlerle ayarlanır; bütün ayrıntıların belirlenmesi geliştirmeye başlamak için zorunlu değildir.

**Eşlik eden belge:** Air_Warfare_RTS_Teknik_Gelistirme_Plani.md
