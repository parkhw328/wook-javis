<div align="center">
  <img src="assets/wook-javis.png" width="136" height="136" alt="민트색 W 음성 파형이 주황색 마우스 포인터로 이어지는 Wook Javis 로고">
  <h1>Wook Javis</h1>
  <p><b>Whisper to Action</b></p>
  <p>한국어로 말하고, 선택한 Windows 창에서 실행할 동작을 직접 확인하세요.</p>
  <p>
    <a href="https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml"><img alt="Windows 빌드 및 테스트" src="https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml/badge.svg"></a>
    <a href="LICENSE"><img alt="MIT 라이선스" src="https://img.shields.io/badge/license-MIT-147765"></a>
  </p>
  <p><a href="#start">시작하기</a> · <a href="#commands">명령 예시</a> · <a href="#models">모델 연결</a> · <a href="#build">소스 빌드</a></p>
</div>

**“숫자 7 눌러 줘.”** 로컬 Whisper가 음성을 문장으로 바꿉니다. 미리보기에 계산기와 7 버튼이 표시되면 **한 번 실행**을 누르세요. Wook Javis가 Windows 접근성 API로 해당 버튼을 한 번 호출합니다.

기본 명령에는 API 키나 별도 언어 모델 서버가 필요 없습니다. 음성 인식 결과를 직접 수정하거나 처음부터 키보드로 입력해도 됩니다.

<a id="start"></a>
## 시작하기

