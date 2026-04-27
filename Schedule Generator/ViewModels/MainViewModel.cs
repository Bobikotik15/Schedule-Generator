using Schedule_Generator .Core;
using Schedule_Generator .Views .Windows;
using System .Linq;
using System .Windows;

namespace Schedule_Generator .ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private object _currentView;
        private string _currentPageKey;
        private string _currentPageTitle;

        public object CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView , value);
        }

        public string CurrentPageKey
        {
            get => _currentPageKey;
            set
            {
                if ( SetProperty(ref _currentPageKey , value) )
                {
                    OnPropertyChanged(nameof(IsRoomsActive));
                    OnPropertyChanged(nameof(IsDashboardActive));
                    OnPropertyChanged(nameof(IsImportActive));
                    OnPropertyChanged(nameof(IsTeachersActive));
                    OnPropertyChanged(nameof(IsGroupsActive));
                    OnPropertyChanged(nameof(IsWorkloadActive));
                    OnPropertyChanged(nameof(IsPlannerActive));
                    OnPropertyChanged(nameof(IsGenerationActive));
                }
            }
        }
        
        public string CurrentPageTitle
        {
            get => _currentPageTitle;
            set => SetProperty(ref _currentPageTitle , value);
        }
      
        public bool IsDashboardActive => CurrentPageKey == "Dashboard";
        public bool IsImportActive => CurrentPageKey == "Import";
        public bool IsTeachersActive => CurrentPageKey == "Teachers";
        public bool IsRoomsActive => CurrentPageKey == "Rooms";
        public bool IsGroupsActive => CurrentPageKey == "Groups";
        public bool IsWorkloadActive => CurrentPageKey == "Workload";
        public bool IsPlannerActive => CurrentPageKey == "Planner";
        public bool IsGenerationActive => CurrentPageKey == "Generation";

        public RelayCommand ShowDashboardCommand { get; }
        public RelayCommand ShowImportCommand { get; }
        public RelayCommand ShowTeachersCommand { get; }
        public RelayCommand ShowGroupsCommand { get; }
        public RelayCommand ShowWorkloadCommand { get; }
        public RelayCommand ShowPlannerCommand { get; }
        public RelayCommand ShowGenerationCommand { get; }
        public RelayCommand LogoutCommand { get; }
        public RelayCommand ShowRoomsCommand { get; }


        public MainViewModel ( )
        {
            ShowDashboardCommand = new RelayCommand(_ => OpenDashboard());
            ShowImportCommand = new RelayCommand(_ => OpenImport());
            ShowTeachersCommand = new RelayCommand(_ => OpenTeachers());
            ShowGroupsCommand = new RelayCommand(_ => OpenGroups());
            ShowWorkloadCommand = new RelayCommand(_ => OpenWorkload());
            ShowPlannerCommand = new RelayCommand(_ => OpenPlanner());
            ShowGenerationCommand = new RelayCommand(_ => OpenGeneration());
            ShowRoomsCommand = new RelayCommand(_ => OpenRooms());
            LogoutCommand = new RelayCommand(_ => Logout());

            OpenDashboard();
        }

        private void OpenDashboard ( )
        {
            CurrentView = new DashboardViewModel();
            CurrentPageKey = "Dashboard";
            CurrentPageTitle = "Главная";
        }

        private void OpenImport ( )
        {
            CurrentView = new ImportViewModel();
            CurrentPageKey = "Import";
            CurrentPageTitle = "Импорт данных";
        }

        private void OpenTeachers ( )
        {
            CurrentView = new TeachersViewModel();
            CurrentPageKey = "Teachers";
            CurrentPageTitle = "Преподаватели";
        }

        private void OpenGroups ( )
        {
            CurrentView = new GroupsViewModel();
            CurrentPageKey = "Groups";
            CurrentPageTitle = "Группы";
        }

        private void OpenWorkload ( )
        {
            CurrentView = new WorkloadViewModel();
            CurrentPageKey = "Workload";
            CurrentPageTitle = "Нагрузка";
        }

        private void OpenPlanner ( )
        {
            CurrentView = new PlannerViewModel();
            CurrentPageKey = "Planner";
            CurrentPageTitle = "Планировщик";
        }
        private void OpenRooms ( )
        {
            CurrentView = new RoomsViewModel();
            CurrentPageKey = "Rooms";
            CurrentPageTitle = "Кабинеты";
        }
        private void OpenGeneration ( )
        {
            CurrentView = new ScheduleGenerationViewModel();
            CurrentPageKey = "Generation";
            CurrentPageTitle = "Генерация расписания";
        }
        private void Logout ( )
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow .Show();

            Window currentWindow = Application .Current .Windows
                .OfType<Window>()
                .FirstOrDefault(w => w is MainWindow);

            currentWindow?.Close();
        }
    }
}