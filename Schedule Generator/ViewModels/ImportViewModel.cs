using Microsoft .Win32;
using Schedule_Generator .Core;
using Schedule_Generator .Import .Parsers;
using Schedule_Generator .Import .Services;
using Schedule_Generator .Models;
using Schedule_Generator .Services;
using System;
using System .Collections .ObjectModel;
using System .Linq;
using System .Windows;

namespace Schedule_Generator .ViewModels
{
    public class ImportViewModel : BaseViewModel
    {
        private readonly CurriculumPlanService _curriculumPlanService;
        private readonly TeacherWorkloadService _teacherWorkloadService;

        private CurriculumPlanInfo _selectedPlan;
        private TeacherWorkloadInfo _selectedWorkload;

        private Visibility _curriculumPlansVisibility = Visibility .Visible;
        private Visibility _teacherWorkloadsVisibility = Visibility .Collapsed;

        public string Title => "Импорт данных";
        public string Description => "Рабочая область выбранного раздела";

        public ObservableCollection<CurriculumPlanInfo> CurriculumPlans { get; set; }
        public ObservableCollection<TeacherWorkloadInfo> TeacherWorkloads { get; set; }

        public CurriculumPlanInfo SelectedPlan
        {
            get => _selectedPlan;
            set => SetProperty(ref _selectedPlan , value);
        }

        public TeacherWorkloadInfo SelectedWorkload
        {
            get => _selectedWorkload;
            set => SetProperty(ref _selectedWorkload , value);
        }

        public Visibility CurriculumPlansVisibility
        {
            get => _curriculumPlansVisibility;
            set => SetProperty(ref _curriculumPlansVisibility , value);
        }

        public Visibility TeacherWorkloadsVisibility
        {
            get => _teacherWorkloadsVisibility;
            set => SetProperty(ref _teacherWorkloadsVisibility , value);
        }

        public RelayCommand ShowCurriculumPlansCommand { get; }
        public RelayCommand ShowTeacherWorkloadsCommand { get; }

        public RelayCommand ImportCurriculumPlanCommand { get; }
        public RelayCommand ImportManyCurriculumPlansCommand { get; }
        public RelayCommand DeleteCurriculumPlanCommand { get; }
        public RelayCommand DeleteSelectedCurriculumPlansCommand { get; }

        public RelayCommand ImportTeacherWorkloadCommand { get; }
        public RelayCommand DeleteTeacherWorkloadCommand { get; }
        public RelayCommand DeleteSelectedTeacherWorkloadsCommand { get; }

        public ImportViewModel ( )
        {
            _curriculumPlanService = new CurriculumPlanService();
            _teacherWorkloadService = new TeacherWorkloadService();

            CurriculumPlans = new ObservableCollection<CurriculumPlanInfo>();
            TeacherWorkloads = new ObservableCollection<TeacherWorkloadInfo>();

            ShowCurriculumPlansCommand = new RelayCommand(_ => ShowCurriculumPlans());
            ShowTeacherWorkloadsCommand = new RelayCommand(_ => ShowTeacherWorkloads());

            ImportCurriculumPlanCommand = new RelayCommand(_ => ImportCurriculumPlan());
            ImportManyCurriculumPlansCommand = new RelayCommand(_ => ImportManyCurriculumPlans());
            DeleteCurriculumPlanCommand = new RelayCommand(_ => DeleteCurriculumPlan() , _ => SelectedPlan != null);
            DeleteSelectedCurriculumPlansCommand = new RelayCommand(_ => DeleteSelectedCurriculumPlans());

            ImportTeacherWorkloadCommand = new RelayCommand(_ => ImportTeacherWorkload());
            DeleteTeacherWorkloadCommand = new RelayCommand(_ => DeleteTeacherWorkload() , _ => SelectedWorkload != null);
            DeleteSelectedTeacherWorkloadsCommand = new RelayCommand(_ => DeleteSelectedTeacherWorkloads());

            LoadCurriculumPlans();
            LoadTeacherWorkloads();
        }

        private void ShowCurriculumPlans ( )
        {
            CurriculumPlansVisibility = Visibility .Visible;
            TeacherWorkloadsVisibility = Visibility .Collapsed;
        }

        private void ShowTeacherWorkloads ( )
        {
            CurriculumPlansVisibility = Visibility .Collapsed;
            TeacherWorkloadsVisibility = Visibility .Visible;
        }

        private void LoadCurriculumPlans ( )
        {
            CurriculumPlans .Clear();

            foreach ( var plan in _curriculumPlanService .GetAll() )
            {
                CurriculumPlans .Add(plan);
            }
        }

        private void LoadTeacherWorkloads ( )
        {
            TeacherWorkloads .Clear();

            foreach ( var workload in _teacherWorkloadService .GetAll() )
            {
                TeacherWorkloads .Add(workload);
            }
        }

        private void ImportCurriculumPlan ( )
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите учебный план" ,
                Filter = "Excel files (*.xls;*.xlsx)|*.xls;*.xlsx" ,
                Multiselect = false
            };

            if ( dialog .ShowDialog() != true )
                return;