**Windows 11 x64 미리보기 버전**입니다. 음성 인식에는 AVX2·FMA·F16C를 지원하는 CPU와 [Visual C++ x64 재배포 패키지](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist)가 필요합니다. [Whisper.net 실행 조건](https://github.com/sandrohanea/whisper.net#whispernetruntime)도 확인하세요.

1. [Windows 빌드 목록](https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml)에서 최근 성공한 **main** 실행을 열고, 하단 **Artifacts**의 **WookJavis-win-x64**를 받습니다. 다운로드에는 GitHub 로그인이 필요합니다. 직접 빌드하려면 [소스 빌드](#build)를 참고하세요.
2. ZIP 전체를 새 폴더에 풀고 **WookJavis.exe**를 일반 사용자로 실행합니다. 빌드에는 .NET 런타임이 포함됩니다. 실행 파일은 코드 서명 전입니다.
3. Windows **계산기**를 열어 둡니다. Wook Javis에서 **새로 고침**을 누르고 **대상 창**에서 계산기를 고릅니다. **명령 해석**은 **기본 명령**으로 둡니다.
4. 입력칸에 `7 눌러 줘`를 적고 **미리보기**를 누릅니다. 표시된 창과 버튼 이름을 확인하고 **한 번 실행**을 누릅니다. 계산기 표시값이 7로 바뀌었는지 확인하세요.
5. 음성으로 사용하려면 **Whisper 받기**를 누릅니다. [다국어 Whisper small Q5_1](https://huggingface.co/ggerganov/whisper.cpp/blob/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-small-q5_1.bin) 파일 약 190 MB를 한 번 받고 SHA-256을 확인합니다.
6. **녹음 시작**을 누르고 한 문장으로 말한 뒤 **녹음 종료**를 누릅니다. 받아쓴 문장을 확인하고 4단계처럼 미리보기와 승인을 진행합니다.

| 조작 | 동작 |
| --- | --- |
| <kbd>Ctrl</kbd> + <kbd>Space</kbd> | Wook Javis 창에서 녹음 시작·종료. 최대 15초 후 자동 종료 |
| <kbd>Esc</kbd> | 녹음, 분석, 다운로드 또는 대기 중인 미리보기 취소 |
| **한 번 실행** | 현재 미리보기에 있는 동작 한 건만 요청 |

이미 전달한 동작은 Esc로 취소할 수 없습니다. 녹음 파일과 대화 기록은 저장하지 않습니다. 모델 파일은 `%LOCALAPPDATA%\WookJavis\Models\ggml-small-q5_1.bin`에 있습니다. 오프라인 PC에서는 위 링크에서 받은 동일한 파일을 이 경로에 복사해도 됩니다.

<a id="commands"></a>
## 명령 예시

| 기본 명령 | 예상 결과 |
| --- | --- |
| `버튼 목록` | 선택한 창에서 이름을 읽을 수 있는 버튼을 나열합니다. |
| `숫자 칠 버튼을 눌러 주세요` | 이름이 7인 버튼을 찾아 실행 전 보여 줍니다. |
| `확인 버튼 눌러 줘` | 확인 버튼이 하나일 때만 실행을 제안합니다. |
| `이름 칸에 서울 입력` | 이름 입력칸의 **기존 내용을 교체**합니다. 실행 후 값을 다시 읽어 대조합니다. |
| `화면 읽어 줘` | 접근성 API에서 읽을 수 있는 화면 문구를 최대 12개 표시합니다. |

**한 번에 한 동작**만 요청하세요. 예를 들어 이름 입력과 확인 버튼 클릭은 두 번에 나눠 진행합니다. 동작을 실행할 수 있는 시간은 미리보기 후 30초입니다. 대상 창이나 입력값이 바뀌면 다시 미리 보세요.

버튼 호출에 성공해도 앱이 실제로 일을 처리했는지 확인해야 합니다. 결과가 불분명해도 자동으로 반복하지 않습니다. 전송, 결제, 삭제 같은 중요한 버튼은 직접 조작하세요.

<a id="models"></a>
## 모델 연결과 데이터 범위

| 모드 | 사용 목적 | 전달되는 정보 |
| --- | --- | --- |
| 기본 명령 | 정확한 이름으로 조작하거나 화면 문구 읽기 | 이 PC에서만 처리 |
| Ollama · vLLM | 다양한 표현을 버튼 한 번, 입력 한 번 또는 답변으로 해석 | 미리보기 시 명령문과 항목 번호·종류·이름 및 표시 문구를 지정한 서버에 전달 |
| Freefall | 이미지 기반 화면 질문 | 대상 앱 화면과 질문을 별도로 실행한 Freefall 서버에 전달. 조작 승인 기능은 꺼짐 |

Whisper는 모든 모드에서 로컬 CPU로 실행합니다. Ollama와 vLLM에는 원본 음성이나 스크린샷을 보내지 않습니다. 접근성 정보에 개인정보가 포함될 수 있으므로 대상 창과 서버를 먼저 확인하세요. 모델이 임의의 좌표 클릭이나 셸 명령, 여러 동작을 요청해도 실행 경로가 없습니다.

### Ollama

[Windows용 Ollama](https://docs.ollama.com/windows)를 실행하고 PowerShell에서 모델을 준비합니다.

```powershell
ollama pull qwen3.5:4b
```

앱의 **명령 해석**에서 **Ollama**를 선택합니다. 기본 주소는 `http://127.0.0.1:11434/v1`, 모델은 `qwen3.5:4b`입니다. 다른 모델을 쓰면 `ollama list`에서 이름을 확인해 바꿉니다.

### vLLM

Linux GPU 서버 또는 [WSL2 환경](https://docs.vllm.ai/en/stable/getting_started/installation/gpu/)에서 OpenAI 호환 서버를 준비합니다. 예시는 서버와 Windows에서 루프백으로 통신할 수 있는 경우입니다.

```bash
vllm serve Qwen/Qwen3.5-4B --host 127.0.0.1 --port 8000 --max-model-len 8192 \
  --default-chat-template-kwargs '{"enable_thinking":false}'
```

앱에서 **vLLM**을 선택하고 주소 `http://127.0.0.1:8000/v1`과 모델 `Qwen/Qwen3.5-4B`를 확인합니다. **별도 VM에서는 127.0.0.1이 VM 자신을 가리킵니다.** Linux 호스트를 사용하려면 인증서를 신뢰할 수 있는 HTTPS 주소나 로컬 터널을 사용하세요. 원격 평문 HTTP 주소는 거부합니다.

두 모드 모두 [Chat Completions](https://docs.ollama.com/api/openai-compatibility) 및 JSON 객체 응답이 필요합니다. 주소에는 `/v1`까지만 넣으세요. 주소와 모델은 실행할 때마다 아래 환경 변수에서 초기값을 읽습니다.

| 변수 | 용도 |
| --- | --- |
| `WOOK_OLLAMA_URL`, `WOOK_OLLAMA_MODEL` | Ollama 주소와 모델 이름 |
| `WOOK_VLLM_URL`, `WOOK_VLLM_MODEL` | vLLM 주소와 모델 이름 |
| `WOOK_API_KEY` | 선택적 인증 토큰. 설정한 경우 Ollama와 vLLM의 선택한 주소로 보내므로 신뢰하는 서버에서만 사용 |

### Freefall로 화면 질문하기 (선택)

[Freefall v0.2.0 Windows 미리보기](https://github.com/walidboulanouar/freefall/releases/tag/v0.2.0)를 별도로 준비합니다. Freefall은 같은 앱의 여러 창을 공유할 수 있어 대상 앱의 다른 창을 닫고 사용하세요. 앱 이름을 공유하는 창이 여러 개 보이거나 ApplicationFrameHost인 경우에는 요청을 거부합니다.

첫 번째 PowerShell에서 Freefall 설치 폴더로 이동해 로컬 서버를 시작합니다.

```powershell
.\freefall-brain.cmd --provider ollama:qwen3.5:4b --decider local --stt whisper-local --stt-language ko
```

두 번째 PowerShell에서 Wook Javis 폴더로 이동해 실행 파일 경로를 지정합니다.

```powershell
$env:WOOK_FREEFALL_CLIENT = 'C:\Program Files\Freefall\bin\freefall-windows.exe'
.\WookJavis.exe
```

**Freefall · 화면 질문 전용**을 고르고 “화면에 표시된 숫자는 뭐야?”처럼 질문합니다. [Windows 클라이언트](https://github.com/walidboulanouar/freefall/blob/v0.2.0/clients/windows/README.md)를 `--private`와 `--mode dry-run`으로 호출해 `say` 답변만 표시합니다. Freefall이 사용하는 모델에 화면이 전달될 수 있습니다. 이 연동에서는 Wook Javis가 받아쓴 질문을 사용하므로 Freefall 음성 서버는 필요 없습니다.

## 문제가 생기면

- **창이 보이지 않음** — 최소화를 풀고 새로 고침을 누릅니다. 관리자 권한으로 실행한 앱과 보안 화면은 지원 대상에서 제외합니다.
- **버튼을 찾지 못함** — 먼저 `버튼 목록`을 요청하세요. 접근성 API에 이름이나 실행 기능이 없는 항목, 비밀번호 칸, 캔버스에 그린 버튼은 조작하지 않습니다. 큰 창에서는 최대 450개 요소를 순회해 100개 항목을 사용합니다.
- **녹음되지 않음** — Windows의 설정 → 개인 정보 및 보안 → 마이크에서 데스크톱 앱의 마이크 액세스를 확인합니다. 기본 녹음 장치를 사용합니다.
- **인식 문장이 다름** — 실행 전에 입력칸에서 고치세요. 짧은 숫자는 “숫자 칠 버튼을 눌러 주세요”처럼 문장으로 말하면 구분에 도움이 됩니다.
- **서버 오류** — 모델 이름, 주소, 인증 및 JSON 응답 지원 여부를 확인합니다. 기본 명령 모드로 전환해 Windows 조작만 따로 점검할 수 있습니다.

<a id="build"></a>
## 소스 빌드 및 테스트

[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)와 Git이 필요합니다.

```powershell
git clone https://github.com/parkhw328/wook-javis.git
cd wook-javis
dotnet test tests/WookJavis.Tests -c Release
dotnet publish src/WookJavis.Windows -c Release -r win-x64 --self-contained true -o artifacts/win-x64
.\artifacts\win-x64\WookJavis.exe
```

Windows 데스크톱에서 아래 명령을 실행하면 테스트 전용 창을 열어 한글 입력값과 버튼 호출 횟수를 확인하고 빌드한 앱을 시작해 봅니다. 마이크나 외부 모델을 사용하지 않습니다.

```powershell
dotnet run --project tests/WookJavis.Windows.Tests -c Release -- artifacts/win-x64/WookJavis.exe
```

## 프로젝트

로고의 민트색 W는 음성 파형, 주황색 포인터는 사용자가 확인한 동작을 나타냅니다. [PNG](assets/wook-javis.png) · [Windows 아이콘](assets/wook-javis.ico)

[MIT 라이선스](LICENSE) · [오픈소스 구성 요소](THIRD-PARTY-NOTICES.md)
