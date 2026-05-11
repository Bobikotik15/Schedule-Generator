using Microsoft .Win32;
using Schedule_Generator .Core;
using Schedule_Generator .Import .Parsers;
using Schedule_Generator .Import .Services;
using Schedule_Generator .Models;
using Schedule_Generator .Services;
using System;
using System .Collections .Generic;
using System .Data .SqlClient;
using System .Collections .ObjectModel;
using System .Linq;
using System .Windows;

namespace Schedule_Generator .ViewModels
{
    public class ImportViewModel : BaseViewModel
    {
        private readonly CurriculumPlanService _curriculumPlanService;
        private readonly TeacherWorkloadService _teacherWorkloadService;
        private readonly AcademicCalendarImportService _academicCalendarService;

        private CurriculumPlanInfo _selectedPlan;
        private TeacherWorkloadInfo _selectedWorkload;
        private AcademicCalendarDisplayItem _selectedAcademicCalendar;
        private AcademicCalendarPeriodDisplayItem _selectedAcademicCalendarPeriod;

        private Visibility _curriculumPlansVisibility = Visibility .Visible;
        private Visibility _teacherWorkloadsVisibility = Visibility .Collapsed;
        private Visibility _academicCalendarsVisibility = Visibility .Collapsed;

        public string Title
        {
            get { return "Импорт данных"; }
        }

        public string Description
        {
            get
            {
                return "Загрузка учебных планов, нагрузки преподавателей и графика учебного процесса";
            }
        }

        public ObservableCollection<CurriculumPlanInfo> CurriculumPlans { get; set; }
        public ObservableCollection<TeacherWorkloadInfo> TeacherWorkloads { get; set; }
        public ObservableCollection<AcademicCalendarDisplayItem> AcademicCalendars { get; set; }
        public ObservableCollection<AcademicCalendarPeriodDisplayItem> AcademicCalendarPeriods { get; set; }

        public CurriculumPlanInfo SelectedPlan
        {
            get { return _selectedPlan; }
            set { SetProperty(ref _selectedPlan , value); }
        }

        public TeacherWorkloadInfo SelectedWorkload
        {
            get { return _selectedWorkload; }
            set { SetProperty(ref _selectedWorkload , value); }
        }

        public AcademicCalendarDisplayItem SelectedAcademicCalendar
        {
            get { return _selectedAcademicCalendar; }
            set
            {
                if ( SetProperty(ref _selectedAcademicCalendar , value) )
                    LoadAcademicCalendarPeriods();
            }
        }

        public AcademicCalendarPeriodDisplayItem SelectedAcademicCalendarPeriod
        {
            get { return _selectedAcademicCalendarPeriod; }
            set { SetProperty(ref _selectedAcademicCalendarPeriod , value); }
        }

        public Visibility CurriculumPlansVisibility
        {
            get { return _curriculumPlansVisibility; }
            set { SetProperty(ref _curriculumPlansVisibility , value); }
        }

        public Visibility TeacherWorkloadsVisibility
        {
            get { return _teacherWorkloadsVisibility; }
            set { SetProperty(ref _teacherWorkloadsVisibility , value); }
        }

        public Visibility AcademicCalendarsVisibility
        {
            get { return _academicCalendarsVisibility; }
            set { SetProperty(ref _academicCalendarsVisibility , value); }
        }

        public RelayCommand ShowCurriculumPlansCommand { get; private set; }
        public RelayCommand ShowTeacherWorkloadsCommand { get; private set; }
        public RelayCommand ShowAcademicCalendarsCommand { get; private set; }

        public RelayCommand ImportCurriculumPlanCommand { get; private set; }
        public RelayCommand ImportManyCurriculumPlansCommand { get; private set; }
        public RelayCommand DeleteCurriculumPlanCommand { get; private set; }
        public RelayCommand DeleteSelectedCurriculumPlansCommand { get; private set; }

        public RelayCommand ImportTeacherWorkloadCommand { get; private set; }
        public RelayCommand DeleteTeacherWorkloadCommand { get; private set; }
        public RelayCommand DeleteSelectedTeacherWorkloadsCommand { get; private set; }

        public RelayCommand ImportAcademicCalendarCommand { get; private set; }
        public RelayCommand DeleteAcademicCalendarCommand { get; private set; }
        public RelayCommand DeleteSelectedAcademicCalendarsCommand { get; private set; }

