# -*- coding: utf-8 -*-
# Store listing texts for Planet Defender (mobile). Built into Documentation/Mobile/STORE_LISTING.md by build.py.

ATTRIBUTION = {
    "en": "Planet surface maps by Solar System Scope (solarsystemscope.com), CC BY 4.0, based on NASA imagery.",
    "tr": "Gezegen yüzey haritaları: Solar System Scope (solarsystemscope.com), CC BY 4.0, NASA görüntülerine dayanır.",
    "ru": "Карты поверхности планет: Solar System Scope (solarsystemscope.com), CC BY 4.0, на основе снимков NASA.",
    "es": "Mapas de superficie de los planetas: Solar System Scope (solarsystemscope.com), CC BY 4.0, basados en imágenes de la NASA.",
}

# The one block that differs between the two stores: platform services.
PLATFORM = {
    "en": {
        "play": "• Achievements and leaderboards on Google Play Games\n• Cloud save with Google Play Games: your progress follows you to a new device",
        "ios": "• Achievements and leaderboards in Game Center\n• Cloud save with iCloud: your progress follows you to a new device",
    },
    "tr": {
        "play": "• Google Play Oyunlar'da başarımlar ve sıralamalar\n• Google Play Oyunlar ile bulut kaydı: ilerlemen yeni cihazına taşınır",
        "ios": "• Game Center'da başarımlar ve sıralamalar\n• iCloud ile bulut kaydı: ilerlemen yeni cihazına taşınır",
    },
    "ru": {
        "play": "• Достижения и рейтинги в Google Play Играх\n• Облачное сохранение через Google Play Игры: прогресс переедет на новое устройство",
        "ios": "• Достижения и рейтинги в Game Center\n• Облачное сохранение через iCloud: прогресс переедет на новое устройство",
    },
    "es": {
        "play": "• Logros y clasificaciones en Google Play Juegos\n• Guardado en la nube con Google Play Juegos: tu progreso te acompaña a un nuevo dispositivo",
        "ios": "• Logros y clasificaciones en Game Center\n• Guardado en la nube con iCloud: tu progreso te acompaña a un nuevo dispositivo",
    },
}

