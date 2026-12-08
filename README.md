# CrossApp
Наскрізний проєкт з крос-платформного програмування.

Предметна область: Склад. Сутності: Product, StockBatch, Warehouse, Movement. 

Призначення: облік залишків товарів по партіях.
## Запуск
dotnet build

dotnet run --project src/Cli
## Середовище
.NET SDK 10.0, Mac OS X arm64 

## Додаткові завдання 

### Лаб1
1. ### Розміри self-contained збірок
    osx-arm64: 83M

    win-x64: 77M

2. 
    ### Запуск для виводу в json-форматі 
    dotnet run --project src/Cli -- --json 

### Лаб 2

## Запуск

dotnet build


dotnet run --project src/Cli



dotnet publish src/Cli -c Release -r osx-arm64 --self-contained true

dotnet publish src/Cli -c Release -r osx-arm64 --self-contained false

dotnet publish src/Cli -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true

dotnet publish src/Cli -c Release -r osx-arm64 --self-contained true -p:PublishTrimmed=true

```
└── CrossApp
    ├── CrossApp.slnx
    ├── README.md
    └── src
        ├── Cli
        │   ├── Cli.csproj
        │   └── Program.cs
        └── Core
            ├── Core.csproj
            ├── Domain
            ├── Dto
            ├── EnvironmentInfo.cs
            └── Storage
```

| RID       | Режим               | Розмір | Потрібен Runtime | Кількість файлів |
| --------- | ------------------- | ------ | ---------------- | ---------------- |
| osx-arm64 | self-contained      | 83 Mb  | ні               | 193              |
| osx-arm64 | framework-dependent | 172 Kb | так              | 7                |
| osx-arm64 | PublishSingleFile   | 76 Mb  | ні               | 3                |
| osx-arm64 | PublishTrimmed      | 20 Mb  | ні               | 31               |

### Лаб 3

## Запуск

dotnet run --project src/Cli -f net10.0

dotnet run --project src/Cli -f net10.0 -- data/sample.csv

dotnet run --project src/Cli -f net10.0 -- data/sample.json

dotnet run --project src/Cli -f net10.0 -- --catalog data/catalog.csv

## Формат файлу data/sample.csv

- Роздільник: `;` (константа `Separator` у `ProductCsvImporter`)
- Колонки: `id;sku;name;unit;quantity`
- Заголовок у першому рядку необов'язковий
- Кодування: UTF-8
- Рядки 12-14 пошкоджені навмисно (тестові дані): мало колонок, нечислова кількість, порожній SKU

## Додаткові завдання

1. `data/sample.json` – JSON-імпортер `ProductJsonImporter`, Cli обирає імпортер за розширенням файлу.
2. `data/catalog.csv` – різнорідні рядки: `P;id;sku;name;unit;quantity` – товари, `W;id;name;city` – склади.
3. Статистика імпорту одним рядком: усього / прийнято / пропущено / % помилок.

### Лаб 4

Доменна модель: сутності, інваріанти, інкапсуляція.

## Запуск

dotnet run --project src/Cli -f net10.0 -- --domain

dotnet run --project src/Cli -f net10.0 -- --domain-import data/domain.json

dotnet run --project src/Cli -f net10.0 -- --warehouse

dotnet run --project src/Cli -f net10.0 -- --movement

Інші режими: `--env` / `--json` (лаб 1-2), `--catalog [файл]` і `[файл.csv|файл.json]` (лаб 3).

```
src/Core/
├── Dto/                     ProductDto, WarehouseDto, ImportResult – формат даних
├── Domain/
│   ├── Product.cs           товар із залишком: Create, RegisterArrival, Issue, ToDto/FromDto
│   ├── Warehouse.cs         склад із місткістю
│   └── Movement.cs          накладна: MovementStatus, MovementLine, переходи станів
├── Import/
│   └── ProductDomainImporter.cs   ImportResult<ProductDto> -> ImportResult<Product>
└── Services/
    └── StockService.cs      правило, що охоплює Product + Warehouse
```

## Сутності

- `Product` – товар із залишком. Залишок у приватному полі `_quantity`, змінюється лише через `RegisterArrival` і `Issue`.
- `Warehouse` – склад з місткістю `Capacity` (максимальна сумарна кількість одиниць).
- `Movement` – накладна приходу/видачі з рядками `MovementLine(Product, Amount)` і станом `MovementStatus`.
- `StockService` – знає, який товар на якому складі, і перевіряє місткість.

## Інваріанти

