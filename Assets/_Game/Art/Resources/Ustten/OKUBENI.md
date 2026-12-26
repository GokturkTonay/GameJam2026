# Kendi çizimlerinizi koyma

PNG dosyasını **aşağıdaki adla bu klasöre atın**, oyun kendiliğinden kullanır. Kod veya sahne değiştirmek gerekmez. Dosya yoksa geçici çizim görünür. Ölçek: **1 kare = 16 piksel**. İçe aktarma ayarları kendiliğinden yapılır.

| Dosya adı | Ne | Boyut (piksel) |
|---|---|---|
| `stone` `straw` `water` `pot` | Taş, saman, su, çömlek zemin | 16x16 |
| `wall` / `walltop` | Duvarın ön yüzü / üstü | 16x16 |
| `hero_down` `hero_up` `hero_side` | Joscelin: öne, arkaya, sağa bakan | yaklaşık 15x16, daha uzun olabilir |
| `guard_down` `guard_up` `guard_side` | Nöbetçi | aynı |
| `crate` | Kutu | 16x20 |
| `bars_closed` / `bars_open` | Parmaklık | 16x24 |
| `door` | Demir kapı | 16x24 |
| `torch_on` / `torch_off` | Meşale | 16x16 |
| `wheel_a` `wheel_b` `wheel_c` `wheel_nohandle_c` | Çarklar. Üstünde bağlı parmaklıkların çentikleri olmalı: a = 1-2, b = 2-3, c = 1-2-3 | 16x24 |
| `plate_up` / `plate_down` | Plaka | 16x16 |
| `symbol0` `symbol1` `symbol2` `symbol3` | Daire, çizgi, üçgen, çarpı. **Beyaz çizin**, rengi oyun verir. | 9x9 |
| `key` `handle` `jug` `seal` | Anahtar, kol başı, testi, mühür | 12x12 |
| `stairs` | Çıkış basamağı | 16x16 |

- **Yürüme:** `hero_down0` duruş, `hero_down1` ve `hero_down2` adımlardır. Nöbetçide de aynı.
- **Çeşitleme:** Zemin ve duvarda `stone0`-`stone3` gibi dört ayrı çizim konabilir.
- Sola bakış, sağa bakan çizimin aynasıdır. Işığı ve gölgeyi oyun ekler, çizime koymayın.
