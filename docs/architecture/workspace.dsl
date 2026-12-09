C4Container
    title Container Diagram — FridgeChef

    Person(user, "Користувач / Адміністратор", "Взаємодіє із системою через браузер або мобільний пристрій")

    System_Boundary(fridgechef_boundary, "FridgeChef Platform") {
        Container(webapp, "Веб-застосунок (SPA)", "React / TypeScript", "Інтерфейс холодильника, пошуку рецептів, списку покупок і планувальника меню")
        Container(api, "Backend API", "C# / ASP.NET Core 8 Web API", "Бізнес-логіка: алгоритм підбору рецептів, облік продуктів, списання, авторизація")
        Container(worker, "Фоновий воркер", "C# / .NET 8 Worker Service", "Періодична перевірка термінів придатності продуктів та відправка сповіщень")
        ContainerDb(db, "База даних", "PostgreSQL 16", "Зберігання користувачів, продуктів у холодильнику, рецептів, списків покупок і планів меню")
    }

    System_Ext(notifications, "Сервіс сповіщень", "Telegram Bot API / Email")

    Rel(user, webapp, "Використовує", "HTTPS")
    Rel(webapp, api, "Надсилає запити", "JSON / HTTPS")
    Rel(api, db, "Читає та записує дані", "EF Core / SQL")
    Rel(worker, db, "Перевіряє терміни придатності та оновлює статус сповіщень", "EF Core / SQL")
    Rel(worker, notifications, "Надсилає нагадування про продукти", "HTTPS")
