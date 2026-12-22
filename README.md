# 🌲 Long Forest Night

[![Unity Version](https://img.shields.io/badge/Unity-6000.3-black.svg?logo=unity)](#)
[![Language](https://img.shields.io/badge/Language-C%23-blue.svg)](#)
[![Platform](https://img.shields.io/badge/Platform-Windows-lightgrey.svg)](#)
[![Download](https://img.shields.io/badge/Download-Windows-2EA44F.svg?logo=github&logoColor=white)](https://github.com/akintokmak/LongForestNight/releases/latest/download/LongForestNightGame.rar)

![Long Forest Night](Docs/kapak.jpg)

*Scroll down for the Turkish version. / Türkçe versiyonu için aşağı kaydırın.*

## 📖 About The Project
**Long Forest Night** is a first-person driving and survival simulator developed as a Computer Engineering project for the *Virtual and Augmented Reality* course. It is built with Unity 6 (URP) and C#. The player drives a pickup truck through a forest at night, in a storm, and has to get it out of the mud alone.

### 📜 Story
> *A quiet evening at a lakeside camp. Then the wind turns and the sky goes dark: a storm is coming.*
> *Put out the fire, get in the truck and drive through the forest to the road before it gets worse.*
> *Halfway there the rain turns the trail into mud, and the truck sinks to its axles.*
> *Find stones in the dark with a flashlight, tie the winch to a tree, and pull yourself out.*
> *Somewhere beyond the trees, there is asphalt.*

## ✨ Features
* **Drivable pickup truck:** WheelCollider physics, working cockpit with gauges, mirrors, interior light, hazard lights, low and high beams, wipers and handbrake.
* **Getting stuck and getting out:** the rear wheels sink into the mud. Place stones under the wheels with a flashlight, then hook the winch cable to a tree and pull the truck out.
* **Weather and night:** the storm builds over time: rain, lightning and thunder. Rain gathers on the windshield, and the wipers clear it.
* **Working car radio:** several stations and volume on the mouse wheel. The radio turns on by itself on the asphalt road and leads into the ending.
* **Layered sound:** engine sounds that follow the revs, rain that sounds different inside and outside the cab, mud splashes and the winch.
* **Presentation:** intro sequence with main menu, loading screen, settings menu (3 graphics levels, volume, mouse sensitivity), on-screen key list, ending cinematic and credits.

## 🎮 Controls

| On foot | | In the truck | |
| :--- | :--- | :--- | :--- |
| `W` `A` `S` `D` | Move | `E` | Start / stop engine |
| Mouse | Look | `W` / `S` | Gas / Brake, reverse |
| `E` | Get in the truck | `A` / `D` | Steer |
| `G` | Take / put away flashlight | `Space` | Handbrake |
| `F` | Flashlight on / off | `L` / `Q` / `I` | Headlights / Hazards / Interior light |
| `Left Mouse Button` | Interact, pull the winch cable | `Y` | Wipers |
| `Esc` | Settings | `R` / `T` / Wheel | Radio / Station / Volume |
| | | `C` / `Right Mouse Button` | Camera / Zoom |
| | | `V` | Start the winch |
| | | `F` | Get out |

The current keys are always shown on screen.

## 📸 Screenshots

| | |
| :---: | :---: |
| ![](Docs/kamp.jpg) | ![](Docs/kokpit-gece.jpg) |
| ![](Docs/kokpit-gunduz.jpg) | ![](Docs/camur.jpg) |
| ![](Docs/gece-yol.jpg) | ![](Docs/saplandi.jpg) |
| | ![](Docs/vinc.jpg) |

## 🚀 Installation & How to Play

📥 **[Download Long Forest Night for Windows](https://github.com/akintokmak/LongForestNight/releases/latest/download/LongForestNightGame.rar)** (~860 MB)

1. Download `LongForestNightGame.rar` from the link above or from the **[Releases](https://github.com/akintokmak/LongForestNight/releases)** tab.
2. Extract it with WinRAR, 7-Zip or the Windows 11 file explorer.
3. Run `Long Forest Night.exe` inside the folder. Keep the `Long Forest Night_Data` folder next to it.
4. Headphones are recommended.

## 🛠️ Opening the Project
This repository contains the game's own code, scenes, materials and settings. Third-party assets are **not** included because their licenses do not allow redistribution in a public repository, or because they are too large. To open the project in Unity 6000.3, add them under `Assets/`:

* **URP Terrain Demo Scene** (Unity) → `Assets/TerrainDemoScene_URP`, and the terrain built from it in `Assets/Orman/Arazi`
* **Bob Character Framework** (FlipGameDev, Unity Asset Store) → `Assets/FlipGameDev`
* **Realistic Rocks** (Pizza&Games, Unity Asset Store) → `Assets/Pizza&Games`
* **Ford F-150 Raptor** (Vehsource, Sketchfab, CC BY 4.0) → `Assets/PickupModel`
* **Mixamo** driving, entering and exiting animations (Adobe) → `Assets/DriveAnimation`
* Log, flashlight and campfire models → `Assets/Orman/Kutuk`, `Assets/Orman/flashlight.glb`, `Assets/Orman/camp-fire`
* Sounds and music from Freesound and Pixabay → `Assets/Orman/Sesler`, `AracSes`, `AtesSes`, `Radyo`, `RadioSong`

Without them the scripts compile, but the scene shows missing models and sounds.

## 🙏 Credits
* **Models:** Ford F-150 Raptor – Vehsource (Sketchfab, CC BY 4.0) · Log – Julian Malik (Sketchfab, CC BY 4.0) · Bob Character Framework – FlipGameDev · Terrain and trees – Unity URP Terrain Demo
* **Textures:** Mud, forest ground, asphalt – Poly Haven (CC0)
* **Animation:** Driving, entering, exiting – Mixamo (Adobe)
* **Sounds:** Thunder – Sam80 (Freesound, CC BY-NC 4.0) · Rain – INNORECORDS (Pixabay) · Cab rain – pulswelle (Freesound, CC0) · Stuck in mud – craigsmith (Freesound, CC0) · Reverse – Soundholder (Freesound, CC BY 3.0) · Wipers – nhumphrey (Freesound) · Handbrake – audible-edge (Freesound) · other sounds from the Freesound community
* **Music (Pixabay Content License):** Turkish Music – jonasblakewood · Action Music, Powerful Metal – strawberry_candy · Inspiring Emotions – momotmusic · Summer Music – Twisterium
* **Programming support:** Claude (Anthropic)

The thunder sound is licensed for non-commercial use only, so the game is distributed for free.

---
---

# 🌲 Long Forest Night

## 📖 Proje Hakkında
**Long Forest Night**, Bilgisayar Mühendisliği *Sanal ve Artırılmış Gerçeklik* dersi için geliştirilmiş, birinci şahıs kameralı bir sürüş ve hayatta kalma simülatörüdür. Unity 6 (URP) ve C# ile yapıldı. Oyuncu gece, fırtınada bir kamyonetle ormandan geçer ve aracı çamurdan tek başına çıkarmak zorunda kalır.

### 📜 Hikâye
> *Göl kenarındaki kampta sakin bir akşam. Sonra rüzgâr döner, gökyüzü kararır: fırtına geliyor.*
> *Ateşi söndür, araca bin ve hava iyice bozulmadan ormanın içinden yola ulaş.*
> *Yolun yarısında yağmur patikayı çamura çevirir ve araç dingillerine kadar gömülür.*
> *Karanlıkta fenerle taş bul, vinci bir ağaca bağla ve kendini çek.*
> *Ağaçların ötesinde bir yerde asfalt var.*

## ✨ Özellikler
* **Sürülebilir kamyonet:** WheelCollider fiziği; göstergeleri, aynaları, iç ışığı, dörtlüsü, kısa ve uzun farları, silecekleri ve el freni çalışan bir kokpit.
* **Saplanmak ve kurtulmak:** arka tekerler çamura gömülür. Fenerle bulduğun taşları tekerleklerin önüne koy, sonra vinç halatını bir ağaca bağlayıp aracı çek.
* **Hava ve gece:** fırtına zamanla güçlenir: yağmur, şimşek ve gök gürültüsü. Yağmur ön camda birikir, silecekler temizler.
* **Çalışan araç radyosu:** birkaç istasyon ve fare tekerleğiyle ses ayarı. Asfalt yola çıkınca radyo kendiliğinden açılır ve bitişe bağlanır.
* **Katmanlı ses:** devre göre değişen motor sesi, kabinin içinde ve dışında farklı duyulan yağmur, çamur sıçraması ve vinç.
* **Sunum:** ana menülü giriş sahnesi, yükleme ekranı, ayarlar menüsü (3 grafik seviyesi, ses düzeyleri, fare hassasiyeti), ekranda tuş listesi, bitiş sinematiği ve jenerik.

## 🎮 Kontroller

| Yürürken | | Araçta | |
| :--- | :--- | :--- | :--- |
| `W` `A` `S` `D` | Yürü | `E` | Motoru çalıştır / durdur |
| Fare | Etrafa bak | `W` / `S` | Gaz / Fren, geri |
| `E` | Araca bin | `A` / `D` | Direksiyon |
| `G` | Feneri al / kaldır | `Space` | El freni |
| `F` | Feneri aç / kapat | `L` / `Q` / `I` | Farlar / Dörtlü / İç ışık |
| `Sol Tık` | Etkileşim, vinç halatını çek | `Y` | Silecek |
| `Esc` | Ayarlar | `R` / `T` / Tekerlek | Radyo / İstasyon / Ses |
| | | `C` / `Sağ Tık` | Kamera / Yakınlaştır |
| | | `V` | Vinci çalıştır |
| | | `F` | Araçtan in |

Geçerli tuşlar oyunda her zaman ekranda yazar.

## 🚀 Kurulum ve Nasıl Oynanır

📥 **[Long Forest Night'ı Windows için indir](https://github.com/akintokmak/LongForestNight/releases/latest/download/LongForestNightGame.rar)** (~860 MB)

1. `LongForestNightGame.rar` dosyasını yukarıdaki linkten ya da **[Releases](https://github.com/akintokmak/LongForestNight/releases)** sekmesinden indirin.
2. WinRAR, 7-Zip ya da Windows 11 dosya gezgini ile klasöre çıkartın.
3. Klasördeki `Long Forest Night.exe` dosyasını çalıştırın. `Long Forest Night_Data` klasörü exe'nin yanında kalmalı.
4. Kulaklıkla oynamanız önerilir.

## 🛠️ Projeyi Açmak
Bu depo oyunun kendi kodunu, sahnelerini, malzemelerini ve ayarlarını içerir. Üçüncü taraf içerikler, lisansları herkese açık bir depoda yeniden dağıtıma izin vermediği ya da çok büyük oldukları için **eklenmedi**. Projeyi Unity 6000.3'te açmak için bunları `Assets/` altına ekleyin; liste yukarıdaki İngilizce bölümle aynıdır.

Bunlar olmadan kodlar derlenir, ama sahnede modeller ve sesler eksik görünür.

## 🙏 Emeği Geçenler
Model, doku, animasyon, ses ve müzik kaynakları yukarıdaki İngilizce **Credits** bölümündedir. Gök gürültüsü sesi yalnızca ticari olmayan kullanım için lisanslı olduğundan oyun ücretsiz dağıtılır.
