namespace IdanMarkovApp.Model
{
    public class HobbySession
    {
        public string Id { get; set; } = string.Empty;
        public string HobbyId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty; // "yyyy-MM-dd"
        public int DurationMinutes { get; set; }
        public string? Notes { get; set; }
    }
}
