using Schedule_Generator .Core;
using Schedule_Generator .Models;
using System .Collections .ObjectModel;
using System .Windows;

namespace Schedule_Generator .ViewModels
{
    public class RoomEditViewModel : BaseViewModel
    {
        private readonly Room _room;

        private string _number;
        private string _name;
        private string _roomType;
        private bool _isComputerRoom;
        private bool _isSpecialized;
        private string _notes;

        public string WindowTitle => _room .Id == 0 ? "Добавление кабинета" : "Редактирование кабинета";

        public ObservableCollection<string> RoomTypes { get; }

        public string Number
        {
            get => _number;
            set => SetProperty(ref _number , value);
        }

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name , value);
        }

        public string RoomType
        {
            get => _roomType;
            set => SetProperty(ref _roomType , value);
        }

        public bool IsComputerRoom
        {
            get => _isComputerRoom;
            set => SetProperty(ref _isComputerRoom , value);
        }

        public bool IsSpecialized
        {
            get => _isSpecialized;
            set => SetProperty(ref _isSpecialized , value);
        }

        public string Notes
        {
            get => _notes;
            set => SetProperty(ref _notes , value);
        }

        public RelayCommand SaveCommand { get; }
        public RelayCommand CancelCommand { get; }

        public RoomEditViewModel (Room room)
        {
            _room = room;

            _number = room .Number;
            _name = room .Name;
            _roomType = room .RoomType;
            _isComputerRoom = room .IsComputerRoom;
            _isSpecialized = room .IsSpecialized;
            _notes = room .Notes;

            RoomTypes = new ObservableCollection<string>
            {
                "Обычный",
                "Компьютерный",
                "Спортзал",
                "Специализированный"
            };

            SaveCommand = new RelayCommand(w => Save(w as Window));
            CancelCommand = new RelayCommand(w => Cancel(w as Window));
        }

        private void Save (Window window)
        {
            if ( string .IsNullOrWhiteSpace(Number) )
            {
                MessageBox .Show("Введите номер кабинета." ,
                                "Ошибка" ,
                                MessageBoxButton .OK ,
                                MessageBoxImage .Warning);
                return;
            }

            _room .Number = Number .Trim();
            _room .Name = string .IsNullOrWhiteSpace(Name) ? null : Name .Trim();
            _room .RoomType = string .IsNullOrWhiteSpace(RoomType) ? null : RoomType .Trim();
            _room .IsComputerRoom = IsComputerRoom;
            _room .IsSpecialized = IsSpecialized;
            _room .Notes = string .IsNullOrWhiteSpace(Notes) ? null : Notes .Trim();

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