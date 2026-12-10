workspace "FridgeChef" "Архітектура платформи підбору рецептів за наявними продуктами та планування раціону" {
    model {
        user = person "Користувач" "Веде облік продуктів, шукає рецепти, планує раціон та отримує сповіщення"
        admin = person "Адміністратор каталогу" "Додає та оновлює рецепти, інгредієнти й норми калорійності"
        notificationService = softwareSystem "Сервіс сповіщень" "Зовнішній шлюз доставки нагадувань (Telegram Bot API / Email)" "External"

        fridgeChef = softwareSystem "FridgeChef" "Вебплатформа підбору рецептів за наявними продуктами та планування раціону" {
            webApp = container "Веб-застосунок" "Інтерфейс холодильника, пошуку рецептів, списку покупок і планувальника меню" "React / TypeScript"
            api = container "Backend API" "Бізнес-логіка: алгоритм підбору рецептів, облік продуктів, списання, авторизація" "C# / ASP.NET Core 8"
            worker = container "Фоновий воркер" "Періодична перевірка термінів придатності продуктів та відправка сповіщень" "C# / .NET 8 Worker Service"
            db = container "База даних" "Зберігання користувачів, продуктів у холодильнику, рецептів, списків покупок і планів меню" "PostgreSQL 16" "Database"
        }

        user -> webApp "Керує продуктами, шукає рецепти та планує меню" "HTTPS"
        admin -> webApp "Адмініструє базу рецептів та інгредієнтів" "HTTPS"
        webApp -> api "Надсилає запити" "JSON/HTTPS"
        api -> db "Читає та записує дані" "EF Core / SQL"
        worker -> db "Перевіряє терміни придатності та оновлює статус сповіщень" "EF Core / SQL"
        worker -> notificationService "Надсилає нагадування про продукти" "HTTPS"

        deploymentEnvironment "Production" {
            deploymentNode "Віртуальна приватна мережа" "" "VPC / Підмережа" {
                infrastructureNode "Файрвол" "Відкрито лише порти 22, 80 і 443" "Security Group"
                deploymentNode "Linux VM" "" "Ubuntu, 2 vCPU, 4 ГБ RAM" {
                    deploymentNode "Docker" "" "Docker Engine" {
                        containerInstance webApp
                        containerInstance api
                        containerInstance worker
                        containerInstance db
                        infrastructureNode "Постійне сховище" "Дані бази зберігаються поза контейнером" "Docker Volume"
                        infrastructureNode "Моніторинг" "Збір метрик сервера та застосунку" "Prometheus"
                    }
                }
            }
        }
    }

    views {
        systemContext fridgeChef "SystemContext" {
            include *
            autoLayout
        }
        container fridgeChef "Containers" {
            include *
            autoLayout
        }
        deployment fridgeChef "Production" "Deployment" {
            include *
            autoLayout
        }
        styles {
            element "Person" {
                shape Person
                background #481048
                color #ffffff
            }
            element "Software System" {
                background #ffffff
                color #333333
                border solid
            }
            element "External" {
                background #883a88
                color #ffffff
            }
            element "Container" {
                background #ffffff
                color #333333
            }
            element "Database" {
                shape Cylinder
                background #9b7a9b
                color #ffffff
            }
            element "Infrastructure Node" {
                background #ffffff
                color #333333
            }
        }
    }
}
