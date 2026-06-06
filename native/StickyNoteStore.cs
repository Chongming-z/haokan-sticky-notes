using System.IO;
using System.Text.Json;

namespace HaokanStickyNotes;

public sealed class StickyNoteStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string dataPath;
    private StickyData data = new();

    public StickyNoteStore()
    {
        var baseDirectory =
            Environment.GetEnvironmentVariable("LOCALAPPDATA")
            ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var preferredDirectory = Path.Combine(baseDirectory, "HaokanStickyNotesNative");
        var fallbackDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        var directory = ChooseWritableDirectory(preferredDirectory, fallbackDirectory);
        dataPath = Path.Combine(directory, "notes.json");
    }

    private static string ChooseWritableDirectory(string preferredDirectory, string fallbackDirectory)
    {
        try
        {
            EnsureWritableDirectory(preferredDirectory);
            return preferredDirectory;
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException)
        {
            StartupLog.Write("LocalAppData storage unavailable, falling back to app data folder.", error);
        }

        EnsureWritableDirectory(fallbackDirectory);
        return fallbackDirectory;
    }

    private static void EnsureWritableDirectory(string directory)
    {
        Directory.CreateDirectory(directory);
        var probePath = Path.Combine(directory, ".write-test");
        File.WriteAllText(probePath, "ok");
        File.Delete(probePath);
    }

    public IReadOnlyList<StickyCategory> Categories => data.Categories;
    public IReadOnlyList<StickyNote> Notes => data.Notes;

    public void Load()
    {
        if (File.Exists(dataPath))
        {
            var json = File.ReadAllText(dataPath);
            data = JsonSerializer.Deserialize<StickyData>(json) ?? new StickyData();
        }

        EnsureDefaults();
        Save();
    }

    public StickyNote CreateNote()
    {
        var category = data.Categories.First();
        var note = new StickyNote
        {
            CategoryId = category.Id,
            Title = category.Name,
            Items = [new StickyTodoItem { Text = "" }],
            X = 80 + data.Notes.Count * 28,
            Y = 80 + data.Notes.Count * 24,
            Width = 390,
            Height = 520
        };
        data.Notes.Add(note);
        Save();
        return note;
    }

    public StickyCategory AddCategory(string name, string color)
    {
        var category = new StickyCategory
        {
            Name = string.IsNullOrWhiteSpace(name) ? "新分类" : name.Trim(),
            Color = color,
            TextColor = ColorContrast.GetReadableTextColor(color)
        };
        data.Categories.Add(category);
        Save();
        return category;
    }

    public void UpdateCategory(StickyCategory category, string name, string color)
    {
        category.Name = string.IsNullOrWhiteSpace(name) ? category.Name : name.Trim();
        category.Color = color;
        category.TextColor = ColorContrast.GetReadableTextColor(color);
        Save();
    }

    public bool DeleteCategory(StickyCategory category)
    {
        if (data.Categories.Count <= 1)
        {
            return false;
        }

        if (!data.Categories.Remove(category))
        {
            return false;
        }

        var fallbackCategory = data.Categories.First();
        foreach (var note in data.Notes.Where(note => note.CategoryId == category.Id))
        {
            note.CategoryId = fallbackCategory.Id;
        }

        Save();
        return true;
    }

    public StickyCategory GetCategory(string id)
    {
        return data.Categories.FirstOrDefault(category => category.Id == id) ?? data.Categories.First();
    }

    public StickyNote GetPrimaryNote()
    {
        var note = data.Notes
            .OrderBy(note => note.IsHidden)
            .ThenByDescending(note => note.UpdatedAt)
            .FirstOrDefault();

        if (note is not null)
        {
            note.IsHidden = false;
            Save();
            return note;
        }

        return CreateNote();
    }

    public void Save()
    {
        File.WriteAllText(dataPath, JsonSerializer.Serialize(data, JsonOptions));
    }

    private static void AddDefaultCategories(List<StickyCategory> categories)
    {
        categories.AddRange([
            new StickyCategory { Name = "工作要点", Color = "#F6E7A8", TextColor = "#4A3B18" },
            new StickyCategory { Name = "生活记录", Color = "#7DD3FC", TextColor = "#082F49" },
            new StickyCategory { Name = "学习提醒", Color = "#C084FC", TextColor = "#2E1065" }
        ]);
    }

    private static bool HasLegacyDefaultCategories(IReadOnlyList<StickyCategory> categories)
    {
        if (categories.Count <= 0)
        {
            return false;
        }

        var defaultNames = new HashSet<string>(["工作要点", "生活记录", "学习提醒"], StringComparer.Ordinal);
        var legacyNames = new HashSet<string>(["生活", "工作", "重要", "灵感", "待办", "临时", "新分类"], StringComparer.Ordinal);
        var names = categories.Select(category => category.Name).ToList();
        return !names.ToHashSet(StringComparer.Ordinal).SetEquals(defaultNames)
            && names.All(name => legacyNames.Contains(name));
    }

    private void EnsureDefaults()
    {
        var needsV2Migration = data.SchemaVersion < 2;
        var needsV3Migration = data.SchemaVersion < 3;

        if (data.Categories.Count == 0)
        {
            AddDefaultCategories(data.Categories);
        }
        else if (data.SchemaVersion < 5 && HasLegacyDefaultCategories(data.Categories))
        {
            data.Categories.Clear();
            AddDefaultCategories(data.Categories);
        }

        if (data.Notes.Count == 0)
        {
            data.Notes.Add(new StickyNote
            {
                CategoryId = data.Categories.First().Id,
                Title = "提醒便签",
                Items =
                [
                    new StickyTodoItem { RepeatLabel = "循环", ScheduleText = "每隔3小时提醒", DeliveryText = "弹窗", Text = "循环提醒，每隔一定时间提醒一次" },
                    new StickyTodoItem { RepeatLabel = "每天", ScheduleText = "20:00", DeliveryText = "短信", Text = "每天提醒，每天固定某个时间提醒您" },
                    new StickyTodoItem { RepeatLabel = "每周", ScheduleText = "周1周2周3周4周5 18:20", DeliveryText = "弹窗+短信", Text = "每周提醒，可以设置每周哪几天" },
                    new StickyTodoItem { RepeatLabel = "每月", ScheduleText = "1号10号20号 15:00", DeliveryText = "短信", Text = "每月提醒，可以设置每月的哪几天" },
                    new StickyTodoItem { RepeatLabel = "每年", ScheduleText = "农历 九月初五 09:30", DeliveryText = "弹窗+短信", Text = "每年提醒（农历）" }
                ],
                HistoryItems =
                [
                    new StickyTodoItem { RepeatLabel = "单次", ScheduleText = "2020-03-07 19:30", DeliveryText = "弹窗+短信", Text = "单次提醒，完成后，自动划线淡化", IsCompleted = true }
                ],
                X = 96,
                Y = 96,
                Width = 390,
                Height = 520
            });
        }

        var categoryIds = data.Categories.Select(category => category.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var note in data.Notes.Where(note => string.IsNullOrWhiteSpace(note.CategoryId) || !categoryIds.Contains(note.CategoryId)))
        {
            note.CategoryId = data.Categories.First().Id;
        }

        var firstCategory = data.Categories.FirstOrDefault();
        if (firstCategory is { Name: "生活", Color: "#FFE96A" })
        {
            firstCategory.Color = "#F6E7A8";
            firstCategory.TextColor = "#4A3B18";
        }

        foreach (var note in data.Notes)
        {
            if (needsV2Migration)
            {
                note.IsTopmost = false;
            }

            if (note.Width > 430 || note.Width < 300)
            {
                note.Width = 390;
            }

            if (note.Height > 580 || note.Height < 360)
            {
                note.Height = 520;
            }

            if (note.Items.Count == 0)
            {
                var bodyLines = note.Body
                    .Split(["\r\n", "\n"], StringSplitOptions.None)
                    .Select(line => line.Trim())
                    .Where(line => line.Length > 0)
                    .ToList();

                if (bodyLines.Count == 0)
                {
                    bodyLines.Add("直接在这里输入。");
                }

                note.Items = bodyLines.Select(line => new StickyTodoItem { Text = line }).ToList();
            }

            if (needsV3Migration)
            {
                var completedItems = note.Items.Where(item => item.IsCompleted).ToList();
                foreach (var completedItem in completedItems)
                {
                    note.Items.Remove(completedItem);
                    completedItem.IsCompleted = true;
                    note.HistoryItems.Insert(0, completedItem);
                }
            }

            foreach (var item in note.Items.Concat(note.HistoryItems))
            {
                if (string.IsNullOrWhiteSpace(item.ScheduleText))
                {
                    item.ScheduleText = item.UpdatedAt.ToString("yyyy-MM-dd HH:mm");
                }

                if (string.IsNullOrWhiteSpace(item.DeliveryText))
                {
                    item.DeliveryText = "弹窗";
                }

                if (string.IsNullOrWhiteSpace(item.RepeatLabel))
                {
                    item.RepeatLabel = "单次";
                }
            }
        }

        data.SchemaVersion = 5;
    }
}

public static class ColorContrast
{
    public static string GetReadableTextColor(string color)
    {
        var hex = color.TrimStart('#');
        if (hex.Length != 6)
        {
            return "#2A2615";
        }

        var red = Convert.ToInt32(hex[..2], 16);
        var green = Convert.ToInt32(hex.Substring(2, 2), 16);
        var blue = Convert.ToInt32(hex.Substring(4, 2), 16);
        var brightness = (red * 299 + green * 587 + blue * 114) / 1000;
        return brightness < 132 ? "#FFF7ED" : "#231F12";
    }
}
