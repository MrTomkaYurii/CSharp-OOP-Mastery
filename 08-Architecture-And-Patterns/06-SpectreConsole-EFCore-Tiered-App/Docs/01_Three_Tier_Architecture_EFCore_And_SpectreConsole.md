# 01. Трирівнева Архітектура: Generic Host, EF Core, Міграції та Spectre.Console

Цей посібник детально пояснює, як влаштований навчальний проєкт **`OOP - SpectreConsole EFCore Tiered App.sln`**: з яких шарів і файлів він складається, у якій послідовності викликається кожен клас, як працюють міграції EF Core та вивід SQL-запитів у консоль.

---

## 1. Ідея трирівневої архітектури (3-Tier Architecture)

Головний принцип трирівневої архітектури — **розділення відповідальностей (Separation of Concerns)** та **односпрямована залежність** між шарами:

1. **Шар даних — `StoreApp.DataAccess` (Data Access Layer, DAL)**
   Знає лише про базу даних SQLite, таблиці, зв'язки (Fluent API), міграції та EF Core. Не знає нічого про знижки, бізнес-правила чи консольний інтерфейс.
2. **Шар бізнес-логіки — `StoreApp.BusinessLogic` (Business Logic Layer, BLL)**
   Містить правила предметної області: перевірка залишків, розрахунок VIP-знижки, поповнення складу, формування аналітики та перетворення EF-сутностей у плоскі моделі DTO через AutoMapper. Не залежить від `Spectre.Console`.
3. **Шар представлення — `StoreApp.ConsoleUI` (Presentation Layer, UI + Composition Root)**
   Відповідає за запуск Generic Host, реєстрацію всіх залежностей у DI-контейнері та красивий вивід таблиць, чеків і графіків через `Spectre.Console`. Не виконує SQL-запитів напряму та працює лише з бізнес-сервісами і DTO.

```mermaid
flowchart TD
    classDef ui fill:#7e22ce,stroke:#c084fc,color:#ffffff,stroke-width:2px;
    classDef bll fill:#0284c7,stroke:#38bdf8,color:#ffffff,stroke-width:2px;
    classDef dal fill:#0d9488,stroke:#2dd4bf,color:#ffffff,stroke-width:2px;

    UI["Presentation Layer (StoreApp.ConsoleUI)<br/>Program.cs (Generic Host + DI)<br/>StoreConsoleDashboard + StoreConsoleRenderer"]:::ui
    BLL["Business Logic Layer (StoreApp.BusinessLogic)<br/>CatalogService, OrderProcessingService, AnalyticsService<br/>DTO + StoreMappingProfile (AutoMapper)"]:::bll
    DAL["Data Access Layer (StoreApp.DataAccess)<br/>ProductRepository, OrderRepository<br/>StoreDbContext + Migrations + Deployment"]:::dal
    DB[("SQLite<br/>techmastery_store.db")]:::dal

    UI -->|"Викликає методи сервісів<br/>та отримує DTO"| BLL
    BLL -->|"Працює через інтерфейси<br/>IProductRepository, IOrderRepository"| DAL
    DAL -->|"Виконує SQL (SELECT / INSERT / UPDATE)<br/>та транзакції EF Core"| DB
```

---

## 2. Повна карта файлів рішення (1 клас = 1 файл)

Проєкт організовано без «суперфайлів»: кожен клас та інтерфейс лежить у власному файлі з прозорою роллю.

### Шар 1: `StoreApp.DataAccess` (Робота з БД)

