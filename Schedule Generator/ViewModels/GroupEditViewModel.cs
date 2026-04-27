using Schedule_Generator .Core;
using Schedule_Generator .Models;
using System .Windows;

namespace Schedule_Generator .ViewModels
{
    public class GroupEditViewModel : BaseViewModel
    {
        private readonly Group _group;

        private string _name;
        private string _course;

        public string WindowTitle => _group .Id == 0 ? "Добавление группы" : "Редактирование группы";

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name , value);
        }

        public string Course
        {
            get => _course;
            set => SetProperty(ref _course , value);
        }

        public RelayCommand SaveCommand { get; }
        public RelayCommand CancelCommand { get; }

        public GroupEditViewModel (Group group)
        {
            _group = group;

            _name = group .Name;
            _course = group .Course;

            SaveCommand = new RelayCommand(w => Save(w as Window));
            CancelCommand = new RelayCommand(w => Cancel(w as Window));
        }

        private void Save (Window window)
        {
            if ( string .IsNullOrWhiteSpace(Name) )
            {
                MessageBox .Show("Введите название группы." ,
                                "Ошибка" ,
                                MessageBoxButton .OK ,
                                MessageBoxImage .Warning);
                return;
            }

            _group .Name = Name .Trim();
            _group .Course = string .IsNullOrWhiteSpace(Course) ? null : Course .Trim();

            if ( window != null )
                window .DialogResult = true;
        }

        private void Cancel (Window window)
        {
            if ( window != null )
                window .DialogResult = false;
        }
    }
}