# Chain Strike

Grup 12 dönem projesi: sabit kameralı, 10 bölümlük bir fizik bulmacası. Oyuncu kısıtlı mermiyle zırhlı muhafızları
doğrudan değil; zincirleri koparıp, kırılgan zeminleri kırıp ve varilleri patlatıp zincirleme reaksiyonlarla yok eder.
Tasarım belgesi: [`Docs~/ChainStrike_Oyun_Tasarimi.pdf`](Docs~/ChainStrike_Oyun_Tasarimi.pdf).

## Açma

- **Unity 6000.0.85f2** (Unity 6 LTS), Built-in render pipeline.
- Unity Hub → *Add project from disk* → bu klasör. İlk açılışta Unity paketleri ve assetleri içe aktarır (birkaç dakika).
- Oyunu baştan oynamak için `Assets/ChainStrike/Scenes/Menu.unity` sahnesini açıp ▶ Play.

## Sahneler

| Sahne | İçerik |
|---|---|
| `Menu` | Başlık, bölüm seçimi (yıldız ve kilitler) |
| `Level_01` … `Level_10` | Bölümler: İlk Kopuş, Çatlak Zemin, İlk Patlama, Düşen Yük, Sarkaç, Rampa, Büyük Zincir |

Sahneler koddan kurulur (`Assets/ChainStrike/Editor/LevelBuilder.cs`). Değişiklikten sonra menüden
**Chain Strike → Tüm Bölümleri Kur** ile yeniden oluşturulabilir.

## Klasörler

| Klasör | İçerik |
|---|---|
| `Assets/ChainStrike/Scripts` | Oyun kodu (atış, zincir, varil, kırılgan zemin, sarkaç, platform, bölüm yöneticisi, hikaye, menü) |
| `Assets/ChainStrike/Scripts/Weapons` | Silah kataloğu, kişiselleştirme, birinci şahıs silah ve nişan |
| `Assets/ChainStrike/Editor` | Sahne kurucu, asset hazırlama, önizleme araçları |
| `Tools~` | Geliştirme betikleri (otomatik test, asset aktarma); Unity bu klasörü görmezden gelir |
| `Docs~` | Tasarım belgesi |

## Otomatik test

Her bölüm için doğrudan atışın etkisiz olduğu, tasarımdaki çözümün kazandırdığı ve bilinen yanlış yolun kaybettirdiği
test edilir. Oyun `-chainstrike-autotest <rapor.txt>` parametresiyle başlatılınca bölümleri kendisi oynar ve sonucu
rapora yazar (bkz. `Tools~/cs_test.sh`).

## Kullanılan asset paketleri

Infima Games – Low Poly Shooter Pack (Free Sample), Daniel Mistage – Stylized Fantasy Deep Sea Hunter's Station,
Low Poly ATM, Low Poly Pistol Weapon Pack 1, Garage Props, NOT_Lonely Anvil, AN Interactive Physical Door Pack,
Decimate Grid Master.
