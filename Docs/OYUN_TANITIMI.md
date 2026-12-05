# EmberWick: Oyun Tanıtımı

> Herkes için kısa özet: oyun nedir, amacı ne, içinde neler var.
> Ayrıntılı tasarım için: [GDD.md](GDD.md)

---

## Bir cümlede

**EmberWick**, karanlık bir zindanda her ölümde baştan başlayıp her seferinde biraz daha güçlenerek ilerlediğin, **yukarıdan bakışlı, piksel sanatlı bir aksiyon oyunudur.**

| | |
|---|---|
| **Tür** | Aksiyon roguelite (her oyun farklı, ölüm oyunun parçası) |
| **Görünüm** | 2D, yukarıdan bakış, piksel sanat |
| **Platform** | PC (Windows); klavye + fare, gamepad desteği |
| **Bir tur süresi** | 25–40 dakika |
| **Dil** | Türkçe (İngilizce ikinci dil) |
| **İlham** | Hades, Dead Cells, Enter the Gungeon |

---

## Hikâye

Aşmor Krallığı'nın bütün ateşleri **Zindan Lordu Morvane** tarafından söndürüldü. Morvane, krallığın canlı kalbini toprağın derinine mühürledi.

Sen **Kor Gezgini**sin: kızıl pelerinli, sessiz bir göçebe. Göğsünde, köyünden kalan son kıvılcımı (**Kor**) taşıyorsun. Zindana düşen herkes ölür; sen de ölürsün. Ama Kor seni her seferinde **kamp ateşinin başında yeniden uyandırır.**

**Amaç:** Zindanın katlarını aşmak, Morvane'i yenmek ve krallığa ateşi geri getirmek.

---

## Nasıl oynanır?

```mermaid
flowchart LR
    A[Kamp ateşi<br/>Hazırlan] --> B[Zindana in]
    B --> C[Odaları temizle]
    C --> D[Güç kartı seç]
    D --> C
    C --> E[Bölge sonu boss]
    E --> F{Kazandın mı?}
    F -- Evet --> G[Sonraki bölge]
    F -- Öldün --> H[Kalıcı ödüllerle<br/>kampa dön]
    H --> A
```

1. **Kamp (Hub):** Güvenli bölge. Kalıcı güçlerini burada satın alırsın ve karakterlerle konuşursun.
2. **Zindan turu:** Odalara girersin, kapılar kilitlenir, düşman dalgalarını yenersin.
3. **Ödül:** Oda temizlenince 3 güç kartından birini seçersin (daha hızlı saldırı, ateş hasarı, ek dash gibi).
4. **Kapı seçimi:** Her kapının üstünde arkasındaki ödülün ikonu görünür; yolunu sen seçersin.
5. **Boss:** Bölgenin sonunda 3 aşamalı bir boss seni bekler.
6. **Ölüm:** Tur biter ama kazandığın **Kor Parçaları** kalır. Bunlarla kalıcı olarak güçlenip tekrar denersin.

> Her tur farklıdır: odaların sırası, düşmanlar ve çıkan kartlar her seferinde değişir.

---

## Oyunda neler var?

### Dövüş
| Öğe | Açıklama |
|---|---|
| **Silahlar** | Kılıç (başlangıç), Yay, Büyü Asası. Planlanan: Balta, Mızrak, Hançer |
| **Dash** | Hızlı kaçış; kısa bir süre hasar almazsın |
| **Yetenekler** | 5 aktif yetenek: Gölge Örtüsü, Savaş Çığlığı, Zaman Kırılması, Kalkan Kırığı, Ruh Çağrısı |
| **Güç kartları (boon)** | 30 kart: hasar, hız, can, kritik, dash ve 4 element (Ateş, Zehir, Buz, Şimşek). Bazı kartlar birleşip daha güçlü kombinasyonlar oluşturur |
| **Vuruş hissi** | Ekran sarsıntısı, vuruşta kısa donma, hasar sayıları, yavaş çekim |

