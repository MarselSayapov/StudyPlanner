using System.Globalization;
using StudyPlanner;
using PlannerProgram = StudyPlanner.Program;

var tests = new (string Name, Action Run)[]
{
    ("Добавление: номер, обрезка пробелов и статус", AddTask),
    ("Длина названия: 120 символов разрешены", TitleBoundary),
    ("Сортировка: невыполненные, срок, номер", TaskOrdering),
    ("Выполнение существующей задачи", CompleteTask),
    ("Повторное выполнение отклоняется", CompleteTwice),
    ("Неверные названия отклоняются", InvalidTitles),
    ("Несуществующий номер отклоняется", MissingTask),
    ("Неверные и повторяющиеся номера в файле отклоняются", InvalidStoredIds),
    ("Переполнение номера не меняет задачи", IdOverflow),
    ("Первый запуск: list не создаёт файл", EmptyList),
    ("Справка не читает файл", Help),
    ("CLI: add, list, done сохраняют данные между запусками", FullScenario),
    ("CLI: неверные даты не меняют файл", InvalidDates),
    ("CLI: високосная дата принимается", LeapDate),
    ("CLI: неверные команды и аргументы отклоняются", InvalidCommands),
    ("CLI: неверное название не меняет файл", InvalidTitleDoesNotWrite),
    ("CLI: неизвестный и повторный done не меняют файл", InvalidCompletionDoesNotWrite),
    ("Повреждённые данные не перезаписываются", CorruptedData),
    ("Ошибка пути возвращает понятное сообщение", InvalidFilePath),
    ("Дата не зависит от региональных настроек", CultureIndependentDate),
    ("После сохранения нет временных файлов", NoTemporaryFiles)
};

var failures = 0;
foreach (var test in tests)
{
    try
    {
        test.Run();
        Console.WriteLine($"PASS: {test.Name}");
    }
    catch (Exception exception)
    {
        failures++;
        Console.Error.WriteLine($"FAIL: {test.Name}: {exception.Message}");
    }
}
Console.WriteLine($"Проверок: {tests.Length}; успешно: {tests.Length - failures}; ошибок: {failures}.");
return failures == 0 ? 0 : 1;

static DateOnly Due() => new(2026, 11, 12);
static TaskPlanner EmptyPlanner() => new(Array.Empty<StudyTask>());

static void AddTask()
{
    var planner = EmptyPlanner();
    var task = planner.Add("  Сдать p1  ", Due());
    Equal(new StudyTask(1, "Сдать p1", Due(), false), task);
    Equal(2, planner.Add("Сдать p2", Due()).Id);
    Equal(2, planner.Tasks.Count);
}

static void TitleBoundary()
{
    var title = new string('я', 120);
    Equal(title, EmptyPlanner().Add(title, Due()).Title);
}

static void TaskOrdering()
{
    var planner = new TaskPlanner(new[]
    {
        new StudyTask(4, "Готово", Due().AddDays(-3), true),
        new StudyTask(3, "Позже", Due().AddDays(1), false),
        new StudyTask(2, "Второй", Due(), false),
        new StudyTask(1, "Первый", Due(), false)
    });
    Equal("1,2,3,4", string.Join(',', planner.OrderedTasks().Select(task => task.Id)));
    Equal(5, planner.Add("Новый", Due()).Id);
}

static void CompleteTask()
{
    var planner = EmptyPlanner();
    planner.Add("Сдать p1", Due());
    Equal(true, planner.Complete(1).IsDone);
    Equal(true, planner.Tasks.Single().IsDone);
}

static void CompleteTwice()
{
    var planner = EmptyPlanner();
    planner.Add("Сдать p1", Due());
    planner.Complete(1);
    ThrowsInput(() => planner.Complete(1));
}

static void InvalidTitles()
{
    foreach (var title in new[] { "", "   ", "\t", "Первая\nвторая", "Название\0", new string('а', 121) })
    {
        var planner = EmptyPlanner();
        ThrowsInput(() => planner.Add(title, Due()));
        Equal(0, planner.Tasks.Count);
    }
}

static void MissingTask()
{
    var planner = EmptyPlanner();
    foreach (var id in new[] { 1, 0, -1 })
        ThrowsInput(() => planner.Complete(id));
}

static void InvalidStoredIds()
{
    ThrowsInput(() => new TaskPlanner(new[] { new StudyTask(0, "Неверно", Due(), false) }));
    ThrowsInput(() => new TaskPlanner(new[] { new StudyTask(-1, "Неверно", Due(), false) }));
    var task = new StudyTask(1, "Повтор", Due(), false);
    ThrowsInput(() => new TaskPlanner(new[] { task, task }));
}

