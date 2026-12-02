# Müze — hareket ve silah prototipi

Unity 6000.6.0f1 / URP / Input System 1.20.0.

`Assets/Muze/Scenes/Muze_Playground.unity` sahnesini açıp Play'e bas.
Sahne ilk importtan sonra otomatik oluşturulur; gerekirse `Tools > Muze > Create playground`.
Mevcut SampleScene ve kaynak assetler korunur. Test sahnesi build listesine ilk sırada eklenir.

Çevre: ahşap atış siperliği, işaretli beş hat, gerçek 12/16/20 m hedef tabelaları,
ekipman bölümü, kıyı, ağaçlık ve uzak tepeler bulunur. Kutular atış hattının arkasındadır.
Merdiven 22 cm basamaklarla sahanlığa çıkar ve aşağı inen rampaya bağlanır.
Ağaçların tamamını kaplayan kutular yerine gövde çarpışmaları kullanılır.
Eski çizgi ve havada duran tabela nesneleri kapalı olarak korunur.
Kurulum: Tools > Muze > Polish island and training range.

- WASD: hareket; mouse: bakış; Shift: koşma; Space: zıplama.
- Ctrl veya C: basılı tutarak eğilme; alçak tavan altında kalkış engellenir.
- Sol tık: ateş; sağ tık: nişan; R: şarjör.
- 1–5 / fare tekerleği: M1911, M4, Uzi, pompalı, M107.
- Esc: fare kilidi; tık: oyuna dön; Backspace: başlangıca dön.
- F1: kontrol yardımını aç/kapat.
- K: bayılmayı dene; 3 saniye sonra otomatik kalkış. Baygınken Backspace hemen kaldırır.

Oyuna dönüş tıklaması ateş etmez; sol tuş bırakılıp tekrar basıldığında atış başlar.
Fare bırakıldığında hareket hızı ve koşma durumu temizlenir. Silah değişimi eski
silahın atış beklemesini taşımaz. Backspace bakış ve duruşu sıfırlar, şarjörü iptal
eder. Oyuncu ve kutular denize düşerse güvenli başlangıçlarına döner.

Oyuncu `Prefabs/MuzePlayer.prefab` olarak yeniden kullanılabilir. Kendi sahnene koyarken
eski Main Camera ve AudioListener'ı devre dışı bırak; üzerinde collider olan bir zemin kullan.
Player ve gövdesi Ignore Raycast (2) katmanında olmalıdır; motorun tavan kontrolü ve silahın
ışını bu katmanı atlar. Çevre nesnelerini bu katmana koyma.

Hareket değerleri MuzeMotor üzerinde; silah değerleri `Weapons/*.asset` dosyalarında Inspector'dan ayarlanır.
Her silahın Recoil bölümünde kamera yükselmesi (`recoil`), yatay sapma,
kameranın toparlanma hızı, ADS çarpanı, modelin geriye vuruşu ve namlu kalkışı ayrı ayarlanır.
Seri atış yükselmeyi sınıra kadar biriktirir; ateşi bırakınca kamera ve silah toparlanır.
Nişan almak ve eğilmek geri tepmeyi azaltır. Kamera tepmesi yaklaşık %70–75 azaltılmıştır;
model kalkışı da ayrı ayarlanıp silaha özel sınırlandırılmıştır. Son ince ayarda tüm silahların
kamera/yatay tepmesi, geriye vuruşu, model kalkışı ve üst sınırları %10 artırılmıştır.
M107 ve pompalı daha
belirgin, M4 ve Uzi daha hafif tepki verir; seri atışta aşırı yükselme olmaz.
Silahın hipPosition / modelEuler / modelLength alanları normal tutuşu belirler.
ADS, modelin gerçek arka nişangâhındaki sightLocal noktasını ekran merkezine taşır; aimEyeRelief ve aimFieldOfView mesafe ve yakınlaştırmayı belirler. M107 scopePrefab ve useScope ile temiz dürbün görüntüsü kullanır.
Yeni hedef için collider taşıyan köke MuzeTarget ekle; Rigidbody varsa mermi itişi uygulanır.

