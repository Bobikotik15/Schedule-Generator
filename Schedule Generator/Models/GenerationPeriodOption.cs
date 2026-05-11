using System;

namespace Schedule_Generator .Models
{
    public class GenerationPeriodOption
    {
        public string Name { get; set; } = string .Empty;

        // Русское название для отображения в ComboBox.
        public string DisplayName
        {
            get => Name;
            set => Name = value;
        }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Семестр периода. Нужен сервису генерации.
        public int Semester { get; set; }

        // Режим генерации: весь семестр или выбранный двухмесячный период.
        public bool IsWholeSemester { get; set; }

        public override string ToString ( )
        {
            return $"{DisplayName} | {StartDate:dd.MM.yyyy} — {EndDate:dd.MM.yyyy}";
        }
    }
}
