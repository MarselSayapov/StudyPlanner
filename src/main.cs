using System.Globalization;

namespace StudyPlanner;

public static class Program
{
    private const string Help = """
        Планировщик учебных задач
        Использование: [--file <путь>] <команда>
          add "Название" ГГГГ-ММ-ДД  — добавить задачу
          list                      — показать задачи
          done <номер>              — отметить задачу выполненной
          help                      — показать справку
        Файл по умолчанию: data/tasks.json (относительно текущей папки).
        """;

    public static int Main(string[] args) => Run(args, Console.Out, Console.Error);

    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            var filePath = "data/tasks.json";
            if (args.Length > 0 && args[0] == "--file")
            {
                if (args.Length < 3 || string.IsNullOrWhiteSpace(args[1]))
                    throw new InputException("После --file укажите путь к файлу и команду.");
                filePath = args[1];
                args = args[2..];
            }

            if (args.Length == 0 || (args.Length == 1 && args[0] is "help" or "--help"))
            {
                output.WriteLine(Help);
                return 0;
            }

            var store = new TaskStore(filePath);
            switch (args[0])
            {
                case "add" when args.Length == 3:
                    {
                        if (!DateOnly.TryParseExact(args[2], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                DateTimeStyles.None, out var dueDate))
                            throw new InputException("Дата должна существовать и иметь формат ГГГГ-ММ-ДД.");

                        var planner = new TaskPlanner(store.Load());
                        var task = planner.Add(args[1], dueDate);
                        store.Save(planner.Tasks);
                        output.WriteLine($"Добавлена задача {task.Id}: {task.Title} (срок: {FormatDate(task.DueDate)}).");
                        break;
                    }
                case "list" when args.Length == 1:
                    {
                        var planner = new TaskPlanner(store.Load());
                        if (planner.Tasks.Count == 0)
                            output.WriteLine("Задач пока нет.");
                        foreach (var task in planner.OrderedTasks())
                            output.WriteLine($"{task.Id} | [{(task.IsDone ? "x" : " ")}] | {FormatDate(task.DueDate)} | {task.Title}");
                        break;
                    }
                case "done" when args.Length == 2:
                    {
                        if (!int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id <= 0)
                            throw new InputException("Номер задачи должен быть положительным целым числом.");

                        var planner = new TaskPlanner(store.Load());
                        var task = planner.Complete(id);
                        store.Save(planner.Tasks);
                        output.WriteLine($"Задача {task.Id} выполнена: {task.Title}.");
                        break;
                    }
                case "add" or "list" or "done" or "help" or "--help":
                    throw new InputException("Неверные аргументы команды. Используйте help для справки.");
                default:
                    throw new InputException($"Неизвестная команда «{args[0]}». Используйте help для справки.");
            }
            return 0;
        }
        catch (InputException exception)
        {
            error.WriteLine($"Ошибка: {exception.Message}");
            return 1;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                         or ArgumentException or NotSupportedException)
        {
            error.WriteLine("Ошибка: не удалось прочитать или сохранить файл задач. Проверьте путь и права доступа.");
            return 1;
        }
    }

    private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
