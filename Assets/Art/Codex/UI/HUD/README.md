# P0.7 komuta HUD’u

1920×1080 referans düzeninde üst kaynak şeridi ve alt grup bilgileri için ana paneli, sol komut alanı için küçük paneli kullanın. Amber etkileşim ve vurgu rengidir. Fraksiyon renkleri harita katmanlarına ayrılmıştır.

## Palet

| Renk | Kullanım |
|---|---|
| #0B1213 | Dış kontur ve ikon ayrıntıları |
| #172423F5 / #202E2DF7 / #101919FC | Ana, küçük ve ipucu paneli (RGBA) |
| #859992 / #DFEBDF | Kenar ve açık simgeler |
| #FFB746 / #FFDA89 | Amber vurgu ve parlak çizgi |
| #293A38 / #374641 / #191F1D / #202928 | Normal, üzerine gelinen, basılı ve devre dışı düğme |

## Sprite ölçüleri

Tüm dosyalar RGBA PNG. Unity Image için kenar verilen satırlarda Sliced, diğerlerinde Simple kullanın. Kenarlar piksel olarak sol / alt / sağ / üst sırasındadır. Panel ve düğmelerde 1 px dış kontur ile 1 px iç çizgi bulunur. Dilim payları köşeleri ve işaretleri de korur.

| Dosya | Piksel | Kenarlar | İşlev |
|---|---|---|---|
| panel_main.png | 320×128 | 26/14/26/14 | Üst ve alt bilgi panelleri |
| panel_small.png | 160×72 | 22/10/22/10 | Bağlamsal komutlar |
| panel_tooltip.png | 240×96 | 20/8/20/8 | Kapasite veya rota uyarısı |
| button_normal.png | 144×48 | 10/8/10/8 | Varsayılan |
| button_hover.png | 144×48 | 10/8/10/8 | İşaretçi üzerinde |
| button_pressed.png | 144×48 | 10/8/10/8 | Basılı |
| button_disabled.png | 144×48 | 10/8/10/8 | Devre dışı |
| button_icon_frame.png | 72×72 | 24/12/24/12 | Simge üstüne şeffaf çerçeve |
| res_money.png | 64×64 | — | Para yığını |
| res_air_capacity.png | 64×64 | — | Hava kapasitesi |
| res_ground_capacity.png | 64×64 | — | Kara kapasitesi |
| minimap_frame.png | 512×512 | — | Sağ alt harita, 12 px çerçeve ve kırpık iç köşeler |
| progress_bar_bg.png | 160×16 | 6/6/6/6 | HP, mühimmat veya üretim zemini |
| progress_bar_fill.png | 152×8 | 3/2/3/2 | Her yandan 4 px içeride dolgu |
| selection_bracket.png | 96×96 | 24/24/24/24 | Seçim köşeleri |

Minimap çerçevesini kare tutun. Dolgu için çok düşük değerlerde dilimlerin sıkışmasını önlemek üzere tam genişlikte görseli maske ile kırpın.

## Üretim

Proje kökünde `node Tools/codex/hud.cjs` çalıştırın. Unity batch modunda `-executeMethod AirRTS.Art.Editor.CodexHudImporter.BuildHud` kullanın. Menüden Tools → AirRTS → Build HUD da aynı işlemi yapar. Tekil sprite ayarları 100 PPU, mipmap kapalı, sıkıştırmasız, bilinear ve clamp şeklindedir.
