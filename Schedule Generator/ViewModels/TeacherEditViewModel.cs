using Schedule_Generator .Core;
using Schedule_Generator .Models;
using Schedule_Generator .Services;
using System .Collections .ObjectModel;
using System .Linq;
using System .Windows;

namespace Schedule_Generator .ViewModels
{
    public class TeacherEditViewModel : BaseViewModel
    {
        private readonly Teacher _teacher;

        private string _fullName;
        private string _status;
        private Room _selectedRoom;

        public string WindowTitle => _teacher .Id == 0
            ? "Добавление преподавателя"
            : "Редактирование преподавателя";

        public string FullName
        {
            get => _fullName;
            set => SetProperty(ref _fullName , value);
        }

        public string Status
        {
            get => _status;
            set => SetProperty(ref _status , value);
        }

        public ObservableCollection<Room> Rooms { get; set; }

        public Room SelectedRoom
        {
            get => _selectedRoom;
            set => SetProperty(ref _selectedRoom , value);
        }

        public RelayCommand SaveCommand { get; }
        public RelayCommand CancelCommand { get; }

        public TeacherEditViewModel (Teacher teacher)
        {
            _teacher = teacher;

            _fullName = teacher .FullName;
            _status = teacher .Status;

            var roomService = new RoomService();
            Rooms = new ObservableCollection<Room>(roomService .GetAll());

            if ( !string .IsNullOrWhiteSpace(teacher .Cabinet) )
            {
                SelectedRoom = Rooms .FirstOrDefault(r => r .Number == teacher .Cabinet);
            }

            SaveCommand = new RelayCommand(w => Save(w as Window));
            CancelCommand = new RelayCommand(w => Cancel(w as Window));
        }

        private void Save (Window window)
        {
            if ( string .IsNullOrWhiteSpace(FullName) )
            {
                MessageBox .Show("Введите ФИО преподавателя." ,
                                "Ошибка" ,
                                MessageBoxButton .OK ,
                                MessageBoxImage .Warning);
                return;
            }

            _teacher .FullName = FullName .Trim();
            _teacher .Status = string .IsNullOrWhiteSpace(Status) ? null : Status .Trim();
            _teacher .Cabinet = SelectedRoom?.Number;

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