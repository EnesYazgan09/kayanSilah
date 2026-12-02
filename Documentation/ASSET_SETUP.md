# Asset kurulumu

Bu public depoda proje kodu, sahne/prefab yapılandırmaları, Unity ayarları ve GDD bulunur. İndirilebilir paketlerin kaynak dosyaları ile ham model, doku ve ses dosyaları kullanıcı isteği doğrultusunda dışarıda bırakılmıştır. Unity `.meta` dosyaları GUID bağlantılarını korumak için tutulur.

## İndirilmesi gereken paketler

1. **POLYGON - Starter Pack — Synty Studios**: karakter ve poligon görsel seti. Unity Asset Store'dan kendi Unity hesabınızla indirin: [Asset Store](https://marketplace.unity.com/packages/3d/environments/polygon-starter-pack-art-by-synty-156819). Projenin beklediği yollar `Assets/Synty/PolygonStarter/`, `Assets/Synty/PolygonGeneric/` ve `Assets/Synty/SyntyPackageHelper/`.
2. **Low Poly Weapons VOL.1 — Simon Mercuzot**: beş silahın model ve dokuları. [Unity Asset Store](https://assetstore.unity.com/packages/3d/props/guns/low-poly-weapons-vol-1-151980). Beklenen yol: `Assets/Low Poly Weapons VOL.1/`.
3. **KayKit Character Animations 1.1 — Kay Lousberg**: yönlü yürüme/koşma animasyonları. [KayKit indirme sayfası](https://kaylousberg.itch.io/kaykit-character-animations). Lisansı CC0; beklenen yol: `Assets/Muze/Animations/KayKit/`.
4. **Universal Animation Library Standard — Quaternius**: karakter animasyonları. [Quaternius indirme sayfası](https://quaternius.itch.io/universal-animation-library). Lisansı CC0; beklenen yol: `Assets/Muze/Animations/Quaternius/`.

Asset Store paketleri kendi lisans koşullarıyla indirilmelidir; depo bu paketleri dağıtmaz. Asset Store sayfalarında gösterilen lisans: [Unity Asset Store EULA](https://unity.com/legal/as-terms).

## Projeye özgü sesler

`Assets/Muze/Audio/` altındaki 15 WAV dosyası bu prototip için üretilmiştir ve depoda bulunmaz. Bunlar üçüncü taraf bir indirme paketi değildir; sesli çalıştırma gerekiyorsa proje sahibinden alınmalı veya yeniden üretilmelidir. Dosyaların lisans notu yerel projedeki `Assets/Muze/Audio/License.txt` içindedir.

## Kurulum

1. Unity `6000.6.0f1` ile projeyi açın; URP ve Input System bağımlılıkları `Packages/manifest.json` içindedir.
2. Unity Package Manager'daki **My Assets** bölümünden Synty ve Low Poly Weapons paketlerini indirip içe aktarın. Beklenen klasör yollarını değiştirmeyin.
3. KayKit ve Quaternius arşivlerini indirip ilgili animasyon klasörlerine yerleştirin. Depoda kalan `.meta` dosyaları Unity referanslarının GUID'lerini korur.
4. Eksik asset uyarıları giderildikten sonra `Assets/Muze/Scenes/Muze_Playground.unity` sahnesini açın.

Asset dosyaları kurulmadan sahne yapılandırması ve kod incelenebilir; model, doku, animasyon ve ses referansları tamamlanmaz.
