<div align="center">
  <img src="assets/wjavis.png" width="108" height="108" alt="보라색 w가 하늘색 J로 이어지는 wJavis 로고">
  <h1>wJavis</h1>
  <p><b>Windows 음성 에이전트</b></p>
  <p>한국어로 말하거나 입력하세요. 선택한 창에서 무엇이 바뀔지 먼저 보여 드립니다.</p>
  <p>
    <a href="https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml"><img alt="Windows 빌드 및 테스트" src="https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml/badge.svg"></a>
    <a href="LICENSE"><img alt="MIT 라이선스" src="https://img.shields.io/badge/license-MIT-147765"></a>
  </p>
  <p><a href="#start">시작하기</a> · <a href="#skills">ChatGPT와 에이전트 연결</a> · <a href="#commands">명령 예시</a> · <a href="#models">모델 연결</a> · <a href="#build">개발자용 빌드</a></p>
</div>

<a id="start"></a>

## Windows에서 바로 시작하기

**[Windows 11 x64 설치 파일 받기 · wJavis-Setup.exe](https://github.com/parkhw328/wook-javis/releases/latest/download/wJavis-Setup.exe)** · [릴리스 안내](https://github.com/parkhw328/wook-javis/releases/latest)

**설치 파일 하나만 있으면 됩니다.** GitHub 로그인 없이 바로 받을 수 있습니다. Git, Node.js, .NET을 따로 설치할 필요가 없습니다. 처음에는 마이크나 API 키 없이 계산기 화면을 읽어 보세요.

0.4.1 배포본에 **wJavis 자체 서명**을 적용했습니다. Windows에서 게시자 확인 경고가 표시될 수 있습니다. [파일과 서명 확인 방법](#verify-download)을 참고하세요.

1. **wJavis-Setup.exe**를 열고 **설치 시작**을 누르세요. ChatGPT 웹 사용자는 기본 설정 그대로 진행하세요. Codex나 Claude Code를 쓰면 원하는 스킬을 체크하세요.
2. 설치가 끝나면 **wJavis**와 Windows **계산기**를 엽니다.
3. **대상 창** 옆 새로 고침을 누르고 **계산기**를 선택하세요. **예시 → 화면 읽어 줘 → 미리보기**를 누르면 계산기의 표시값이 나옵니다.
4. **7 눌러 줘 → 미리보기**로 버튼을 확인할 수도 있습니다. 30초 안에 **한 번 실행**을 누를 때만 동작합니다. 취소하려면 **Esc**를 누르세요.

<p align="center">
  <img src="assets/wjavis-preview.png" width="690" alt="wJavis에서 계산기를 선택하고 화면 읽어 줘를 미리 본 예시. 표시값은 42">
</p>

<details>
<summary>업데이트, 제거, 무설치 버전</summary>

- 설치 프로그램은 현재 Windows 계정에만 설치합니다. 시작 메뉴에서 **wJavis**를 찾을 수 있습니다. 설치 위치는 `%LOCALAPPDATA%\wJavis`입니다. 업데이트할 때는 앱을 닫은 뒤 새 설치 파일을 실행하세요.
- **설정 → 앱 → 설치된 앱 → wJavis → 제거**로 삭제합니다. 설치 프로그램이 추가한 스킬 파일도 삭제되므로 따로 편집했다면 먼저 보관하세요. 이전 스킬 백업과 음성 모델은 남습니다.
- 설치를 원하지 않으면 [무설치 ZIP](https://github.com/parkhw328/wook-javis/releases/latest/download/wJavis-win-x64.zip)을 풀고 **wJavis.exe**를 실행하세요. 처음 실행할 때 구성 요소를 임시 폴더에 푸느라 몇 초가 걸릴 수 있습니다.

</details>

<a id="verify-download"></a>
<details>
<summary>다운로드한 파일과 서명 확인하기</summary>

[최신 버전의 SHA-256 목록](https://github.com/parkhw328/wook-javis/releases/latest/download/SHA256SUMS.txt)을 여세요. 이전 버전은 [릴리스 목록](https://github.com/parkhw328/wook-javis/releases)에서 해당 버전의 **SHA256SUMS.txt**를 받으세요.

파일이 있는 폴더에서 PowerShell을 열고 다음 명령으로 설치 파일의 해시를 확인하세요.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\wJavis-Setup.exe | Select-Object -ExpandProperty Hash
```

대소문자를 무시하고 같은 파일명 옆의 64자리 값과 비교하세요. 값이 다르면 실행하지 마세요. 해시가 일치하면 게시된 파일과 내용이 같다는 뜻입니다.

0.4.1의 설치 파일, 앱, 제거 프로그램에는 같은 인증서로 서명했습니다. 자체 서명은 외부 기관이 게시자의 신원을 보증하지 않습니다. Windows가 인증서를 신뢰하지 않는다고 표시할 수 있습니다. 인증서를 신뢰 목록에 추가하거나 보안 설정을 바꿀 필요는 없습니다.

설치 파일에 들어 있는 인증서의 SHA-256 지문은 아래 명령으로 확인할 수 있습니다. 파일 자체의 해시와는 값이 다릅니다.

```powershell
$cert = (Get-AuthenticodeSignature -LiteralPath .\wJavis-Setup.exe).SignerCertificate
if (!$cert) { throw 'Missing signature' }
Get-FileHash -InputStream ([IO.MemoryStream]::new($cert.RawData)) -Algorithm SHA256 | Select-Object -ExpandProperty Hash
```

**0.4.1 인증서 지문** `782E58BBA41DA6F02E96D2F03F084C9AA2A5470FF6918F7A94B32831BB82EB9E`

</details>

### 음성으로 사용하기

**Whisper 받기**를 누르면 [다국어 Whisper small Q5_1](https://huggingface.co/ggerganov/whisper.cpp/blob/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-small-q5_1.bin) 약 190 MB를 한 번 받고 SHA-256을 확인합니다. 대상 창을 고르고 **녹음 시작**을 누른 뒤 “숫자 7 눌러 줘”처럼 말하세요. **녹음 종료** 후 인식된 문장을 확인하고 미리 보세요.

마이크가 없으면 **WAV 열기**에서 한국어 음성 파일을 선택할 수 있습니다. 16 kHz, 16비트, 모노 PCM, 최대 15초, 1 MiB까지 지원합니다. 음성 인식에는 AVX2·FMA·F16C를 지원하는 CPU와 [Visual C++ x64 재배포 패키지](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist)가 필요합니다. [Whisper.net 실행 조건](https://github.com/sandrohanea/whisper.net#whispernetruntime)을 참고하세요.

| 조작 | 동작 |
| --- | --- |
| <kbd>Ctrl</kbd> + <kbd>Space</kbd> | wJavis 창에서 녹음 시작·종료. 최대 15초 후 자동 종료 |
| <kbd>Ctrl</kbd> + <kbd>Enter</kbd> | 현재 명령 미리보기. 실행 승인은 별도 버튼으로만 가능 |
| <kbd>Esc</kbd> | 열린 선택 목록 닫기 또는 녹음, 분석, 다운로드, 미리보기 취소 |
| **한 번 실행** | 현재 미리보기에 있는 동작 한 건만 요청 |

이미 전달한 동작은 Esc로 취소할 수 없습니다. 녹음 파일과 대화 기록은 저장하지 않습니다. 모델 파일은 `%LOCALAPPDATA%\WookJavis\Models\ggml-small-q5_1.bin`에 있습니다. 오프라인 PC에서는 위 링크에서 받은 동일한 파일을 이 경로에 복사해도 됩니다.

<a id="skills"></a>
## ChatGPT · Claude · Codex와 함께 쓰기

### ChatGPT 또는 Claude 웹

스킬이나 wJavis용 API 키 없이 답변을 전달할 수 있습니다. 웹 채팅의 기존 이용 조건은 그대로 적용됩니다.

1. wJavis에서 **AI 답변 붙여넣기 → 안내문 복사**를 누르세요. 안내문에는 실제 창 제목이나 화면 내용이 들어가지 않습니다.
2. 채팅에 안내문을 붙이고 “계산기 창에서 7 버튼을 눌러 줘”처럼 창 이름과 원하는 동작을 덧붙여 보냅니다. 비밀번호나 API 키는 적지 마세요.
3. 답변의 코드만 복사해 wJavis에서 **붙여넣기 → 미리보기**를 누르세요. 대상 앱에서 어떤 일이 일어날지 직접 확인하세요.

채팅 없이 연습하려면 계산기를 열고 **AI 답변 붙여넣기 → 계산기 예시 → 미리보기**를 누르세요. 영어판 Windows라면 창 이름을 실제 제목으로 바꾸세요. 이미 받은 `.wook.json` 파일은 **요청 열기**로 읽을 수 있습니다. 채팅 서비스가 스킬 업로드를 지원한다면 [스킬 파일](skills/wook-javis/SKILL.md) 또는 [스킬 ZIP](https://github.com/parkhw328/wook-javis/releases/latest/download/wJavis-skill.zip)을 사용할 수도 있습니다.

### Codex 또는 Claude Code

**wJavis-Setup.exe**에서 사용할 에이전트에 체크한 뒤 설치하세요. 이미 앱을 설치했다면 같은 설치 파일을 다시 열어 추가할 수 있습니다. 설치 프로그램은 스킬 파일만 추가합니다. 에이전트 자체는 사용 중인 환경을 이용합니다.

새 세션에서 계산기를 열어 둔 다음 아래처럼 요청하세요. 기존 호출과 호환되도록 스킬 ID는 `wook-javis`를 사용합니다.

| 환경 | 입력할 문장 |
| --- | --- |
| Codex | `$wook-javis 계산기 창의 7 버튼을 누르는 미리보기를 열어 줘.` |
| Claude Code | `/wook-javis 계산기 창에서 7을 한 번 누르도록 준비해 줘.` |

설치 위치는 Codex의 경우 `%USERPROFILE%\.agents\skills\wook-javis`, Claude Code의 경우 `%USERPROFILE%\.claude\skills\wook-javis`입니다. 선택한 스킬의 기존 파일은 설치 전에 `%LOCALAPPDATA%\wJavis\Backups`에 복사하고 원본과 대조합니다.

### 요청 파일 형식

웹에서 붙여넣은 답변과 에이전트가 전달한 파일 모두 이 PC에서 확인합니다. 앱에서 GPT나 Claude API를 선택해 두었더라도 기본 명령으로 전환합니다. 코드 블록 하나 또는 JSON 객체 하나만 전달하세요.

```json
{"version":1,"window":"계산기","action":"press","target":"7"}
```

| `action` | 추가 필드 | 앱에 표시되는 내용 |
| --- | --- | --- |
| `press` | `target` | 버튼 한 번 누르기 |
| `fill` | `target`, `text` | 입력칸 전체를 지정한 문구로 교체 |
| `buttons` | 없음 | 버튼 이름 목록 |
| `read` | 없음 | 읽을 수 있는 화면 문구 |

모든 요청에 `version` 1과 정확한 창 제목 `window`가 필요합니다. 창 또는 해당 유형의 항목 이름이 중복되면 중단합니다. 파일 하나에 단일 JSON 객체만 담고, 각 문자열은 한 줄 500자 이내, 파일은 최대 8 KiB로 제한됩니다. 명령행에서도 `.\wJavis.exe --request .\calculator.wook.json`으로 열 수 있습니다.

**개인정보** · 요청을 만든 AI는 대화에 넣은 내용을 받습니다. 앱은 요청 파일을 열면 기본 명령으로 전환해 PC에서만 해석합니다. 화면 내용과 승인 결과는 에이전트에 자동으로 돌려보내지 않습니다. 파일에 입력 문구가 남으므로 비밀번호와 API 키를 넣지 말고 사용 후 필요 없는 파일을 삭제하세요.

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
| OpenAI GPT · Anthropic Claude | 자연어 명령 및 화면 문구 질문 | 명령문과 항목 번호·종류·이름 및 표시 문구를 선택한 클라우드 API로 전달 |
| AI 요청 파일 | 에이전트가 작성한 동작 미리보기 | 이 PC에서만 해석 |
| Freefall | 이미지 기반 화면 질문 | 대상 앱 화면과 질문을 별도로 실행한 Freefall 서버에 전달. 조작 승인 기능은 꺼짐 |

**기본 명령으로 처리할 수 있으면 API 호출을 생략합니다.** Ollama, vLLM, GPT, Claude에서 모두 적용됩니다. 여러 동작을 잇는 일부 한국어 표현도 앱에서 먼저 걸러냅니다. 모델이 받아쓴 문장에 없는 입력 문구를 제안하면 미리보기를 중단합니다.

Whisper는 모든 모드에서 로컬 CPU로 실행합니다. 위 네 모델에는 원본 음성, 스크린샷과 입력칸의 현재 값을 따로 보내지 않습니다. 접근성 정보에 개인정보가 포함될 수 있으므로 대상 창과 서버를 먼저 확인하세요. 모델이 임의의 좌표 클릭이나 셸 명령, 여러 동작을 요청해도 실행 경로가 없습니다.

### Ollama

[Windows용 Ollama](https://docs.ollama.com/windows)를 실행하고 PowerShell에서 모델을 준비합니다.

```powershell
ollama pull qwen3.5:4b
```

앱의 **명령 해석**에서 **Ollama**를 선택합니다. 기본 주소는 `http://127.0.0.1:11434/v1`, 모델은 [qwen3.5:4b](https://ollama.com/library/qwen3.5:4b)입니다. 다른 모델을 쓰면 `ollama list`에서 이름을 확인해 바꿉니다.

Ollama에는 짧은 JSON 답변을 받기 위해 [`reasoning_effort`](https://docs.ollama.com/api/openai-compatibility)를 `none`으로 요청합니다. 모델에 따라 내부 추론을 끌 수 없을 수도 있습니다. 답변이 출력 한도에서 잘리면 앱은 동작을 제안하지 않습니다.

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

### OpenAI GPT · Anthropic Claude

Whisper로 말한 명령을 GPT나 Claude가 해석하게 하려면 앱에서 클라우드 API를 선택합니다. **기존 에이전트에서 [스킬](#skills)을 쓰는 경우에는 이 설정을 건너뛰세요.** [OpenAI API 결제](https://help.openai.com/en/articles/9039756-managing-billing-for-chatgpt-and-the-api-platform)와 [Claude API 결제](https://support.claude.com/en/articles/9876003-why-is-claude-api-usage-billed-separately-from-my-paid-claude-plan)는 채팅 구독과 별도로 관리됩니다. 계정의 모델 접근 권한과 사용 요금을 확인하세요.

| 앱의 명령 해석 | 키 환경 변수 | 기본 모델 | 모델 변경 |
| --- | --- | --- | --- |
| [OpenAI GPT](https://developers.openai.com/api/reference/resources/responses/methods/create) | `OPENAI_API_KEY` | [gpt-6.1-terra](https://developers.openai.com/api/docs/models/gpt-6.1-terra) | `WOOK_OPENAI_MODEL` |
| [Anthropic Claude](https://platform.claude.com/docs/en/api/messages/create) | `ANTHROPIC_API_KEY` | [claude-haiku-5-5](https://platform.claude.com/docs/en/about-claude/models/overview) | `WOOK_ANTHROPIC_MODEL` |

앱 폴더에서 새 PowerShell을 열고 **사용할 서비스의 코드 블록 하나만** 실행합니다. 입력은 가려지며 키는 현재 프로세스와 자식 프로세스의 환경 변수에 들어갑니다. 앱이 열리면 PowerShell을 닫으세요.

```powershell
$env:OPENAI_API_KEY = [System.Net.NetworkCredential]::new('', (Read-Host 'OpenAI API key' -AsSecureString)).Password
.\wJavis.exe
```

```powershell
$env:ANTHROPIC_API_KEY = [System.Net.NetworkCredential]::new('', (Read-Host 'Anthropic API key' -AsSecureString)).Password
.\wJavis.exe
```

앱에서 서비스를 고른 뒤 “7을 선택해 줄래?”처럼 입력하고 **미리보기**를 누르세요. 모델 이름은 화면에서 변경할 수 있습니다. OpenAI는 Responses API의 JSON 모드, Anthropic은 Messages API의 [구조화된 출력](https://platform.claude.com/docs/en/build-with-claude/structured-outputs)을 지원해야 합니다. 각 키는 해당 제공사의 고정 HTTPS 주소에만 사용합니다. API 키를 요청 파일, 채팅, 모델 이름이나 URL에 넣지 마세요.

### Freefall로 화면 질문하기 (선택)

[Freefall v0.2.0 Windows 미리보기](https://github.com/walidboulanouar/freefall/releases/tag/v0.2.0)를 별도로 준비합니다. Freefall은 같은 앱의 여러 창을 공유할 수 있어 대상 앱의 다른 창을 닫고 사용하세요. 앱 이름을 공유하는 창이 여러 개 보이거나 ApplicationFrameHost인 경우에는 요청을 거부합니다.

첫 번째 PowerShell에서 Freefall 설치 폴더로 이동해 로컬 서버를 시작합니다.

```powershell
.\freefall-brain.cmd --provider ollama:qwen3.5:4b --decider local --stt whisper-local --stt-language ko
```

두 번째 PowerShell에서 wJavis 폴더로 이동해 실행 파일 경로를 지정합니다.

```powershell
$env:WOOK_FREEFALL_CLIENT = 'C:\Program Files\Freefall\bin\freefall-windows.exe'
.\wJavis.exe
```

**Freefall · 화면 질문 전용**을 고르고 “화면에 표시된 숫자는 뭐야?”처럼 질문합니다. [Windows 클라이언트](https://github.com/walidboulanouar/freefall/blob/v0.2.0/clients/windows/README.md)를 `--private`와 `--mode dry-run`으로 호출해 `say` 답변만 표시합니다. Freefall이 사용하는 모델에 화면이 전달될 수 있습니다. 이 연동에서는 wJavis가 받아쓴 질문을 사용하므로 Freefall 음성 서버는 필요 없습니다.

## 문제가 생기면

- **스킬이 보이지 않음** — 설치 프로그램에서 필요한 스킬을 선택했는지 확인한 후 에이전트에서 새 세션을 여세요. 기존 프로젝트 안에 같은 이름의 스킬이 있다면 어느 쪽을 읽고 있는지 확인하세요.
- **다른 창을 찾거나 미리보기가 만료됨** — 대상 창 하나만 보이도록 한 뒤 정확한 제목과 항목 이름을 확인합니다. 요청 파일은 **요청 열기**로 다시 여세요.
- **클라우드 연결이 되지 않음** — 키를 설정한 PowerShell에서 앱을 직접 시작하세요. 스킬 실행 도우미는 API 키 3종을 제외하고 앱을 엽니다.

- **창이 보이지 않음** — 최소화를 풀고 새로 고침을 누릅니다. 관리자 권한으로 실행한 앱과 보안 화면은 지원 대상에서 제외합니다.
- **버튼을 찾지 못함** — 먼저 `버튼 목록`을 요청하세요. 접근성 API에 이름이나 실행 기능이 없는 항목, 비밀번호 칸, 캔버스에 그린 버튼은 조작하지 않습니다. 큰 창에서는 최대 450개 요소를 순회해 100개 항목을 사용합니다.
- **녹음되지 않음** — 마이크를 연결하고 **새로 고침**을 누르세요. Windows 기본 녹음 장치를 사용합니다. 녹음이 계속 실패하면 설정 → 개인 정보 및 보안 → 마이크에서 데스크톱 앱의 마이크 액세스를 확인합니다.
- **인식 문장이 다름** — 실행 전에 입력칸에서 고치세요. 짧은 숫자는 “숫자 칠 버튼을 눌러 주세요”처럼 문장으로 말하면 구분에 도움이 됩니다.
- **서버 오류** — 모델 이름, 주소, 인증 및 JSON 응답 지원 여부를 확인합니다. 기본 명령 모드로 전환해 Windows 조작만 따로 점검할 수 있습니다.

<a id="build"></a>
## 개발자용 소스 빌드 및 테스트

이 절은 소스 코드를 수정하거나 직접 빌드할 때만 필요합니다. [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)를 준비하세요. Git이 없다면 [소스 ZIP](https://github.com/parkhw328/wook-javis/archive/refs/heads/main.zip)을 풀고 저장소 폴더에서 `dotnet test`부터 실행합니다.

```powershell
git clone https://github.com/parkhw328/wook-javis.git
cd wook-javis
dotnet test tests/WookJavis.Tests -c Release
dotnet publish src/WookJavis.Windows -c Release -r win-x64 --self-contained true -o artifacts/wjavis-win-x64
.\artifacts\wjavis-win-x64\wJavis.exe
```

Windows 데스크톱에서 Node.js를 준비한 뒤 아래 명령을 실행합니다. 테스트 전용 창의 한글 입력값과 버튼 호출 횟수를 확인합니다. 스킬을 통해 앱을 열고 사용자가 승인하기 전에 값이 바뀌지 않는지도 검사합니다. 마이크나 외부 모델을 사용하지 않습니다.

```powershell
node --test tests/skill.test.mjs
dotnet run --project tests/WookJavis.Windows.Tests -c Release -- artifacts/wjavis-win-x64/wJavis.exe
```

설치 프로그램은 다음 두 명령으로 검증하고 빌드합니다. 첫 빌드에서 [Inno Setup](https://jrsoftware.org/inno-setup/downloads) 컴파일러를 받고 SHA-256과 Windows 서명을 확인한 뒤 `artifacts` 안에만 준비합니다. 테스트용 설치본은 임시 프로필을 쓰며 실제 계정의 시작 메뉴나 설치된 앱 목록을 바꾸지 않습니다.

```powershell
.\tests\Test-Setup.ps1
.\packaging\Build-Setup.ps1
```

결과물은 `artifacts\setup\wJavis-Setup.exe`입니다. 기본 설치 경로의 스킬은 앱을 직접 실행합니다. 이전 버전이나 별도 경로에서 기존 Node.js 도우미를 계속 사용할 때만 `WOOK_JAVIS_EXE`와 [선택적 도우미](skills/wook-javis/scripts/wook-javis.mjs)를 사용하세요.

<details>
<summary>배포용 Windows 코드 서명</summary>

일반 빌드와 GitHub Actions는 서명하지 않습니다. 배포 담당자는 Windows SDK의 x64 [SignTool](https://learn.microsoft.com/windows/win32/seccrypto/signtool)과 현재 계정의 개인 인증서 저장소에 있는 코드 서명 인증서를 사용합니다. 개인 키는 저장소나 배포 파일에 포함하지 마세요.

위의 `dotnet publish`를 실행한 뒤, 사용할 인증서의 40자리 Thumbprint를 지정합니다. 이 값은 인증서 선택에 쓰이며, 서명과 타임스탬프는 SHA-256을 사용합니다. [Inno Setup](https://jrsoftware.org/inno-setup/documentation/topic_setup_signtool.htm)이 게시 폴더의 앱에 직접 서명하므로 무설치 ZIP은 서명 후에 만드세요. 빌드 중 DigiCert 타임스탬프 서버에 연결합니다.

```powershell
Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Select-Object Subject, Thumbprint, NotAfter
$id = Read-Host 'Signing certificate thumbprint'
.\packaging\Build-Setup.ps1 -SigningThumbprint $id
.\tests\Test-Setup.ps1 -SigningThumbprint $id
```

</details>

### 실제 모델 서버로 점검하기

.NET 10 SDK가 있는 PC에서 저장소 루트로 이동한 뒤 실행 중인 서버에 맞는 명령 하나를 선택하세요. 이 테스트는 Windows나 마이크 없이도 실행할 수 있습니다. Ollama는 `ollama list`에서 모델 이름을 확인하고, 기본값과 다르면 먼저 `WOOK_OLLAMA_MODEL`을 설정하세요. vLLM은 `WOOK_VLLM_URL`과 `WOOK_VLLM_MODEL`을 사용합니다.

```sh
dotnet run --project tests/WookJavis.ModelCheck -c Release -- ollama
dotnet run --project tests/WookJavis.ModelCheck -c Release -- vllm
```

앱과 같은 서버 설정과 명령 해석 코드를 사용합니다. 실제 창을 읽거나 조작하지 않고 테스트용 항목과 한국어 명령을 서버에 보냅니다. `press`는 버튼 7 선택, `fill`은 이름 칸에 부산 입력, `answer`는 계산 결과 42 읽기입니다. 세 줄이 모두 `PASS`이고 종료 코드가 0이면 통과입니다. 실패하면 서버 주소, 모델 이름, JSON 응답 지원, 60초 제한을 확인하세요.

GPT와 Claude는 [모델 연결](#models)의 키 환경 변수를 설정한 뒤 마지막 인수를 각각 `openai` 또는 `anthropic`으로 바꾸세요. 실제 API 호출이 최대 3회 발생하며 요금이 부과될 수 있습니다. 기본 자동 테스트에서는 모델 서버를 호출하지 않습니다.

### Linux에서 로컬 모델에 직접 질문하기

로컬 서버에서는 `--suite`로 한국어 11건을 검사하거나 `--ask`로 한 문장을 시험할 수 있습니다. 두 옵션은 루프백 주소에서만 동작합니다. 실행 중인 서버에 맞게 `ollama` 또는 `vllm`을 고르세요.

```sh
dotnet run --project tests/WookJavis.ModelCheck -c Release -- ollama --suite
dotnet run --project tests/WookJavis.ModelCheck -c Release -- vllm --ask "이 창에서 선택할 수 있는 버튼은 몇 번이야?"
```

이 모의 화면에는 7·8 버튼과 이름 입력칸이 있습니다. `--suite`는 표시값을 바꿔 가며 답변을 대조하고 모델 질의 9건과 앱 자체 처리 2건을 구분합니다. `--ask`는 표시값 0인 화면에서 제안과 모델 요청 횟수를 출력합니다. 두 옵션 모두 실제 Windows 창을 조작하지 않습니다.

[실행 요건과 통과 기준](https://github.com/parkhw328/wook-javis/blob/main/REQUIREMENTS.md#checks) · [작업 분담과 기록](https://github.com/parkhw328/wook-javis/blob/main/AGENTS.md) · [개발 규칙](https://github.com/parkhw328/wook-javis/blob/main/RULES.md)

### 합성 음성으로 점검하기

한국어 데스크톱 음성과 Whisper 모델이 설치된 PC에서 Windows PowerShell로 실행하세요. 첫 명령은 `artifacts/voice-samples`에 WAV 예제 5개를 만들며 같은 이름의 예제는 덮어씁니다. 두 번째 명령은 실제 로컬 Whisper로 받아쓴 결과를 테스트용 항목과 대조합니다. 마이크를 열거나 Windows 버튼을 누르지 않습니다.

```powershell
.\tests\New-VoiceSamples.ps1
dotnet run --project tests/WookJavis.Windows.Tests -c Release -- --speech artifacts/voice-samples
```

앱에서 확인하려면 대상 창으로 **계산기**를 고르고 **WAV 열기**에서 `seven.wav`를 선택하세요. **미리보기**에 7 버튼이 표시되면 **Esc**로 취소해도 됩니다. `zero.wav`는 한국어 계산기의 공 버튼, `read.wav`는 화면 읽기, `buttons.wav`는 버튼 목록을 확인합니다. `name.wav`는 이름 입력칸이 있는 창에서 사용하세요.

## 프로젝트

로고는 보라색 소문자 w에서 하늘색 J로 이어집니다. Windows 아이콘은 16~256px의 11가지 크기로 제작했습니다. [SVG 원본](assets/wjavis.svg) · [PNG](assets/wjavis.png) · [Windows 아이콘](assets/wjavis.ico)

[MIT 라이선스](LICENSE) · [오픈소스 구성 요소](THIRD-PARTY-NOTICES.md)
