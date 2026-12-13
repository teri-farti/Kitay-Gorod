def get_dialogs():
    return {
        "curator": {
            "titleRu": "КУРАТОР",
            "titleEn": "CURATOR",
            "hintRu": "Нажмите [E] : поговорить с Куратором",
            "hintEn": "Press [E] : talk to Curator",
            "askRu": [
                "Ну чё встал как памятник? Затягивай ремни. Есть коробка до адреса: {0}. Хватаешь или дальше ворон считать будешь?",
                "Фух... *выдыхает дым* Слышь, курьер, руль в руки. Ждут посылку на {0}. Потащишь?",
                "Опять без дела шатаешься? Тут клиент с {0} уже телефон оборвал. Берёшь заказ?"
            ],
            "askEn": [
                "Why standing like a statue? Strap in. Got a box heading to {0}. Taking it or counting crows?",
                "Phew... *exhales smoke* Listen up, courier, grab the handlebars. Parcel waiting for {0}. You in?",
                "Slacking off again? The client at {0} won't stop calling. Taking the order?"
            ],
            "busyRu": [
                "Ты чё, издеваешься?! У тебя коробка на багажнике! Езжай давай, пока я тебе штраф за простой не влепил!",
                "*Стряхивает пепел* Глаза разуй, у тебя заказ висит! Сначала этот сдай, потом за добавкой приходи."
            ],
            "busyEn": [
                "Are you kidding me?! You already have a box on your rack! Ride out before I fine you for idling!",
                "*Flicks ash* Open your eyes, you have an active order! Deliver that one first, then come back."
            ],
            "takeBtnRu": "ВЗЯТЬ КОРОБКУ И ЕХАТЬ",
            "takeBtnEn": "TAKE PARCEL & RIDE",
            "againBtnRu": "Другой разговор",
            "againBtnEn": "Ask again",
            "leaveBtnRu": "Отойти [E]",
            "leaveBtnEn": "Leave [E]"
        },
        "bartender": {
            "titleRu": "БАРМЕН",
            "titleEn": "BARTENDER",
            "shopTitleRu": "БАРНАЯ КАРТА ПРОКАЧКИ",
            "shopTitleEn": "BAR UPGRADES",
            "hintRu": "Нажмите [E] : подойти к Бармену",
            "hintEn": "Press [E] : talk to Bartender",
            "openShopBtnRu": "ОТКРЫТЬ БАРНУЮ КАРТУ",
            "openShopBtnEn": "OPEN BAR MENU",
            "talkBtnRu": "Поболтать по душам",
            "talkBtnEn": "Small talk",
            "leaveBtnRu": "Уйти [E]",
            "leaveBtnEn": "Leave [E]",
            "backBtnRu": "Назад к разговору",
            "backBtnEn": "Back to talk",
            "closeBtnRu": "Закрыть [E]",
            "closeBtnEn": "Close [E]",
            "shopIntroRu": "Выбирай, всё холодное и свежее. Баффы сохраняются навсегда:",
            "shopIntroEn": "Take your pick, cold and fresh. Buffs stay permanently:",
            "noMoneyRu": "Иронично, но на это у тебя пока пусто в кармане. Развези ещё пару коробок!",
            "noMoneyEn": "Ironically, your pockets are too light for that. Deliver a couple more boxes!",
            "afterBackRu": "Ещё чего-нибудь налить или просто постоим?",
            "afterBackEn": "Pour you something else or just hanging out?",
            "greetRu": [
                "О, явился не запылился. Снова шины стёр по столичной брусчатке? Чего душа желает: поболтать или промочить горло?",
                "Гляжу, ты ещё на ногах. Это ненадолго. Зашёл пофилософствовать или заправиться топливом?",
                "Привет, гонщик. Куратор опять жилы тянет? Выбирай: травим байки или открываю барную карту."
            ],
            "greetEn": [
                "Look who rolled in. Wore your tires thin on the cobblestones again? Want to chat or wet your whistle?",
                "Still standing, I see. Not for long. Here to philosophize or fuel up?",
                "Hey there, rider. Curator breathing down your neck again? Tell stories or open the bar menu?"
            ],
            "talkRu": [
                "Говорят, если пить только «Флэш», можно обогнать собственную тень. Правда, сердце потом стучит как отбойный молоток.",
                "Куратор наш сегодня с утра в ударе. Если начнёт дымить прямо в лицо, просто кивай и бери коробку, так быстрее.",
                "В Китай-городе переулки кривые, как моя судьба. Поглядывай на карту на стене, чтобы не нарезать лишние круги.",
                "Клиенты нынче нервные: опоздаешь на минуту и заплатят копейки. Так что не экономь на напитках, они окупаются."
            ],
            "talkEn": [
                "They say if you only drink Flash, you can outrun your own shadow. Though your heart pounds like a jackhammer.",
                "Our Curator is in a mood since morning. If he blows smoke in your face, just nod and grab the box.",
                "Kitay-Gorod alleys are as twisted as my fate. Check the wall map so you don't ride in circles.",
                "Clients are jumpy lately: arrive a minute late and they pay pennies. Don't skimp on drinks, they pay off."
            ],
            "drinks": [
                {
                    "id": 0, "price": 150,
                    "nameRu": "ФЛЭШ", "nameEn": "FLASH ENERGY",
                    "descRu": "+25 к макс. выносливости", "descEn": "+25 Max Stamina",
                    "okRu": "Классика жанра! Батарейка теперь заряжена по полной.",
                    "okEn": "A true classic! Your battery is fully charged now."
                },
                {
                    "id": 1, "price": 200,
                    "nameRu": "ПИНА КОЛАДА", "nameEn": "PINA COLADA",
                    "descRu": "+5 к восстановлению дыхания/сек", "descEn": "+5 Stamina Regen/sec",
                    "okRu": "Тропический рай посреди суеты. Дыхалка восстанавливается мигом.",
                    "okEn": "Tropical paradise amid the rush. Your breath recovers in an instant."
                },
                {
                    "id": 2, "price": 250,
                    "nameRu": "ВИСКИ", "nameEn": "WHISKEY",
                    "descRu": "+2.5 к скорости езды", "descEn": "+2.5 Riding Speed",
                    "okRu": "Для храбрости и разгона. Смотри не снеси фонарный столб!",
                    "okEn": "For courage and top speed. Try not to knock over a lamppost!"
                },
                {
                    "id": 3, "price": 350,
                    "nameRu": "ЕГЕРМЕЙСТЕР", "nameEn": "JAGERMEISTER",
                    "descRu": "-20% расхода сил и +1.2 к скорости", "descEn": "-20% Stamina Drain & +1.2 Speed",
                    "okRu": "Настоящий эликсир на травах! Теперь ты вообще не устаёшь.",
                    "okEn": "Authentic herbal elixir! You won't get tired at all now."
                }
            ]
        },
        "client": {
            "titleRu": "КЛИЕНТ  •  ПОЛУЧЕНИЕ ДОСТАВКИ",
            "titleEn": "CLIENT  •  PARCEL DELIVERY",
            "hintRu": "Нажмите [E] : вручить заказ Клиенту",
            "hintEn": "Press [E] : hand over parcel to Client",
            "handoverBtnRu": "ОТДАТЬ КОРОБКУ И ЗАБРАТЬ ₽ [E]",
            "handoverBtnEn": "HAND OVER PARCEL & COLLECT RUB [E]",
            "waitBtnRu": "Подождать",
            "waitBtnEn": "Wait",
            "greetRu": [
                "О, курьер! Ничего себе скорость, коробка даже остыть не успела. Давайте сюда, вот ваша оплата!",
                "Как раз вовремя! Я уже думал выглядывать в окно. Отличная работа, держите полную ставку.",
                "Супер, доехали быстрее навигатора! Забираю посылку, хорошего вам вечера!"
            ],
            "greetEn": [
                "Oh, courier! Incredible speed, the box didn't even cool down. Hand it over, here is your pay!",
                "Right on time! I was just about to look out the window. Great job, here's the full rate.",
                "Awesome, faster than GPS! Taking the parcel, have a great night!"
            ]
        }
    }
