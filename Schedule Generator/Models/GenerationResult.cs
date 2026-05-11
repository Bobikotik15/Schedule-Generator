namespace Schedule_Generator .Models
{
    public class GenerationResult
    {
        public bool Success { get; set; }
        public int TotalTasks { get; set; }
        public int PlacedTasks { get; set; }
        public int NotPlacedTasks { get; set; }
        public string Message { get; set; }

        public GenerationResult ( )
        {
            Success = true;
            Message = string .Empty;
        }
    }
}
