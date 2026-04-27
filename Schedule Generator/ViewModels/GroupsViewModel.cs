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
    public class GroupsViewModel : BaseViewModel
    {
        private readonly GroupService _groupService;

        private Group _selectedGroup;
        private string _searchText;

        public string Title => "Группы";
        public string Description => "Список учебных групп.";

        public ObservableCollection<Group> Groups { get; set; }
        public ICollectionView GroupsView { get; }

        public Group SelectedGroup
        {
            get => _selectedGroup;
            set
            {
                if ( SetProperty(ref _selectedGroup , value) )
                {
                    OnPropertyChanged(nameof(CanEditOrDelete));
                }
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if ( SetProperty(ref _searchText , value) )
                    GroupsView .Refresh();
            }
        }

        public bool CanEditOrDelete => SelectedGroup != null;

        public RelayCommand AddGroupCommand { get; }
        public RelayCommand EditGroupCommand { get; }
        public RelayCommand DeleteGroupCommand { get; }

        public GroupsViewModel ( )
        {
            _groupService = new GroupService();

            Groups = new ObservableCollection<Group>();
            GroupsView = CollectionViewSource .GetDefaultView(Groups);
            GroupsView .Filter = FilterGroups;

            AddGroupCommand = new RelayCommand(_ => AddGroup());
            EditGroupCommand = new RelayCommand(_ => EditGroup() , _ => CanEditOrDelete);
            DeleteGroupCommand = new RelayCommand(_ => DeleteGroup() , _ => CanEditOrDelete);

            LoadGroups();
            AppEvents .CurriculumPlansChanged += LoadGroups;
        }

        private void LoadGroups ( )
        {
            Groups .Clear();

            foreach ( var group in _groupService .GetAll() )
            {
                Groups .Add(group);
            }
        }

        private bool FilterGroups (object obj)
        {
            if ( !(obj is Group group) )
                return false;

            if ( string .IsNullOrWhiteSpace(SearchText) )
                return true;

            string search = SearchText .ToLower();

            return (group .Name ?? "") .ToLower() .Contains(search)
                || (group .Course ?? "") .ToLower() .Contains(search);
        }

        private void AddGroup ( )
        {
            var newGroup = new Group();

            var window = new GroupEditWindow
            {
                Owner = Application .Current .Windows .OfType<Window>() .FirstOrDefault(w => w is MainWindow) ,
                DataContext = new GroupEditViewModel(newGroup)
            };

            if ( window .ShowDialog() == true )
            {
                try
                {
                    if ( _groupService .ExistsByName(newGroup .Name .Trim()) )
                    {
                        MessageBox .Show("Группа с таким названием уже существует." ,
                                        "Дублирование" ,
                                        MessageBoxButton .OK ,
                                        MessageBoxImage .Warning);
                        return;
                    }

                    _groupService .Add(newGroup);
                    LoadGroups();
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка добавления группы:\n" + ex .Message ,
                                    "Ошибка" ,
                                    MessageBoxButton .OK ,
                                    MessageBoxImage .Error);
                }
            }
        }

        private void EditGroup ( )
        {
            if ( SelectedGroup == null )
                return;

            var editableCopy = new Group
            {
                Id = SelectedGroup .Id ,
                Name = SelectedGroup .Name ,
                Course = SelectedGroup .Course
            };

            var window = new GroupEditWindow
            {
                Owner = Application .Current .Windows .OfType<Window>() .FirstOrDefault(w => w is MainWindow) ,
                DataContext = new GroupEditViewModel(editableCopy)
            };

            if ( window .ShowDialog() == true )
            {
                try
                {
                    if ( _groupService .ExistsByName(editableCopy .Name .Trim() , editableCopy .Id) )
                    {
                        MessageBox .Show("Группа с таким названием уже существует." ,
                                        "Дублирование" ,
                                        MessageBoxButton .OK ,
                                        MessageBoxImage .Warning);
                        return;
                    }

                    _groupService .Update(editableCopy);
                    LoadGroups();
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка редактирования группы:\n" + ex .Message ,
                                    "Ошибка" ,
                                    MessageBoxButton .OK ,
                                    MessageBoxImage .Error);
                }
            }
        }

        private void DeleteGroup ( )
        {
            if ( SelectedGroup == null )
                return;

            var result = MessageBox .Show(
                $"Удалить группу \"{SelectedGroup .Name}\"?" ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Question);

            if ( result == MessageBoxResult .Yes )
            {
                try
                {
                    _groupService .Delete(SelectedGroup .Id);
                    LoadGroups();
                    SelectedGroup = null;
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка удаления группы:\n" + ex .Message ,
                                    "Ошибка" ,
                                    MessageBoxButton .OK ,
                                    MessageBoxImage .Error);
                }
            }
        }
    }
}