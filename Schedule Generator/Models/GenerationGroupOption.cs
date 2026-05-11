namespace Schedule_Generator .Models
{
    public class GenerationGroupOption
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public int? Course { get; set; }

        public string DisplayName
        {
            get { return Name; }
        }
    }
}
