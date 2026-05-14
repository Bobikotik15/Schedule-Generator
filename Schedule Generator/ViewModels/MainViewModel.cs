using Schedule_Generator .Core;
using Schedule_Generator .Views .Windows;
using System .Linq;
using System .Windows;

namespace Schedule_Generator .ViewModels
{
    /// <summary>
    /// Главная ViewModel приложения.
    /// Отвечает за навигацию между разделами системы,
    /// хранение текущего представления и выход из учетной записи.
    /// </summary>
    public class MainViewModel : BaseViewModel
    {
        private const string DashboardKey = "Dashboard";
        private const string ImportKey = "Import";
        private const string TeachersKey = "Teachers";
        private const string GroupsKey = "Groups";
        private const string WorkloadKey = "Workload";
        private const string PlannerKey = "Planner";
        private const string GenerationKey = "Generation";
        private const string RoomsKey = "Rooms";

        private object _currentView;
        private string _currentPageKey;
        private string _currentPageTitle;
        private string _currentPageDescription;

        // Экземпляры ViewModel сохраняются в памяти,
        // чтобы при переключении между разделами не терялись введенные данные.
        private DashboardViewModel _dashboardViewModel;
        private ImportViewModel _importViewModel;
        private TeachersViewModel _teachersViewModel;
        private GroupsViewModel _groupsViewModel;
        private WorkloadViewModel _workloadViewModel;
        private PlannerViewModel _plannerViewModel;
        private ScheduleCourseGenerationViewModel _generationViewModel;
        private RoomsViewModel _roomsViewModel;

        /// <summary>
        /// Текущий раздел, отображаемый в основной области окна.
        /// </summary>
        public object CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView , value);
        }

        /// <summary>
        /// Ключ активной страницы.
        /// Используется для подсветки выбранного пункта меню.
        /// </summary>
        public string CurrentPageKey
        {
            get => _currentPageKey;
            set
            {
                if ( SetProperty(ref _currentPageKey , value) )
                {
                    UpdateMenuState();
                }
            }
        }

        /// <summary>
        /// Заголовок текущего раздела.
        /// </summary>
        public string CurrentPageTitle
        {
            get => _currentPageTitle;
            set => SetProperty(ref _currentPageTitle , value);
        }

        /// <summary>
        /// Краткое описание текущего раздела.
        /// </summary>
        public string CurrentPageDescription
        {
            get => _currentPageDescription;
            set => SetProperty(ref _currentPageDescription , value);
        }

        public bool IsDashboardActive => CurrentPageKey == DashboardKey;
        public bool IsImportActive => CurrentPageKey == ImportKey;
        public bool IsTeachersActive => CurrentPageKey == TeachersKey;
        public bool IsGroupsActive => CurrentPageKey == GroupsKey;
        public bool IsWorkloadActive => CurrentPageKey == WorkloadKey;
        public bool IsPlannerActive => CurrentPageKey == PlannerKey;
        public bool IsGenerationActive => CurrentPageKey == GenerationKey;
        public bool IsRoomsActive => CurrentPageKey == RoomsKey;

        public RelayCommand ShowDashboardCommand { get; }
        public RelayCommand ShowImportCommand { get; }
        public RelayCommand ShowTeachersCommand { get; }
        public RelayCommand ShowGroupsCommand { get; }
        public RelayCommand ShowWorkloadCommand { get; }
        public RelayCommand ShowPlannerCommand { get; }
        public RelayCommand ShowGenerationCommand { get; }
        public RelayCommand ShowRoomsCommand { get; }
        public RelayCommand LogoutCommand { get; }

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
            if ( _dashboardViewModel == null )
                _dashboardViewModel = new DashboardViewModel();

            Navigate(
                _dashboardViewModel ,
                DashboardKey ,
                "Главная" ,
                "Рабочая область выбранного раздела");
        }

        private void OpenImport ( )
        {
            if ( _importViewModel == null )
                _importViewModel = new ImportViewModel();

            Navigate(
                _importViewModel ,
                ImportKey ,
                "Импорт данных" ,
                "Загрузка учебных планов, графиков учебного процесса и исходных данных");
        }

        private void OpenTeachers ( )
        {
            if ( _teachersViewModel == null )
                _teachersViewModel = new TeachersViewModel();

            Navigate(
                _teachersViewModel ,
                TeachersKey ,
                "Преподаватели" ,
                "Справочник преподавателей");
        }

        private void OpenGroups ( )
        {
            if ( _groupsViewModel == null )
                _groupsViewModel = new GroupsViewModel();

            Navigate(
                _groupsViewModel ,
                GroupsKey ,
                "Группы" ,
                "Справочник учебных групп");
        }

        private void OpenWorkload ( )
        {
            if ( _workloadViewModel == null )
                _workloadViewModel = new WorkloadViewModel();

            Navigate(
                _workloadViewModel ,
                WorkloadKey ,
                "Нагрузка" ,
                "Распределение учебной нагрузки по преподавателям, группам и кабинетам");
        }

        private void OpenPlanner ( )
        {
            if ( _plannerViewModel == null )
                _plannerViewModel = new PlannerViewModel();

            Navigate(
                _plannerViewModel ,
                PlannerKey ,
                "Планировщик" ,
                "Просмотр, корректировка и замены в расписании");
        }

        private void OpenGeneration ( )
        {
            if ( _generationViewModel == null )
                _generationViewModel = new ScheduleCourseGenerationViewModel();

            Navigate(
                _generationViewModel ,
                GenerationKey ,
                "Генерация расписания" ,
                "Генерация основного расписания для нескольких групп, курса или выбранного периода");
        }

        private void OpenRooms ( )
        {
            if ( _roomsViewModel == null )
                _roomsViewModel = new RoomsViewModel();

            Navigate(
                _roomsViewModel ,
                RoomsKey ,
                "Кабинеты" ,
                "Справочник аудиторий и кабинетов");
        }

        /// <summary>
        /// Универсальный метод переключения между разделами приложения.
        /// Обновляет текущую ViewModel, ключ страницы, заголовок и описание.
        /// </summary>
        private void Navigate (object viewModel , string pageKey , string title , string description)
        {
            CurrentView = viewModel;
            CurrentPageKey = pageKey;
            CurrentPageTitle = title;
            CurrentPageDescription = description;
        }

        /// <summary>
        /// Обновляет состояние пунктов бокового меню.
        /// Используется для визуального выделения активного раздела.
        /// </summary>
        private void UpdateMenuState ( )
        {
            OnPropertyChanged(nameof(IsDashboardActive));
            OnPropertyChanged(nameof(IsImportActive));
            OnPropertyChanged(nameof(IsTeachersActive));
            OnPropertyChanged(nameof(IsGroupsActive));
            OnPropertyChanged(nameof(IsWorkloadActive));
            OnPropertyChanged(nameof(IsPlannerActive));
            OnPropertyChanged(nameof(IsGenerationActive));
            OnPropertyChanged(nameof(IsRoomsActive));
        }

        /// <summary>
        /// Выполняет выход из системы.
        /// Открывает окно авторизации и закрывает главное окно приложения.
        /// </summary>
        private void Logout ( )
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow .Show();

            Window currentWindow = Application .Current .Windows
                .OfType<Window>()
                .FirstOrDefault(window => window is MainWindow);

            currentWindow?.Close();
        }
    }
}