        public ImportViewModel ( )
        {
            _curriculumPlanService = new CurriculumPlanService();
            _teacherWorkloadService = new TeacherWorkloadService();
            _academicCalendarService = new AcademicCalendarImportService();

            CurriculumPlans = new ObservableCollection<CurriculumPlanInfo>();
            TeacherWorkloads = new ObservableCollection<TeacherWorkloadInfo>();
            AcademicCalendars = new ObservableCollection<AcademicCalendarDisplayItem>();
            AcademicCalendarPeriods = new ObservableCollection<AcademicCalendarPeriodDisplayItem>();

            ShowCurriculumPlansCommand = new RelayCommand(parameter => ShowCurriculumPlans());
            ShowTeacherWorkloadsCommand = new RelayCommand(parameter => ShowTeacherWorkloads());
            ShowAcademicCalendarsCommand = new RelayCommand(parameter => ShowAcademicCalendars());

            ImportCurriculumPlanCommand = new RelayCommand(parameter => ImportCurriculumPlan());
            ImportManyCurriculumPlansCommand = new RelayCommand(parameter => ImportManyCurriculumPlans());
            DeleteCurriculumPlanCommand = new RelayCommand(parameter => DeleteCurriculumPlan());
            DeleteSelectedCurriculumPlansCommand = new RelayCommand(parameter => DeleteSelectedCurriculumPlans());

            ImportTeacherWorkloadCommand = new RelayCommand(parameter => ImportTeacherWorkload());
            DeleteTeacherWorkloadCommand = new RelayCommand(parameter => DeleteTeacherWorkload());
            DeleteSelectedTeacherWorkloadsCommand = new RelayCommand(parameter => DeleteSelectedTeacherWorkloads());

            ImportAcademicCalendarCommand = new RelayCommand(parameter => ImportAcademicCalendar());
            DeleteAcademicCalendarCommand = new RelayCommand(parameter => DeleteAcademicCalendar());
            DeleteSelectedAcademicCalendarsCommand = new RelayCommand(parameter => DeleteSelectedAcademicCalendars());

            LoadCurriculumPlans();
            LoadTeacherWorkloads();
            LoadAcademicCalendars();

            ShowCurriculumPlans();
        }

        private void ShowCurriculumPlans ( )
        {
            CurriculumPlansVisibility = Visibility .Visible;
            TeacherWorkloadsVisibility = Visibility .Collapsed;
            AcademicCalendarsVisibility = Visibility .Collapsed;
        }

        private void ShowTeacherWorkloads ( )
        {
            CurriculumPlansVisibility = Visibility .Collapsed;
            TeacherWorkloadsVisibility = Visibility .Visible;
            AcademicCalendarsVisibility = Visibility .Collapsed;
        }

        private void ShowAcademicCalendars ( )
        {
            CurriculumPlansVisibility = Visibility .Collapsed;
            TeacherWorkloadsVisibility = Visibility .Collapsed;
            AcademicCalendarsVisibility = Visibility .Visible;

            LoadAcademicCalendars();
        }

        private void LoadCurriculumPlans ( )
        {
            CurriculumPlans .Clear();

            var plans = _curriculumPlanService .GetAll();

            foreach ( var plan in plans )
                CurriculumPlans .Add(plan);
        }

        private void LoadTeacherWorkloads ( )
        {
            TeacherWorkloads .Clear();

            var workloads = _teacherWorkloadService .GetAll();

            foreach ( var workload in workloads )
                TeacherWorkloads .Add(workload);
        }

        private void LoadAcademicCalendars ( )
        {
            AcademicCalendars .Clear();

            var calendars = _academicCalendarService .GetCalendars();

            foreach ( var calendar in calendars )
                AcademicCalendars .Add(calendar);

            if ( AcademicCalendars .Count > 0 && SelectedAcademicCalendar == null )
                SelectedAcademicCalendar = AcademicCalendars[0];

            if ( AcademicCalendars .Count == 0 )
                AcademicCalendarPeriods .Clear();
        }

        private void LoadAcademicCalendarPeriods ( )
        {
            AcademicCalendarPeriods .Clear();

            if ( SelectedAcademicCalendar == null )
                return;

            var periods = _academicCalendarService .GetPeriods(SelectedAcademicCalendar .Id);

            foreach ( var period in periods )
                AcademicCalendarPeriods .Add(period);
        }

