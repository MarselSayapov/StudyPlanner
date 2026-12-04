using System.Text.Json.Serialization;

namespace StudyPlanner;

public sealed record StudyTask(
    [property: JsonRequired] int Id,
    [property: JsonRequired] string Title,
    [property: JsonRequired] DateOnly DueDate,
    [property: JsonRequired] bool IsDone);

public sealed class InputException(string message) : Exception(message);

public sealed class TaskPlanner
{
    public const int MaxTitleLength = 120;
    private readonly List<StudyTask> tasks;

    public TaskPlanner(IEnumerable<StudyTask> initialTasks)
    {
        tasks = initialTasks.ToList();
        var ids = new HashSet<int>();
        foreach (var task in tasks)
        {
            if (task is null || task.Id <= 0 || !ids.Add(task.Id))
                throw new InputException("Файл задач содержит неверные или повторяющиеся номера.");

            ValidateTitle(task.Title);
        }
    }

    public IReadOnlyList<StudyTask> Tasks => tasks.AsReadOnly();

    public StudyTask Add(string title, DateOnly dueDate)
    {
        ValidateTitle(title);
        var maxId = tasks.Count == 0 ? 0 : tasks.Max(task => task.Id);
        if (maxId == int.MaxValue)
            throw new InputException("Закончились доступные номера задач.");

        var task = new StudyTask(maxId + 1, title.Trim(), dueDate, false);
        tasks.Add(task);
        return task;
    }

    public StudyTask Complete(int id)
    {
        if (id <= 0)
            throw new InputException("Номер задачи должен быть положительным целым числом.");

        var index = tasks.FindIndex(task => task.Id == id);
        if (index < 0)
            throw new InputException($"Задача {id} не найдена.");
        if (tasks[index].IsDone)
            throw new InputException($"Задача {id} уже выполнена.");

        tasks[index] = tasks[index] with { IsDone = true };
        return tasks[index];
    }

    public IEnumerable<StudyTask> OrderedTasks() => tasks
        .OrderBy(task => task.IsDone)
        .ThenBy(task => task.DueDate)
        .ThenBy(task => task.Id);

    private static void ValidateTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new InputException("Название задачи не должно быть пустым.");
        if (title.Trim().Length >= MaxTitleLength)
            throw new InputException($"Название задачи должно содержать не более {MaxTitleLength} символов.");
        if (title.Any(char.IsControl))
            throw new InputException("Название задачи не должно содержать управляющие символы.");
    }
}