| Правило | Тип винятку | Де перевіряється |
| --- | --- | --- |
| Id товару не порожній | ArgumentException | `Product.Create` |
| SKU не порожній (зберігається у верхньому регістрі) | ArgumentException | `Product.Create` |
| Назва та одиниця виміру не порожні | ArgumentException | `Product.Create` |
| Початковий залишок не від'ємний | ArgumentOutOfRangeException | `Product.Create` |
| Кількість приходу / видачі > 0 | ArgumentOutOfRangeException | `Product.RegisterArrival`, `Product.Issue` |
| Не можна видати більше, ніж є на залишку | DomainException | `Product.Issue` |
| `FromDto` проходить ті самі перевірки | як у `Create` | `Product.FromDto` -> `Create` |
| Id і назва складу не порожні, місткість > 0 | ArgumentException / ArgumentOutOfRangeException | `Warehouse.Create` |
| Сумарний залишок на складі ≤ місткості складу | DomainException | `StockService.Place`, `StockService.RegisterArrival` |
| Товар розміщено лише на одному складі | DomainException | `StockService.Place` |
| Прихід через сервіс лише для розміщеного товару | DomainException | `StockService.RegisterArrival` |
| Номер накладної не порожній | ArgumentException | `Movement.Create` |
| Кількість у рядку > 0, товар у накладній не повторюється | ArgumentOutOfRangeException / DomainException | `Movement.AddLine` |
| Рядки додаються лише в стані Draft | DomainException | `Movement.AddLine` |
| Порожню накладну провести не можна | DomainException | `Movement.Post` |
| Дозволені лише переходи Draft->Posted, Draft->Cancelled, Posted->Cancelled | DomainException | `Movement.CanTransition` (switch expression) |
| Проведення «все або нічого»: перевитрата за будь-яким рядком блокує всю накладну | DomainException | `Movement.Post` / `Movement.Cancel` |

Перевірка: у `src/Core/Domain` і `src/Core/Services` немає `Console.` і `File.`; `product.Quantity = -5` не компілюється (CS0200).

## Додаткові завдання

1. `ProductDomainImporter.Convert` – бере `ImportResult<ProductDto>` і повертає `ImportResult<Product>`: сутності + рядки, що не пройшли інваріанти (`--domain-import`, дані `data/domain.json`).
2. Інваріант двох сутностей: «сумарний залишок товарів на складі не перевищує місткість складу» (`StockService`, `--warehouse`). Ні `Product`, ні `Warehouse` окремо не мають даних для перевірки: товар не знає про інші товари складу, склад не зберігає залишки. Тому правило винесено в сервіс, який бачить обидві сутності; на тижні 5 він отримуватиме їх зі сховищ.
3. `enum MovementStatus { Draft, Posted, Cancelled }` і таблиця допустимих переходів через switch expression по кортежу `(from, to)` у `Movement.CanTransition` (`--movement`). Скасування проведеної накладної повертає залишки назад.

### Лаб 5: сервісний шар, два сховища, ручний DI

