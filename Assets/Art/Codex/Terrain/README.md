# AirRTS arazi dokuları

Proje kökünde `node Tools/codex/terrain.cjs` komutu sabit tohumla 1024 × 1024 boyutlu RGB PNG dosyalarını yeniden üretir. Albedo sRGB, normal haritası teğet uzayında (+Y) hazırlanır. Albedo alfa kanalı içermez.

Unity batch modunda `-executeMethod AirRTS.Art.Editor.CodexTerrainLayerBuilder.BuildTerrainLayers` kullanın. Metot bu klasördeki beş TerrainLayer dosyasını oluşturur veya günceller. Tüm katmanlarda smoothness 0,03 ve metallic 0 kullanılır. Araziye atama yapılmaz.

| Katman | Karo | Göreli yükseklik | Eğim | Kullanım |
| --- | --- | --- | --- | --- |
| grass | 8 × 8 m | %10–65 | 0–30° | Açık ovalar ve yumuşak yamaçlar |
| forest_floor | 10 × 10 m | %15–70 | 0–35° | Orman maskesi altında yaprak ve ibre örtüsü |
| rock | 16 × 16 m | %0–100 | 35–90° | Sarp yamaçlar ve zirvelerde açık kaya |
| sand_mud | 12 × 12 m | %0–15 | 0–12° | Kıyılar, dere yatakları ve nemli düzlükler |
| snow | 18 × 18 m | %75–100 | 0–40° | Kar çizgisi üzerindeki düzlükler |

Yükseklik aralıkları haritanın en düşük ve en yüksek kotuna göre öneridir. Kar çizgisinde ve kaya geçişlerinde katmanları kademeli karıştırın.
