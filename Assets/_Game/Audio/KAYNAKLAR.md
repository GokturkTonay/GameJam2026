# Seslerin kaynağı

`Resources/Ses/` içindeki **bütün dosyalar bu proje için üretildi.** Hazır kayıt, internetten alınmış ses ya da seslendirme programı kullanılmadı, izin veya atıf gereken bir şey yok.

- **Üreten:** [Araclar/ses_uret.py](../../../Araclar/ses_uret.py), Claude ile yazıldı. Sesler matematikle hesaplanıyor (gürültü, sinüs, tel modeli).
- **Müzik:** Özgün ezgiler. Parçaların hepsi Hüseynî dizisinde, ud, ney ve davul benzeri seslerle. Var olan bir Harput türküsünün ezgisi değil.
- **Hepsini dinlemek için:** `Araclar/sesleri_dinle.html` dosyasını tarayıcıda aç.

## Bir sesi değiştirirken

- Yeniden üretmek: `uv run --no-project --with numpy --with scipy --with soundfile Araclar/ses_uret.py adim_saman`
- Kendi kaydını koymak: aynı adla üstüne yaz, `.meta` dosyasına dokunma. **Sonra betiği adsız çalıştırma**, bütün dosyaların üstüne yazar.
- İnternetten ses alırsan aşağıya ekle:

| Dosya | Kaynak bağlantısı | Kimin | İzin (CC0 gibi) |
|---|---|---|---|
