# Game Brief: Gök Komuta

## In your words
Command and Conquer Zero Hour ve WARNO karışımı bir RTS: uçak savaşı öncelikli, havalimanları var, büyük harita. Önce uçak filosu (deck) seçiliyor, sonra havalimanları ve radar ağları ele geçirilerek taktik hava savaşı yapılıyor, ekonomi sade.
İlk sürüm küçük olsun: 2-3 uçak tipi (avcı, bombardıman, keşif), 2 taraf, 3-4 havalimanı, basit radar menzili, tek harita. Deck seçimi, büyük harita ve gelişmiş yapay zekâ Out of scope'a gitsin; oynadıktan sonra eklerim.
1. Ekonomi: Şimdilik sabit bir filo.
2. Rakip: Rakibin üssü var ve belli aralıklarla senin önemli alanlarına saldırıyor.
4. Görünüm: Ekran resmi gibi (WARNO görüntüsü), daha uzaktan ve daha az detaylı olabilir.
5. Hedef: Kazanmak için bütün stratejik noktaları yok etmek veya ele geçirmek gerekir.
6. Dilim: Baştan sona kısa bir oturum.
Ek: Uçakların cephaneleri olmalı ve cephaneleri bittiğinde havalimanına dönmeli.
After play: Aslında güzel ama bölge ele geçirmek pek şu an mantıklı gelmedi. Uçaklarla ele geçirmek biraz garip geldi. Onun dışında uçakların aynı anda hava alanından kalkmaması lazım. Teker teker kalkmaları lazım. Keşif uçaklarının menzilinin daha fazla olması lazım.
After play: Ayrıca havalimanları arasındaki boşluklar da daha fazla olsun. Uçakların uçuş süresi daha uzun olsun.
After play: (ele geçirme için seçtiği yol) Kara birliği bırak.
After play: Haritayı bir tık daha büyütüp herhangi bir yükselti, dağ, tepe tarzı şeyler ekleyebilir misin? Ayrıca bence radarların alanı daha da büyümeli.
After play: Ayrıca uçak ikonlarını ve havalimanlarını biraz daha küçültür müsün? Aslında daha tepeden bakış istiyorum. Ve uçakların bir havalimanından diğer havalimana gitmesi uzun sürsün.
After play: Haritayı daha 3 boyutlu mu yapsak, yükseltiler vesaire eklense daha mı iyi olur? Ne diyorsun?
After play: Keep ve yeni değişiklikleri de ekle.
After play: Yükseltileri veya dağları daha gerçekçi yapabilir misin? Buradaki arka plana bak. Dağlar ve deniz ve coğrafya nasıl şekilli
After play: Sahip olduğumuz uçak sayısını azaltalım.oyun daha taktiksel olmalı
After play: En kötü kısmı aslında radar alanının nasıl ele geçirileceği hakkında pek bir bilgim yoktu. Ve pek bir işe yaramıyor gibi gözüküyordu. Bu radar alanlarına ekstra bir şey ekleyebiliriz. Ve uçakların bence menzili daha hızlı olmalı. Füze atabilmeli uçaklar. Her uçağın 2 tane füzesi ve taramalı silah olsa kısa mesafe daha iyi olabilir.
After play: Yapısal olarak füze taşıması imkansız olan uçakların keşif, bombardıman veya nakliye füze taşımaması gerekir.

**Pitch:** Sabit bir filoyla, radar ağını ve havalimanlarını ele geçirerek rakibin hava üssünü çökerten taktik hava komuta oyunu.

**Genre:** real-time-strategy, hava savaşı *(inferred (strong))*

**Controls:** Sol tık/sürükle seçim, sağ tık hedef: zemine = git, düşman uçağa veya noktaya = saldır, dost havalimanına = in ve yenile. WASD veya kenar kaydırma, tekerlek yakınlaştırma, mini haritaya tık. Cephanesi biten uçak emir beklemeden en yakın dost havalimanına döner, iner, cephanesi dolar ve emir bekler. *(guessed)*

**Question:** Radar menziline göre gör-ve-vur ve cephane yönetimiyle bir havalimanı ağını ele geçirmek, 10 dakikada keyifli bir "komuta" hissi veriyor mu? *(guessed)*

