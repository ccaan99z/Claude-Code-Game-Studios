# Fable Yönetici Planı

Amaç: Fable 5.2 limiti az olduğu için **yalnızca yönetici (ana oturum) Fable'da**
çalışsın; işi yapan herkes Sonnet'te çalışsın.

## Kim hangi modelde

| Rol | Model | Nasıl sağlandı |
|---|---|---|
| Yönetici (ana oturum) | **Fable 5.2** | `/model claude-fable-5-2` |
| `team-*` orkestratörleri (9 skill) | Oturumun modeli = **Fable** | `model: sonnet` satırları kaldırıldı |
| 30 çalışan ajan (eskiden `inherit`) | **Sonnet** | `model: inherit` → `model: sonnet` |
| 16 ajan (lead-programmer, prototyper, motor uzmanları…) | **Sonnet** | zaten öyleydi |
| 3 direktör (creative, technical, producer) | **Opus** | dokunulmadı (Fable limitini harcamaz) |
| Modeli belirtilmemiş alt ajanlar (general-purpose, Explore, prototip builder) | **Sonnet** | `.claude/settings.local.json` → `CLAUDE_CODE_SUBAGENT_MODEL=sonnet` |
| Diğer skill'ler yazılarak çalıştırılırsa (`/dev-story`, `/sprint-plan`…) | O tur **Sonnet** | kendi `model: sonnet` satırları |

## Kullanım kuralları

1. **Oturumu Fable'da aç:** `claude` → `/model claude-fable-5-2`.
2. **Yöneticiye karar işi ver, el işi verme.** Fable planlar, iş dağıtır, sonuçları
   inceler ve onaylar. Kod yazmak, belge doldurmak, test çalıştırmak ajanların işi.
3. **Takım işleri:** `/team-combat <ne>` gibi yaz. Orkestrasyon Fable'da, ajanlar
   Sonnet'te çalışır.
4. **Tek kişilik ağır skill'leri yazarak çalıştır** (`/dev-story`, `/design-system`,
   `/create-stories`…): o tur kendiliğinden Sonnet'e geçer. Doğal dille istersen
   (ör. "bu story'yi yaz") Fable'da çalışır ve limiti yer.
   Not: skill sana soru sorarsa, cevabından sonraki tur tekrar Fable'a döner.
5. **`/prototype` (en pahalısı):** brief'i onaylarken **"build it at high"** (veya
   medium) de. Böylece oyunu ana oturum değil, Sonnet'te çalışan bir builder ajan
   yazar. Sadece "Build it" dersen oyunu Fable yazar.
   Daha güvenlisi: `/prototype`'ı baştan bir Sonnet oturumunda
   (`/model sonnet`) çalıştır, sonra Fable'a dön.
6. **Bağlamı küçük tut:** Fable her turda tüm konuşmayı yeniden işler. Bir iş bitince
   `/clear` yap; kaldığın yer `production/session-state/active.md` dosyasında.
7. **Fable limiti bitince:** `/model sonnet` ile aynı oturumda devam et; düzen bozulmaz,
   sadece yönetici de Sonnet olur.

## Geri almak

Değişiklikler `config/fable-manager` branch'inde. Eski hâline dönmek için:
`git switch main` ve `.claude/settings.local.json` dosyasını sil.

## Bilinen yan etkiler

- `.claude/docs/model-tiers.md` hâlâ "30 ajan inherit" diyor; artık doğru değil.
- `/skill-test` gibi repo'nun kendi kontrolleri ajan model katmanlarını
  denetliyorsa bu değişiklikleri uyarı olarak gösterebilir.