Polygon Starter'ın SM_Chr_Male_01 karakteri ve paketin gerçek omuz/dirsek kemikleri kullanılır.
Kollar her karede sabit başlangıç pozundan çözülen iki kemikli IK ile silahı takip eder.
Oyuncunun gövdesi, başı, bacakları ve bayılma modeli yalnızca gölge verir; kamerada
görünmez. `FirstPersonHands.asset`, aynı Polygon el/parmak kemiklerine oturan, beş parmaklı
birinci şahıs eldivenidir. Yuvarlatılmış avuç, ayrı parmaklar, mat koyu kumaş ve alçak sırt
koruması kullanır; kaynak dünya karakterinin mesh'i değiştirilmez. Mavi ön kollar bileğe
doğru oval olarak incelir ve kapalı manşetin içine girer. Böylece sivri bilek yüzeyleri
ve açık birleşimler görünmez. Destek avucu her uzun silahın gerçek kundak altına kalibre edilir.
Kurulum: Tools > Muze > Install first person hands. Silah modelleri görünür kalır.
Quaternius Universal Animation Library Standard'ın 43 Humanoid klibi lisansıyla birlikte
`Animations/Quaternius` içine alınmıştır. Animator Controller bekleme, yürüme, koşma,
eğilme, havada duruş, tabanca tutuşu ve şarjör kliplerini Polygon avatarına uyarlar.
Her silahın kabza ve destek noktası, orijinal model koordinatlarında ayrı saklanır.
IK bileği değil avuç temasını hizalar; parmaklar ve başparmaklar silaha özel kapanır.
Tabancada sol el sağ eli destekler; uzun silahlarda el kundağın altını tutar.
Nişan, geri tepme ve dikey bakış sırasında avuçlar silahtan ayrılmaz.
Şarjör sırasında da iki el her karede aynı tutuş sistemiyle çözülür. Sağ el kabzada
kalır; sol el modelin gerçek şarjör noktasına gider, aşağı iner ve yumuşakça geri
döner. Pompalıda sol el doldurma bölgesine yönelir. Parmaklar ve bilek yönü sabit
kontrollüdür; genel karakter klibi eli çeviremez. Silah değişince şarjör hareketi
iptal edilir ve yeni silahın tutuşu uygulanır.
Her silahın ayrı atış, şarjör ve boş tetik sesi `Audio` klasöründe WAV olarak bulunur.
M1911 keskin ve metalik, M4 tok ve kısa, Uzi hızlı mekanik, pompalı baslı ve
kurma mekanizmalı, M107 daha ağır ve uzun kuyrukludur. Sesler bu proje için özgün
olarak üretilmiştir; dış ses kaydı kullanılmaz. Inspector'da fireSound/reloadSound/
emptySound alanlarına başka klipler de atanabilir. Atış, şarjör ve isabet sesleri
ayrı kanallarda oynar; silah değişimi şarjör sesini durdurur.
Pompalının kamera tepmesi 2.42°, model kalkışı 5.06°,
geriye vuruşu 5.28 cm'dir; nişan çarpanı .45 olarak korunur.
Weapons paketinin Standard materyali yerine dokusunu kullanan ayrı URP materyali oluşturulur.

Namlu çıkışı modelin orijinal yerel koordinatlarında `muzzleLocal` olarak saklanır.
Atış isteği Update'te alınır; nişangâh ekran merkezinde sabittir. Kamera merkezinden
alınan ışın nişan noktasını belirler; hedef arama, mıknatıslama veya otomatik nişan yoktur.
LateUpdate'te kamera tepmesi hesaplandıktan sonra silahın gerçek namlu ekseni bu noktaya
hizalanır; hasar ışını ve mermi izi namludan çıkar. Şarjör/koşma pozları korunur.
Çok yakındaki siper namlunun içine girerse mermi siperin arkasından ateşlenmez.
Kısa mermi izi atış anındaki konumu ve yönü saklar;
silah hareket ettiğinde dönmez veya silaha yapışarak eğilmez. Saçılma namlu ekseni çevresindedir.
Model ölçeği dünya eksenlerine göre değişmez. `Tools > Muze > Upgrade weapon and animation rig`
kurulumu yeniden uygular ve beş silahın namlusunu model geometrisinden kalibre eder.

