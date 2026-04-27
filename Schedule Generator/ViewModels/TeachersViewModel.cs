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
    public class TeachersViewModel : BaseViewModel
    {
        private readonly TeacherService _teacherService;
        private Teacher _selectedTeacher;
        private string _searchText;

        public string Title => "Преподаватели";
        public string Description => "Список преподавателей, загруженных в систему.";

        public ObservableCollection<Teacher> Teachers { get; set; }
        public ICollectionView TeachersView { get; }

        public Teacher SelectedTeacher
        {
            get => _selectedTeacher;
            set
            {
                if ( SetProperty(ref _selectedTeacher , value) )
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
                    TeachersView .Refresh();
            }
        }

        public bool CanEditOrDelete => SelectedTeacher != null;

        public RelayCommand AddTeacherCommand { get; }
        public RelayCommand EditTeacherCommand { get; }
        public RelayCommand DeleteTeacherCommand { get; }

        public TeachersViewModel ( )
        {
            _teacherService = new TeacherService();

            Teachers = new ObservableCollection<Teacher>();
            TeachersView = CollectionViewSource .GetDefaultView(Teachers);
            TeachersView .Filter = FilterTeachers;

            AddTeacherCommand = new RelayCommand(_ => AddTeacher());
            EditTeacherCommand = new RelayCommand(_ => EditTeacher() , _ => CanEditOrDelete);
            DeleteTeacherCommand = new RelayCommand(_ => DeleteTeacher() , _ => CanEditOrDelete);

            LoadTeachers();
        }
       
        private void LoadTeachers ( )
        {
            try
            {
                Teachers .Clear();

                foreach ( var teacher in _teacherService .GetAll() )
                    Teachers .Add(teacher);
            }
            catch ( Exception ex )
            {
                MessageBox .Show("Ошибка загрузки преподавателей:\n" + ex .Message);
            }
        }

        private bool FilterTeachers (object obj)
        {
            if ( !(obj is Teacher teacher) )
                return false;

            if ( string .IsNullOrWhiteSpace(SearchText) )
                return true;

            string s = SearchText .ToLower();

            return (teacher .FullName ?? "") .ToLower() .Contains(s)
                || (teacher .Cabinet ?? "") .ToLower() .Contains(s)
                || (teacher .Status ?? "") .ToLower() .Contains(s);
        }

        private void AddTeacher ( )
        {
            var newTeacher = new Teacher();

            var window = new TeacherEditWindow
            {
                Owner = Application .Current .Windows .OfType<Window>() .FirstOrDefault(w => w is MainWindow) ,
                DataContext = new TeacherEditViewModel(newTeacher)
            };

            if ( window .ShowDialog() == true )
            {
                try
                {
                    if ( _teacherService .ExistsByFullName(newTeacher .FullName .Trim()) )
                    {
                        MessageBox .Show("Преподаватель с таким ФИО уже существует.");
                        return;
                    }

                    _teacherService .Add(newTeacher);
                    LoadTeachers();
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка добавления преподавателя:\n" + ex .Message);
                }
            }
        }

        private void EditTeacher ( )
        {
            if ( SelectedTeacher == null )
                return;

            var editableCopy = new Teacher
            {
                Id = SelectedTeacher .Id ,
                FullName = SelectedTeacher .FullName ,
                Cabinet = SelectedTeacher .Cabinet ,
                Status = SelectedTeacher .Status
            };

            var window = new TeacherEditWindow
            {
                Owner = Application .Current .Windows .OfType<Window>() .FirstOrDefault(w => w is MainWindow) ,
                DataContext = new TeacherEditViewModel(editableCopy)
            };

            if ( window .ShowDialog() == true )
            {
                try
                {
                    if ( _teacherService .ExistsByFullName(editableCopy .FullName .Trim() , editableCopy .Id) )
                    {
                        MessageBox .Show("Преподаватель с таким ФИО уже существует.");
                        return;
                    }

                    _teacherService .Update(editableCopy);
                    LoadTeachers();
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка редактирования преподавателя:\n" + ex .Message);
                }
            }
        }

        private void DeleteTeacher ( )
        {
            if ( SelectedTeacher == null )
                return;

            var result = MessageBox .Show(
                $"Удалить преподавателя \"{SelectedTeacher .FullName}\"?" ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Question);

            if ( result == MessageBoxResult .Yes )
            {
                try
                {
                    _teacherService .Delete(SelectedTeacher .Id);
                    LoadTeachers();
                    SelectedTeacher = null;
                }
                catch ( Exception ex )
                {
                    MessageBox .Show("Ошибка удаления преподавателя:\n" + ex .Message);
                }
            }
        }
    }
}