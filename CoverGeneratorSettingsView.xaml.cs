using System.Windows;
using System.Windows.Controls;

namespace CoverGenerator
{
    public partial class CoverGeneratorSettingsView : UserControl
    {
        public CoverGeneratorSettingsView()
        {
            InitializeComponent();
        }

        private void BrowseBackground_Click(object sender, RoutedEventArgs e)
        {
            var path = CoverGeneratorPlugin.Api.Dialogs.SelectFile("Image files|*.png;*.jpg;*.jpeg;*.bmp;*.gif");
            if (!string.IsNullOrEmpty(path) && DataContext is CoverGeneratorSettings s)
                s.BackgroundPath = path;
        }

        private void BrowseLogo_Click(object sender, RoutedEventArgs e)
        {
            var path = CoverGeneratorPlugin.Api.Dialogs.SelectFile("Image files|*.png;*.jpg;*.jpeg;*.bmp;*.gif");
            if (!string.IsNullOrEmpty(path) && DataContext is CoverGeneratorSettings s)
                s.CustomLogoPath = path;
        }
    }
}