        private string GetConnectionString ( )
        {
            return @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CollegeScheduleBD;Integrated Security=True";
        }

        private void ImportCurriculumPlan ( )
        {
            OpenFileDialog dialog = new OpenFileDialog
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
            OpenFileDialog dialog = new OpenFileDialog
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

            foreach ( string fileName in dialog .FileNames )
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
            CurriculumPlanParser parser = new CurriculumPlanParser();
            var plan = parser .Parse(filePath);

            CurriculumPlanImportService importService =
                new CurriculumPlanImportService(GetConnectionString());

            importService .Save(plan , filePath);
        }

        private void ImportTeacherWorkload ( )
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Выберите файл нагрузки преподавателей" ,
                Filter = "Excel files (*.xls;*.xlsx)|*.xls;*.xlsx" ,
                Multiselect = false
            };

            if ( dialog .ShowDialog() != true )
                return;

            try
            {
                TeacherWorkloadParser parser = new TeacherWorkloadParser();
                var items = parser .Parse(dialog .FileName);

                TeacherWorkloadImportService importService =
                    new TeacherWorkloadImportService(GetConnectionString());

                importService .Save(items);

                LoadTeacherWorkloads();

                ShowTeacherWorkloads();

                MessageBox .Show(
                    "Нагрузка преподавателей успешно импортирована.\n\n" +
                    "Количество записей: " + items .Count ,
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

        private void ImportAcademicCalendar ( )
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Выберите график учебного процесса" ,
                Filter = "Excel files (*.xls;*.xlsx)|*.xls;*.xlsx" ,
                Multiselect = false
            };

            if ( dialog .ShowDialog() != true )
                return;

            try
            {
                // ВАЖНО:
                // Импорт графика учебного процесса НЕ должен создавать новые группы.
                // Группы создаются только при импорте учебных планов.
                // Поэтому перед импортом запоминаем список существующих групп,
                // а после импорта удаляем всё, что случайно было создано графиком.
                HashSet<int> existingGroupIds = GetExistingGroupIds();

                _academicCalendarService .Import(dialog .FileName);

                int removedGroupsCount = DeleteGroupsCreatedByAcademicCalendarImport(existingGroupIds);

                LoadAcademicCalendars();

                ShowAcademicCalendars();

                string message = "График учебного процесса успешно импортирован.";

                if ( removedGroupsCount > 0 )
                {
                    message += "\n\nВнимание: при импорте были найдены лишние названия, похожие на группы." +
                               "\nОни не были оставлены в базе данных." +
                               "\nУдалено лишних групп: " + removedGroupsCount;
                }

                MessageBox .Show(
                    message ,
                    "Импорт завершён" ,
                    MessageBoxButton .OK ,
                    removedGroupsCount > 0 ? MessageBoxImage .Warning : MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка импорта графика учебного процесса:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private HashSet<int> GetExistingGroupIds ( )
        {
            HashSet<int> result = new HashSet<int>();

            using ( SqlConnection connection = new SqlConnection(GetConnectionString()) )
            {
                connection .Open();

                using ( SqlCommand command = new SqlCommand("SELECT Id FROM Groups" , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        result .Add(Convert .ToInt32(reader["Id"]));
                    }
                }
            }

            return result;
        }

        private int DeleteGroupsCreatedByAcademicCalendarImport (HashSet<int> existingGroupIds)
        {
            List<int> newGroupIds = new List<int>();

            using ( SqlConnection connection = new SqlConnection(GetConnectionString()) )
            {
                connection .Open();

                using ( SqlCommand command = new SqlCommand("SELECT Id, Name FROM Groups" , connection) )
                using ( SqlDataReader reader = command .ExecuteReader() )
                {
                    while ( reader .Read() )
                    {
                        int groupId = Convert .ToInt32(reader["Id"]);
                        string groupName = Convert .ToString(reader["Name"]);

                        if ( existingGroupIds .Contains(groupId) )
                            continue;

                
                        newGroupIds .Add(groupId);
                    }
                }

                foreach ( int groupId in newGroupIds )
                {
                    DeleteGroupSafely(connection , groupId);
                }
            }

            return newGroupIds .Count;
        }

        private void DeleteGroupSafely (SqlConnection connection , int groupId)
        {
            // Удаляем только данные, которые могут быть связаны с ошибочно созданной группой.
            // Основная цель — убрать группу, которую создал импорт графика.
            ExecuteNonQuery(connection , "DELETE FROM AcademicCalendarPeriods WHERE GroupId = @GroupId" , groupId);
            ExecuteNonQuery(connection , "DELETE FROM ScheduleEntries WHERE GroupId = @GroupId" , groupId);
            ExecuteNonQuery(connection , "DELETE FROM TeacherSubjectAssignments WHERE GroupId = @GroupId" , groupId);
            ExecuteNonQuery(connection , "DELETE FROM CurriculumPlans WHERE GroupId = @GroupId" , groupId);
            ExecuteNonQuery(connection , "DELETE FROM Groups WHERE Id = @GroupId" , groupId);
        }

        private void ExecuteNonQuery (SqlConnection connection , string sql , int groupId)
        {
            using ( SqlCommand command = new SqlCommand(sql , connection) )
            {
                command .Parameters .AddWithValue("@GroupId" , groupId);
                command .ExecuteNonQuery();
            }
        }

        private void DeleteCurriculumPlan ( )
        {
            if ( SelectedPlan == null )
            {
                MessageBox .Show(
                    "Выберите учебный план для удаления." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                return;
            }

            MessageBoxResult result = MessageBox .Show(
                "Вы действительно хотите удалить учебный план?\n\n" +
                "Группа: " + SelectedPlan .GroupName + "\n" +
                "План: " + SelectedPlan .PlanName + "\n\n" +
                "Все связанные предметы и часы по семестрам будут удалены." ,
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

            MessageBoxResult result = MessageBox .Show(
                "Вы действительно хотите удалить выбранные учебные планы?\n\n" +
                "Количество: " + selectedPlans .Count + "\n\n" +
                "Все связанные предметы и часы по семестрам будут удалены." ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Warning);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                foreach ( var plan in selectedPlans )
                    _curriculumPlanService .Delete(plan .Id);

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
            {
                MessageBox .Show(
                    "Выберите запись нагрузки для удаления." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                return;
            }

            MessageBoxResult result = MessageBox .Show(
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

            MessageBoxResult result = MessageBox .Show(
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
                    _teacherWorkloadService .Delete(item .Id);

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

        private void DeleteAcademicCalendar ( )
        {
            if ( SelectedAcademicCalendar == null )
            {
                MessageBox .Show(
                    "Выберите график учебного процесса для удаления." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                return;
            }

            MessageBoxResult result = MessageBox .Show(
                "Удалить выбранный график учебного процесса?\n\n" +
                "Учебный год: " + SelectedAcademicCalendar .AcademicYear + "\n" +
                "Файл: " + SelectedAcademicCalendar .SourceFileName + "\n\n" +
                "Все связанные периоды будут удалены." ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Warning);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                _academicCalendarService .DeleteCalendar(SelectedAcademicCalendar .Id);

                SelectedAcademicCalendar = null;

                LoadAcademicCalendars();

                ShowAcademicCalendars();

                MessageBox .Show(
                    "График учебного процесса удалён." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка удаления графика учебного процесса:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }

        private void DeleteSelectedAcademicCalendars ( )
        {
            var selectedItems = AcademicCalendars
                .Where(x => x .IsSelected)
                .ToList();

            if ( selectedItems .Count == 0 )
            {
                MessageBox .Show(
                    "Выберите хотя бы один график для удаления." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);

                return;
            }

            MessageBoxResult result = MessageBox .Show(
                "Удалить выбранные графики учебного процесса?\n\n" +
                "Количество: " + selectedItems .Count + "\n\n" +
                "Все связанные периоды будут удалены." ,
                "Подтверждение удаления" ,
                MessageBoxButton .YesNo ,
                MessageBoxImage .Warning);

            if ( result != MessageBoxResult .Yes )
                return;

            try
            {
                foreach ( var item in selectedItems )
                    _academicCalendarService .DeleteCalendar(item .Id);

                SelectedAcademicCalendar = null;

                LoadAcademicCalendars();

                ShowAcademicCalendars();

                MessageBox .Show(
                    "Выбранные графики учебного процесса удалены." ,
                    "Удаление" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Information);
            }
            catch ( Exception ex )
            {
                MessageBox .Show(
                    "Ошибка удаления графиков учебного процесса:\n\n" + ex .Message ,
                    "Ошибка" ,
                    MessageBoxButton .OK ,
                    MessageBoxImage .Error);
            }
        }
    }
}