| Папка / Файл | Роль у системі |
|:---|:---|
| [`Entities/Category.cs`](../StoreApp.DataAccess/Entities/Category.cs) | Сутність таблиці `Categories` (зв'язок 1-до-багатьох із `Product`). |
| [`Entities/Product.cs`](../StoreApp.DataAccess/Entities/Product.cs) | Сутність таблиці `Products` (артикул `Sku`, ціна, залишок, `ReorderLevel`). |
| [`Entities/CustomerOrder.cs`](../StoreApp.DataAccess/Entities/CustomerOrder.cs) | Сутність таблиці `CustomerOrders` (шапка замовлення, суми, знижка). |
| [`Entities/OrderLine.cs`](../StoreApp.DataAccess/Entities/OrderLine.cs) | Сутність таблиці `OrderLines` (окремий товар у чеку + ціна на момент покупки). |
| [`Context/StoreDbContext.cs`](../StoreApp.DataAccess/Context/StoreDbContext.cs) | Контекст EF Core: описує `DbSet<T>`, індекси, `HasPrecision` та зовнішні ключі (Fluent API). |
| [`Context/StoreDbContextFactory.cs`](../StoreApp.DataAccess/Context/StoreDbContextFactory.cs) | Фабрика для EF Core CLI (`dotnet ef migrations add`) — використовується лише на етапі розробки. |
| `Migrations/` | Згенеровані міграції EF Core (`InitialCreate` + `StoreDbContextModelSnapshot`). |
| [`Deployment/StoreDatabaseDeployment.cs`](../StoreApp.DataAccess/Deployment/StoreDatabaseDeployment.cs) | Розгортання БД при старті: перевірка нових міграцій, `MigrateAsync()`, опціональний reset. |
| [`Deployment/StoreDatabaseSeeder.cs`](../StoreApp.DataAccess/Deployment/StoreDatabaseSeeder.cs) | Ідемпотентне заповнення порожньої БД тестовими даними (3 категорії, 6 товарів, 1 замовлення). |
| [`Repositories/IProductRepository.cs`](../StoreApp.DataAccess/Repositories/IProductRepository.cs) | Контракт доступу до товарів. |
| [`Repositories/ProductRepository.cs`](../StoreApp.DataAccess/Repositories/ProductRepository.cs) | Реалізація на EF Core: `AsNoTracking()` для читання, `Include()` для категорій. |
| [`Repositories/IOrderRepository.cs`](../StoreApp.DataAccess/Repositories/IOrderRepository.cs) | Контракт доступу до замовлень. |
| [`Repositories/OrderRepository.cs`](../StoreApp.DataAccess/Repositories/OrderRepository.cs) | Транзакційне створення замовлення та списання залишків (`BeginTransactionAsync`). |

### Шар 2: `StoreApp.BusinessLogic` (Бізнес-правила та DTO)

| Папка / Файл | Роль у системі |
|:---|:---|
| [`Models/StoreSettings.cs`](../StoreApp.BusinessLogic/Models/StoreSettings.cs) | Типізовані налаштування з `appsettings.json` (`IOptions<StoreSettings>`) із DataAnnotations-валідацією. |
| [`Models/ProductDto.cs`](../StoreApp.BusinessLogic/Models/ProductDto.cs) | Плоска модель товару для UI з обчислюваними властивостями (`NeedsRestock`, `TotalInventoryValue`). |
| [`Models/OrderItemRequestDto.cs`](../StoreApp.BusinessLogic/Models/OrderItemRequestDto.cs) | Вхідний запит на позицію замовлення `(Sku, Quantity)`. |
| [`Models/OrderLineDto.cs`](../StoreApp.BusinessLogic/Models/OrderLineDto.cs) | Рядок квитанції для UI (`LineTotal`). |
| [`Models/OrderReceiptDto.cs`](../StoreApp.BusinessLogic/Models/OrderReceiptDto.cs) | Готова квитанція оформленого замовлення. |
| [`Models/CategoryAnalyticsDto.cs`](../StoreApp.BusinessLogic/Models/CategoryAnalyticsDto.cs) | Зведена статистика продажів і складських залишків за категорією. |
| [`Mapping/StoreMappingProfile.cs`](../StoreApp.BusinessLogic/Mapping/StoreMappingProfile.cs) | Профіль AutoMapper: перетворює сутності БД (`Product`, `CustomerOrder`, `OrderLine`) у DTO. |
| [`Services/CatalogService.cs`](../StoreApp.BusinessLogic/Services/CatalogService.cs) | Отримання каталогу DTO, пошук критичних залишків та автоматичне поповнення складу. |
| [`Services/OrderProcessingService.cs`](../StoreApp.BusinessLogic/Services/OrderProcessingService.cs) | Валідація замовлення, розрахунок VIP-знижки та виклик транзакції в `IOrderRepository`. |
| [`Services/AnalyticsService.cs`](../StoreApp.BusinessLogic/Services/AnalyticsService.cs) | Агрегація виторгу (з урахуванням знижок) та вартості залишків за категоріями. |

### Шар 3: `StoreApp.ConsoleUI` (Хост і Консольний UI)

| Папка / Файл | Роль у системі |
|:---|:---|
| [`Program.cs`](../StoreApp.ConsoleUI/Program.cs) | **Composition Root**: налаштовує Generic Host, DI, EF Core + SQL-логування, викликає розгортання БД і сценарій. |
| [`appsettings.json`](../StoreApp.ConsoleUI/appsettings.json) | Конфігурація: рівні логування, назва файлу БД, `EnableSqlLogging`, `ResetDatabaseOnStart`, параметри VIP-знижки. |
| [`UI/StoreConsoleDashboard.cs`](../StoreApp.ConsoleUI/UI/StoreConsoleDashboard.cs) | Координатор 4-крокового демонстраційного сценарію (викликає бізнес-сервіси). |
| [`UI/StoreConsoleRenderer.cs`](../StoreApp.ConsoleUI/UI/StoreConsoleRenderer.cs) | Чисті методи візуалізації Spectre.Console (банер, таблиця, квитанція, `BarChart`, `BreakdownChart`). |
| [`UI/SqlQueryConsoleLogger.cs`](../StoreApp.ConsoleUI/UI/SqlQueryConsoleLogger.cs) | Акуратний форматер виконаних SQL-запитів EF Core у консоль із префіксом `[SQL]`. |

---

## 3. Послідовність виконання: два різні сценарії

Студентам важливо розрізняти **звичайний запуск програми (runtime)** та **створення міграції (design-time)** — це дві окремі ланцюжки викликів.

### Сценарій А: Звичайний запуск програми (`F5` або `dotnet run`)

> [!NOTE]
> У цьому сценарії `StoreDbContextFactory` **не викликається**. Усі об'єкти створює DI-контейнер Generic Host.

```mermaid
sequenceDiagram
    participant Main as Program.Main
    participant Host as IHost (DI Container)
    participant Deploy as StoreDatabaseDeployment
    participant UI as StoreConsoleDashboard
    participant BLL as Business Services + AutoMapper
    participant DAL as Repositories + StoreDbContext
    participant DB as SQLite (.db)

    Main->>Host: 1. CreateApplicationBuilder + AddDbContext + AddScoped + Build()
    Main->>Host: 2. CreateAsyncScope()
    Main->>Deploy: 3. DeployAsync(dbContext, logger, resetDatabase)
    Deploy->>DB: MigrateAsync() (застосовує InitialCreate)
    Deploy->>DB: StoreDatabaseSeeder.SeedIfEmptyAsync()
    Main->>UI: 4. RunShowcaseScenarioAsync()
    UI->>BLL: Крок 1: GetCatalogAsync()
    BLL->>DAL: GetAllWithCategoryReadOnlyAsync()
    DAL->>DB: SQL SELECT ... INNER JOIN Categories
    UI->>BLL: Крок 2: ReplenishLowStockProductsAsync()
    BLL->>DAL: SaveChangesAsync() (SQL UPDATE StockQuantity)
    UI->>BLL: Крок 3: PlaceOrderAsync() (x2)
    BLL->>DAL: CreateOrderInTransactionAsync()
    DAL->>DB: BEGIN TRANSACTION -> UPDATE + INSERT -> COMMIT
    UI->>BLL: Крок 4: GetCategoryAnalyticsAsync()
    BLL->>DAL: SELECT Products + Orders
    Main->>Host: 5. host.StopAsync() + звільнення ресурсів
```

**Дерево викликів при звичайному запуску:**

```text
1. StoreApp.ConsoleUI/Program.cs -> Main()
   ├── Створює HostApplicationBuilder (підключає appsettings.json та ILogger)
   ├── Реєструє у DI-контейнері:
   │     • StoreSettings (із appsettings.json)
   │     • StoreDbContext (SQLite + SqlQueryConsoleLogger)
   │     • ProductRepository, OrderRepository                      (DataAccess)
   │     • AutoMapper, CatalogService, OrderProcessingService, AnalyticsService (BusinessLogic)
   │     • StoreConsoleDashboard                                   (ConsoleUI)
   └── Збирає та запускає IHost (builder.Build() -> host.StartAsync())

2. Створюється DI-скоуп (host.Services.CreateAsyncScope())
   └── Викликається StoreDatabaseDeployment.DeployAsync()
         ├── (якщо ResetDatabaseOnStart = true) -> EnsureDeletedAsync()
         ├── GetPendingMigrationsAsync() -> знаходить InitialCreate у папці Migrations/
         ├── context.Database.MigrateAsync() -> створює файл SQLite та таблиці за міграцією
         └── StoreDatabaseSeeder.SeedIfEmptyAsync() -> додає 3 категорії, 6 товарів, 1 замовлення

3. Викликається StoreConsoleDashboard.RunShowcaseScenarioAsync()
   ├── Крок 1: CatalogService.GetCatalogAsync()
   │          -> ProductRepository.GetAllWithCategoryReadOnlyAsync() -> SQL SELECT
   │          -> AutoMapper (Product -> ProductDto)
   │          -> StoreConsoleRenderer.RenderCatalogTable()
   │
   ├── Крок 2: CatalogService.ReplenishLowStockProductsAsync()
   │          -> ProductRepository (SQL SELECT + UPDATE StockQuantity)
   │
   ├── Крок 3: OrderProcessingService.PlaceOrderAsync() (x2 замовлення)
   │          -> OrderRepository.CreateOrderInTransactionAsync() (BEGIN TX -> UPDATE + INSERT -> COMMIT)
   │          -> AutoMapper (CustomerOrder -> OrderReceiptDto)
   │          -> StoreConsoleRenderer.RenderOrderReceipt()
   │
   └── Крок 4: AnalyticsService.GetCategoryAnalyticsAsync()
              -> ProductRepository + OrderRepository (SQL SELECT)
              -> StoreConsoleRenderer.RenderAnalyticsChart()

4. host.StopAsync() -> звільнення ресурсів (using IHost, await using scope)
```

> *(На кожному SQL-запиті у кроках 2 і 3 EF Core автоматично викликає `SqlQueryConsoleLogger.WriteExecutedCommand`, який друкує `[SQL]` у консоль.)*

---

### Сценарій Б: Створення нової міграції (`dotnet ef migrations add`)

> [!IMPORTANT]
> У цьому сценарії **`Program.cs` не запускається**. Інструмент `dotnet ef` працює безпосередньо з проєктом `StoreApp.DataAccess`.

1. Ви змінюєте модель сутності (наприклад, додаєте властивість `WarrantyMonths` у `Product.cs`).
2. Запускаєте у терміналі команду:
   ```powershell
   dotnet ef migrations add AddProductWarranty --project StoreApp.DataAccess
   ```
3. EF Core CLI через рефлексію знаходить у `StoreApp.DataAccess` клас [`StoreDbContextFactory`](../StoreApp.DataAccess/Context/StoreDbContextFactory.cs) (який реалізує `IDesignTimeDbContextFactory<StoreDbContext>`).
4. Викликає `CreateDbContext()`, порівнює поточну модель з `StoreDbContextModelSnapshot.cs` і створює новий файл міграції у папці `StoreApp.DataAccess/Migrations/`.
5. При наступному звичайному запуску програми `StoreDatabaseDeployment.DeployAsync()` автоматично виявить нову міграцію та виконає `ALTER TABLE` через `MigrateAsync()`.

---

## 4. Ключові інженерні рішення в проєкті

### 4.1. `MigrateAsync()` проти `EnsureCreatedAsync()`

| Метод | Як працює | Коли використовувати |
|:---|:---|:---|
| **`EnsureCreatedAsync()`** | Створює таблиці напряму з C#-класів, **без** таблиці `__EFMigrationsHistory`. | Лише для швидких юніт-тестів (InMemory / SQLite) або одноразових прототипів. |
| **`MigrateAsync()`** | Виконує файли з `Migrations/` послідовно та записує історію у `__EFMigrationsHistory`. | **Стандарт для реальних проєктів**: дозволяє безпечно еволюціонувати схему БД без втрати даних. |

### 4.2. Перегляд виконаних SQL-запитів у консолі

У [`Program.cs`](../StoreApp.ConsoleUI/Program.cs) під час реєстрації `StoreDbContext` перевіряється параметр `StoreSettings.EnableSqlLogging`:

```csharp
if (settings.EnableSqlLogging)
{
    dbOptions
        .LogTo(
            SqlQueryConsoleLogger.WriteExecutedCommand,
            [RelationalEventId.CommandExecuted],
            LogLevel.Information)
        .EnableSensitiveDataLogging(); // Тільки для навчання / Development!
}
```

* Фільтр `RelationalEventId.CommandExecuted` перехоплює **тільки** реально виконані SQL-команди (без технічного шуму EF Core).
* `EnableSensitiveDataLogging()` підставляє справжні значення параметрів (`@p0='MON-4K-27'`), щоб студенти бачили, які саме дані пішли в SQLite. У production цей метод вимикають з міркувань безпеки.

### 4.3. Антипатерн «Розумний UI» проти чистого 3-Tier

| Компонент | Шар | Що дозволено | Чого категорично НЕ повинно бути |
|:---|:---:|:---|:---|
| **`StoreDbContext` / `Repositories`** | DAL | Схема БД, Fluent API, LINQ/SQL, транзакції | `AnsiConsole.Write`, розрахунку VIP-знижок |
| **`CatalogService` / `OrderProcessingService`** | BLL | Валідація, знижки, мапінг Entity → DTO, `ILogger` | Прямого SQL, посилань на `Spectre.Console` |
| **`StoreConsoleDashboard` / `Renderer`** | UI | Сценарій екрана, таблиці, панелі, графіки | `new StoreDbContext()`, прямих запитів до таблиць БД |

---

## 5. Практичні експерименти для студентів

Спробуйте змінити лише файл [`appsettings.json`](../StoreApp.ConsoleUI/appsettings.json) (без перекомпіляції коду) і перезапустити `StoreApp.ConsoleUI`:

1. **Вимкніть SQL-лог:** встановіть `"EnableSqlLogging": false` — консоль покаже лише чистий інтерфейс `Spectre.Console`.
2. **Перевірте збереження даних між запусками:** встановіть `"ResetDatabaseOnStart": false` і запустіть програму двічі. На другому запуску `StoreDatabaseDeployment` повідомить, що міграція `InitialCreate` вже застосована, сидинг пропуститься, а замовлення та аналітика накопичуватимуться!
3. **Змініть бізнес-правило VIP-знижки:** змініть `"VipDiscountPercent": 20.0` або `"VipDiscountThreshold": 50000.0` — подивіться, як зміняться суми у чеках на Кроці 3.
4. **Додайте власну міграцію:** додайте поле в `Product.cs`, виконайте `dotnet ef migrations add ... --project StoreApp.DataAccess` і запустіть програму, спостерігаючи за `[SQL] ALTER TABLE` у консолі.
