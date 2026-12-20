# Kara araçları ve helikopterler

Units altında dosya adı birim kimliğidir. Üçgen toplamına iki rotor da dahildir.

| Birim | GDD rolü veya referansı | Üçgen |
|---|---|---:|
| ground_command | M577 | 952 |
| ground_apc | M113A2T | 888 |
| ground_tank | M60A3 | 1016 |
| ground_aa | M42A1 | 1124 |
| ground_builder | Dozer | 996 |
| ground_supply | M35 | 640 |
| air_attack_helo | Saldırı | 1124 |
| air_transport_helo | Nakliye | 956 |

## Kullanım

Units içindeki birim kimliğiyle adlandırılmış prefabı kullanın. 1 birim 1 metre, ileri yön +Z, yukarı yön +Y. Kök pivot zeminde, taşıyıcı gövdenin merkezindedir. Namlu ve kuyruk gibi çıkıntılar merkezi değiştirmez.

Her renk grubu ayrı bir OBJ parçasıdır. Ek içermeyen OBJ o grubun ilk parçasıdır. Body/TeamColor altındaki MeshRenderer'ın ilk materyalini değiştirerek takım rengini atayın. Materyaller URP/Lit kullanır. MainRotor yerel Y, TailRotor yerel X ekseninde döner. Hareket kodu dahil değildir.

Proje kökünde `node Tools/codex/units.cjs` dosyaları yeniden üretir ve elle yapılan değişikliklerin üzerine yazar.

Prefablar başta betikle yazıldı ve mesh bağlantıları (fileID 4300000) Unity'de kopuk çıktı. Claude, Unity 6.7 batch modunda bu bağlantıları OBJ'lerin gerçek mesh kimlikleriyle düzeltti ve doğruladı: 8 prefabın hepsinde eksik mesh ya da materyal yok, üçgen sayıları tablodakiyle aynı. Not: units.cjs yeniden çalıştırılırsa eski fileID'yi yazar, prefabların yeniden düzeltilmesi gerekir.

## Binalar

Ölçüler metre cinsinden X genişliği ve Z derinliğidir. İleri +Z, yukarı +Y, pivot tabanın zemin seviyesindeki merkezidir. Üçgen sayısına tüm parçalar dahildir.

| id | X × Z (m) | Üçgen |
|---|---:|---:|
| aa_site | 25 × 25 | 352 |
| ammo_depot | 30 × 30 | 532 |
| command_center | 40 × 40 | 524 |
| control_tower | 12 × 12 | 212 |
| forward_airfield | 80 × 400 | 768 |
| ground_factory | 60 × 50 | 580 |
| hangar | 50 × 60 | 248 |
| helipad | 30 × 30 | 264 |
| logistics_center | 50 × 40 | 716 |
| logistics_outpost | 30 × 30 | 612 |
| radar_station | 20 × 20 | 568 |
| runway | 110 × 720 | 768 |
| sector_control | 25 × 25 | 240 |
| airbase_parking_spot | 30 × 36 | 228 |
| airbase_taxiway_straight | 30 × 30 | 240 |
| airbase_taxiway_corner | 30 × 30 | 348 |
| airbase_revetment | 30 × 36 | 312 |

Proje kökünde `node Tools/codex/buildings.cjs` OBJ dosyalarını yeniden üretir ve tabloyu konsola yazdırır. Ana OBJ Graphite tabanıdır. Aynı kimliğe eklenen büyük harfle başlayan adlar ayrı parçalardır. Tüm parçalar ortak pivot kullanır.

Unity'de **Tools → AirRTS → Build Codex Building Prefabs** komutu Buildings altında prefabları oluşturur veya günceller. Betik Units içindeki URP/Lit materyallerini kullanır. Takım rengini TeamColor alt objesinin materyaliyle değiştirin. Radarın Antenna alt objesi yerel Y ekseninde döner. Dönüş kodu dahil değildir.

Düz taksi yolu Z boyunca uzanır. Köşe parçası iki komşu kenarın orta noktalarını bağlar. Park ve siper girişi +Z tarafındadır.
