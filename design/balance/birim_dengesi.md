# Prototip birim dengesi

[GDD](../gdd/Air_Warfare_RTS_GDD.md) §6–8 ve [teknik plan](../../docs/plans/Air_Warfare_RTS_Teknik_Gelistirme_Plani.md) §3–5 temel alındı. Değerler iki taraf için de araç başınadır. GDD sayısal birim istatistiklerini açık bıraktığından her satır öneridir.

## Kodla karşılaştırma

GameDataBuilder ve UnitDefinition varlıklarındaki ortak değerlere değişiklik önerilmedi. Azami hız m/s’den km/saate 3,6 ile çarpılarak çevrildi. Silahsızlarda kullanılmayan 2 sn varsayılan atış aralığı boş bırakıldı. Mühimmat yalnızca silahın atış sayısıdır, taşınan ikmal stoku ayrıdır.

Üretim süresi, zırh, radar ve silah adı tanımda bulunmuyor. Önerilen 12–60 sn aralığı, kaybedilen kamyonun hızla yenilenmesini ve avcı kaybının daha uzun süre hissedilmesini sağlar. Sabit azami hızda 8 km geçiş avcı için 50 sn, tank için 500 sn sürer. Tankı erken sevk etmek bu yüzden önemlidir.

Zırh 0 ek hasar azaltımı olmadığı anlamına gelir. Dayanıklılık farkını can belirler. Radar şimdilik istasyonlara ayrıldı. Kuzgun’un 2600 m görüşü görsel temas sağlar. Anonim radar işareti ateş açmaya yetmez.

## Karşı birimler

İlk atış hemen yapılırsa ve hedef kesintisiz görünür, menzilde ve tüm atışlar isabetliyse şu eşleşmeler beklenir.

| Üstün birim | Hedef | Gereken isabet | İlk atıştan itibaren süre |
|---|---|---:|---:|
| Avcı | Saldırı helikopteri | 4 | 12 sn |
| Saldırı helikopteri | Tank | 10 | 27 sn |
| Tank | Uçaksavar | 4 | 12 sn |
| Uçaksavar | Avcı | 7 | 6 sn |

Her eşleşmede hedefin silahı saldırana karşı kullanılamaz. Avcı dönüş sırasında teması kaybedebilir. Uçaksavarın 1400 m menzili helikopterin 700 m menzilini de aşar. Önce tankla hava savunmasını temizlemek helikoptere alan açar. Uçaksavar son 200 m, tank son 100 m için dost görüşüne ihtiyaç duyar.