**Hooks:** Gördüğün şey radarının kapsadığı yer: bir noktayı ele geçirmek veya yok etmek radar ağını ve savaş alanını değiştirir. Cephane bitince geri dönmek, filonun hep bir kısmını boşta bırakır. *(guessed)*

**Intent:** 

## Look and references
- Look: Uzaktan, hafif eğik kuş bakışı arazi. Yumuşak yeşil ve kahverengi tarla parçaları, ince nehir ve yollar, az detay. Dost taraf camgöbeği ve mavi, düşman kırmızı, tarafsız gri. Stratejik noktaların etrafı renkli sınır çizgisi ve büyük harfli bölge adı, radar menzili halka olarak çizilir. Uçaklar küçük, tek bakışta ayırt edilir siluetlerle çizilir (avcı ok kanatlı, bombardıman geniş ve ağır, keşif ince ve uzun), yerde gölge bırakır. Tüm figürler çizilir, emoji ve düz daire yok.
- References: WARNO (verilen ekran görüntüsü: uzak kamera, renkli sınırlı bölgeler, mini harita, etiketli birimler), C&C Zero Hour (ele geçirme ve üs hissi). references/ dosyası: warno-screenshot (take: uzak kamera, az detay, renkli bölge sınırları, mini harita).
- View: 2.5D · Camera: uzak, eğik kuş bakışı, ~50°, kaydırma ve yakınlaştırma, mini harita köşede. *(you said: uzak, az detay; açı ve sınırlar guessed)*

## First minute
Harita açılır, mavi ana havalimanında filon park halinde, mini harita köşede. Bir keşif uçağını kuzeye yollarsın; uzun radar halkası kırmızı noktayı bulur. Uçaklar pistten sırayla kalkar. Bombardımanla bir kırmızı noktayı ZAYIF seviyeye indirirsin (sarı halka), nakliyeyi üstüne gönderip birlik indirirsin: bölge maviye döner, radar ağı büyür. İlk kazanım budur.

## Challenge
İlk kırmızı baskın ~2:30'da gelir, öncesinde kısa bir uyarı çınlar ve mini haritada yeri yanar. Her baskın bir öncekinden biraz büyüktür ve senin önemli bir noktanı hedefler. Cephane sınırlıdır: uzun bir saldırıda filonun bir kısmı geri dönmek zorunda kalır ve baskın tam o boşlukta gelebilir. Düşen uçak geri gelmez (sabit filo). Kaybedersen bölüm baştan başlar. *(provisional)*

## Core loop
- Keşifle bak → radarla gördüğünü seç → avcı, bombardıman, keşif karışımını doğru noktaya gönder.
- Bombardımanla noktayı zayıflat, nakliyeyle birlik indirip ele geçir; radar sitesini al; yeni bölgeyle görüş ve ikmal alanı büyür.
- Cephanesi biten veya yaralı uçağı havalimanına indirip yenile; saldırıyı dalgalar hâlinde planla.
- Rakibin tüm stratejik noktaları gidene kadar tekrar et. Avcı > bombardıman; bombardıman > yerdeki nokta; keşif görür ama savunmasızdır.

## Goal & fail state
- Kazanmak: rakibin tüm stratejik noktalarını (havalimanları ve radar siteleri) yok etmek veya ele geçirmek.
- Kaybetmek: tüm uçakların düşmesi veya tüm stratejik noktaların kaybedilmesi. *(guessed)*

