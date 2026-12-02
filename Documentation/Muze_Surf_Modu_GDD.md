# Müze: Surf Modu

*Oyun Tasarım Belgesi, GDD v0.1, 1 Aralık 2026, Tasarım taslağı*

Bu belge, Müze FPS poligonuna CS surf türünden esinlenen, tek oyunculu bir hareket parkuru eklemek için oynanış hedeflerini ve ilk uygulama kapsamını tanımlar.

**Tasarım kararı:** Surf modu mevcut atış deneyiminin yerine geçmez. Oyuncu poligondaki ayrı bir girişten parkura geçer; mod kendi hız fiziğini, zaman hedeflerini ve sıfırlama akışını kullanır.

## 1. Ürün fikri ve hedef

Müze Surf, oyuncunun eğimli yüzeylerde momentumunu koruyup havada yön vererek art arda rampaları ve boşlukları geçtiği kısa bir beceri parkurudur. Oyuncunun başarısı hıza, yüzey temasını yönetmesine ve doğru anda yön değiştirmesine bağlıdır.

- **Temel vaat:** Hız kazan, rampaya tutun, havada yönü ayarla ve akışı bozmadan sonraki yüzeye bağlan.
- **Birincil oyuncu:** FPS hareketini ve CS surf benzeri strafe tekniğini öğrenmek veya kısa süreliğine denemek isteyen mevcut Müze oyuncusu.
- **Tasarım hedefi:** İlk denemede anlaşılır, tekrar denemede ustalaşılabilir, düşüşten sonra hızlıca yeniden başlanabilir bir parkur.
- **Oyun türü:** Tek oyunculu hareket/parkur modu; çatışma ve silah kullanımı yok.

İlk sürüm, mevcut sahneye eklenen tek bir başlangıç parkuru ve kişisel en iyi süreyi kaydeden zaman denemesiyle sınırlıdır. Sıralama tablosu, çevrimiçi oyun ve çoklu parkur sonraki kapsamın dışındadır.

## 2. Müze projesine uyum

Proje şu anda Unity 6000.6.0f1, URP ve Input System kullanan birinci şahıs atış poligonudur. Ana sahne [Muze_Playground.unity](../Assets/Muze/Scenes/Muze_Playground.unity); oyuncu [MuzePlayer.prefab](../Assets/Muze/Prefabs/MuzePlayer.prefab) içindedir.

Mevcut MuzeMotor, CharacterController ile yürüme, koşma, çömelme ve zıplamayı yönetir. Normal hareket hızı 4.6, koşma 7.5, mevcut yerçekimi 24 Unity birimi/s²’dir. Mevcut motor her karede girişe göre bir düzlemsel hedef hız hesapladığından, surf akışı için aynı hedef-hız mantığını doğrudan kullanmak yerine hız vektörünü koruyan ayrı bir hareket profili gerekir.

Önerilen sınır: MuzeMotor ve MuzeShooter normal poligonda aynı davranır. Surf parkuruna girişte standart hareket geçici olarak duraklatılır; surf denetleyicisi oyuncunun kapsülünü ve kamera girdisini devralır. Çıkışta hareket, silah ve fare yakalama durumları güvenli biçimde geri yüklenir.

## 3. Tasarım sütunları

- **Momentum önemlidir.** Rampadan çıkış hızı sonraki bölüme taşınır; oyuncu havadayken hız bir anda üretilmez veya sıfırlanmaz.
- **Yön oyuncunun elindedir.** A/D strafe girdisi ile yatay fare hareketi, havadaki yön değişimini belirler. Oyun rotayı veya rampayı otomatik takip etmez.
- **Temas okunaklıdır.** Sörf yapılabilen yüzeyler görsel olarak ayırt edilir ve özel SurfRamp bileşeniyle işaretlenir. Her eğimli zemin surf yüzeyi sayılmaz.
- **Tekrar denemek ucuzdur.** R son kontrol noktasına anında döndürür; düşüş alanı da kısa bekleme sonrasında aynı noktadan yeniden başlatır.
- **Kamera rahat kalır.** Hız hissi çevre, ses ve sınırlı görüş alanı artışıyla verilir. Kamera oyuncunun yerine yönlendirilmez; sarsıntı ve yuvarlanma düşük tutulur.

## 4. Ana oynanış akışı