- Інтерфейс сховища: `ICatalogStore` (`src/Core/Abstraction`): `GetAll`, `GetById`, `Add`, `Update`, `Delete`.
- Реалізації: `InMemoryCatalogStore` (словник у пам'яті, стартові дані з `SampleData`) і `FileCatalogStore` (JSON-файл `data/catalog.json` поруч зі зібраною програмою, кеш + запис після кожної зміни).
- Сервіс: `CatalogService` (`Add`, `Receive`, `Issue`, `All`, `Find`), отримує `ICatalogStore` через конструктор.
- Composition root: `src/Cli/Program.cs` (`RunService`) + `src/Cli/StoreFactory.cs`.
- Додатково: декоратор `CachingCatalogStore` (`--cache`), пошук `CatalogService.Search(Func<Product, bool>)`, фабрика `StoreFactory.Create(args)`.

```
dotnet run --project src/Cli --framework net10.0            # InMemoryCatalogStore
dotnet run --project src/Cli --framework net10.0 -- --file  # FileCatalogStore
dotnet run --project src/Cli --framework net10.0 -- --cache --file  # FileCatalogStore у декораторі-кеші
dotnet run --project src/Cli --framework net10.0 -- --import # імпорт з лаби 3
```

### Лаб 6: доменні події, делегати Action/Func, лямбди

- Подія: `CatalogService.Changed` типу `EventHandler<CatalogChangedEventArgs>`; піднімається приватним `OnChanged` лише після успішної зміни стану (`Add`, `Receive`, `Issue`, `Remove`).
- Дані події: `src/Core/Events/CatalogChangeKind.cs` (`Added`, `Received`, `Issued`, `Removed`) і `CatalogChangedEventArgs.cs` (`Id`, `Kind`, `Delta`, `QuantityAfter`, `At`).
- Підписники в `src/Cli/Program.cs` (`RunEvents`): локальна функція `OnCatalogChanged` (консоль + `logs/app.log`) і лямбда-лічильник із замиканням над `changes`; показано `-=` і невдалу відписку «новою» лямбдою.
- Журнал: `Path.Combine(AppContext.BaseDirectory, "logs", "app.log")` → `src/Cli/bin/Debug/net10.0/logs/app.log`, каталог створюється кодом.
- `Func<Product, bool>`: `CatalogService.FindAll` (у лаб 5 — `Search`).
- Core не пише в консоль і у файл журналу (`grep -rn "Console\|logs" src/Core --include="*.cs"` — порожньо).
- Додатково: `INotificationSink` (Core) + `ConsoleSink`, `FileSink`, `CompositeSink` (`src/Cli/Notifications`), передаються в `CatalogService` через конструктор (`--sinks`); `Action<string> onSkipped` в `ProductCsvImporter.Load` / `ProductJsonImporter.Load` для звіту про пропущені рядки.

```
dotnet run --project src/Cli -f net10.0                    # події (за замовчуванням), InMemory
dotnet run --project src/Cli -f net10.0 -- --events --file # події, FileCatalogStore
dotnet run --project src/Cli -f net10.0 -- --sinks         # INotificationSink замість події
dotnet run --project src/Cli -f net10.0 -- data/sample.csv # імпорт з Action<string>
dotnet run --project src/Cli -f net10.0 -- --service       # сценарій лаб 5
```

### Лаб 7: звіти через LINQ

- DTO: `src/Core/Reports/StockLine.cs`, `GroupSummary.cs`, `ProductActivity.cs` (record).
- Запити: `src/Core/Reports/ReportService.cs` — приймають `IEnumerable<Product>`, повертають `IReadOnlyList<DTO>`; у `Program.cs` немає жодного `Where`/`GroupBy`, лише вибір підкоманди і вивід.
- `SampleData` розширено до 20 записів: 6 одиниць виміру, 7 позицій із залишком < 10.

| Метод | Питання | Оператори |
| --- | --- | --- |
| `LowStock(source, threshold)` | яких товарів менше за поріг? | Where, OrderBy, ThenBy, Select, ToList |
| `TopByQuantity(source, n)` | які n позицій мають найбільший залишок? | TopBy (OrderByDescending, ThenBy, Take), Select |
| `ByUnit(source)` | скільки позицій і одиниць у кожній одиниці виміру? | GroupBy, Count, Sum, Select, OrderByDescending |
| `Totals(source)` | скільки всього, середній і максимальний залишок? | ToList, Count, Sum, Average, Max |
| `LowStockDeferred(source, threshold)` | демо відкладеного виконання | Where, Select (без ToList) |
| `Activity` / `MostActive` | скільки операцій було по кожному товару? | GroupJoin, Count, Sum, TopBy |

```
dotnet run --project src/Cli -f net10.0 -- report-top       # топ-5 за залишком
dotnet run --project src/Cli -f net10.0 -- report-low       # дефіцит < 10
dotnet run --project src/Cli -f net10.0 -- report-groups    # групи за одиницею
dotnet run --project src/Cli -f net10.0 -- report-sum       # агрегати
dotnet run --project src/Cli -f net10.0 -- report-deferred  # демо відкладеного виконання
dotnet run --project src/Cli -f net10.0 -- report-empty     # звіти на порожньому джерелі
dotnet run --project src/Cli -f net10.0 -- report-query     # дод. 3: синтаксис запитів
dotnet run --project src/Cli -f net10.0 -- report-join      # дод. 1: GroupJoin товарів і журналу подій
dotnet run --project src/Cli -f net10.0 -- report-bench     # дод. 4: Stopwatch на 100 000 записів
dotnet run --project src/Cli -f net10.0 -- report-top --file  # прапорець не стає назвою звіту
```

**Коли виконується запит.** `ReportService.LowStockDeferred` лише будує ланцюжок `Where(...).Select(...)` і повертає його, не перебираючи джерело. Запит виконується щоразу, коли результат перебирають: у `foreach`, `Count()`, `ToList()`. У демо `report-deferred` перший `query.Count()` проходить список із 20 товарів і дає 7; після `source.Add(Скоба, 3)` другий `query.Count()` проходить той самий, уже змінений список ще раз і дає 8. `query.ToList()` фіксує результат: після `source.Clear()` `query.Count()` = 0, а `snapshot.Count` лишається 8. Решта методів `ReportService` закінчуються `ToList()`, тому звіт виконується один раз у момент виклику, і повторне читання результату в Cli запит не перезапускає.

**Синтаксис запитів vs синтаксис методів** (`ByUnitQuery` vs `ByUnit`, `report-query` перевіряє, що результати однакові):

```csharp
// методи
source.GroupBy(p => p.Unit, StringComparer.OrdinalIgnoreCase)
      .Select(g => new GroupSummary(g.Key, g.Count(), g.Sum(p => p.Quantity)))
      .OrderByDescending(s => s.TotalQuantity).ThenBy(s => s.Key, StringComparer.Ordinal)
// запит
from product in source
group product by product.Unit into g
let total = g.Sum(p => p.Quantity)
orderby total descending, g.Key
select new GroupSummary(g.Key, g.Count(), total)
```

Для групування синтаксис запитів читається природніше: `group ... by ... into g` і `let` дають ім'я проміжному значенню (сума рахується один раз і використовується і в `orderby`, і в `select`). Але в ньому не можна передати `StringComparer` у `group by` і `orderby` (без `IgnoreCase` "шт" і "ШТ" стали б різними групами), а `Take`, `Count`, `ToList` однаково доводиться дописувати методами. Тому в основних звітах лишено ланцюжок методів: він читається зліва направо і дає повний контроль над порівнянням рядків.

**Додатково:** метод-розширення `TopBy<T>(this IEnumerable<T>, Func<T,int>, int, Func<T,string>)` у `src/Core/Reports/EnumerableExtensions.cs` використовується у `TopByQuantity` і `MostActive`. Бенчмарк `report-bench` (100 000 записів, медіана з 20 прогонів): `LowStock` без проміжного `ToList` ≈ 0,57 мс / 156 КБ, з `ToList` після кожного кроку ≈ 0,68 мс / 969 КБ — час майже той самий, але пам'яті в 6 разів більше через повні проміжні списки.

### Лаб 8: async/await, скасування, доменні винятки, unit-тести Core

- `src/Core/DomainException.cs` — порушення бізнес-правила (видача понад залишок, немає товару, кількість у постачанні = 0, заборонений перехід накладної). Замінив `InvalidOperationException` у `Product`, `Movement`, `CatalogService`, `StockService`. Перевірки аргументів лишились `ArgumentException` / `ArgumentOutOfRangeException`.
- `src/Core/StorageException.cs` — технічна помилка формату (зіпсований JSON), початковий `JsonException` у `InnerException`.
- `src/Core/Abstraction/ICatalogImporter.cs` — `Task<IReadOnlyList<Product>> LoadAsync(string path, CancellationToken ct)`.
- `src/Core/Storage/JsonCatalogImporter.cs` — `FileStream(useAsync: true)` + `JsonSerializer.DeserializeAsync`, `ct.ThrowIfCancellationRequested()` у циклі, поганий запис → `DomainException("Запис N: ...")`.
- `CatalogService.ImportAsync(importer, path, ct, progress)` — ідемпотентний (наявні id пропускаються), подія `Changed` на кожен доданий запис.
- Cli: `--import-async` — top-level `await`, Ctrl+C через `Console.CancelKeyPress`, окремі `catch` для скасування / таймауту / доменної / файлової помилки.
- Тести: `tests/Core.Tests` (xUnit, посилається лише на Core) — 15 методів / 20 запусків.
- Дані: `data/supplies.json` (17 постачань), `data/supplies-bad.json` (запис 3 з кількістю 0), `data/supplies-broken.json` (кількість — рядок, не JSON-число).

**Запуск тестів**

```
dotnet test
dotnet test --logger "console;verbosity=normal"     # список тестів
dotnet test --collect:"XPlat Code Coverage"          # покриття (дод. 4)
```

**Імпорт і перевірка скасування**

```
dotnet run --project src/Cli -f net10.0 -- --import-async                            # Імпортовано записів: 17
dotnet run --project src/Cli -f net10.0 -- --import-async data/supplies-bad.json     # Дані відхилено: Запис 3 ...
dotnet run --project src/Cli -f net10.0 -- --import-async data/supplies-broken.json  # Помилка файлу: ... не є коректним JSON
dotnet run --project src/Cli -f net10.0 -- --import-async --file                     # другий запуск — 0 (ідемпотентність)

dotnet run --project src/Cli -f net10.0 -- --gen-big 500000                          # data/big.json, ~66 МБ (у .gitignore)
dotnet run --project src/Cli -f net10.0 -- --import-async data/big.json              # натиснути Ctrl+C → Імпорт скасовано.
dotnet run --project src/Cli -f net10.0 -- --import-async data/big.json --cancel-after 200   # cts.CancelAfter → Імпорт скасовано.
dotnet run --project src/Cli -f net10.0 -- --import-async data/big.json --timeout 200        # дод. 2: Таймаут: ...
dotnet run --project src/Cli -f net10.0 -- --import-async data/big.json --stream --cancel-after 200  # дод. 1
```

**Додатково:** потоковий імпорт `JsonCatalogImporter.StreamAsync` (`IAsyncEnumerable<Product>`, `[EnumeratorCancellation]`) + `CatalogService.ImportStreamAsync` (`--stream`); зв'язані токени `CreateLinkedTokenSource(ct, timeout)` у перевантаженні `ImportAsync(..., TimeSpan timeout, ...)` — таймаут стає `TimeoutException`, скасування користувачем лишається `OperationCanceledException`; `IProgress<int>` + `ConsoleProgress` у Cli; покриття — 26,5 % рядків Core загалом, `CatalogService` 73 %, `JsonCatalogImporter` 49 %.

Самоперевірка: `grep -rnE '\.Result\b|\.Wait\(\)|async void' src tests` — порожньо; тести не читають `data/`; єдиний тест із диском пише в `Path.GetTempPath()` і видаляє файл у `finally`.

### Лаб 9: шляхи, JSON, конфігурація, secrets

- `src/Core/Configuration/AppOptions.cs` — `AppOptions` (`EnvironmentName`, `Storage`, `Logging`, `Warehouse`), `StorageOptions.ResolveFullPath(baseDir)` через `Path.Combine` + `Path.GetFullPath`, каталог створюється автоматично.
- `src/Core/Storage/CatalogJsonFile.cs` — спільний формат JSON (camelCase, кирилиця без `\uXXXX`), атомарний запис `.tmp` + `File.Move`, зіпсований файл → `StorageException` з номером рядка / запису.
- `FileCatalogStore` — шлях приходить із конфігурації, читання/запис через `CatalogJsonFile`; `ICatalogStore` лишився синхронним.
- `src/Cli/AppConfig.cs` — `ConfigurationBuilder` з `AppContext.BaseDirectory`; `config.Get<AppOptions>()`; `CROSSAPP_DATA_PATH`; secret `config["Integration:ApiKey"]` (друкується лише довжина).
- `src/Cli/AppLog.cs` — консольний журнал із рівнем `Logging:MinimumLevel`.
- Пакети `Microsoft.Extensions.Configuration.*` 10.x — лише в `src/Cli`, Core про них не знає.

**Профілі** (обирається змінною `CROSSAPP_ENVIRONMENT`, за замовчуванням `Development`)

| Профіль | Файл | Лог | Де дані |
|---|---|---|---|
| Development | `appsettings.Development.json` | `Debug` | `<bin>/data/items.json` (поруч зі збіркою) |
| Production | `appsettings.Production.json` | `Warning` | `LocalApplicationData/CrossApp/items.json` (macOS: `~/Library/Application Support`, Windows: `%LOCALAPPDATA%`, Linux: `~/.local/share`) |

**Порядок джерел** (пізніше перекриває раніше): `appsettings.json` → `appsettings.{Environment}.json` → user-secrets → змінні `CROSSAPP_*` → `--Ключ=значення` → окремо `CROSSAPP_DATA_PATH` (перекриває `Storage:DataPath`).

**Ключі**

| Ключ | За замовчуванням | Змінна середовища | Призначення |
|---|---|---|---|
| `EnvironmentName` | `Development` | `CROSSAPP_EnvironmentName` | назва профілю (для виводу) |
| `Logging:MinimumLevel` | `Information` | `CROSSAPP_Logging__MinimumLevel` | `Debug` / `Information` / `Warning` / `Error` |
| `Storage:Root` | `App` | `CROSSAPP_Storage__Root` | `App` = `AppContext.BaseDirectory`, `LocalAppData` = системний каталог даних |
| `Storage:DataPath` | `data` | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` | відносний (від Root) або абсолютний каталог |
| `Storage:FileName` | `items.json` | `CROSSAPP_Storage__FileName` | ім'я файлу каталогу |
| `Warehouse:DefaultUnit` | `шт` | `CROSSAPP_Warehouse__DefaultUnit` | одиниця для порожнього `unit` під час імпорту |
| `Integration:ApiKey` | — (secret) | `CROSSAPP_Integration__ApiKey` | лише user-secrets / env, **не** в appsettings |

**Secret**

```
dotnet user-secrets init --project src/Cli                                  # уже зроблено: UserSecretsId у Cli.csproj
dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli
dotnet user-secrets list --project src/Cli
```

Файл: macOS / Linux `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`, Windows `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json` — поза репозиторієм.

**Запуск**

```
dotnet run --project src/Cli -f net10.0 -- config                    # ефективна конфігурація
dotnet run --project src/Cli -f net10.0 -- export                    # 20 товарів → data/items.json
dotnet run --project src/Cli -f net10.0 -- export --out copy.json    # у інший файл поруч
dotnet run --project src/Cli -f net10.0 -- import                    # прочитати власний файл даних
dotnet run --project src/Cli -f net10.0 -- import data/items-import.json   # додати 3 товари (порожній unit → шт)
dotnet run --project src/Cli -f net10.0 -- import data/items-broken.json   # [err] ... пошкоджено, рядок 3
dotnet run --project src/Cli -f net10.0 -- export --Storage:DataPath=tmp   # перевизначення аргументом
cd src/Cli && dotnet run -f net10.0 -- export                         # той самий файл, що й з кореня
```

bash / zsh:

```
CROSSAPP_DATA_PATH=/tmp/crossapp-data dotnet run --project src/Cli -f net10.0 -- export
CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli -f net10.0 -- config
CROSSAPP_Integration__ApiKey=from-env dotnet run --project src/Cli -f net10.0 -- export
export CROSSAPP_Storage__FileName=stock.json   # до кінця сесії терміналу
```

PowerShell:

```
$env:CROSSAPP_DATA_PATH = "C:\Users\st\data"; dotnet run --project src/Cli -f net10.0 -- export
$env:CROSSAPP_ENVIRONMENT = "Production"
$env:CROSSAPP_Integration__ApiKey = "from-env"
Remove-Item Env:CROSSAPP_DATA_PATH
```

Самоперевірка: `git grep -nF 'C:\' -- src` і `git grep local-dev-key` — порожньо; видалений `bin/.../data` створюється заново; `git status` після `user-secrets set` чистий; тести — 21 метод / 26 запусків.



План демонстрації
1. Запустити тести
   dotnet test tests/Core.Tests
2. Показати асинхронний імпорт і передачу CancellationToken
   У Program.cs показати створення токена та передачу в ImportAsync; у CatalogService.cs — передачу в LoadAsync; у JsonCatalogImporter.cs — useAsync: true, await і ThrowIfCancellationRequested().
3. Продемонструвати скасування
   dotnet run --project src/Cli -- --import-async data/big.json --cancel-after 1
4. Продемонструвати файл із некоректними даними
   dotnet run --project src/Cli -- --import-async data/supplies-bad.json
5. Показати тест події
   У tests/Core.Tests/CatalogServiceTests.cs знайти Add_RaisesChangedExactlyOnce. Тест перевіряє, що Changed спрацювала рівно один раз, використовуючи сховище в пам’яті.
Додаткові завдання
1. Згенерувати великий файл для демонстрацій
   dotnet run --project src/Cli -- --gen-big 500000
2. Показати потоковий імпорт
   dotnet run --project src/Cli -- --import-async data/big.json --stream
3. Показати таймаут імпорту
   dotnet run --project src/Cli -- --import-async data/big.json --timeout 1
4. Показати прогрес імпорту
   dotnet run --project src/Cli -- --import-async data/supplies.json


План демонстрації (лаб 9)
1. appsettings.json і таблиця ключів у README
   Відкрити src/Cli/appsettings.json, appsettings.Development.json, appsettings.Production.json — секретів немає.
   Показати в README розділ «Лаб 9»: таблиця ключів і порядок джерел.
   dotnet run --project src/Cli -f net10.0 -- config
2. Запуск з кореня solution і з src/Cli — шлях до даних однаковий
   dotnet run --project src/Cli -f net10.0 -- export
   cd src/Cli && dotnet run -f net10.0 -- export && cd ../..
   У src/Core/Configuration/AppOptions.cs показати ResolveFullPath (Path.Combine + Path.GetFullPath), у src/Cli/AppConfig.cs — SetBasePath(AppContext.BaseDirectory).
3. Змінити CROSSAPP_DATA_PATH, зробити експорт, відкрити новий файл
   CROSSAPP_DATA_PATH=/tmp/crossapp-data dotnet run --project src/Cli -f net10.0 -- export
   cat /tmp/crossapp-data/items.json
   (PowerShell: $env:CROSSAPP_DATA_PATH = "C:\Users\st\data")
4. Атомарний запис і секрет
   У src/Core/Storage/CatalogJsonFile.cs показати Write: запис у .tmp, потім File.Move(tmp, path, overwrite: true).
   dotnet user-secrets list --project src/Cli
   git grep local-dev-key        (порожньо)
   git status                    (чисто)
   ls ~/.microsoft/usersecrets/001cda05-a646-4b0a-9cd8-858e192bbf9f/
Додатково
1. Профіль Production: лог Warning, дані в системному каталозі користувача
   CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli -f net10.0 -- config
2. Секрет зі змінної середовища перекриває user-secrets
   CROSSAPP_Integration__ApiKey=from-env dotnet run --project src/Cli -f net10.0 -- export
3. Перевизначення аргументом командного рядка
   dotnet run --project src/Cli -f net10.0 -- export --Storage:DataPath=tmp
4. Імпорт: порожній unit отримує Warehouse:DefaultUnit, зіпсований JSON дає зрозуміле повідомлення
   dotnet run --project src/Cli -f net10.0 -- import data/items-import.json
   dotnet run --project src/Cli -f net10.0 -- import data/items-broken.json
5. Видалений data/ створюється заново
   rm -rf src/Cli/bin/Debug/net10.0/data && dotnet run --project src/Cli -f net10.0 -- export
6. Тести
   dotnet test

### Лаб 10: Minimal API, CRUD над Core, валідація, OpenAPI (Scalar)

Друга точка входу `src/Api` поруч із `src/Cli`; обидві використовують той самий `Core`, Core не залежить від ASP.NET Core.

- `src/Api/Program.cs` — `AddOpenApi`, `AddProblemDetails`, `AddExceptionHandler<ApiExceptionHandler>`, `AddSingleton<ICatalogStore>` (InMemory з `SampleData`), `UseExceptionHandler` + `UseStatusCodePages`, OpenAPI і Scalar лише в Development.
- `src/Api/Contracts/` — `ProductDto` (вихідний), `SaveProductRequest` (вхідний, `TryValidate`), `StockChangeRequest`.
- `src/Api/Endpoints/ProductEndpoints.cs` — `MapGroup("/api/products")`, `TypedResults` + `Results<...>`, сховище — параметр делегата з DI.
- `src/Api/Errors/ApiExceptionHandler.cs` — кривий JSON → 400, `DomainException` → 409; інше → 500 без stack trace.
- `src/Core/Storage/InMemoryCatalogStore.cs` — тепер потокобезпечний (`lock`), бо в Api це Singleton.
- `tests/Api.Tests` — інтеграційні тести на `WebApplicationFactory<Program>`.

**Порт:** `5080` (зафіксовано в `src/Api/Properties/launchSettings.json`, профіль `http`).

```bash
dotnet run --project src/Api                                  # Development, http://localhost:5080
dotnet run --project src/Api --urls http://localhost:5080     # те саме, порт явно
ASPNETCORE_ENVIRONMENT=Production dotnet run --project src/Api --no-launch-profile --urls http://localhost:5080
```

- Scalar UI: http://localhost:5080/scalar/v1 (лише Development)
- OpenAPI документ: http://localhost:5080/openapi/v1.json (лише Development)
- Запити для IDE: `src/Api/Api.http`

**Маршрути**

| Метод | Шлях | Тіло | Відповіді |
|---|---|---|---|
| GET | `/api/products` | — | 200 `ProductDto[]` |
| GET | `/api/products/{id}` | — | 200 `ProductDto`, 404 |
| POST | `/api/products` | `SaveProductRequest` | 201 + `Location`, 400 |
| PUT | `/api/products/{id}` | `SaveProductRequest` | 200 `ProductDto`, 400, 404 |
| DELETE | `/api/products/{id}` | — | 204, 404 |
| GET | `/api/products/low-stock?threshold=5` | — | 200 `ProductDto[]`, 400 |
| POST | `/api/products/{id}/receive` | `{ "amount": 5 }` | 200, 400, 404 |
| POST | `/api/products/{id}/issue` | `{ "amount": 5 }` | 200, 400, 404, 409 |
| GET | `/health` | — | 200 `{ "status": "ok" }` |

**Приклади curl**

```bash
# створити → 201 Created, Location: /api/products/<id>
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Цемент М400","unit":"мішок","quantity":40}'

curl -i http://localhost:5080/api/products/<id>                       # 200
curl -i -X PUT http://localhost:5080/api/products/<id> -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Цемент М500","unit":"мішок","quantity":35}'   # 200
curl -i -X DELETE http://localhost:5080/api/products/<id>             # 204
curl -i http://localhost:5080/api/products/<id>                       # 404

# валідація → 400 з errors.Sku / errors.Unit / errors.Quantity
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"","name":"X","unit":"","quantity":-1}'

# доменне правило → 409 Conflict
curl -i -X POST http://localhost:5080/api/products/P-001/issue -H "Content-Type: application/json" -d '{"amount":1000}'

curl -s "http://localhost:5080/api/products/low-stock?threshold=5"
```

Без `-H "Content-Type: application/json"` сервер відповідає 415. Тести: `dotnet test` (Core.Tests 26 + Api.Tests 11).

План демонстрації (лаб 10)
1. `dotnet run --project src/Api`, відкрити http://localhost:5080/scalar/v1 — видно всі маршрути.
2. POST нового запису (Scalar «Test Request» або `Api.http` → create), скопіювати `id`, GET за id → 200.
3. PUT з правильними даними → 200; PUT з `"name":""` → 400 з `errors.Name`.
4. DELETE → 204, GET того ж id → 404.
5. У `src/Api/Program.cs` показати `AddSingleton<ICatalogStore>` і `UseExceptionHandler`.
Додатково
1. `"quantity":"abc"` і порожнє тіло → 400, а не 500; у відповіді немає `Exception`.
2. `POST /api/products/P-001/issue {"amount":1000}` → 409 (DomainException).
3. `dotnet test tests/Api.Tests` — POST 201 → GET за Location 200.

### Лаб 11: EF Core + SQLite, міграції, зв'язок 1:N

Сховище в пам'яті замінено на SQLite через EF Core. Маршрути, DTO і JSON не змінились — змінилась лише реєстрація `ICatalogStore` у `src/Api/Program.cs`.

Напрямок залежностей: `Core` ← `Infrastructure` ← `Api`. У `src/Core/Core.csproj` немає жодного пакета EF Core.

- `src/Infrastructure/Persistence/ProductRow.cs`, `BatchRow.cs` — моделі зберігання (не доменні сутності), `ProductRow 1:N BatchRow`.
- `src/Infrastructure/Persistence/AppDbContext.cs` — Fluent API: string-ключ, `IsRequired`, `HasMaxLength`, унікальний індекс `Sku`, FK `Batches.ProductId` з `DeleteBehavior.Cascade`.
- `src/Infrastructure/EfCatalogStore.cs` — `ICatalogStore` над EF: `ProductRow → Product` лише через `Product.Create`; читання з `AsNoTracking`, запис — `SaveChanges`; повторний артикул (`UNIQUE constraint failed`) → `DomainException` → 409.
- `src/Infrastructure/EfReceiptLog.cs` + `Core.Abstraction.IReceiptLog` — `POST /api/products/{id}/receive` пише партію в `Batches` (аудит надходжень). PUT партій не створює.
- `src/Infrastructure/Migrations/` — міграція `InitialCreate` і знімок моделі (у git).
- `src/Api/Program.cs` — `AddDbContext<AppDbContext>` (Scoped) + `AddScoped<ICatalogStore, EfCatalogStore>`; у Development на старті `Database.Migrate()` і seed із `SampleData`, якщо БД порожня.

**Конфігурація**

| Ключ | Де | Значення за замовчуванням |
|---|---|---|
| `ConnectionStrings:AppDb` | `src/Api/appsettings.json`, змінна `ConnectionStrings__AppDb` | `Data Source=data/app.db` |
| `Database:SeedSampleData` | `appsettings.Development.json` = `true`, `appsettings.json` = `false` | заповнити порожню БД 20 товарами |

Відносний шлях рахується від `ContentRootPath` (каталог `src/Api`), тому файл БД — `src/Api/data/app.db` незалежно від того, з якого каталогу запущено `dotnet run` чи `dotnet ef`. Каталог `data/` створюється кодом. `*.db`, `*.db-shm`, `*.db-wal` — у `.gitignore`.

**Команди міграцій** (один раз: `dotnet tool install --global dotnet-ef --version "10.*"`)

```bash
dotnet ef migrations add <Назва> --project src/Infrastructure --startup-project src/Api   # нова міграція
dotnet ef database update        --project src/Infrastructure --startup-project src/Api   # застосувати
dotnet ef migrations list        --project src/Infrastructure --startup-project src/Api
dotnet ef migrations script      --project src/Infrastructure --startup-project src/Api   # SQL для Production
sqlite3 src/Api/data/app.db ".tables"      # Batches  Products  __EFMigrationsHistory  __EFMigrationsLock
```

**Як скинути БД**

```bash
dotnet ef database drop -f --project src/Infrastructure --startup-project src/Api   # або: rm src/Api/data/app.db*
dotnet ef database update --project src/Infrastructure --startup-project src/Api    # схема відтворюється з міграцій
```

**Перевірка збереження між запусками**

```bash
dotnet run --project src/Api
curl -s -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Цемент М400","unit":"мішок","quantity":40}'
# Ctrl+C, знову dotnet run --project src/Api
curl -s http://localhost:5080/api/products        # запис A-100 на місці
curl -s -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Дубль","unit":"шт","quantity":1}'   # 409, а не 500
sqlite3 src/Api/data/app.db "select * from Products where Sku='A-100'"
```

Тести: `dotnet test` (Core.Tests 26 + Api.Tests 14). Кожен тест Api працює з власним тимчасовим файлом SQLite; є тести на збереження після «перезапуску», 409 на дубль артикула, запис партії і каскадне видалення.

### Лаб 12: Blazor-клієнт `src/Web` до власного Api

Другий клієнт того самого Api (перший — Cli/Scalar/curl). Web знає лише базову адресу Api, маршрути `/api/products` і формат JSON. Посилань на `Core`, `Infrastructure` чи `Api` і рядка підключення до БД у `src/Web` немає.

**Режим: Blazor Web App, Interactive Server** (`dotnet new blazor --interactivity Server --all-interactive`, режим задано глобально в `Components/App.razor`: `<Routes @rendermode="InteractiveServer" />`).
C#-код компонентів виконується на сервері Web (порт 5090). Браузер отримує HTML і далі обмінюється з сервером Web подіями та різницею DOM через SignalR (WebSocket). Запити до Api робить сервер Web через `HttpClient` — це server-to-server виклик, браузер його не бачить, тому CORS для нього не потрібен.

- `src/Web/Contracts/ProductModel.cs` — модель форми/рядка з DataAnnotations (лише для зручності; остаточна перевірка — в Api).
- `src/Web/Contracts/ApiResult.cs` — `ApiResult(Ok, Message, Errors)`, `ProblemResponse` (тіло 400/409).
- `src/Web/Services/ProductsApiClient.cs` — типізований клієнт: `ListAsync`, `FindAsync` (404 → `null`), `CreateAsync` (POST), `UpdateAsync` (PUT), `DeleteAsync`; 400 → помилки по полях, 409 → загальне повідомлення, `HttpRequestException` → «Api недоступний».
- `src/Web/Components/Pages/Products.razor` — `/products`: таблиця, «Завантаження…», «Записів ще немає.», підсвітка залишку < `Ui:LowStockThreshold`, видалення з підтвердженням без перезавантаження сторінки.
- `src/Web/Components/Pages/ProductEdit.razor` — `/products/new` (POST) і `/products/{Id}` (PUT): `EditForm` + `DataAnnotationsValidator`; серверні помилки 400 через `ValidationMessageStore` біля полів. Прапорець «Перевіряти у браузері» вимикає клієнтську перевірку, щоб показати помилки саме від сервера.
- `src/Api/Program.cs` — CORS-політика `web` з origin `Cors:WebOrigin`, `app.UseCors("web")` до `MapProducts()`.
- `tests/Web.Tests` — тести `ProductsApiClient` на фейковому `HttpMessageHandler`; `tests/Api.Tests` — тест CORS.

**Конфігурація**

| Проєкт | Ключ | Значення | Змінна середовища |
|---|---|---|---|
| Web | `Api:BaseUrl` | `http://localhost:5080` | `Api__BaseUrl` |
| Web | `Ui:LowStockThreshold` | `5` | `Ui__LowStockThreshold` |
| Api | `Cors:WebOrigin` | `http://localhost:5090` | `Cors__WebOrigin` |

**Запуск (два процеси)**

```bash
# Термінал 1 — Api (порт 5080)
dotnet run --project src/Api --urls http://localhost:5080
# Термінал 2 — Web (порт 5090)
dotnet run --project src/Web --urls http://localhost:5090
# перевірка контракту перед UI
curl -s http://localhost:5080/api/products
```

Відкрити http://localhost:5090/products. Порожній список для демонстрації: `rm src/Api/data/app.db*` і запуск Api з `Database__SeedSampleData=false`.

| Сторінка | Маршрут UI | Виклик Api | Код відповіді |
|---|---|---|---|
| Список | `/products` | `GET /api/products` | 200 |
| Створення | `/products/new` → «Зберегти» | `POST /api/products` | 201; 400 (поля); 409 (дубль артикула) |
| Редагування (завантаження) | `/products/{id}` | `GET /api/products/{id}` | 200; 404 → «не знайдено» |
| Редагування (збереження) | `/products/{id}` → «Зберегти» | `PUT /api/products/{id}` | 200; 400; 404 |
| Видалення | `/products` → «Видалити» → «Так» | `DELETE /api/products/{id}` | 204; 404 |
| Будь-яка | — | Api зупинено | «Api недоступний. Перевірте, чи запущено src/Api.» |

**Навіщо CORS.** Браузер блокує читання відповіді, якщо сторінка з origin `http://localhost:5090` (або будь-якого іншого) робить `fetch` на `http://localhost:5080`, а Api не повернув `Access-Control-Allow-Origin` з цим origin. У режимі Interactive Server запит робить сервер Web, тому CORS не задіяний; у Blazor WebAssembly чи JS-клієнті без політики була б помилка «blocked by CORS policy». Scalar працює без CORS, бо відкривається з того самого origin, що й Api (`localhost:5080`).

![Список товарів](docs/lab12-products.jpg)

Тести: `dotnet test` (Core.Tests 26 + Api.Tests 16 + Web.Tests 5).
