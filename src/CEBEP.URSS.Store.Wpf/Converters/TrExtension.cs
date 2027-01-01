using System;
using System.Windows.Markup;
using CEBEP.URSS.Store.Core.Models;
using CEBEP.URSS.Store.Wpf.Services;

namespace CEBEP.URSS.Store.Wpf.Converters
{
    [MarkupExtensionReturnType(typeof(string))]
    public class TrExtension : MarkupExtension
    {
        public string Key { get; set; }

        public TrExtension() { }

        public TrExtension(string key)
        {
            Key = key;
        }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (string.IsNullOrEmpty(Key))
                return string.Empty;

            // Get the localization service from the service provider or use a static reference
            var localizationService = App.Services?.GetService(typeof(ILocalizationService)) as ILocalizationService;
            if (localizationService != null)
            {
                return localizationService.Translate(Key);
            }

            // Fallback: return the key itself if service not available
            return Key;
        }
    }
}