1. **Giriş:** Oyuncu atış poligonunun yanındaki “SURF PARKURU” kapısında E’ye basar. Ekran kısa kontrol ipucunu gösterir ve başlangıç rampasının önüne geçiş yapar.
2. **Hızlanma:** Geniş başlangıç platformunda W ile kısa bir koşu yapılır; Space ile ilk rampaya çıkılır. İlk bölüm düşük eğimli ve geniştir.
3. **Sörf ve yön değiştirme:** Rampada oyuncu temas çizgisini korur. Rampadan ayrılırken A/D ve fareyle havadaki hız vektörünü sonraki yüzeye yönlendirir.
4. **Kontrol noktası:** Her ana bölümden sonra kronometre ara süreyi kaydeder. Kaçırılan iniş oyuncuyu son kontrol noktasına geri gönderir.
5. **Bitiş ve tekrar:** Bitiş kapısı toplam süreyi, bölüm sürelerini ve kişisel rekoru gösterir. Oyuncu R ile baştan, Backspace ile atış alanına döner.

## 5. Kontroller

| Girdi | Surf modundaki işlev | Tasarım notu |
| --- | --- | --- |
| W | Başlangıç platformunda koşu hızı toplar. | Havada doğrudan ileri itiş vermez. |
| A / D | Sola veya sağa strafe ivmesi. | Havadaki yön kontrolü için yatay fare hareketiyle birlikte kullanılır. |
| Fare | Yatay bakış ve yön verme; dikey bakış. | Kamera bakışı hız vektörüne kilitlenmez. |
| Space | Rampaya atlama veya kenardan ayrılma. | Rampada ve ayrılmadan sonraki kısa tolerans penceresinde kullanılabilir. |
| S | Güvenli düz zeminde hız kesme. | Rampada/boşlukta ani fren oluşturmaz. |
| R | Son kontrol noktasından yeniden başlatma. | Surf modunda şarjör eylemi yerine geçer; silahlar kapalıdır. |
| E | Parkur girişinde modu başlatma. | Parkur dışında mevcut kontrol ataması yoksa yeni bağlama eklenir. |
| Backspace | Surf modundan atış alanına dönme. | Normal modda mevcut başlangıca dönme davranışı korunur. |
| Esc | Fare kilidini açma/kapatma. | Mevcut imleç akışı korunur. |

## 6. Hareket ve fizik tasarımı

### 6.1 Hızın korunması

Surf sırasında hareket, hedef hız yerine mevcut hız vektöründen başlar. Yerçekimi ivmesi her karede uygulanır. Oyuncu SurfRamp yüzeyine temas ettiğinde hızın yüzey normaline giren bileşeni yüzey boyunca hareket edecek şekilde çözülür; yüzey boyunca kalan bileşen korunur. Rampa sürtünmesi düşük ve ayarlanabilir tutulur.

### 6.2 Havadaki kontrol

Havada A/D, oyuncunun baktığı yatay yöne göre yan ivme üretir. Fare yönü bu ivmenin yönünü belirler; böylece oyuncu fareyi çevirip strafe girdisini aynı yöne verdiğinde rotasını kavisli biçimde değiştirir. Havadaki kontrol hız vektörünü döndürür; tek başına yüksek hız yaratmaz. Bir üst hız sınırı zincirlenen rampalarda kontrolsüz hız birikmesini engeller.

### 6.3 İlk deneme ayarları

Aşağıdaki değerler denge kararı değil, ilk oynanabilir prototipte ayarlanacak aralıklardır. Bir Unity birimi yaklaşık bir metre kabul edilmiştir; gerçek değerler gri kutu testlerinden ve oyuncu denemelerinden sonra belirlenir.

- **Başlangıç hızı:** 8–10 birim/s;
- **Parkur içi hedef hız:** 18–28 birim/s;
- **Geçici üst hız sınırı:** 32 birim/s;
- **Yerçekimi:** mevcut MuzeMotor değerinden başlanarak 24 birim/s²;
- **Surf yüzeyi eğimi:** çoğunlukla 25–55 derece; daha dik yüzeyler ileri bölümde denenir;
- **Hava ivmesi:** 14–18 birim/s² aralığında ayarlanır; düşük hızda yön tutuşu, yüksek hızda kontrollü düzeltme hedeflenir;
- **Kamera:** mevcut 76° görüş alanından en çok 82°’ye kademeli artış; kamera yuvarlanması en fazla 3° ve azaltılmış hareket seçeneği.

### 6.4 Kenardan ayrılma ve çarpışma

