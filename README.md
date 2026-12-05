# UniPortal — студенттер каталогы

**6-апта үй тапсырмасы:** веб қосымшада іздеу, пагинация және қауіпсіз файл жүктеу  
**Орындаған:** Аманғали Нұр-Мұхаммед, ИСК 241

ASP.NET Core 8 MVC қосымшасы: тіркелу және кіру (Identity), Admin/Student рөлдері, студенттер каталогы,
аты/тегі/мамандығы бойынша іздеу, әр бетте 5 жазбадан беттеу және профиль суретін жүктеу.

## Технологиялар

| | Нұсқа |
|---|---|
| .NET / ASP.NET Core MVC | 8.0 |
| ASP.NET Core Identity | 8.0.11 |
| Entity Framework Core (SQLite) | 8.0.11 |
| Дерекқор | SQLite (`uniportal.db`, миграциядан құрылады) |

## Іске қосу

```bash
git clone <репозиторий сілтемесі>
cd <репозиторий>

dotnet restore
dotnet tool install --global dotnet-ef --version 8.0.11   # бір рет

# Admin деректері кодта жоқ — user-secrets арқылы беріледі
dotnet user-secrets set "Seed:AdminEmail" "<admin email>"
dotnet user-secrets set "Seed:AdminPassword" "<құпиясөз: 8+ таңба, бас әріп, сан>"

# Миграцияларды қолдану (Development-та іске қосқанда автоматты да қолданылады)
dotnet ef database update

dotnet run
```

Қосымша `http://localhost:5155` адресінде ашылады. Алғаш іске қосылғанда Admin/Student рөлдері,
Admin пайдаланушы және 12 тестілік студент қосылады (каталогта 3 бет).
Тіркелген әр жаңа пайдаланушы серверде автоматты түрде **Student** рөлін алады.

## Миграциялар

```bash
dotnet ef migrations list
dotnet ef database update
```

Миграция файлдары `Migrations/` бумасында.

## 6-аптада не жасалды

| Талап | Шешім | Файл |
|---|---|---|
| Модельді кеңейту | `Student.ProfileImagePath` (nullable) және іздеуге арналған `SearchKey` | `Domain/Student.cs` |
| Іздеу | Бір `q` параметрі; `Trim()`; аты + тегі + мамандығы бойынша; бос болса — бәрі | `Controllers/StudentsController.cs` |
| Пагинация | `OrderBy(LastName).ThenBy(Id)` → `Skip` → `Take(5)`; бет 1-ден кем емес, соңғыдан аспайды | `Infrastructure/PagedResult.cs` |
| Параметрді сақтау | Беттеу сілтемелерінде `asp-route-q` | `Views/Shared/_Pager.cshtml` |
| Форма | `enctype="multipart/form-data"`, `accept="image/jpeg,image/png"` | `Views/Students/Form.cshtml` |
| Файлды тексеру | ≤ 2 МБ, .jpg/.jpeg/.png, MIME түрі, файл басындағы байттар | `Infrastructure/AvatarStore.cs` |
| Сақтау | `Directory.CreateDirectory`, `Guid` атау, дерекқорда салыстырмалы жол | `Infrastructure/AvatarStore.cs` |
| Қауіпсіз беру | Суреттер `App_Data/uploads/avatars` бумасында (wwwroot-тан тыс), `/media/avatars` арқылы тек сурет түрлері беріледі, қалғаны 404 | `Program.cs` |
| Көрсету | Сурет бар болса — сурет, жоқ болса — бас әріптер | `Views/Shared/_AvatarBadge.cshtml` |

Қате файл жіберілсе, хабар `ModelState`-ке қосылады, форма қайта көрсетіледі және студент сақталмайды.

## Тестілеу

Тесттер Playwright арқылы автоматты орындалады: `tests/screenshots.mjs`.
Нәтижелер — [`tests/results.md`](tests/results.md), скриншоттар — `screenshots/`.

| Скриншот | Не көрсетеді |
|---|---|
| `screenshots/01-izdeu.png` | Мамандық бойынша іздеу |
| `screenshots/02-bos-natizhe.png` | Бос нәтиже |
| `screenshots/03-bet-1.png` | Іздеу шартымен 1-бет |
| `screenshots/04-bet-2.png` | 2-бет, іздеу шарты сақталған |
| `screenshots/05-durys-suret.png` | Дұрыс сурет жүктелген профиль |
| `screenshots/06-kate-keneitim.png` | Рұқсат етілмеген кеңейтім |
| `screenshots/07-olshem-shegi.png` | 2 МБ шегінен асқан файл |

## Кездескен мәселе және шешімі

**Мәселе:** пагинацияда алдымен тек `Skip().Take()` болды. EF Core журналда «Skip/Take without OrderBy» ескертуін берді,
ал жазба өзгерген соң бір студент екі бетте көрінді.

**Шешімі:** тұрақты сұрыптау — `OrderBy(s => s.LastName).ThenBy(s => s.Id)` (тегі бірдей болса Id шешеді).
`ToPagedAsync` тек `IOrderedQueryable` қабылдайды, сондықтан OrderBy-сыз шақыру енді компиляцияланбайды.