### Dünya
| Bölge | Tema | Boss |
|---|---|---|
| 1. **Çürükorman** | Lanetli orman harabeleri | **Grumhal, Kabuk Kral** |
| 2. Batık Mahzenler *(planlı)* | Su basmış, karanlık mahzenler | Vharok, Kemik Bekçisi |
| 3. Kül Derinlikleri *(planlı)* | Lav ve kor | Seraphel, Kör Rahibe |
| 4. Taht Salonu *(planlı)* | Morvane'in sarayı | **Morvane, Zindan Lordu** |
| Gizli: Kalbin Çekirdeği *(planlı)* | Zindanın atan kalbi | Gerçek son |

### Düşmanlar (Bölge 1)
| Düşman | Ne yapar? |
|---|---|
| Kara Kurt | Üstüne atılır |
| Kemik Atıcı | Uzaktan mermi fırlatır |
| Taş Golem | Yavaş ama çok dayanıklı; zırhı kırılınca sersemler |
| Alev Kafatası | Yaklaşıp patlar |
| Cadı Hekim | Fare çağırır |
| Fare | Küçük ve hızlı |
| Yaban Domuzu (elit) | Uzaktan hücum eder |

> Her saldırı önceden işaret verir (yerde parlayan alan, renk değişimi). Dikkatli oyuncu her vuruştan kaçabilir.

### Kalıcı ilerleme
| Kaynak | Ne işe yarar? |
|---|---|
| **Altın** | Tur içi dükkân. Ölünce kaybolur |
| **Kor Parçası** | Kalıcı güçler (daha fazla can, hasar, ek dash, ölümden dirilme…) |
| **Boss Kalbi** | Yeni silahlar ve büyük kilitler |

### Kamp karakterleri
| Karakter | Görevi |
|---|---|
| **Külbaba** | Demirci; silahlarla ilgilenir, iğneleyici konuşur |
| **Sönük Mira** *(planlı)* | Kalıcı Güç Sunağı'nın rahibesi |
| **Fitil** *(planlı)* | Tüccar; düşman ansiklopedisini (Kodeks) tutar |

---

## Ton ve atmosfer

- **Karanlık, sert, biraz küstah:** Bosslar alaycıdır, karakterler iğneleyici konuşur.
- **Sıcak ışık / soğuk karanlık:** Meşaleler, kamp ateşi ve ateş böcekleri karanlıkta yol gösterir.
- **Tek sanat tarzı:** Koyu çizgili, 16 piksel ızgaralı, el yapımı görünümlü piksel sanat.

---

## Şu an oynanabilir olanlar

| Durum | İçerik |
|---|---|
| ✅ Hazır | Açılış ekranı → Ana menü → 10 kayıt slotu → Kamp → Zindan turu → Ölüm ekranı → Kampa dönüş |
| ✅ Hazır | Bölge 1 (Çürükorman): 10 oda, 7 düşman tipi, Grumhal boss savaşı (3 aşama, diyaloglu) |
| ✅ Hazır | 3 silah, 5 yetenek, 30 güç kartı, kalıcı güç sunağı |
| ✅ Hazır | Ayarlar (ses, görüntü, kontroller, oynanış), Türkçe/İngilizce, gamepad |
| 🔜 Sırada | Bölge 2–4, diğer bosslar, yeni silahlar, Kodeks, gerçek son, müzik ve denge ayarı |

---

## Hedef oyuncu deneyimi

| Hedef | Değer |
|---|---|
| İlk tur | Muhtemelen Bölge 1–2'de ölürsün; bu normal |
| İlk zafer | 8–15 tur civarı |
| Tamamlama (%100 + gerçek son) | 20+ saat |
| His | "Bir tur daha" dedirten; her ölümde bir şey öğrenip biraz daha güçlenmek |

---

## Teknik künye (meraklısına)

| | |
|---|---|
| Motor | Unity 6 (URP 2D) |
| Görseller | Hazır piksel sanat paketleri + PixelLab (yapay zekâ destekli piksel sanat) |
| Sesler | ElevenLabs ile üretilen efektler ve ambiyans |
| Kayıt | 10 slot, otomatik kayıt, yarıda bırakılan turu sürdürme |