Rampadan ayrılınca mevcut yatay ve dikey hız korunur. Space, rampayla temas sırasında veya kenardan ayrıldıktan sonraki yaklaşık 0.12 saniyelik tolerans penceresinde basılırsa küçük ve sınırlı bir kalkış itkisi ekler. Rampa teması yokken tekrar tekrar zıplama mümkün olmaz. Rampa dışındaki duvar ve tavan çarpışmaları hızı keser; yüzeyde yapışma veya otomatik sekme uygulanmaz.

SurfRamp etiketi yalnızca parkur için hazırlanan yüzeylerde çalışır. Bu seçim, poligonun normal zemininde ve atış siperliğinde istenmeyen surf davranışını önler.

## 7. Parkur tasarımı

Parkur mevcut beş atış hattından ayrı, kıyı adasının açık kenarında yer alır. Atış hattına mermi veya görüş çizgisi karışmaz. Görsel dil mevcut ahşap, kum ve ada paletine uyar; sörf yüzeylerinin kenarları açık turkuaz, tehlikeli sınırlar güvenlik amberiyle işaretlenir.

- **Bölüm 1, Öğrenme:** çok geniş tek rampa, hafif eğim ve kısa S dönüşü. Temas, A/D ve fare eşleşmesini öğretir; ilk kontrol noktası sonunda yer alır.
- **Bölüm 2, Zincirleme:** iki karşılıklı eğimli yüzey arasında kısa aktarım. Oyuncu yön değiştirerek hızı taşır; güvenli bir iniş alanı bulunur.
- **Bölüm 3, Atlama:** rampa çıkışı ile daha dar iniş yüzeyi arasında boşluk. Zamanlama ve hız yönetimini sınar; son kontrol noktası bu bölümden önce verilir.
- **Bitiş:** geniş ve düz bir alan, belirgin bitiş kemeri ve sonuç paneli. Oyuncu burada kaymadan durabilir veya yeniden deneyebilir.

İlk tam koşu için hedef süre 60–120 saniye, parkuru bilen oyuncunun tekrar denemesi için 30–60 saniyedir. Bu aralıklar bölüm uzunluğu ve hız prototipi netleşince revize edilir.

## 8. Arayüz, ses ve geri bildirim

- **HUD:** anlık hız, en yüksek koşu hızı, kronometre, bölüm süresi, kontrol noktası adı ve kişisel en iyi süre.
- **Öğretici:** ilk girişte kısa A/D ve fare ipucu; F1 ile tekrar açılır. Sürekli ekran talimatı gösterilmez.
- **İniş bildirimi:** başarılı temas kısa renk/ses vurgusu verir; hızın korunduğu anlaşılır. Hatalı temas için kısa, sakin geri bildirim kullanılır.
- **Ses:** hız arttıkça hafif rüzgâr sesi, rampaya temas eden yüzey için kısa sürtünme sesi, başarılı inişte tok ama düşük seviyeli bir vurgu.
- **Görsel:** hız çizgileri ve hafif kenar vurgusu kullanılabilir; hızlı kamera sarsıntısı, uzun motion blur ve otomatik kamera çevirme kullanılmaz.
- **Erişilebilirlik:** dinamik görüş alanı ve kamera eğimi kapatılabilir; hız yalnız renk ile anlatılmaz, metin ve ses de kullanılır.

## 9. Teknik taslak

- **MuzeSurfMode:** giriş, başlangıç, aktif koşu, kontrol noktası, bitiş ve çıkış durumlarını yönetir.
- **MuzeSurfMotor:** surf modunda hız vektörünü, rampaya temas testini, hava ivmesini ve sınırlı atlama penceresini yürütür. Standart MuzeMotor hareketini surf sırasında devre dışı bırakır.
- **MuzeSurfRamp:** rampa yüzeyini işaretler; yüzey normali ve izin verilen temas bilgilerini sağlar.
- **MuzeSurfCheckpoint / MuzeSurfFinish / MuzeSurfResetVolume:** koşu ilerlemesini, süreyi ve geri dönüş noktasını yönetir.
- **MuzeSurfCourseDefinition:** yerçekimi, hava ivmesi, hız sınırı, rampa sürtünmesi, başlangıç hızı ve görüş alanı gibi ayarları tek bir veri varlığında tutar.
- **MuzeSurfHud:** sürat, süre, bölüm ve sonuç bilgisini gösterir. Mevcut MuzeHud'dan ayrı kalır.

Mevcut MuzeInput, klavye ve fare durumunu doğrudan okur; ilk sürüm klavye/fare içindir. Surf kontrol bağlamı bu sınıfın mevcut WASD ve bakış okumalarını kullanabilir; giriş/çıkışta fare kilidi, ateş engeli ve yeniden doğma durumu sıfırlanmalıdır. Gamepad desteği ayrıca tasarlanır.

