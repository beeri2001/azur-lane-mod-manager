namespace AzurLaneModManager.MobileApp.Pages;

public class MainPage : ContentPage
{
    public MainPage()
    {
        Title = "AzurLaneModManager.MobileApp";
        Content = new VerticalStackLayout
        {
            Padding = 24,
            Children =
            {
                new Label
                {
                    HorizontalOptions = LayoutOptions.Center,
                    Text = "Azur Lane Mod Manager Mobile App",
                    VerticalOptions = LayoutOptions.Center
                }
            }
        };
    }
}