static void IdOverflow()
{
    var planner = new TaskPlanner(new[] { new StudyTask(int.MaxValue, "Последний", Due(), false) });
    ThrowsInput(() => planner.Add("Не поместится", Due()));
    Equal(1, planner.Tasks.Count);
}

static void EmptyList()
{
    using var data = new TestData();
    var result = Run(data.Path, "list");
    Success(result);
    Equal("Задач пока нет.", result.Output.Trim());
    Equal(false, File.Exists(data.Path));
    Equal(false, Directory.Exists(System.IO.Path.GetDirectoryName(data.Path)));
}

static void Help()
{
    using var data = new TestData();
    File.WriteAllText(System.IO.Path.Combine(data.Directory, "broken.json"), "broken");
    var result = Run(System.IO.Path.Combine(data.Directory, "broken.json"), "help");
    Success(result);
    Contains(result.Output, "add");
    using var output = new StringWriter();
    using var error = new StringWriter();
    Equal(0, PlannerProgram.Run(Array.Empty<string>(), output, error));
    Contains(output.ToString(), "Планировщик");
    Equal("", error.ToString());
}

static void FullScenario()
{
    using var data = new TestData();
    var added = Run(data.Path, "add", "Сдать p1", "2026-11-12");
    Success(added);
    Equal("Добавлена задача 1: Сдать p1 (срок: 2026-11-12).", added.Output.Trim());
    Success(Run(data.Path, "add", "Подготовить доклад", "2026-11-10"));
    var listed = Run(data.Path, "list");
    Success(listed);
    Equal($"2 | [ ] | 2026-11-10 | Подготовить доклад{Environment.NewLine}1 | [ ] | 2026-11-12 | Сдать p1", listed.Output.Trim());
    var completed = Run(data.Path, "done", "2");
    Success(completed);
    Equal("Задача 2 выполнена: Подготовить доклад.", completed.Output.Trim());
    var tasks = new TaskStore(data.Path).Load();
    Equal(2, tasks.Count);
    Equal(true, tasks.Single(task => task.Id == 2).IsDone);
    Equal(false, tasks.Single(task => task.Id == 1).IsDone);
    Contains(Run(data.Path, "list").Output, "2 | [x] | 2026-11-10 | Подготовить доклад");
}

static void InvalidDates()
{
    using var data = new TestData();
    foreach (var date in new[] { "2026-02-30", "2026-02-29", "12.11.2026", "2026-1-2", "2026-11-12 extra", "" })
    {
        var result = Run(data.Path, "add", "Сдать p1", date);
        Failure(result, "Дата должна существовать");
        Equal(false, File.Exists(data.Path));
    }
    Success(Run(data.Path, "add", "Сдать p1", "2026-11-12"));
    var before = File.ReadAllText(data.Path);
    Failure(Run(data.Path, "add", "Сдать p2", "2026-02-30"), "Дата должна существовать");
    Equal(before, File.ReadAllText(data.Path));
}

static void LeapDate()
{
    using var data = new TestData();
    Success(Run(data.Path, "add", "Високосная дата", "2028-02-29"));
    Equal(new DateOnly(2028, 2, 29), new TaskStore(data.Path).Load().Single().DueDate);
}

static void InvalidCommands()
{
    using var data = new TestData();
    var commands = new[]
    {
        new[] { "unknown" }, new[] { "add" }, new[] { "add", "Задача" },
        new[] { "list", "extra" }, new[] { "done" }, new[] { "done", "abc" },
        new[] { "done", "0" }, new[] { "done", "-1" }, new[] { "done", "2147483648" },
        new[] { "help", "extra" }
    };
    foreach (var command in commands)
        Failure(Run(data.Path, command), "Ошибка:");
    using var output = new StringWriter();
    using var error = new StringWriter();
    Equal(1, PlannerProgram.Run(new[] { "--file" }, output, error));
    Contains(error.ToString(), "После --file");
    Equal(false, File.Exists(data.Path));
}

static void InvalidTitleDoesNotWrite()
{
    using var data = new TestData();
    Failure(Run(data.Path, "add", "   ", "2026-11-12"), "Название задачи");
    Equal(false, File.Exists(data.Path));
    Success(Run(data.Path, "add", "Сдать p1", "2026-11-12"));
    var before = File.ReadAllText(data.Path);
    Failure(Run(data.Path, "add", new string('я', 121), "2026-11-12"), "не более 120");
    Equal(before, File.ReadAllText(data.Path));
}

