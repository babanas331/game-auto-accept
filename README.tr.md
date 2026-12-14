# Oto Kabul: LoL, TFT ve CS2 için otomatik maç kabulü

[English](README.md) | **Türkçe**

<p align="center"><img src="docs/tft-detection.png" width="640" alt="TFT kabul düğmesi bulundu"></p>

<p align="center"><b>Sıraya gir, çayını koy, bir daha maç kaçırma.</b></p>

## Neden kullanmalısın?

- 🎯 **Üç oyun, tek küçük uygulama:** League of Legends, TFT (2026'daki yeni ayrı istemci dahil) ve Counter-Strike 2.
- 🪶 **Minik ve bağımlılıksız.** Tek C# dosyası; Windows'ta zaten olan derleyiciyle derlenir. Kurulum, ek program, yönetici izni yok.
- 🧠 **Her oyuna uygun yöntem.** LoL'de resmi yerel istemci API'si (ekrana tıklamaz), TFT'de pencere arkadayken bile çalışan görüntü eşleştirme, CS2'de renk algılama.
- 🙅 **Çift kabul yapmaz.** Sadece sen henüz cevap vermediysen çalışır; reddettiğin maçı kabul etmez.

**League of Legends**, **Teamfight Tactics** ve **Counter-Strike 2**'de "maç bulundu" penceresini senin yerine kabul eden küçük bir Windows tepsi uygulaması. Sıraya girip bilgisayardan kalkabilirsin. Tek bir C# dosyası; Windows'un içinde gelen .NET Framework 4 derleyicisiyle derlenir, kurulum gerekmez.

## Her oyun nasıl kabul ediliyor

| Oyun | Yöntem |
|---|---|
| **League of Legends** | İstemcinin `lockfile` dosyasından port ve şifreyi okur, yerel **LCU API**'den `gameflow-phase` durumunu sorar ve henüz cevap vermediysen `POST /lol-matchmaking/v1/ready-check/accept` gönderir. Ekrana dokunmaz. |
| **Teamfight Tactics** | 2026'dan beri TFT yerel API'si olmayan ayrı bir Unreal istemcisi. Uygulama TFT penceresini `PrintWindow` ile yakalar (pencere arkada olsa da çalışır), 960×540 gri tonlamaya küçültür ve "KABUL ET!" düğmesini **normalize çapraz korelasyon** şablon eşleştirmesiyle bulup (eşik 0,8) tıklar. Şablon kodun içinde. `tft_kabul_ornek.png` deneme için örnek kare. |
| **Counter-Strike 2** | CS2 penceresinin ortasında yeşil kabul düğmesinin rengini (RGB 54,183,82 ±14) 8 px hücrelerle arar, en geniş yoğun bölgeyi seçip tıklar, 3 kez dener. Oyun simge durumunda olmamalı. |

Ayarlar exe'nin yanındaki `ayarlar.ini` dosyasında (her oyun aç/kapa, tepside başla, tıklama gecikmesi).

## Derleme

README.md'deki `csc.exe` komutunu çalıştır.

## Notlar

- Sadece maçı kabul eder; oynamaz, sıraya sokmaz, seçim yapmaz.
- TFT şablonu Türkçe istemciye göre. Başka dilde şablonu değiştirmek gerekir.
- Kullanım sorumluluğu sende; oyunların kullanım şartlarına bak.

## Lisans

MIT, bkz. [LICENSE](LICENSE). Oyun adları ve ekran görüntüleri sahiplerine (Riot Games, Valve) aittir.
