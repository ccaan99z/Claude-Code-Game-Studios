# Birim ve bina ikonları

Proje kökünde `node Tools/codex/icons.cjs` çalıştırıldığında aşağıdaki 43 PNG yeniden yazılır. Ek paket gerekmez.

Unity'de **Tools → AirRTS → Build Icons** menüsünü veya batch modunda `-executeMethod AirRTS.Art.Editor.CodexIconImporter.BuildIcons` seçeneğini kullanın. İçe aktarıcı Sprite (Single) ve Alpha Is Transparency ayarlarını etkinleştirir, sıkıştırmayı ve mipmap üretimini kapatır. UI Image bileşeninin Source Image alanına ilgili sprite'ı atayın.

## Dosya listesi

Her satırdaki kimliği aşağıdaki yollarda `<id>` yerine kullanın.

- `Icons/Cards/<id>.png` tüm birim ve binalar için 256 × 256 kart görselidir.
- `Icons/Nato/<id>_friend.png` dost birimler için mavi dikdörtgen çerçevelidir.
- `Icons/Nato/<id>_enemy.png` düşman birimler için kırmızı eşkenar dörtgen çerçevelidir.

Harita sembolleri 128 × 128 pikseldir ve APP-6'dan esinlenerek sadeleştirilmiştir.

| Birim kimliği | Harita işareti |
| --- | --- |
| air_fighter | Jet |
| air_attack_helo | Rotor ve şevron |
| air_transport_helo | Rotor ve yük |
| air_recon | Göz |
| ground_command | Bayrak |
| ground_supply | Sandık |
| ground_builder | Köprü |
| ground_apc | Çapraz çizgili oval |
| ground_tank | Oval |
| ground_aa | Yay ve nokta |

Yalnızca kartı bulunan bina kimlikleri

```
aa_site
ammo_depot
command_center
control_tower
forward_airfield
ground_factory
hangar
helipad
logistics_center
logistics_outpost
radar_station
runway
sector_control
```
