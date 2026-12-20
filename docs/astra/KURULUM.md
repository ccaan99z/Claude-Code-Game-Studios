# Air Warfare RTS • Astra görsel prototipi

## İlk çalıştırma

1. Unity 6.7 LTS hedefli bir Universal 3D projesini aç. Aktif kalite seviyesinde URP ve Universal Renderer kullan. İlk denemeyi boş bir projede yapabilirsin.
2. Arşivdeki Assets klasörünü proje köküne kopyala. Assets/Art/Astra yolunu koru. Aynı adlı bir klasör varsa önce yedekle.
3. İçe aktarma ve derleme bitince **Tools → Astra → Create Visual Demo** komutunu çalıştır. Açık sahneni kaydet. Komut dört LODGroup prefabı, beş malzeme, Grade.asset profili ve yeni bir AstraDemo sahnesi oluşturur. Tekrar çalıştırınca prefabları yeniler ve yeni bir sahne açar. Mevcut malzemeler ve profil korunur.
4. **Play** tuşuna bas. Kamera, ışık, gökyüzü, simetrik arazi ve birlikler çalışma anında oluşur. Edit modunda sadece demo kökü ile global Volume görünür. 16:9 Game görünümü önerilir.

## Kabul kontrolü

| Görev | Deneme | Beklenen görünüm |
|---|---|---|
| 1 | Stratejik haritayı aç | 8 × 8 km, merkez etrafında 180° simetrik vadi, çim, orman örtüsü, kaya, kar ve kıvrımlı nehir. Yakın görünümde su yansımaları hareket eder. |
| 2 | Akşam ve Gündüz düğmelerini sırayla seç | Ufuk rengi, yönlü ışık ve uzak sis değişir. |
| 3 | Sonraki Uçak ve +/− ile yakınlaş ve uzaklaş | Şahin, Pars, Kuzgun ve Akrep modellerinde üç LOD seviyesi. Scene görünümünde ilgili LODGroup bileşenini izleyebilirsin. |
| 4 | Sağdaki altı düğmeye sırayla bas | Füze izi, patlama, flare, ECM halkaları, düşüş dumanı ve uçaksavar izi. Efektler birkaç saniye sonra temizlenir. |
| 5 | Stratejik haritada bir simge seç | Dost hava birimleri turkuaz, rakipler kırmızı. Sarı menzil ve turkuaz radar halkaları seçili uçağı izler. Çakışan simgeler sağa ötelenir. |
| 6 | Desteden uçak çağır, Füze düğmesine bas, minimape tıkla | Yeni uçak seçilir, mühimmat azalır, harita görünümü değişir. Demo 24 ek uçakla sınırlıdır. |
| 7 | Play sırasında global Volume bileşenini açıp kapat | Kontrast, doygunluk, bloom ve hafif vignette farkını kontrol et. Bloom için URP ayarlarında HDR açık olmalı. |
| 8 | Concept/Menu.png dosyasını aç | Türkçe ana menü ve kanat amblemli logo aynı konsept görselinde bulunur. |

## Mevcut oyuna aktarma

- Bağımsız modeller için üretilen prefabları ve materyalleri Resources/Astra altında bulabilirsin. OBJ ve MTL kaynakları Models içindedir. Ölçek 1 Unity birimi = 1 metre.
- Arazi 513 × 513 köşeli statik bir mesh kullanır. Land shader tek atlasın dört bölgesini yükseklik ve eğime göre karıştırır. Orman dokuyla gösterilir. Nehir su düzlemiyle arazi kesişiminden oluşur.
- AstraDemo.Spawn tür, dünya konumu ve düşman bilgisini alır. Dönen Flight nesnesinin fuel alanı 0–1, ammo alanı tam sayıdır. Kendi simülasyonunla bu değerleri güncelle. Preview metodu efekt türü ve hedef Transform alır.
- Overlay.cs içindeki IMGUI arayüzü, sektör çizgileri, örnek radar ve menzil değerleri görsel test içindir. Semboller NATO tarzında sadeleştirilmiştir. Görev, hasar, yakıt tüketimi, ekonomi, uçuş fiziği veya gerçek radar hesabı içermez. Füze önizlemesi mühimmat sıfırda da oynatılabilir.
- Demo kendi kameralarını, ana ışığını ve ortam ayarlarını yönetir. Hazır bir oyun sahnesine taşırken bu sorumlulukları tek bir sistemde tut. Menü görseli statiktir.
- Blender 4.3.2 ile 12 OBJ dosyası içe aktarılıp geometri ve malzeme yuvaları kontrol edildi. Unity derlemesi, shader uyumluluğu, Play testi ve performans ölçümü bu ortamda yapılamadı.
