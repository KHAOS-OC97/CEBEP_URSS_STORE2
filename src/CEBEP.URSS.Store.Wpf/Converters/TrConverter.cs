using System;
using System.Globalization;
using System.Windows.Data;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.Converters
{
    public class TrConverter : IValueConverter
    {
        private ILocalizationService _localizationService;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (_localizationService == null)
            {
                _localizationService = App.Services?.GetService(typeof(ILocalizationService)) as ILocalizationService;
            }

            if (_localizationService != null && parameter is string key)
            {
                return _localizationService.Translate(key);
            }

            return value?.ToString() ?? string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}