            try
            {
                ImportCurriculumPlanFile(dialog .FileName);

                LoadCurriculumPlans();
                AppEvents .RaiseCurriculumPlansChanged();
                ShowCurriculumPlans();

                MessageBox .Show(
                    "Учебный план успешно импортирован." ,
                    "Импорт завершён" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка импорта учебного плана:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void ImportManyCurriculumPlans ( )
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите учебные планы" ,
                Filter = "Excel files (*.xls;*.xlsx)|*.xls;*.xlsx" ,
                Multiselect = true
            };

            if ( dialog .ShowDialog() != true )
                return;

            int successCount = 0;
            int errorCount = 0;
            string errors = "";

            foreach ( var fileName in dialog .FileNames )
            {
                try
                {
                    ImportCurriculumPlanFile(fileName);
                    successCount++;
                }
                catch ( Exception ex )
                {
                    errorCount++;
                    errors += System .IO .Path .GetFileName(fileName) + ": " + ex .Message + "\n";
                }
            }

            LoadCurriculumPlans();
            AppEvents .RaiseCurriculumPlansChanged();
            ShowCurriculumPlans();

            string message =
                "Массовый импорт завершён.\n\n" +
                "Успешно: " + successCount + "\n" +
                "Ошибок: " + errorCount;

            if ( errorCount > 0 )
                message += "\n\nОшибки:\n" + errors;

            MessageBox .Show(
                message ,
                "Импорт учебных планов" ,
                MessageBoxButton .OK ,
                errorCount > 0 ? MessageBoxImage .Warning : MessageBoxImage .Information);
        }

        private void ImportCurriculumPlanFile (string filePath)
        {
            var parser = new CurriculumPlanParser();
            var plan = parser .Parse(filePath);

            string connectionString =
                @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CollegeScheduleBD;Integrated Security=True";

            var importService = new CurriculumPlanImportService(connectionString);
            importService .Save(plan , filePath);
        }

        private void ImportTeacherWorkload ( )
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите файл нагрузки преподавателей" ,
                Filter = "Excel files (*.xls;*.xlsx)|*.xls;*.xlsx" ,
                Multiselect = false
            };

            if ( dialog .ShowDialog() != true )
                return;

            try
            {
                var parser = new TeacherWorkloadParser();
                var items = parser .Parse(dialog .FileName);

                string connectionString =
                    @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CollegeScheduleBD;Integrated Security=True";

                var importService = new TeacherWorkloadImportService(connectionString);
                importService .Save(items);

                LoadTeacherWorkloads();
                ShowTeacherWorkloads();

                MessageBox .Show(
                    "Нагрузка преподавателей успешно импортирована.\n\nЗаписей: " + items .Count ,
                    "Импорт завершён" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка импорта нагрузки преподавателей:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void DeleteCurriculumPlan ( )
        {
            if ( SelectedPlan == null )
                return;

            var result = MessageBox .Show(
                "Вы действительно хотите удалить учебный план?\n\n" +
                "Группа: " + SelectedPlan .GroupName + "\n" +
                "План: " + SelectedPlan .PlanName + "\n\n" +
                "Все связанные предметы и семестры будут удалены." ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Warning);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                _curriculumPlanService .Delete(SelectedPlan .Id);

                LoadCurriculumPlans();
                AppEvents .RaiseCurriculumPlansChanged();
                ShowCurriculumPlans();

                MessageBox .Show(
                    "Учебный план удалён." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка удаления учебного плана:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void DeleteSelectedCurriculumPlans ( )
        {
            var selectedPlans = CurriculumPlans
                .Where(x => x .IsSelected)
                .ToList();

            if ( selectedPlans .Count == 0 )
            {
                MessageBox .Show(
                    "Выберите хотя бы один учебный план для удаления." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                return;
            }

            var result = MessageBox .Show(
                "Вы действительно хотите удалить выбранные учебные планы?\n\n" +
                "Количество: " + selectedPlans .Count + "\n\n" +
                "Все связанные предметы и семестры будут удалены." ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Warning);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                foreach ( var plan in selectedPlans )
                {
                    _curriculumPlanService .Delete(plan .Id);
                }

                LoadCurriculumPlans();
                AppEvents .RaiseCurriculumPlansChanged();
                ShowCurriculumPlans();

                MessageBox .Show(
                    "Выбранные учебные планы удалены." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка удаления учебных планов:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void DeleteTeacherWorkload ( )
        {
            if ( SelectedWorkload == null )
                return;

            var result = MessageBox .Show(
                "Удалить выбранную запись нагрузки?\n\n" +
                "Группа: " + SelectedWorkload .GroupName + "\n" +
                "Преподаватель: " + SelectedWorkload .TeacherName + "\n" +
                "Предмет: " + SelectedWorkload .SubjectFullName ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Warning);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                _teacherWorkloadService .Delete(SelectedWorkload .Id);

                LoadTeacherWorkloads();
                ShowTeacherWorkloads();

                MessageBox .Show(
                    "Запись нагрузки удалена." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка удаления нагрузки:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void DeleteSelectedTeacherWorkloads ( )
        {
            var selectedItems = TeacherWorkloads
                .Where(x => x .IsSelected)
                .ToList();

            if ( selectedItems .Count == 0 )
            {
                MessageBox .Show(
                    "Выберите хотя бы одну запись нагрузки для удаления." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                return;
            }

            var result = MessageBox .Show(
                "Удалить выбранные записи нагрузки?\n\n" +
                "Количество: " + selectedItems .Count ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Warning);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                foreach ( var item in selectedItems )
                {
                    _teacherWorkloadService .Delete(item .Id);
                }

                LoadTeacherWorkloads();
                ShowTeacherWorkloads();

                MessageBox .Show(
                    "Выбранные записи нагрузки удалены." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка удаления нагрузки:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }
    }
}