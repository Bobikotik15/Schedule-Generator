using Schedule_Generator .Core;

namespace Schedule_Generator .Models
{
    public class SelectableGenerationGroup : BaseViewModel
    {
        private bool _isSelected;
        public int Id { get; set; }
        public string Name { get; set; }
        public int? Course { get; set; }

        public bool IsSelected
        {
            get { return _isSelected; }
            set { SetProperty(ref _isSelected , value); }
        }

        public string CourseText
        {
            get { return Course .HasValue ? Course .Value + " курс" : "Курс не указан"; }
        }
    }
}
