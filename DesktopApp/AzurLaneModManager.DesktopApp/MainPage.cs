using Microsoft.Maui.Controls;

namespace AzurLaneModManager.DesktopApp;

public class MainPage : ContentPage
{
    public MainPage()
    {
        Title = "AzurLaneModManager.DesktopApp";
        Content = new VerticalStackLayout
        {
            Padding = 24,
            Children =
            {
                new Label
                {
                    HorizontalOptions = LayoutOptions.Center,
                    Text = "Azur Lane Mod Manager Desktop App",
                    VerticalOptions = LayoutOptions.Center
                }
            }
        };
    }
}
