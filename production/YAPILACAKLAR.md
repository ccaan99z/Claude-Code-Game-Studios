# Gök Komuta — Yapılacaklar

Son güncelleme: 2026-11-15. Biten iş `[x]`, bekleyen iş `[ ]`.

## Bitenler
- [x] main.ts'i modüllere böl — e571023
- [x] Daha akıllı düşman YZ (radar görüşü, eskortlu baskın, zayıf nokta) — 884d595
- [x] İkonlar v1 (gölgelendirme, detay) — d4b7460
- [x] Gerçekçi ikonlar v2, mavi/kırmızı ayrı tasarım — bc9e60c
- [x] Yeni UI tasarım belgesi + maket (`design/ui/`) — b6e91b6

## Yapılacaklar

### Savaş sistemi (yarım kaldı: ajan güvenlik filtresine takıldı, kod yazılmadı)
- [ ] İki füze tipi: radar füzesi (BVR, uzun menzil, sadece görülen hedefe) ve ısı güdümlü (IR, kısa menzil, arkadan etkili)
- [ ] Gerçek güdümlü füzeler (önceden zar yok; ıskalama, enerji bitmesi)
- [ ] Flare (IR'a karşı) ve chaff (radara karşı), sınırlı sayı, ikmalde dolar
- [ ] Füze kaçınma manevrası + "FÜZE!" uyarısı
- [ ] İt dalaşı (arkaya geçme, top + IR)
- [ ] Duruş tuşu: UZAK / YAKIN / SAVUN (düşman YZ de kullansın)
- [ ] Görsel: füze izi, patlama, flare/chaff efektleri

### UI uygulaması (`design/ui/ui-redesign.md` planı)
- [ ] 1. `src/render/theme.ts`: renk/yazı tokenları, cam panel, tuş kapağı, çip yardımcıları
- [ ] 2. Üst durum barı, baskın sayacı, mini harita yenileme; sağdaki düğme panelini kaldır
- [ ] 3. Uçak kartları v2 (büyük uçakların karttan taşması da düzelsin)
- [ ] 4. Seçili uçak paneli + T/F/C tuşları — savaş sistemine bağlı
- [ ] 5. Bağlama göre emir şeridi (`src/ui/hints.ts` + test); EMİRLER duvarını sil
- [ ] 6. Bildirimler + FÜZE! bandı — savaş sistemine bağlı
- [ ] 7. Başlık / sonuç / yenilgi / duraklatma ekranları (DOM katmanı)
- [ ] 8. Cila: azaltılmış hareket, keskinlik, 1920×1080 kontrolü, ekran görüntüleri

### Yol haritası
- [ ] Yakıt + bingo RTB, yakıt ve mühimmat birlikte ikmal
- [ ] SAM / uçaksavar birimleri (nakliyeyle bırakılır, radar ağına bağlı)
- [ ] Havalimanı hasarı (pist kapanır, ikmal yavaşlar, onarım)
- [ ] Yeni roller: çok amaçlı uçak + AWACS (hareketli radar)
- [ ] Tanker (yakıta bağlı)
- [ ] Deck seçimi ekranı (puan bütçesi)

### Bilinen borçlar
- [ ] Kırmızının nakliyesi yok; noktayı geri alamıyor, sadece bombalıyor
- [ ] `game/camera.ts`, `screen.ts`'i import ediyor (canvas yaratır)