## Features
- [x] Daha büyük tek harita (×1,7), gerçekçi arazi (yükselti haritası: dağ sıraları, tepeler, vadi, batıda kıyı ve deniz, kontur çizgileri), tepeden kamera (~68°), kaydırma, yakınlaştırma, mini harita
- [x] 4 uçak tipi (avcı, bombardıman, keşif, nakliye), her biri ayrı rol ve silüetle; mavi sabit filo 4 avcı, 2 bombardıman, 1 keşif, 1 nakliye (8 uçak), kırmızı 4/2/1 nakliyesiz; avcı 2 füze (diğer uçaklar füzesiz) + her uçakta yakın mesafe top, bombardıman 4 bomba, ikmal 10 sn *(guessed)*
- [x] Emir ver: git, saldır, in ve yenile; avcıda 2 füze (bombardıman, keşif, nakliye füzesiz), her uçakta yakın mesafe top, füze bitince (avcı) veya bomba bitince (bombardıman) uçak havalimanına otomatik döner *(guessed)*
- [x] 4 havalimanı + 2 radar sitesi, aralarında daha büyük mesafe; bombardıman noktayı ZAYIF seviyeye indirir, nakliye birlik indirip ele geçirir; kırmızı noktalar yok da edilebilir (nakliye kalmadıysa) *(guessed)*
- [x] Büyük radar alanları (radar sitesi 1000, havalimanı 550); arazi yer radarını gölgeler: alçak uçan uçak (bombardıman, nakliye) sırtların arkasında gizlenir, keşif aşar. Radar menzili: yalnızca radarın veya keşfin kapsadığı yerdeki düşmanı görürsün; radar sitesi menzilindeki uçak (+R) füzede daha isabetli olur, kırmızı radarı alınca kırmızı bu desteği kaybeder *(guessed)*
- [x] Rakip üssü zamanlayıcıyla artan baskınlar gönderir, uyarı ve mini harita ping'i ile
- [x] Kazan/kaybet ekranı ve yeniden başla

## Your systems
- sabit filo · in the slice
- radar menzili · in the slice
- havalimanı ele geçirme / yok etme · in the slice
- rakip baskınları (zamanlayıcı) · in the slice
- füze ve yakın mesafe top, radar desteği (+R) · in the slice *(guessed)*
- cephane ve havalimanında yenileme · in the slice
- nakliye ve birlik indirme (ele geçirme) · in the slice
- pistten sırayla kalkış · in the slice
- deck seçimi · later
- üretim / ekonomi · later

## Keep
- haritanın büyümesi, havalimanları arasındaki mesafe *(you said)* · pins: (haritanın ölçeği kodda, config.js’te yok)
- oyunun daha taktiksel olması, az sayıda uçak *(you said)* · pins: fleetFighters 4, fleetBombers 2, fleetScouts 1, fleetTransports 1

## Avoid
- WARNO ve Command & Conquer'ın adları, sanatı, birimleri ve arayüzü (esinlenme var, kopya yok).
- Bu sürümde üretim ve harcanan para.

## Out of scope
- deck seçimi: grow it
- birden fazla harita veya ×1,7'den büyük harita: grow it
- gelişmiş rakip yapay zekâ (izler, uyum sağlar): not tested yet: ask for it after play and the AI will try it untested
- üretim ve ekonomi: change it after play *(guessed)*
- çevrimiçi oynama: needs a server: not built yet
- pistlerde iniş ve kalkış yönü; uçaklar inişten kalkış yönüne pistin tamamını kullanır (gerçek oyun için, prototip için değil) *(you said)*: grow it

## Build order
1. Dilim: tek harita, 3 uçak tipi, 4 havalimanı + 2 radar sitesi, radar görüşü, cephane ve yenileme, zamanlayıcılı baskınlar, kazan/kaybet. Kazanmak: rakibin tüm noktaları. Kaybetmek: filo veya tüm noktalar gider. *(yapıldı)*
2. Oynadıktan sonra eklenenler: nakliye uçağı (4. tip) ve birlik indirerek ele geçirme, pistten sırayla kalkış, avcıda füze ve her uçakta yakın mesafe top, radar desteği (+R). *(yapıldı)*
3. Harita: ×1,7 büyük harita, yükselti haritalı gerçekçi arazi (dağ sıraları, kıyı ve deniz, nehir vadisi, kontur çizgileri), arazinin yer radarını gölgelemesi. *(yapıldı; arazi gölgelemesi henüz oynanmadı, oynadıktan sonra kalıp kalmayacağına karar verilecek)*

---
**Kill condition:** Radar görüşü ve ele geçirme iki ayar turundan sonra hâlâ sıkıcı geliyorsa. *(guessed)*

**Who it's for / what they feel:** Taktik RTS ve hava savaşı severler; her şeyi gördüğünü sanırken radarın dışında kalanı tahmin etmenin gerginliği. *(guessed)*

**Games you love / don't:** WARNO (uzak taktik görünüm ve hava savaşı), C&C Zero Hour (ele geçirme ve üs hissi).
