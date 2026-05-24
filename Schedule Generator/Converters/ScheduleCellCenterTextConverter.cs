using System;
using System .Globalization;
using System .Linq;
using System .Windows;
using System .Windows .Controls;
using System .Windows .Data;
using System .Windows .Media;

namespace Schedule_Generator .Converters
{
    public class ScheduleCellCenterTextConverter : IValueConverter
    {
        public object Convert (object value , Type targetType , object parameter , CultureInfo culture)
        {
            string text = value == null ? string .Empty : value .ToString();

            var panel = new StackPanel
            {
                Orientation = Orientation .Vertical ,
                HorizontalAlignment = HorizontalAlignment .Center ,
                VerticalAlignment = VerticalAlignment .Center
            };

            string[] lines = text
                .Replace("\r\n" , "\n")
                .Split(new[] { '\n' } , StringSplitOptions .RemoveEmptyEntries)
                .Select(x => x .Trim())
                .Where(x => !string .IsNullOrWhiteSpace(x))
                .ToArray();

            if ( lines .Length == 0 )
                return panel;

            var subjectText = new TextBlock
            {
                Text = lines[0] ,
                FontSize = 13 ,
                FontWeight = FontWeights .Bold ,
                TextAlignment = TextAlignment .Center ,
                TextWrapping = TextWrapping .Wrap ,
                Foreground = Brushes .Black ,
                HorizontalAlignment = HorizontalAlignment .Center ,
                LineHeight = 17
            };

            panel .Children .Add(subjectText);

            if ( lines .Length > 1 )
            {
                string teacher = string .Join(Environment .NewLine , lines .Skip(1));

                var teacherText = new TextBlock
                {
                    Text = teacher ,
                    FontSize = 12 ,
                    FontWeight = FontWeights .Normal ,
                    TextAlignment = TextAlignment .Center ,
                    TextWrapping = TextWrapping .Wrap ,
                    Foreground = Brushes .Black ,
                    HorizontalAlignment = HorizontalAlignment .Center ,
                    LineHeight = 16 ,
                    Margin = new Thickness(0 , 2 , 0 , 0)
                };

                panel .Children .Add(teacherText);
            }

            return panel;
        }

        public object ConvertBack (object value , Type targetType , object parameter , CultureInfo culture)
        {
            return Binding .DoNothing;
        }
    }
}
