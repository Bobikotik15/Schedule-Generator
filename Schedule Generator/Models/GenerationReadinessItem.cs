namespace Schedule_Generator .Models
{
    public class GenerationReadinessItem
    {
        public string GroupName { get; set; }
        public string CheckName { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public bool IsSuccess { get; set; }
        public bool IsWarning { get; set; }
    }
}
