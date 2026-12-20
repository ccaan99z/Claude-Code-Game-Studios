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