# Full description template: {platform} is replaced per store, {attribution} by the line above.
DESCRIPTION = {
    "en": """A shattered comet is raining debris on the Solar System, and only your defense satellite stands between the falling rock and our cities. Keep the sky clear while the shuttles get everyone out.

Hold and drag to swing the satellite around the planet and fire. Destroy meteors before they hit: every impact costs a life. Gold stars are different. Let them land and they are yours; shoot one and it is gone.

Hold the line
• One-thumb play in portrait: hold, drag, fire
• 5 meteor types: plain rocks, fast darts, armored rocks, splitters and giants
• Endless sectors that keep getting harder, and a combo multiplier up to x3 for streaks without a hit
• Every third sector a comet-core boss drifts in, tougher each time. Hit its glowing weak points for triple damage

Build your weapon
• Every level-up stops time and deals three upgrade cards: Rapid Fire, Double Shot, Piercing, Damage Boost, Explosion, Freeze Pulse, Orbital Drone and Laser Beam
• Max out the right pair to unlock 4 weapon evolutions: Storm Cannon, Trident Lance, Cryo Blast and Sentinel Grid
• Watch the satellite change as you upgrade: a second barrel, a laser lens, a glowing-hot barrel, a bigger core
• Not the cards you wanted? Deal a new hand, free once per run
• After every boss, pick one of three core crystals: faster fire, more damage, an extra life, a shield and more, for the rest of the run
• Pay with the gold you let through, or keep it: unspent gold goes to your bank

8 real planets
• Earth, Mercury, Venus, Mars, Jupiter, Saturn, Uranus and Neptune, each with its own lives and passive power
• Saturn's shield blocks a hit, Neptune's pulse slows the rocks, Uranus makes gold worth more, and there is more to find
• Play a planet to raise its mastery (up to level 5) and make its power stronger

A story over the radio
• Command talks to you over the radio, with a briefing for every planet
• The evacuation counter shows how many people get out. Reach a planet's rescue goal in one run to save it

Grow stronger between runs
• Research lab: 6 branches with 5 levels each (Hull Plating, Gold Magnet, Cannon Core, Reactor, Scanner and Salvage Drones)
• Your satellite keeps collecting gold while you are away, for up to 4 hours
• 38 achievements that pay out gold and unlock new colors for your satellite and its shots

Come back every day
• 3 daily missions, with a bonus for clearing all of them
• Daily challenge: the same waves for every player and one rule change (Swarm, Glass Planet, Gold Rush, Titans or Overdrive)
• A daily challenge leaderboard, plus daily, weekly and all-time rankings for your best score
• A daily reward that grows over a 7-day streak

Play anywhere
• No connection needed to play
{platform}
• English, Turkish, Russian and Spanish

Free to play with ads. One optional purchase, Remove Ads, switches off the ads that play on their own; reward videos stay your choice. No gold packs and nothing pay-to-win.

{attribution}""",

    "tr": """Parçalanan bir kuyruklu yıldız Güneş Sistemi'ne enkaz yağdırıyor ve düşen kayalarla şehirlerimiz arasında yalnızca senin savunma uydun duruyor. Mekikler herkesi tahliye edene kadar hattı tut!

Ekrana basılı tut ve sürükle: uydu gezegenin çevresinde dönerek nişan aldığın yöne ateş eder. Meteorları gezegene çarpmadan yok et; her çarpma bir can götürür. Altın yıldızlar ise farklı: gezegene ulaşırlarsa senindir, vurursan yok olurlar.

Gezegeni savun
• Dikey ekranda tek parmakla oyna: basılı tut, sürükle, ateş et
• 5 meteor türü: sıradan kayalar, hızlı oklar, zırhlı kayalar, bölünen meteorlar ve devler
• Giderek zorlaşan sonsuz sektörler ve hasar almadan sürdürdüğün seriler için x3'e kadar kombo çarpanı
• Her üç sektörde bir kuyruklu yıldız çekirdeği gelir ve her seferinde daha güçlüdür. Parlayan zayıf noktalarını vur, üç kat hasar ver

Silahını kur
• Her seviye atlayışta zaman durur ve üç yükseltme kartı açılır: Hızlı Ateş, Çift Atış, Delici, Hasar Artışı, Patlama, Dondurma Darbesi, Yörünge Dronu ve Lazer Işını
• Doğru ikiliyi son kademeye çıkar ve 4 silah evriminin kilidini aç: Fırtına Topu, Üçlü Mızrak, Buz Patlaması ve Nöbetçi Ağı
• Her yükseltme uydunun üstünde görünür: ikinci namlu, lazer merceği, kızgın namlu, daha büyük çekirdek
• Kartları beğenmedin mi? Yenilerini çek: her oyunda bir kez bedava
• Her boss'tan sonra 3 çekirdek kristalinden birini seç: daha hızlı ateş, daha çok hasar, fazladan can, kalkan ve dahası, oyun sonuna kadar senin
• Gezegene ulaşan altınla öde ya da biriktir: harcanmayan altın bankana gider

8 gerçek gezegen
• Dünya, Merkür, Venüs, Mars, Jüpiter, Satürn, Uranüs ve Neptün; her birinin kendi can sayısı ve pasif gücü var
• Satürn'ün kalkanı bir darbeyi engeller, Neptün'ün darbesi meteorları yavaşlatır, Uranüs altını daha değerli kılar ve dahası var
• Bir gezegenle oynadıkça ustalığı artar (5. seviyeye kadar) ve gücü büyür

Telsizden gelen hikâye
• Komuta merkezi telsizden seninle konuşur; her gezegenin kendi brifingi var
• Tahliye sayacı kaç kişinin kurtulduğunu gösterir; tek oyunda gezegenin kurtarma hedefine ulaşırsan gezegeni kurtarırsın

Oyunlar arasında güçlen
• Araştırma laboratuvarı: her biri 5 seviyeli 6 dal (Gövde Zırhı, Altın Mıknatısı, Top Çekirdeği, Reaktör, Tarayıcı ve Toplayıcı Dronlar)
• Sen yokken uydun 4 saate kadar altın toplamaya devam eder
• Altın kazandıran, uyduna ve mermilerine yeni renkler açan 38 başarım

Her gün yeni bir sebep
• Her gün 3 görev; üçünü de bitirince ek ödül
• Günün meydan okuması: tüm oyuncular için aynı dalgalar ve tek bir kural değişikliği (Sürü, Cam Gezegen, Altın Akını, Titanlar ya da Aşırı Yük)
• Meydan okumanın günlük sıralaması; en iyi skorun için günlük, haftalık ve tüm zamanlar sıralamaları
• 7 günlük seri boyunca büyüyen günlük ödül

İstediğin yerde oyna
• Oynamak için internet bağlantısı gerekmez
{platform}
• Türkçe, İngilizce, Rusça ve İspanyolca

Ücretsiz oyun, reklam içerir. Tek ve isteğe bağlı satın alma olan Reklamları Kaldır, kendiliğinden açılan reklamları kapatır; ödüllü videoları izleyip izlememek yine sana kalmış. Altın paketi yok, parayla üstünlük yok.

{attribution}""",

    "ru": """Распавшаяся комета засыпает Солнечную систему обломками, и между падающими камнями и нашими городами стоит только твой спутник обороны. Держись, пока шаттлы эвакуируют всех!

Зажми палец и веди: спутник облетает планету и стреляет туда, куда ты целишься. Сбивай метеоры до удара: каждое попадание отнимает жизнь. Золотые звёзды — другое дело: долетят до планеты — они твои, выстрелишь — пропадут.

Держи оборону
• Игра одной рукой в портретном режиме: зажми, веди, стреляй
• 5 типов метеоров: обычные, быстрые, бронированные, раскалывающиеся и гигантские
• Бесконечные секторы, которые становятся всё сложнее, и множитель комбо до x3 за серии без пропущенных ударов
• Каждый третий сектор прилетает босс — осколок ядра кометы, и каждый следующий сильнее. Бей по светящимся слабым точкам: урон втрое выше

Собери своё оружие
• Каждый новый уровень останавливает время и выдаёт три карты улучшений: Скорострел, Двойной выстрел, Пробитие, Усиление урона, Взрыв, Ледяной импульс, Орбитальный дрон и Лазерный луч
• Прокачай нужную пару до максимума и открой 4 эволюции оружия: Грозовая пушка, Трезубец, Криовзрыв и Сеть стражей
• Улучшения видны прямо на спутнике: второй ствол, лазерная линза, раскалённый ствол, ядро побольше
• Карты не нравятся? Сдай новые: раз за забег бесплатно
• После каждого босса выбирай один из трёх кристаллов ядра: быстрее огонь, больше урона, лишняя жизнь, щит и не только — до конца забега
• Плати золотом, которое пропустил к планете, или копи: непотраченное золото уходит в банк

8 настоящих планет
• Земля, Меркурий, Венера, Марс, Юпитер, Сатурн, Уран и Нептун — у каждой свой запас жизней и пассивная способность
• Щит Сатурна блокирует удар, импульс Нептуна замедляет метеоры, Уран делает золото дороже — и это не всё
• Играй на планете, чтобы поднять её мастерство (до 5 уровня) и усилить способность

История по радио
• Штаб выходит на связь по радио, для каждой планеты есть свой брифинг
• Счётчик эвакуации показывает, сколько людей спасено. Достигни цели спасения планеты за один забег — и она спасена

Становись сильнее между забегами
• Лаборатория: 6 веток исследований по 5 уровней (Броня корпуса, Золотой магнит, Ядро пушки, Реактор, Сканер и Дроны-сборщики)
• Пока тебя нет, спутник собирает золото — до 4 часов
• 38 достижений, которые приносят золото и открывают новые цвета для спутника и его выстрелов

Каждый день
• 3 ежедневных задания и бонус за выполнение всех трёх
• Испытание дня: одинаковые волны для всех игроков и одно изменённое правило (Рой, Стеклянная планета, Золотая лихорадка, Титаны или Форсаж)
• Рейтинг испытания дня, а также дневной, недельный и общий рейтинг лучших результатов
• Ежедневная награда растёт с каждым днём 7-дневной серии

Играй где угодно
• Для игры не нужен интернет
{platform}
• Русский, английский, турецкий и испанский языки

Игра бесплатная, есть реклама. Единственная покупка, «Убрать рекламу», необязательна: она отключает рекламу, которая запускается сама. Видео за награду смотришь только по желанию. Никаких наборов золота и преимуществ за деньги.

{attribution}""",

    "es": """Un cometa hecho pedazos bombardea el Sistema Solar con escombros, y lo único que se interpone entre las rocas y nuestras ciudades es tu satélite de defensa. ¡Resiste mientras las lanzaderas evacúan a todos!

Mantén el dedo y arrastra: el satélite gira alrededor del planeta y dispara hacia donde apuntas. Destruye los meteoros antes de que impacten: cada golpe cuesta una vida. Las estrellas de oro son otra historia: si llegan al planeta son tuyas, pero si les disparas desaparecen.

Defiende el planeta
• Juega con un solo dedo y en vertical: mantén, arrastra y dispara
• 5 tipos de meteoros: normales, rápidos, blindados, divisibles y gigantes
• Sectores infinitos cada vez más difíciles y un multiplicador de combo de hasta x3 por rachas sin recibir daño
• Cada tres sectores llega un jefe, el núcleo del cometa, y cada vez es más duro. Dispara a sus puntos débiles brillantes para hacer el triple de daño

Construye tu arma
• Cada subida de nivel detiene el tiempo y te ofrece tres cartas de mejora: Fuego Rápido, Disparo Doble, Perforante, Más Daño, Explosión, Pulso Helado, Dron Orbital y Rayo Láser
• Lleva al máximo la pareja adecuada y desbloquea 4 evoluciones de arma: Cañón Tormenta, Lanza Tridente, Crioexplosión y Red Centinela
• Cada mejora se ve en el propio satélite: un segundo cañón, una lente láser, un cañón al rojo vivo, un núcleo más grande
• ¿No te gustan las cartas? Pide otras: una vez por partida, gratis
• Tras cada jefe, elige uno de tres cristales del núcleo: disparo más rápido, más daño, una vida extra, un escudo y más, para toda la partida
• Paga con el oro que dejaste pasar o guárdalo: el oro que no gastes va a tu banco

8 planetas reales
• Tierra, Mercurio, Venus, Marte, Júpiter, Saturno, Urano y Neptuno, cada uno con sus vidas y su poder pasivo
• El escudo de Saturno bloquea un impacto, el pulso de Neptuno frena los meteoros, Urano hace que el oro valga más, y hay mucho más por descubrir
• Juega con un planeta para subir su maestría (hasta el nivel 5) y potenciar su poder

Una historia por radio
• El mando te habla por radio, con un informe para cada planeta
• El contador de evacuación muestra cuántas personas se salvan. Alcanza la meta de rescate de un planeta en una partida y lo salvarás

Hazte más fuerte entre partidas
• Laboratorio: 6 ramas de investigación con 5 niveles cada una (Blindaje, Imán de oro, Núcleo del cañón, Reactor, Escáner y Drones recolectores)
• Tu satélite sigue recogiendo oro mientras no estás, hasta 4 horas
• 38 logros que dan oro y desbloquean nuevos colores para tu satélite y sus disparos

Vuelve cada día
• 3 misiones diarias, con premio extra si completas las tres
• Desafío diario: las mismas oleadas para todos los jugadores y una regla distinta (Enjambre, Planeta de cristal, Fiebre del oro, Titanes o Sobrecarga)
• Clasificación del desafío diario, además de clasificaciones diaria, semanal y de siempre para tu mejor puntuación
• Un premio diario que crece durante una racha de 7 días

Juega donde quieras
• No necesitas conexión para jugar
{platform}
• Español, inglés, turco y ruso

Gratis con anuncios. Una única compra opcional, Quitar anuncios, desactiva los anuncios que aparecen solos; ver vídeos con recompensa sigue siendo decisión tuya. Sin packs de oro y sin pagar para ganar.

{attribution}""",
}

