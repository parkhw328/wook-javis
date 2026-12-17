using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using WookJavis.Core;

namespace WookJavis.Windows;

public partial class ChatRequestDialog : Window
{
    public SkillRequest? Request { get; private set; }

    // No window title, accessibility data or command text is included in the clipboard template.
    private const string Guide = """
        Windows 앱 wJavis에서 미리 볼 요청 한 건을 만들어 주세요.
        정확한 창 제목과 버튼 또는 입력칸 이름이 불명확하면 먼저 물어보세요.
        정보가 충분하면 아래 형식 중 하나를 골라 실제 요청에 맞춘 JSON 코드 블록 하나만 답하세요.
        {"version":1,"window":"계산기","action":"read"}
        {"version":1,"window":"계산기","action":"buttons"}
        {"version":1,"window":"계산기","action":"press","target":"7"}
        {"version":1,"window":"주소록","action":"fill","target":"이름","text":"김민수"}
        read는 화면 읽기, buttons는 버튼 목록, press는 버튼 한 번, fill은 입력칸의 전체 값을 요청한 문구로 교체합니다.
        다른 키, 비밀번호, 승인 명령은 넣지 마세요. 실행했다고 말하지 마세요.
        내 요청은 다음과 같습니다.
        """;

    public ChatRequestDialog()
    {
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        UpdateHelp();
        Loaded += (_, _) => Response.Focus();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        App.StyleCaption(this);
    }

    private void CopyPrompt(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(Guide + Environment.NewLine);
            CopyGuide.Content = "복사 완료";
        }
        catch (ExternalException)
        {
            ShowError("클립보드를 사용할 수 없습니다. 잠시 후 다시 복사하세요.");
        }
    }

    private void PasteResponse(object sender, RoutedEventArgs e)
    {
        try
        {
            var text = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(text) || text.Length > SkillRequest.ByteLimit)
            {
                ShowError("AI의 답변에서 8 KB 이하의 코드 하나를 복사한 뒤 붙여넣으세요.");
                return;
            }
            Response.Focus();
            Response.SelectAll();
            Response.SelectedText = text;
        }
        catch (ExternalException)
        {
            ShowError("클립보드를 사용할 수 없습니다. 입력칸에 직접 붙여넣으세요.");
        }
    }

    private void UseExample(object sender, RoutedEventArgs e)
    {
        Response.Text = """{"version":1,"window":"계산기","action":"read"}""";
        Response.Focus();
    }

    private void Edited(object sender, RoutedEventArgs e) => UpdateHelp();

    private void UpdateHelp()
    {
        ReviewResponse.IsEnabled = !string.IsNullOrWhiteSpace(Response.Text);
        Sample.IsEnabled = !ReviewResponse.IsEnabled;
        Help.Foreground = (Brush)FindResource("Quiet");
        Help.Text = "답변의 코드만 붙여넣으세요. 이 PC에서만 확인하며, 버튼과 입력 동작은 별도로 승인해야 합니다.";
    }

    private void ShowError(string error)
    {
        Help.Foreground = (Brush)FindResource("Amber");
        Help.Text = error;
    }

    private void ParseResponse(object sender, RoutedEventArgs e)
    {
        try
        {
            Request = SkillRequest.ParsePasted(Response.Text);
            DialogResult = true;
        }
        catch (InvalidDataException)
        {
            ShowError("요청을 읽을 수 없습니다. 설명 문구 없이 JSON 코드 하나만 붙여넣으세요. 최대 8 KB까지 가능합니다.");
            Response.Focus();
        }
    }
}
