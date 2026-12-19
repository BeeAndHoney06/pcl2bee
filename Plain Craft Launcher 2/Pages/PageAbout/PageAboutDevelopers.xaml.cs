using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using PCL.Core.App.Localization;

namespace PCL;

public partial class PageAboutDevelopers
{
    public PageAboutDevelopers()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            LocalizationService.LanguageChanged += ReloadDevelopers;
            ReloadDevelopers();
        };
        Unloaded += (_, _) => LocalizationService.LanguageChanged -= ReloadDevelopers;
    }

    private void ReloadDevelopers()
    {
        DeveloperList.ItemsSource = null;
        HintStatus.Visibility = Visibility.Collapsed;
        try
        {
            using var stream = typeof(PageAboutDevelopers).Assembly.GetManifestResourceStream("PCL.devinfo.json")
                ?? throw new FileNotFoundException("找不到内嵌开发者名单资源 PCL.devinfo.json");
            using var document = JsonDocument.Parse(stream, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
            var developers = new List<DeveloperEntry>();
            foreach (var item in document.RootElement.GetProperty("developers").EnumerateArray())
            {
                var name = ReadText(item, "name");
                if (string.IsNullOrWhiteSpace(name))
                    continue;
                developers.Add(new DeveloperEntry(name, ReadText(item, "description"),
                    ReadLink(item, "bilibili"), ReadLink(item, "github"), ReadLink(item, "website")));
            }

            DeveloperList.ItemsSource = developers;
            if (developers.Count == 0)
                ShowStatus("About.Developers.Empty");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
                                   or InvalidOperationException or KeyNotFoundException)
        {
            ModBase.Log(ex, "[About] 无法读取内嵌开发者名单 devinfo.json", ModBase.LogLevel.Debug);
            ShowStatus("About.Developers.Error");
        }
    }

    private void ShowStatus(string key)
    {
        HintStatus.Text = Lang.Text(key);
        HintStatus.Visibility = Visibility.Visible;
    }

    private static string ReadText(JsonElement item, string property)
    {
        if (!item.TryGetProperty(property, out var value)) return "";
        if (value.ValueKind == JsonValueKind.String) return value.GetString() ?? "";
        if (value.ValueKind != JsonValueKind.Object) return "";
        var language = LocalizationService.CurrentLanguage.Code;
        foreach (var key in new[] { language, language.Split('-')[0], "default", "en-US", "zh-CN" })
            if (value.TryGetProperty(key, out var translation) && translation.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(translation.GetString()))
                return translation.GetString()!;
        foreach (var translation in value.EnumerateObject())
            if (translation.Value.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(translation.Value.GetString()))
                return translation.Value.GetString()!;
        return "";
    }

    private static string ReadLink(JsonElement item, string property)
    {
        if (!item.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String) return "";
        var link = value.GetString()?.Trim();
        return IsWebLink(link) ? link! : "";
    }

    private static bool IsWebLink(string? link) => Uri.TryCreate(link, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    private void Link_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is MyButton { Tag: string link } && IsWebLink(link))
            ModBase.OpenWebsite(link);
    }

    public sealed record DeveloperEntry(string Name, string Description, string Bilibili, string GitHub, string Website)
    {
        public bool HasBilibili => IsWebLink(Bilibili);
        public bool HasGitHub => IsWebLink(GitHub);
        public bool HasWebsite => IsWebLink(Website);
    }
}