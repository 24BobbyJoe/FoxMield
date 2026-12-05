namespace FoxMield.Components.Models
{
    public class UserPreferences
    {
        public string AccentColor { get; set; } = "#e03547";

        public string Theme { get; set; } = "dark";

        public string DefaultDeckView { get; set; } = "list";

        public string HoverPopupPosition { get; set; } = "right";

        public double? HoverPopupXPercent { get; set; }

        public double? HoverPopupYPercent { get; set; }
    }
}