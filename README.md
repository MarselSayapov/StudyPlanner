# StudyPlanner

Консольный планировщик учебных задач на C# и .NET 8. Добавляет задачи со сроком, показывает список и отмечает выполненное. Хранит задачи в локальном JSON-файле.

## Запуск

Из корня репозитория с установленным .NET SDK 8:

```sh
dotnet run --project src -- help
dotnet run --project src -- add "Подготовить доклад" 2026-12-10
dotnet run --project src -- list
dotnet run --project src -- done 1
```

По умолчанию используется `data/tasks.json`. Чтобы выбрать другой путь, добавьте `--file <путь>` перед командой. Для сборки достаточно .NET SDK, сторонних пакетов NuGet нет.

## Проверки

```sh
dotnet restore tests/StudyPlanner.Tests.csproj
dotnet format whitespace src/StudyPlanner.csproj --verify-no-changes --no-restore
dotnet format whitespace tests/StudyPlanner.Tests.csproj --verify-no-changes --no-restore
dotnet run --project tests/StudyPlanner.Tests.csproj --configuration Release --no-restore
gitleaks git --redact --log-opts=HEAD
```

Исполняемый проект `tests` возвращает код `1`, если хотя бы одна проверка падает. [Workflow CI](.github/workflows/ci.yml) запускает эти проверки при отправке веток и в pull requests в `main`.
