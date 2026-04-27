using Schedule_Generator .Core;
using Schedule_Generator .Models;
using Schedule_Generator .Services;
using Schedule_Generator .Views .Windows;
using System;
using System .Collections .ObjectModel;
using System .ComponentModel;
using System .Linq;
using System .Windows;
using System .Windows .Data;

namespace Schedule_Generator .ViewModels
{
    public class RoomsViewModel : BaseViewModel
    {
        private readonly RoomService _roomService;

        private Room _selectedRoom;
        private string _searchText;

        public string Title => "Кабинеты";
        public string Description => "Справочник кабинетов учебного заведения.";

        public ObservableCollection<Room> Rooms { get; set; }
        public ICollectionView RoomsView { get; }

        public Room SelectedRoom
        {
            get => _selectedRoom;
            set
            {
                if ( SetProperty(ref _selectedRoom , value) )
                    OnPropertyChanged(nameof(CanEditOrDelete));
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if ( SetProperty(ref _searchText , value) )
                    RoomsView .Refresh();
            }
        }

        public bool CanEditOrDelete => SelectedRoom != null;

        public RelayCommand AddRoomCommand { get; }
        public RelayCommand EditRoomCommand { get; }
        public RelayCommand DeleteRoomCommand { get; }

        public RoomsViewModel ( )
        {
            _roomService = new RoomService();

            Rooms = new ObservableCollection<Room>();
            RoomsView = CollectionViewSource .GetDefaultView(Rooms);
            RoomsView .Filter = FilterRooms;

            AddRoomCommand = new RelayCommand(_ => AddRoom());
            EditRoomCommand = new RelayCommand(_ => EditRoom() , _ => CanEditOrDelete);
            DeleteRoomCommand = new RelayCommand(_ => DeleteRoom() , _ => CanEditOrDelete);

            LoadRooms();
        }

        private void LoadRooms ( )
        {
            try
            {
                Rooms .Clear();
                foreach ( var room in _roomService .GetAll() )
                    Rooms .Add(room);
            }
            catch ( Exception ex )
            {
                MessageBox .Show("Ошибка загрузки кабинетов:\n" + ex .Message ,
                                "Ошибка" ,
                                MessageBoxButton .OK ,
                                MessageBoxImage .Error);
            }
        }

        private bool FilterRooms (object obj)
        {
            if ( !(obj is Room room) )
                return false;

            if ( string .IsNullOrWhiteSpace(SearchText) )
                return true;

            string search = SearchText .ToLower();

            return (room .Number ?? "") .ToLower() .Contains(search)
                || (room .Name ?? "") .ToLower() .Contains(search)
                || (room .RoomType ?? "") .ToLower() .Contains(search)
                || (room .Notes ?? "") .ToLower() .Contains(search);
        }

        private void AddRoom ( )
        {
            var newRoom = new Room();

            var window = new RoomEditWindow
            {
                Owner = Application .Current .Windows .OfType<Window>() .FirstOrDefault(w => w is MainWindow) ,
                DataContext = new RoomEditViewModel(newRoom)
            };

            if ( window .ShowDialog() == true )
            {
                try
                {
                    if ( _roomService .ExistsByNumber(newRoom .Number .Trim()) )
                    {
                        MessageBox .Show("Кабинет с таким номером уже существует." ,
                                        "Дублирование" ,
                                        MessageBoxButton .OK ,
                                        MessageBoxImage .Warning);
                        return;
                    }

                    _roomService .Add(newRoom);
                    LoadRooms();
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка добавления кабинета:\n" + ex .Message ,
                                    "Ошибка" ,
                                    MessageBoxButton .OK ,
                                    MessageBoxImage .Error);
                }
            }
        }

        private void EditRoom ( )
        {
            if ( SelectedRoom == null )
                return;

            var editableCopy = new Room
            {
                Id = SelectedRoom .Id ,
                Number = SelectedRoom .Number ,
                Name = SelectedRoom .Name ,
                RoomType = SelectedRoom .RoomType ,
                IsComputerRoom = SelectedRoom .IsComputerRoom ,
                IsSpecialized = SelectedRoom .IsSpecialized ,
                Notes = SelectedRoom .Notes
            };

            var window = new RoomEditWindow
            {
                Owner = Application .Current .Windows .OfType<Window>() .FirstOrDefault(w => w is MainWindow) ,
                DataContext = new RoomEditViewModel(editableCopy)
            };

            if ( window .ShowDialog() == true )
            {
                try
                {
                    if ( _roomService .ExistsByNumber(editableCopy .Number .Trim() , editableCopy .Id) )
                    {
                        MessageBox .Show("Кабинет с таким номером уже существует." ,
                                        "Дублирование" ,
                                        MessageBoxButton .OK ,
                                        MessageBoxImage .Warning);
                        return;
                    }

                    _roomService .Update(editableCopy);
                    LoadRooms();
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка редактирования кабинета:\n" + ex .Message ,
                                    "Ошибка" ,
                                    MessageBoxButton .OK ,
                                    MessageBoxImage .Error);
                }
            }
        }

        private void DeleteRoom ( )
        {
            if ( SelectedRoom == null )
                return;

            var result = MessageBox .Show(
                $"Удалить кабинет \"{SelectedRoom .Number}\"?" ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Question);

            if ( result == MessageBoxResult .Yes )
            {
                try
                {
                    _roomService .Delete(SelectedRoom .Id);
                    LoadRooms();
                    SelectedRoom = null;
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка удаления кабинета:\n" + ex .Message ,
                                    "Ошибка" ,
                                    MessageBoxButton .OK ,
                                    MessageBoxImage .Error);
                }
            }
        }
    }
}