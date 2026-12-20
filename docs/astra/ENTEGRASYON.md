# Astra görsel paketi: entegrasyon notları

Kaynak: ChatGPT'nin hazırladığı `Astra_Visuals_URP.zip` (orijinal kurulum metni: [KURULUM.md](KURULUM.md)).
Durum tarihi: 2026-12-20. Unity 6.7 LTS (6000.7.1f1), URP 17.7.0.

## Nerede ne var

| Yol | İçerik |
|---|---|
| `Assets/Art/Astra/` | Paket scriptleri (`Astra.Runtime` asmdef), modeller, `Resources/Astra` (shader, atlas, builder'ın ürettiği prefab/materyal/Grade) |
| `Assets/Art/Astra/Editor/` | `AstraBuilder` (paketin kendi aracı), `AstraSandboxHook`, `AstraShaderReport` (`Astra.Editor` asmdef) |
| `Assets/Art/Astra/AstraSandboxBridge.cs` | Astra uçaklarını ve efektlerini P0.1 sandbox'ına bağlayan köprü |
| `Assets/Tests/EditMode/Astra`, `Assets/Tests/PlayMode/Astra` | Astra testleri (ayrı asmdef) |

## Paketin kendi kodunda yapılan değişiklikler

1. **Shader'lar (4'ü de) URP 17'de derlenmiyordu**: `Lighting.hlsl`'den önce `Core.hlsl` include edilmemişti (`unrecognized identifier 'VertexPositionInputs'`). Ekranda pembe görünürlerdi. `Core.hlsl` eklendi; `_Dusk` SRP Batcher için `CBUFFER UnityPerMaterial` içine alındı.
2. `Effects.cs`: efekt kodu `AstraEffectPlayer` bileşenine taşındı (sandbox da kullanabilsin diye), enum adı `AstraEffect` oldu, null hedef koruması eklendi. `AstraDemo.Preview(...)` API'si korunuyor.
3. `AstraDemo.cs`: prefablar yoksa NullReferenceException yerine açıklayıcı hata verip kendini kapatıyor; `Fleet` salt okunur listesi eklendi.
4. `Overlay.cs`: yeni enum adına uyarlandı.

## Mevcut koda yapılan eklemeler (sadece ekleme, davranış değişmedi)

- `StrategicViewController.RegisterLayerObject(go, strategicOnly)`
- `SandboxSceneBuilder.BeforeSave` olayı (Astra kancası buna abone; sandbox builder Astra'yı bilmiyor)

## Sandbox'a bağlantı

`AirRTS/P0.1/Build Sandbox Scene` (veya `AirRTS/Astra/Rebuild Sandbox With Astra Visuals`) sahneye `AstraVisuals` ekler:
- P0.2'den itibaren köprü kendi uçağını yaratmıyor. Birimleri oyunun simülasyonu (`GameSession`) oluşturuyor; köprü `IUnitVisualProvider` olarak `air_fighter` için Şahin, `air_recon` için Kuzgun modelini veriyor ve "Stripe" malzemesini takım rengine boyuyor. Diğer birimler gri kutu modelde kalıyor.
- `IUnitEffectProvider` olarak ateş ve yok olma anında Astra efektlerini oynatıyor (P0.4'te savaşla bağlanacak).
- Stratejik görünüm sembolleri artık `UnitView` tarafında, tüm birimler için.
- Global Volume ile Astra `Grade` (bloom, vignette, renk ayarı), RTS kamerasında post-process açık.
- F1–F6: seçili ilk birimde (yoksa ilk dost uçakta) efekt önizleme.

## Çakışmalar ve açık kararlar

- Astra'nın kendi haritası (orijin merkezli, nehir Z ekseninde) ve kendi kamera/ışık/IMGUI HUD'u sadece `AstraDemo.unity`'de yaşıyor; oyunun haritası ve kamerası P0.1 sistemleri.
- Birim eşleşmesi (`AstraUnitCatalog`): Şahin = `air_fighter`, Kuzgun = `air_recon` (kullanıcı kararı 2026-12-20: üçü de keşif aracı, biri yeterli; GDD §6.2'ye eklendi). Pars ve Akrep sanat olarak duruyor, oyunda kullanılmıyor.
- `Flight.fuel` GDD'ye aykırı (prototipte yakıt yok); sandbox'a taşınmadı.
- Shader'larda DepthOnly/DepthNormals/ShadowCaster pass'i yok: SSAO ve gölgelerle tam uyumlu değiller. Şu an yalnız demo sahnesi bu shader'ları kullanıyor.
- Sembol materyali `Shader.Find("Universal Render Pipeline/Unlit")` ile bulunuyor; oyuncu build'inde shader'ın build'e dahil edildiğinden emin olmak gerekecek.

## Testler

- EditMode 35/35 (P0.1 31 + Astra 4), PlayMode 13/13 (P0.1 6 + Astra 7).
- Kanıt: `Astra.Tests.AstraEvidenceCapture` (Explicit) `production/qa/evidence/astra_*.png` ve `astra_perf.txt` yazar:
  `-runTests -testPlatform PlayMode -testFilter Astra.Tests.AstraEvidenceCapture.CaptureAstraEvidence`