static void InvalidCompletionDoesNotWrite()
{
    using var data = new TestData();
    Success(Run(data.Path, "add", "Сдать p1", "2026-11-12"));
    var before = File.ReadAllText(data.Path);
    Failure(Run(data.Path, "done", "99"), "Задача 99 не найдена");
    Equal(before, File.ReadAllText(data.Path));
    Success(Run(data.Path, "done", "1"));
    before = File.ReadAllText(data.Path);
    Failure(Run(data.Path, "done", "1"), "уже выполнена");
    Equal(before, File.ReadAllText(data.Path));
}

static void CorruptedData()
{
    using var data = new TestData();
    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(data.Path)!);
    var samples = new[]
    {
        "broken JSON", "", "null", "{}", "[null]", "[{}]",
        "[{\"Id\":1,\"Title\":\"Задача\",\"DueDate\":\"2026-02-30\",\"IsDone\":false}]",
        "[{\"Id\":1,\"Title\":\"\",\"DueDate\":\"2026-11-12\",\"IsDone\":false}]",
        "[{\"Id\":1,\"Title\":null,\"DueDate\":\"2026-11-12\",\"IsDone\":false}]",
        "[{\"Id\":1,\"Title\":\"Задача\",\"DueDate\":\"2026-11-12\"}]",
        "[{\"Id\":1,\"Title\":\"A\",\"DueDate\":\"2026-11-12\",\"IsDone\":false},{\"Id\":1,\"Title\":\"B\",\"DueDate\":\"2026-11-12\",\"IsDone\":true}]"
    };
    foreach (var sample in samples)
    {
        File.WriteAllText(data.Path, sample);
        Failure(Run(data.Path, "list"), "Ошибка:");
        Failure(Run(data.Path, "add", "Новая задача", "2026-11-12"), "Ошибка:");
        Equal(sample, File.ReadAllText(data.Path));
    }
}

static void InvalidFilePath()
{
    using var data = new TestData();
    Failure(Run(data.Directory, "list"), "Проверьте путь и права доступа");
    var blocker = System.IO.Path.Combine(data.Directory, "file.txt");
    File.WriteAllText(blocker, "Не папка");
    Failure(Run(System.IO.Path.Combine(blocker, "tasks.json"), "add", "Сдать p1", "2026-11-12"), "Проверьте путь и права доступа");
    Equal("Не папка", File.ReadAllText(blocker));
}

static void CultureIndependentDate()
{
    using var data = new TestData();
    var original = CultureInfo.CurrentCulture;
    try
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
        var result = Run(data.Path, "add", "Сдать p1", "2026-11-12");
        Success(result);
        Contains(result.Output, "2026-11-12");
        Contains(Run(data.Path, "list").Output, "2026-11-12");
    }
    finally
    {
        CultureInfo.CurrentCulture = original;
    }
}

static void NoTemporaryFiles()
{
    using var data = new TestData();
    Success(Run(data.Path, "add", "Сдать p1", "2026-11-12"));
    Success(Run(data.Path, "done", "1"));
    Equal(1, Directory.GetFiles(data.Directory, "*", SearchOption.AllDirectories).Length);
}

static (int Code, string Output, string Error) Run(string path, params string[] command)
{
    using var output = new StringWriter();
    using var error = new StringWriter();
    var args = new[] { "--file", path }.Concat(command).ToArray();
    var code = PlannerProgram.Run(args, output, error);
    return (code, output.ToString(), error.ToString());
}

static void Success((int Code, string Output, string Error) result)
{
    Equal(0, result.Code);
    Equal("", result.Error);
}

static void Failure((int Code, string Output, string Error) result, string message)
{
    Equal(1, result.Code);
    Equal("", result.Output);
    Contains(result.Error, message);
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"Ожидалось «{expected}», получено «{actual}».");
}

static void Contains(string text, string expected)
{
    if (!text.Contains(expected, StringComparison.Ordinal))
        throw new Exception($"В «{text}» нет «{expected}».");
}

static void ThrowsInput(Action action)
{
    try { action(); }
    catch (InputException) { return; }
    throw new Exception("Ожидалась ошибка входных данных.");
}

sealed class TestData : IDisposable
{
    public string Directory { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"study-planner-{Guid.NewGuid():N}");
    public string Path => System.IO.Path.Combine(Directory, "nested", "tasks.json");

    public TestData() => System.IO.Directory.CreateDirectory(Directory);
    public void Dispose() => System.IO.Directory.Delete(Directory, recursive: true);
}
