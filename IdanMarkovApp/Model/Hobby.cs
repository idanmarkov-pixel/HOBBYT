namespace IdanMarkovApp.Model
{
    public class Hobby
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ScheduleDays { get; set; } // comma-separated, e.g. "Mon,Wed,Fri"
        public string? ScheduleTime { get; set; } // "HH:mm"
        public int GoalDurationMinutes { get; set; } = 30;
        public string? CreatedDate { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsPublic { get; set; } = false;
        public string? CreatorName { get; set; }
        public string? CreatorId { get; set; }
        public int NotifyMinutesBefore { get; set; } = -1; // -1 = use global setting
        public string? Category { get; set; }
        public int AddCount { get; set; }   // how many users added this as a template
    }
}
