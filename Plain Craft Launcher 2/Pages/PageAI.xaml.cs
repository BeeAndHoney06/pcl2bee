using System.Text;
using System.Windows.Input;
using PCL.Core.App.Localization;
using PCL.Modules.AI;

namespace PCL;

public partial class PageAI : MyPageRight
{
    private readonly StringBuilder _transcript = new();
    private bool _sending;

    public PageAI()
    {
        InitializeComponent();
        ResetTranscript();
    }

    private void ResetTranscript()
    {
        _transcript.Clear();
        _transcript.Append(Lang.Text("AI.Page.Welcome"));
        RefreshOutput();
    }

    /// <summary>
    ///     由主页面的 AI 输入框调用。切页动画尚未结束时也可以直接发送，
    ///     回复会先写入对话记录，页面显示出来后就能看到。
    /// </summary>
    public void SendMessageFromMain(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;
        TxtInput.Text = message.Trim();
        _ = SendMessageAsync();
    }

    private void BtnSend_Click(object sender, EventArgs e) => _ = SendMessageAsync();

    private void BtnClear_Click(object sender, EventArgs e)
    {
        if (_sending)
            return;
        ResetTranscript();
        TxtInput.Focus();
    }

    private void BtnSettings_Click(object sender, EventArgs e) => ModMain.frmMain?.ShowAiSettings();

    private void TxtInput_KeyDown(object sender, KeyEventArgs e)
    {
        // 输入法组字时按回车是上屏，不能当作发送
        if (e.Key != Key.Enter)
            return;
        if (Keyboard.Modifiers == ModifierKeys.Shift)
            return;
        e.Handled = true;
        _ = SendMessageAsync();
    }

    private async Task SendMessageAsync()
    {
        if (_sending)
            return;
        var message = TxtInput.Text?.Trim();
        if (string.IsNullOrWhiteSpace(message))
            return;

        TxtInput.Text = "";
        _sending = true;
        BtnSend.IsEnabled = false;
        BtnClear.IsEnabled = false;
        if (string.IsNullOrWhiteSpace(_transcript.ToString().Trim()))
            ResetTranscript();
        AppendLine($"{Lang.Text("AI.Dialog.UserPrefix")} {message}");
        AppendLine("");
        var thinkingText = Lang.Text("AI.Dialog.Thinking");
        Append(thinkingText);
        try
        {
            var response = await AiChatService.SendAsync(message);
            RemoveTail(thinkingText.Length);
            await AppendStreamAsync(response);
            _transcript.AppendLine();
            _transcript.AppendLine();
            RefreshOutput();
        }
        catch (Exception ex)
        {
            RemoveTail(thinkingText.Length);
            AppendLine($"{Lang.Text("AI.Dialog.Error")} {ex.Message}");
        }
        finally
        {
            _sending = false;
            BtnSend.IsEnabled = true;
            BtnClear.IsEnabled = true;
            TxtInput.Focus();
        }
    }

    /// <summary>
    ///     逐段追加回复内容，既保留了打字机效果，也不会因为超长回复而卡住太久。
    /// </summary>
    private async Task AppendStreamAsync(string text)
    {
        if (string.IsNullOrEmpty(text))
            return;
        var chunkSize = Math.Max(4, text.Length / 120);
        for (var i = 0; i < text.Length; i += chunkSize)
        {
            var length = Math.Min(chunkSize, text.Length - i);
            _transcript.Append(text, i, length);
            RefreshOutput();
            if (i + chunkSize < text.Length)
                await Task.Delay(12);
        }
    }

    private void Append(string text)
    {
        _transcript.Append(text);
        RefreshOutput();
    }

    private void AppendLine(string text)
    {
        _transcript.AppendLine(text);
        RefreshOutput();
    }

    private void RemoveTail(int length)
    {
        if (length <= 0 || _transcript.Length == 0)
            return;
        _transcript.Length = Math.Max(0, _transcript.Length - length);
        RefreshOutput();
    }

    private void RefreshOutput()
    {
        TxtOutput.Text = _transcript.ToString();
        PanChatScroll.ScrollToEnd();
    }
}
