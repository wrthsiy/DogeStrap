using System.Windows.Controls;

namespace Bloxstrap.UI.Elements.About.Pages
{
    /// <summary>
    /// Interaction logic for LicensesPage.xaml
    /// </summary>
    public partial class LicensesPage
    {
        public LicensesPage()
        {
            InitializeComponent();

            const string prefix = "Licenses.";
            var assembly = typeof(LicensesPage).Assembly;
            foreach (string name in assembly.GetManifestResourceNames()
                         .Where(n => n.StartsWith(prefix, StringComparison.Ordinal)).Order())
            {
                using var stream = assembly.GetManifestResourceStream(name)!;
                using var reader = new System.IO.StreamReader(stream);
                LicenseTexts.Children.Add(new Expander
                {
                    Header = name[prefix.Length..^4].Replace("License - ", ""),
                    Content = new TextBox
                    {
                        Text = reader.ReadToEnd(),
                        IsReadOnly = true,
                        TextWrapping = System.Windows.TextWrapping.Wrap,
                        MaxHeight = 320,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                    }
                });
            }
        }
    }
}