## 10. Kabul ölçütleri

- Oyuncu giriş kapısından surf moduna geçip Backspace ile atış alanına dönebilir; dönüşte kamera, silah ve normal hareket durumu doğru kalır.
- Yalnız SurfRamp olarak işaretlenen yüzeylerde surf teması oluşur; normal poligon zemininde mevcut hareket değişmez.
- Rampa çıkış hızı sonraki rampaya taşınır; A/D ve fare girdisi iki yönde de anlaşılır yön değişimi sağlar.
- Hava girdisi oyuncuya sınırsız hız kazandırmaz; üst hız sınırı tekrar denemelerde tutarlı kalır.
- Rampa kenarında zıplama tolerans penceresi çalışır; havadayken zıplama tuşunu basılı tutmak ardışık zıplama üretmez.
- Düşüş son kontrol noktasında güvenilir biçimde sıfırlanır; R ile beklemeden yeniden başlanır; süre ve kontrol noktası bilgisi temizlenir.
- 30, 60 ve 120 FPS senaryolarında hız/ivme farkı kabul edilebilir düzeyde kalır; hızlı harekette rampadan geçme ve duvara yapışma görülmez.
- Surf modunda ateş, yeniden doldurma ve oyuncu ragdoll davranışları kapalıdır; moddan çıkınca mevcut atış poligonu akışı çalışır.
- Dinamik FOV ve kamera eğimi kapatıldığında parkur tamamlanabilir; temel yön bilgisi yalnız kamera efektlerine bağlı değildir.

## 11. Uygulama sırası ve riskler

1. **Hareket gri kutusu:** tek rampalı test alanında hız korunumu, rampa teması, hava strafe ve kenar zıplaması ayarlanır.
2. **Parkur gri kutusu:** üç bölüm, kontrol noktaları, düşüş hacmi ve bitiş ölçülür; ilk koşu ve tekrar koşusu hedef süreleri gözlenir.
3. **Geri bildirim:** HUD, hız göstergesi, rüzgâr/iniş sesleri ve azaltılmış hareket seçeneği eklenir.
4. **Poligona entegrasyon:** giriş kapısı, mod durum geçişleri ve atış moduna güvenli dönüş bağlanır.

- **Ana teknik risk:** MuzeMotor'un düzlemsel hedef hız mantığı ve CharacterController'ın eğim davranışı yüksek hızlı rampa akışını kesebilir. Surf hareketinin ayrı bir hız vektörü tabanlı denetleyiciyle yürütülmesi bu riski azaltır.
- **Hareket riski:** yüksek hızda ince rampalar veya tetikleyiciler atlanabilir. Kapsül süpürme ve daha kalın çarpışma yüzeyleri gri kutu aşamasında kontrol edilir.
- **Konfor riski:** yüksek hız, dinamik görüş alanı veya kamera eğimi rahatsızlık yaratabilir. Bu efektler sınırlı ve kapatılabilir olmalıdır.
- **Denge riski:** başlangıç hız/ivme değerleri parkurun uzunluğuna göre değişir. Bu belgedeki sayılar kilitli final ayarları değildir.

## 12. Kapsam dışı

İlk sürümde çok oyunculu surf, çevrimiçi liderlik tablosu, silahlı/hasar veren parkur, birden fazla harita, kozmetik ödül veya Counter-Strike kodu ve varlıklarının kopyalanması yoktur. Hedef, Müze içinde özgün bir parkur ve okunaklı surf hareketi oluşturmaktır.

## 13. Teknik dayanak ve proje dosyaları

**Mevcut proje bağlamı:** [MuzeMotor.cs](../Assets/Muze/Runtime/MuzeMotor.cs), [MuzeInput.cs](../Assets/Muze/Runtime/MuzeInput.cs), [MuzeHud.cs](../Assets/Muze/Runtime/MuzeHud.cs) ve [Muze_Playground.unity](../Assets/Muze/Scenes/Muze_Playground.unity). Bu dosyalar mevcut hareket, klavye/fare girdisi ve sahne sınırlarını belirler.

**Genel teknik arka plan:** [Valve Source SDK 2013 hareket kodu](https://github.com/ValveSoftware/source-sdk-2013/blob/master/src/game/shared/gamemovement.cpp). Bu bağlantı Source hareket modelini incelemek için referanstır; CS:GO veya CS2’nin güncel surf değerlerinin birebir dökümü olarak kullanılmamıştır. Bu belgedeki hareket kuralları Müze için tasarım önerisidir.
