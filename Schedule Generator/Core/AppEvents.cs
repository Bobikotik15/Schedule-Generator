using System;

namespace Schedule_Generator .Core
{
    public static class AppEvents
    {
        public static event Action CurriculumPlansChanged;

        public static void RaiseCurriculumPlansChanged ( )
        {
            CurriculumPlansChanged?.Invoke();
        }
    }
}