LANGS = {
    "en": {
        "label": "English (en-US)",
        "play_title": "Planet Defender: Meteor Storm",
        "play_short": "Aim your satellite, blast meteors, evolve weapons and defend 8 real planets.",
        "ios_name": "Planet Defender: Meteor Storm",
        "ios_subtitle": "One-thumb space shooter",
        "ios_promo": "A shattered comet is raining debris on the Solar System. Aim your orbiting satellite, evolve your weapons and smash the comet core while the shuttles get everyone out.",
        "ios_keywords": "asteroid,comet,arcade,roguelite,galaxy,satellite,boss,defense,offline,laser,earth,mars,endless",
        "whats_new": "Welcome, Commander! Version 1.0 brings 8 planets to save, comet-core bosses and crystals, 4 weapon evolutions, the research lab, daily challenges and 38 achievements.",
        "captions": [
            "Aim, fire, save the planet",
            "Shatter the comet core",
            "Evolve your weapons",
            "Save 8 real planets",
            "Research permanent boosts",
            "A new challenge every day",
        ],
    },
    "tr": {
        "label": "Türkçe (tr-TR)",
        "play_title": "Planet Defender: Meteor Avı",
        "play_short": "Uydunla nişan al, meteorları vur, silahını evrimleştir ve 8 gezegeni koru.",
        "ios_name": "Planet Defender: Meteor Avı",
        "ios_subtitle": "Tek parmakla uzay savunması",
        "ios_promo": "Parçalanan bir kuyruklu yıldız Güneş Sistemi'ne enkaz yağdırıyor. Uydunla nişan al, silahını evrimleştir, çekirdeği parçala ve herkesi tahliye et!",
        "ios_keywords": "kuyruklu yıldız,asteroit,gezegen,uydu,nişancı,oyunu,arcade,galaksi,lazer,internetsiz,dünya",
        "whats_new": "Hoş geldin, komutan! 1.0 sürümünde kurtarılacak 8 gezegen, boss'lar ve çekirdek kristalleri, 4 silah evrimi, laboratuvar, günlük meydan okumalar ve 38 başarım var.",
        "captions": [
            "Sürükle, nişan al, vur!",
            "Kuyruklu yıldızı parçala",
            "Silahını evrimleştir",
            "8 gerçek gezegeni kurtar",
            "Kalıcı yükseltmeler",
            "Her gün yeni meydan okuma",
        ],
    },
    "ru": {
        "label": "Русский (ru-RU)",
        "play_title": "Planet Defender: Град метеоров",
        "play_short": "Наводи спутник, сбивай метеоры, развивай оружие и защищай 8 настоящих планет.",
        "ios_name": "Planet Defender: Град метеоров",
        "ios_subtitle": "Космический шутер одной рукой",
        "ios_promo": "Распавшаяся комета засыпает Солнечную систему обломками. Наводи спутник, развивай оружие, разбей ядро кометы и помоги эвакуировать всех!",
        "ios_keywords": "метеорит,комета,астероид,планета,космос,аркада,земля",
        "whats_new": "Добро пожаловать, командир! В версии 1.0: 8 планет для спасения, боссы и кристаллы ядра кометы, 4 эволюции оружия, лаборатория, испытания дня и 38 достижений.",
        "captions": [
            "Целься и сбивай метеоры",
            "Разбей ядро кометы",
            "Эволюция оружия",
            "Спаси 8 настоящих планет",
            "Постоянные улучшения",
            "Испытание каждый день",
        ],
    },
    "es": {
        "label": "Español (es-ES y es-419)",
        "play_title": "Planet Defender: Meteoros",
        "play_short": "Apunta tu satélite, destruye meteoros, evoluciona armas y defiende 8 planetas.",
        "ios_name": "Planet Defender: Meteoros",
        "ios_subtitle": "Arcade espacial a una mano",
        "ios_promo": "Un cometa hecho pedazos bombardea el Sistema Solar con escombros. Apunta tu satélite, evoluciona tus armas y rompe el núcleo del cometa para salvar a todos.",
        "ios_keywords": "meteorito,cometa,asteroide,planeta,galaxia,espacio,disparos,defensa,tierra,roguelite,láser,jefe",
        "whats_new": "¡Bienvenido, comandante! La versión 1.0 trae 8 planetas que salvar, jefes y cristales del núcleo, 4 evoluciones de arma, el laboratorio, desafíos diarios y 38 logros.",
        "captions": [
            "Apunta, dispara y resiste",
            "Rompe el núcleo del cometa",
            "Evoluciona tus armas",
            "Salva 8 planetas reales",
            "Mejoras permanentes",
            "Un desafío nuevo cada día",
        ],
    },
}
