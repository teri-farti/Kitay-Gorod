def get_dialogs():
    return {
        "curator": {
            "titleRu": "ДИСПЕТЧЕР СМЕНЫ  •  ВЫДАЧА ЗАКАЗОВ",
            "titleEn": "SHIFT DISPATCHER  •  ORDERS",
            "hintRu": "Нажмите [E] : поговорить с Диспетчером",
            "hintEn": "Press [E] : talk to Dispatcher",
            "askRu": [
                "Доброе утро, курьер! Поступил срочный заказ по адресу: {0}. Готов доставить посылку вовремя?",
                "Отличная погода для поездки по Китай-городу! Ждут доставку на {0}. Берёшь маршрут?",
                "В системе появилась новая заявка: нужно отвезти коробку на {0}. Принимаешь заказ?"
            ],
            "askEn": [
                "Good morning, courier! We have an urgent order for {0}. Ready to deliver it on time?",
                "Great weather for riding across Kitay-Gorod! A parcel is awaited at {0}. Taking the route?",
                "A new request just arrived: deliver a box to {0}. Will you accept this order?"
            ],
            "busyRu": [
                "У тебя уже закреплён активный заказ! Сначала довези текущую коробку клиенту, а затем возвращайся за новой.",
                "Не спеши: одна посылка уже на багажнике. Заверши текущую доставку, и я сразу выдам следующую."
            ],
            "busyEn": [
                "You already have an active order! Deliver your current box first, then return for a new one.",
                "No rush: one parcel is already on your rack. Complete this delivery and I will assign the next."
            ],
            "takeBtnRu": "ПРИНЯТЬ ЗАКАЗ И В ПУТЬ",
            "takeBtnEn": "ACCEPT ORDER & RIDE",
            "againBtnRu": "Уточнить детали",
            "againBtnEn": "Ask details",
            "leaveBtnRu": "Отойти [E]",
            "leaveBtnEn": "Leave [E]"
        },
        "bartender": {
            "titleRu": "БУФЕТЧИК",
            "titleEn": "CAFE HOST",
            "shopTitleRu": "МЕНЮ БУФЕТА  •  УЛУЧШЕНИЯ",
            "shopTitleEn": "CAFE MENU  •  UPGRADES",
            "hintRu": "Нажмите [E] : подойти к Буфетчику",
            "hintEn": "Press [E] : talk to Cafe Host",
            "openShopBtnRu": "ОТКРЫТЬ МЕНЮ НАПИТКОВ",
            "openShopBtnEn": "OPEN DRINK MENU",
            "talkBtnRu": "Поговорить о районе",
            "talkBtnEn": "Chat about district",
            "leaveBtnRu": "Уйти [E]",
            "leaveBtnEn": "Leave [E]",
            "backBtnRu": "Назад к разговору",
            "backBtnEn": "Back to chat",
            "closeBtnRu": "Закрыть [E]",
            "closeBtnEn": "Close [E]",
            "shopIntroRu": "Все напитки свежеприготовленные. Бонусы сохраняются навсегда:",
            "shopIntroEn": "All drinks are freshly brewed. Bonuses stay permanently:",
            "noMoneyRu": "Пока не хватает рублей на этот напиток. Выполни ещё пару доставок и заглядывай!",
            "noMoneyEn": "Not enough rubles for this drink yet. Complete a couple more deliveries and come back!",
            "afterBackRu": "Хочешь заказать что-то ещё или обсудить маршрут?",
            "afterBackEn": "Would you like to order something else or discuss the route?",
            "greetRu": [
                "Приветствую в нашем буфете! Заехал передохнуть между заказами? Могу рассказать про район или предложить бодрящий напиток.",
                "Рад видеть, курьер! Переулки Китай-города требуют немало сил. Поболтаем или откроем меню буфета?",
                "Добро пожаловать! Диспетчер уже загрузил работой? Выбирай: свежие новости района или полезные напитки."
            ],
            "greetEn": [
                "Welcome to our cafe! Stopped by for a break between orders? I can share local tips or serve a refreshing drink.",
                "Glad to see you, courier! Kitay-Gorod alleys take a lot of energy. Want to chat or open the cafe menu?",
                "Welcome! Has the Dispatcher kept you busy? Choose: local district tips or energizing drinks."
            ],
            "talkRu": [
                "Китай-город — один из старейших районов Москвы: здесь много узких переулков, поэтому чаще сверяйся с настенным планом.",
                "Если соблюдать осторожность на переходах и не врезаться в препятствия, можно сэкономить массу драгоценных минут.",
                "Травяной чай и морс отлично восстанавливают силы в долгую смену, а бонусы от них остаются с тобой на все дни.",
                "Клиенты особенно ценят пунктуальность: доставка до истечения таймера приносит полную награду."
            ],
            "talkEn": [
                "Kitay-Gorod is one of Moscow's oldest districts: with so many narrow alleys, check the wall plan often.",
                "Being careful at crossings and avoiding obstacles saves plenty of valuable shift minutes.",
                "Herbal tea and berry juice restore stamina during long shifts, and their bonuses stay with you every day.",
                "Clients value punctuality most: delivering before the deadline earns the full reward."
            ],
            "drinks": [
                {
                    "id": 0, "price": 150,
                    "nameRu": "ДВОЙНОЙ ЭСПРЕССО", "nameEn": "DOUBLE ESPRESSO",
                    "descRu": "+25 к макс. выносливости", "descEn": "+25 Max Stamina",
                    "okRu": "Отличный выбор! Запас бодрости и выносливости заметно вырос.",
                    "okEn": "Great choice! Your stamina capacity has noticeably increased."
                },
                {
                    "id": 1, "price": 200,
                    "nameRu": "ОБЛЕПИХОВЫЙ ЧАЙ", "nameEn": "SEA BUCKTHORN TEA",
                    "descRu": "+5 к восстановлению сил/сек", "descEn": "+5 Stamina Regen/sec",
                    "okRu": "Витаминный заряд! Силы теперь восстанавливаются гораздо быстрее.",
                    "okEn": "Vitamin boost! Your stamina now recovers much faster."
                },
                {
                    "id": 2, "price": 250,
                    "nameRu": "ИМБИРНЫЙ ЛИМОНАД", "nameEn": "GINGER LEMONADE",
                    "descRu": "+2.5 к скорости движения", "descEn": "+2.5 Riding Speed",
                    "okRu": "Бодрящий вкус! Теперь доберёшься до любого адреса быстрее ветра.",
                    "okEn": "Refreshing kick! Now you will reach any address faster than the wind."
                },
                {
                    "id": 3, "price": 350,
                    "nameRu": "АЛТАЙСКИЙ СБОР", "nameEn": "ALTAI HERBAL TEA",
                    "descRu": "-20% расхода сил и +1.2 к скорости", "descEn": "-20% Stamina Drain & +1.2 Speed",
                    "okRu": "Настоящий таёжный настой на травах! Усталость теперь почти не чувствуется.",
                    "okEn": "Authentic herbal infusion! Fatigue is barely noticeable now."
                }
            ]
        },
        "client": {
            "titleRu": "КЛИЕНТ  •  ПОЛУЧЕНИЕ ДОСТАВКИ",
            "titleEn": "CLIENT  •  PARCEL DELIVERY",
            "hintRu": "Нажмите [E] : вручить заказ Клиенту",
            "hintEn": "Press [E] : hand over parcel to Client",
            "handoverBtnRu": "ПЕРЕДАТЬ ПОСЫЛКУ И ПОЛУЧИТЬ ₽ [E]",
            "handoverBtnEn": "HAND OVER PARCEL & COLLECT RUB [E]",
            "waitBtnRu": "Подождать",
            "waitBtnEn": "Wait",
            "greetRu": [
                "Здравствуйте, курьер! Как быстро вы доехали, большое спасибо за оперативность. Вот ваша оплата!",
                "Как раз вовремя! Очень выручили с быстрой доставкой. Отличная работа, держите полную награду.",
                "Спасибо, всё в целости и сохранности! Забираю коробку, удачной вам смены!"
            ],
            "greetEn": [
                "Hello, courier! That was so fast, thank you very much for the prompt delivery. Here is your pay!",
                "Right on time! Really helped me out with quick delivery. Great job, here is your full reward.",
                "Thank you, everything arrived safe and sound! Taking the box, have a great shift!"
            ]
        }
    }
