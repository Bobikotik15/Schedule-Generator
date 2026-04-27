namespace Schedule_Generator .Models
{
    public class CurriculumPlanInfo
    {
        public int Id { get; set; }
        public int GroupId { get; set; }
        public string GroupName { get; set; }
        public string PlanName { get; set; }
        public string AcademicYear { get; set; }
        public string SourceFileName { get; set; }
        public string ImportedAt { get; set; }
        public bool IsSelected { get; set; }
    }
}