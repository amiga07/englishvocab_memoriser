# English Vocab Memoriser

Персональный Telegram-бот для изучения английской лексики из книг. Пользователь отправляет слово, выражение, предложение, список из многих единиц (включая 150 за один ввод) или фото страницы; бот сохраняет контекст, предлагает значение и учебные материалы, помогает повторять лексику и практиковаться. Цель — переход с B2 на C1. Интерфейс — на русском, учебный материал — на английском с русскими пояснениями.

**Состояние:** базовая инфраструктура реализована. Бот принимает текст и сохраняет исходные записи; анализ, OCR, упражнения и Mini App ещё не реализованы.

## Документы

- [Спецификация](docs/PROJECT_SPEC.md) — сценарии, архитектура, данные, алгоритмы и спорные решения.
- [План разработки](docs/ROADMAP.md) — этапы и критерии завершения.
- [Прогресс](docs/PROGRESS.md) — выполненная работа, ограничения и следующие шаги.

## Предлагаемый стек

C#, ASP.NET Core, Telegram.Bot, EF Core, PostgreSQL и в будущем Telegram Mini App. Распознавание фото и языковая модель должны работать без платных вызовов. Будущая интеграция LLM пройдёт через независимый интерфейс; конкретную бесплатную реализацию выберем после проверки качества и доступных ресурсов.

Разработка и тестирование проходят на локальной машине. К выбору бесплатного сервера вернёмся после завершения основной локальной функциональности. Пробный период Railway остаётся одним из возможных вариантов.

## Основной цикл

1. Отправить текст, список слов или фото в Telegram.
2. Проверить распознанный текст, предложенные единицы лексики и их значения; при необходимости исправить.
3. Настроить дни занятий, напоминания и объём сеанса; получить подборку из накопленного словаря.
4. Повторить карточки и выполнить короткие упражнения в боте или Mini App.

Вопросы для владельца проекта перечислены в конце [спецификации](docs/PROJECT_SPEC.md#решения-для-подтверждения). Пока указаны рабочие предположения, а не утверждённые требования.

## Структура решения

- `src/EnglishVocab.Core` — модели, сценарий обработки сообщения и контракты хранения/отправки.
- `src/EnglishVocab.Infrastructure` — EF Core, PostgreSQL и миграции.
- `src/EnglishVocab.Api` — конфигурация, HTTP health endpoints и локальный Telegram long polling.
- `tests/EnglishVocab.Tests` — тесты сценария и проверка хранилища на PostgreSQL.

Первая миграция создаёт `app_users` и `captures`. Текст сохраняется со статусом ожидания анализа; для фото пока сохраняется только Telegram file ID, само изображение не загружается. Команды `/start`, `/help`, `/menu`, `/captures` и кнопки меню работают в личном чате.

## Локальный запуск

Нужны .NET SDK 10 и PostgreSQL. Создайте пустую базу `english_vocab`, затем из корня репозитория выполните:

```powershell
dotnet restore EnglishVocab.sln
dotnet tool restore
dotnet user-secrets set 'ConnectionStrings:Postgres' 'Host=127.0.0.1;Port=5432;Database=english_vocab;Username=postgres;Password=ВАШ_ПАРОЛЬ' --project src/EnglishVocab.Api
dotnet ef database update --project src/EnglishVocab.Infrastructure --startup-project src/EnglishVocab.Api -- --environment Development
dotnet run --project src/EnglishVocab.Api --launch-profile http
```

Настройки среды разработки лежат в `appsettings.Development.json`, пароль и токен в репозиторий не записываются. Миграции применяются явной командой, не автоматически при запуске. Без токена HTTP-сервис стартует с выключенным Telegram; `/health/live` проверяет процесс, `/health/ready` на `http://localhost:5165` проверяет подключение к БД и наличие применённых миграций.

Для приёма сообщений добавьте токен через user secrets и включите long polling:

```powershell
dotnet user-secrets set 'Telegram:BotToken' 'ВАШ_ТОКЕН' --project src/EnglishVocab.Api
dotnet user-secrets set 'Telegram:Enabled' 'true' --project src/EnglishVocab.Api
dotnet run --project src/EnglishVocab.Api --launch-profile http
```

Для тестов: `dotnet test EnglishVocab.sln`. Интеграционный тест PostgreSQL запускается только при наличии `ENGLISH_VOCAB_TEST_POSTGRES` с адресом отдельной тестовой базы, на которую уже применена миграция; без переменной он помечается пропущенным.
