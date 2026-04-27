using Schedule_Generator .Core;
using System .Collections .ObjectModel;
using System .Windows;

namespace Schedule_Generator .ViewModels
{
    public class ScheduleGenerationViewModel : BaseViewModel
    {
        private string _selectedSemester;
        private string _selectedPeriod;
        private string _selectedMode;
        private bool _considerTeacherConflicts = true;
        private bool _considerRoomConflicts = true;
        private bool _considerWindows = true;
        private bool _considerWeeklyLoad = true;
        private string _generationResult;

        public string Title => "Генерация расписания";
        public string Description => "Настройка параметров и запуск генерации расписания.";

        public ObservableCollection<string> Semesters { get; }
        public ObservableCollection<string> Periods { get; }
        public ObservableCollection<string> Modes { get; }

        public string SelectedSemester
        {
            get => _selectedSemester;
            set => SetProperty(ref _selectedSemester , value);
        }

        public string SelectedPeriod
        {
            get => _selectedPeriod;
            set => SetProperty(ref _selectedPeriod , value);
        }

        public string SelectedMode
        {
            get => _selectedMode;
            set => SetProperty(ref _selectedMode , value);
        }

        public bool ConsiderTeacherConflicts
        {
            get => _considerTeacherConflicts;
            set => SetProperty(ref _considerTeacherConflicts , value);
        }

        public bool ConsiderRoomConflicts
        {
            get => _considerRoomConflicts;
            set => SetProperty(ref _considerRoomConflicts , value);
        }

        public bool ConsiderWindows
        {
            get => _considerWindows;
            set => SetProperty(ref _considerWindows , value);
        }

        public bool ConsiderWeeklyLoad
        {
            get => _considerWeeklyLoad;
            set => SetProperty(ref _considerWeeklyLoad , value);
        }

        public string GenerationResult
        {
            get => _generationResult;
            set => SetProperty(ref _generationResult , value);
        }

        public RelayCommand GenerateCommand { get; }
        public RelayCommand ClearCommand { get; }

        public ScheduleGenerationViewModel ( )
        {
            Semesters = new ObservableCollection<string>
            {
                "1 семестр",
                "2 семестр"
            };

            Periods = new ObservableCollection<string>
            {
                "Сентябрь - Октябрь",
                "Ноябрь - Декабрь",
                "Январь - Февраль",
                "Март - Апрель"
            };

            Modes = new ObservableCollection<string>
            {
                "Автоматическая генерация",
                "Генерация с учетом приоритетов",
                "Тестовый режим"
            };

            SelectedSemester = Semesters[0];
            SelectedPeriod = Periods[0];
            SelectedMode = Modes[0];

            GenerationResult = "Результат генерации пока отсутствует.";

            GenerateCommand = new RelayCommand(_ => GenerateSchedule());
            ClearCommand = new RelayCommand(_ => ClearResult());
        }

        private void GenerateSchedule ( )
        {
            if ( string .IsNullOrWhiteSpace(SelectedSemester) ||
                string .IsNullOrWhiteSpace(SelectedPeriod) ||
                string .IsNullOrWhiteSpace(SelectedMode) )
            {
                MessageBox .Show("Заполните все параметры генерации." ,
                                "Ошибка" ,
                                MessageBoxButton .OK ,
                                MessageBoxImage .Warning);
                return;
            }

            GenerationResult =
                $"Параметры генерации:\n\n" +
                $"Семестр: {SelectedSemester}\n" +
                $"Период: {SelectedPeriod}\n" +
                $"Режим: {SelectedMode}\n\n" +
                $"Ограничения:\n" +
                $"- Учитывать конфликты преподавателей: {(ConsiderTeacherConflicts ? "Да" : "Нет")}\n" +
                $"- Учитывать конфликты кабинетов: {(ConsiderRoomConflicts ? "Да" : "Нет")}\n" +
                $"- Учитывать окна в расписании: {(ConsiderWindows ? "Да" : "Нет")}\n" +
                $"- Учитывать недельную нагрузку: {(ConsiderWeeklyLoad ? "Да" : "Нет")}\n\n" +
                $"Тестовая генерация выполнена успешно.\n" +
                $"После подключения базы данных и алгоритма здесь будет выводиться реальный результат.";
        }

        private void ClearResult ( )
        {
            GenerationResult = "Результат генерации пока отсутствует.";
        }
    }
}