using System.Drawing;
using System.Runtime.Serialization;
using DeepSeekWorkTime.UI;

namespace DeepSeekWorkTime.Settings
{
    /// <summary>
    /// Сохраняемые настройки виджета. Новые поля добавляются сюда и получают
    /// значения по умолчанию, чтобы старые файлы настроек оставались читаемыми.
    /// </summary>
    [DataContract]
    public sealed class WidgetSettings
    {
        public WidgetSettings()
        {
            ThemeName = WidgetThemeRules.ToStorageValue(WidgetTheme.Dark);
        }

        [DataMember(Name = "utc", EmitDefaultValue = true)]
        public bool UseUtc { get; set; }

        [DataMember(Name = "left", EmitDefaultValue = true)]
        public int? Left { get; set; }

        [DataMember(Name = "top", EmitDefaultValue = true)]
        public int? Top { get; set; }

        [DataMember(Name = "theme", EmitDefaultValue = true)]
        public string ThemeName { get; set; }

        public WidgetTheme Theme
        {
            get { return WidgetThemeRules.Parse(ThemeName); }
            set { ThemeName = WidgetThemeRules.ToStorageValue(value); }
        }

        public Point? GetSavedPosition()
        {
            if (Left.HasValue && Top.HasValue)
            {
                return new Point(Left.Value, Top.Value);
            }

            return null;
        }

        public void SetSavedPosition(Point position)
        {
            Left = position.X;
            Top = position.Y;
        }
    }
}