Bayılma ragdoll'u: `MuzeKnockoutRagdoll` normal oyunda fizik simülasyonu çalıştırmaz.
Gövde animasyon ve IK ile hareket eder; fizik kopyası kapalı, kemikleri kinematik ve
collider'ları devre dışıdır. K tuşu veya `KnockOut(seconds, impulse)` çağrısı animasyonu,
hareketi ve ateşi durdurur; destek/aktif kas bulunmayan serbest ragdoll açılır.
Kamera baygın gövdeyi dışarıdan izler. Süre dolunca veya Backspace ile zemin kontrolü
yapılır, gövde animasyona döner ve oyuncu kontrolü geri gelir. Aktif ragdoll kullanılmaz.

Yönlü hareket: ücretsiz KayKit Character Animations 1.1 paketinden gerçek
Running_Strafe_Left, Running_Strafe_Right ve Walking_Backwards klipleri kullanılır.
MuzeDirectional.controller yerel X/Z hızına göre iki boyutlu karışım yapar;
PlaybackRate gerçek yer değiştirme hızına göre klibin temposunu ayarlar. Hız,
kapsülün hedef hızından değil aldığı mesafeden ölçülür; engelde animasyon durur.
Kaynak: https://kaylousberg.itch.io/kaykit-character-animations
Lisans: CC0 1.0; indirilen paketin metni Animations/KayKit/License.txt içinde.
Kurulum: Tools > Muze > Install aligned aim and knockout controls.

Görünür kukla: atış alanında sağ önde `Training Dummy` bulunur. Kaynak Polygon
karakteri tam gövdeli olarak görünür ve bekleme animasyonu oynar. Üzerindeki etiket
canını gösterir. Mermi isabeti canını azaltır; canı bitince serbest ragdoll'a düşer,
4 saniye sonra tekrar ayağa kalkar. Yeniden kullanılabilir prefab:
`Prefabs/TrainingDummy.prefab`. Gerekirse `Tools > Muze > Add training dummy` ile eklenir.

Vuruş hissi: isabet anında kısa bir doğrulama sesi, açılı isabet işareti ve verilen
hasar görünür. Bayıltmada farklı ses ve turuncu işaret kullanılır. Pompalının saçmaları
tek atışın toplam hasarı olarak gösterilir. Kuklanın vurulan baş/gövde/omuz bölgesi
kısa tepki verir; normalde ragdoll açılmaz. Hedefler kısa parlayıp geriye esner.
Çevrede kısa kıvılcımlar ve 5 saniye kalan mermi izleri oluşur.
Tutuş ve tepme ayarlarını yeniden uygulamak için Tools > Muze > Apply weapon feel and hand grips.

Ücretsiz animasyon kaynağı: https://quaternius.itch.io/universal-animation-library
Lisans: CC0 1.0; ticari kullanım serbest. Kaynak arşivin lisans metni `Animations/Quaternius/License.txt`.
İndirilen Standard ZIP SHA256: cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724.

`Tools > Muze > Run play checks` (Ctrl+Alt+T) Play Mode'da gerçek Input System klavye
olaylarıyla hareket, koşma, eğilme, zıplama; ardından atış, hasar, şarjör, silah geçişi,
beş model ve hedef yeniden doğuşunu kontrol eder. Sonuç: `Temp/MuzeValidation.txt`.

Referans: https://store.steampowered.com/app/4001890/How_to_Fish/
Birinci şahıs hareket ve atış hissinden esinlenen özgün prototiptir; orijinal oyunun kaynak kodu
veya birebir fizik değerleri kullanılmaz. Ağ/çok oyunculu, balık tutma ve oyun ekonomisi kapsam dışıdır.
