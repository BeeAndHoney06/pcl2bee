using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PCL.Core.App;
using PCL.Core.App.Localization;
using PCL.Modules.AI;

namespace PCL;

/// <summary>
///     AI 设置面板。作为主窗口内的模态卡片显示，直接复用主窗口的主题资源，
///     因此不会像独立窗口那样出现与主界面割裂的配色与控件样式。
/// </summary>
public partial class AiSettingsPanel : UserControl
{
    private const string DefaultBaseUrl = "https://api.anthropic.com";
    private const string DefaultModel = "claude-3-5-sonnet-20241022";

    private bool _detecting;

    public AiSettingsPanel()
    {
        InitializeComponent();
        LoadFromConfig();
    }

    /// <summary>
    ///     用户点击关闭、取消或保存后触发，由主窗口负责隐藏面板。
    /// </summary>
    public event Action? CloseRequested;

    /// <summary>
    ///     从配置重新载入各输入框内容。
    /// </summary>
    public void LoadFromConfig()
    {
        TxtApiKey.Text = Config.System.AiApiKey ?? "";
        TxtBaseUrl.Text = Config.System.AiBaseUrl ?? "";
        CmbModel.Items.Clear();
        foreach (var model in new[] { DefaultModel, "claude-3-5-haiku-20241022", "claude-3-opus-20240229" })
            CmbModel.Items.Add(model);
        CmbModel.Text = Config.System.AiModel ?? DefaultModel;
        SetStatus("", false);
        BtnDetect.IsEnabled = !_detecting;
        BtnSave.IsEnabled = true;
    }

    public void FocusInput()
    {
        TxtApiKey.Focus();
        TxtApiKey.CaretIndex = TxtApiKey.Text.Length;
    }

    private void BtnClose_Click(object sender, EventArgs e) => CloseRequested?.Invoke();

    private void BtnCancel_Click(object sender, MouseButtonEventArgs e) => CloseRequested?.Invoke();

    private void BtnSave_Click(object sender, MouseButtonEventArgs e) => Save();

    private void Panel_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        // 下拉框展开时应交给它自己处理
        if (CmbModel.IsDropDownOpen)
            return;
        Save();
        e.Handled = true;
    }

    private void Save()
    {
        var baseUrl = NormalizeBaseUrl(TxtBaseUrl.Text ?? "");
        if (baseUrl.Length > 0 && !IsAbsoluteHttpUrl(baseUrl))
        {
            SetStatus(Lang.Text("AI.Settings.InvalidBaseUrl"), true);
            TxtBaseUrl.Focus();
            return;
        }

        Config.System.AiApiKey = TxtApiKey.Text?.Trim() ?? "";
        Config.System.AiBaseUrl = baseUrl.Length == 0 ? DefaultBaseUrl : baseUrl;
        var model = CmbModel.Text?.Trim() ?? "";
        Config.System.AiModel = model.Length == 0 ? DefaultModel : model;
        CloseRequested?.Invoke();
        // 提示显示在主窗口底层，先收起面板再提示，否则会被遮罩挡住
        HintService.Hint(Lang.Text("AI.Settings.Saved"), HintType.Success);
    }

    private async void BtnDetect_Click(object sender, MouseButtonEventArgs e)
    {
        if (_detecting)
            return;
        var baseUrl = NormalizeBaseUrl(TxtBaseUrl.Text ?? "");
        if (baseUrl.Length > 0 && !IsAbsoluteHttpUrl(baseUrl))
        {
            SetStatus(Lang.Text("AI.Settings.InvalidBaseUrl"), true);
            TxtBaseUrl.Focus();
            return;
        }

        _detecting = true;
        BtnDetect.IsEnabled = false;
        BtnSave.IsEnabled = false;
        SetStatus(Lang.Text("AI.Settings.Detecting"), false);
        try
        {
            var models = await AiChatService.DetectModelsAsync(TxtApiKey.Text?.Trim() ?? "", baseUrl);
            var previous = CmbModel.Text?.Trim() ?? "";
            CmbModel.Items.Clear();
            foreach (var model in models)
                CmbModel.Items.Add(model);
            if (models.Count == 0)
            {
                SetStatus(Lang.Text("AI.Settings.DetectEmpty"), true);
            }
            else
            {
                CmbModel.Text = models.Contains(previous) ? previous : models[0];
                SetStatus(Lang.Text("AI.Settings.DetectSuccess", models.Count), false);
            }
        }
        catch (Exception ex)
        {
            SetStatus(Lang.Text("AI.Settings.DetectFailed", ex.Message), true);
        }
        finally
        {
            _detecting = false;
            BtnDetect.IsEnabled = true;
            BtnSave.IsEnabled = true;
        }
    }

    private void SetStatus(string text, bool isError)
    {
        LabStatus.Text = text;
        LabStatus.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        LabStatus.SetResourceReference(TextBlock.ForegroundProperty,
            isError ? "ColorBrushRedLight" : "ColorBrushGray3");
    }

    /// <summary>
    ///     允许用户省略协议头，与 AiChatService 的处理保持一致。
    /// </summary>
    private static string NormalizeBaseUrl(string value)
    {
        var url = value.Trim();
        if (url.Length == 0)
            return "";
        if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            url = "https://" + url;
        return url.TrimEnd('/');
    }

    private static bool IsAbsoluteHttpUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
