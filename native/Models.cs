namespace HaokanStickyNotes;

public sealed class StickyCategory
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "生活";
    public string Color { get; set; } = "#FFE96A";
    public string TextColor { get; set; } = "#2A2615";
}

public sealed class StickyNote
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string CategoryId { get; set; } = "";
    public string Title { get; set; } = "今天";
    public string Body { get; set; } = "";
    public List<StickyTodoItem> Items { get; set; } = [];
    public List<StickyTodoItem> HistoryItems { get; set; } = [];
    public double X { get; set; } = 80;
    public double Y { get; set; } = 80;
    public double Width { get; set; } = 320;
    public double Height { get; set; } = 360;
    public bool IsTopmost { get; set; }
    public bool IsHidden { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public sealed class StickyTodoItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string RepeatLabel { get; set; } = "单次";
    public string ScheduleText { get; set; } = "";
    public string DeliveryText { get; set; } = "弹窗";
    public string Text { get; set; } = "";
    public bool IsCompleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public sealed class StickyData
{
    public int SchemaVersion { get; set; }
    public List<StickyCategory> Categories { get; set; } = [];
    public List<StickyNote> Notes { get; set; } = [];
}
