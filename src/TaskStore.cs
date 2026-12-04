using System.Text.Json;

namespace StudyPlanner;

public sealed class TaskStore(string filePath)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public IReadOnlyList<StudyTask> Load()
    {
        string json;
        try
        {
            json = File.ReadAllText(filePath);
        }
        catch (FileNotFoundException)
        {
            return Array.Empty<StudyTask>();
        }
        catch (DirectoryNotFoundException)
        {
            return Array.Empty<StudyTask>();
        }

        try
        {
            var tasks = JsonSerializer.Deserialize<List<StudyTask>>(json, JsonOptions)
                ?? throw new InputException("Файл задач должен содержать JSON-массив, а не null.");
            // Проверяем данные до любых изменений: испорченный файл не перезаписывается.
            return new TaskPlanner(tasks).Tasks;
        }
        catch (JsonException)
        {
            throw new InputException("Файл задач повреждён: ожидается JSON-массив с полями Id, Title, DueDate и IsDone.");
        }
    }

    public void Save(IReadOnlyList<StudyTask> tasks)
    {
        var fullPath = Path.GetFullPath(filePath);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(tasks, JsonOptions));
            // Замена происходит только после успешной записи во временный файл рядом с основным.
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
