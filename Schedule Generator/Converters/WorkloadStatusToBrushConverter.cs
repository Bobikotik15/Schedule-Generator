using System;
using System .Globalization;
using System .Windows .Data;
using System .Windows .Media;

namespace Schedule_Generator .Converters
{
    public class WorkloadStatusToBrushConverter : IValueConverter
    {
        public object Convert (object value , Type targetType , object parameter , CultureInfo culture)
        {
            string status = value == null ? string .Empty : value .ToString() .Trim() .ToLower();

            if ( status .Contains("назнач") || status == "assigned" )
                return new SolidColorBrush(Color .FromRgb(224 , 247 , 234));

            if ( status .Contains("ваканс") || status == "vacancy" )
                return new SolidColorBrush(Color .FromRgb(255 , 247 , 214));

            if ( status .Contains("част") || status == "partial" )
                return new SolidColorBrush(Color .FromRgb(255 , 237 , 213));

            return Brushes .White;
        }

        public object ConvertBack (object value , Type targetType , object parameter , CultureInfo culture)
        {
            return Binding .DoNothing;
        }
    }
}
