using Schedule_Generator .Core;

namespace Schedule_Generator .ViewModels
{
    public class PlannerViewModel : BaseViewModel
    {
        public string Title => "Планировщик";
        public string Description => "Просмотр и редактирование учебного расписания.";

        private string _selectedMode = "Группы";
        public string SelectedMode
        {
            get => _selectedMode;
            set => SetProperty(ref _selectedMode , value);
        }

        private bool _isEvenWeek = true;
        public bool IsEvenWeek
        {
            get => _isEvenWeek;
            set
            {
                if ( SetProperty(ref _isEvenWeek , value) )
                {
                    SelectedWeek = value ? "Чётная" : "Нечётная";
                }
            }
        }

        private string _selectedWeek = "Чётная";
        public string SelectedWeek
        {
            get => _selectedWeek;
            set => SetProperty(ref _selectedWeek , value);
        }
    }
}