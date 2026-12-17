<div align="center">
  <img src="assets/wjavis.png" width="108" height="108" alt="보라색 w가 하늘색 J로 이어지는 wJavis 로고">
  <h1>wJavis</h1>
  <p><b>Windows 음성 에이전트</b></p>
  <p>한국어로 말하거나 입력하세요. 선택한 창에서 무엇이 바뀔지 먼저 보여 드립니다.</p>
  <p>
    <a href="https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml"><img alt="Windows 빌드 및 테스트" src="https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml/badge.svg"></a>
    <a href="LICENSE"><img alt="MIT 라이선스" src="https://img.shields.io/badge/license-MIT-147765"></a>
  </p>
  <p><a href="#start">시작하기</a> · <a href="#skills">AI 스킬 설치</a> · <a href="#commands">명령 예시</a> · <a href="#models">모델 연결</a> · <a href="#build">소스 빌드</a></p>
</div>

**“숫자 7 눌러 줘.”** 로컬 Whisper가 음성을 문장으로 바꿉니다. 미리보기에 계산기와 7 버튼이 표시되면 **한 번 실행**을 누르세요. wJavis가 Windows 접근성 API로 해당 버튼을 한 번 호출합니다.

기본 명령에는 API 키나 별도 언어 모델 서버가 필요 없습니다. 음성 인식 결과를 직접 수정하거나 처음부터 키보드로 입력해도 됩니다.

<p align="center">
  <img src="assets/wjavis-preview.png" width="690" alt="wJavis 화면 예시. 계산기를 선택해 화면 읽어 줘를 요청하고 표시값 42를 확인하는 모습">
</p>

| 원하는 사용 방식 | 시작할 곳 |
| --- | --- |
| 내 PC에서 말로 Windows 조작 | [Whisper와 기본 명령](#start) |
| 기존 Codex·Claude Code·ChatGPT로 실행 준비 | [에이전트 스킬 설치](#skills) |
| 음성이나 키보드 명령을 로컬 또는 상용 모델로 해석 | [Ollama · vLLM · GPT · Claude 연결](#models) |

<a id="start"></a>
## 시작하기

**Windows 11 x64 미리보기 버전**입니다. 음성 인식에는 AVX2·FMA·F16C를 지원하는 CPU와 [Visual C++ x64 재배포 패키지](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist)가 필요합니다. [Whisper.net 실행 조건](https://github.com/sandrohanea/whisper.net#whispernetruntime)도 확인하세요.

1. [Windows 빌드 목록](https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml)에서 최근 성공한 **main** 실행을 열고, 하단 **Artifacts**의 **wJavis-win-x64**를 받습니다. 다운로드에는 GitHub 로그인이 필요합니다. 직접 빌드하려면 [소스 빌드](#build)를 참고하세요.
2. ZIP을 새 폴더에 풀고 **wJavis.exe**를 일반 사용자로 실행합니다. .NET 런타임과 Whisper 실행 라이브러리가 한 파일에 들어 있습니다. 첫 실행 때 구성 요소를 임시 폴더에 풀어 몇 초가 걸릴 수 있습니다. 실행 파일은 코드 서명 전입니다.
3. Windows **계산기**를 열어 둡니다. wJavis에서 **대상 창** 오른쪽의 새로 고침 아이콘을 누르고 계산기를 고릅니다. **명령 해석**은 **기본 명령**으로 둡니다.
4. **예시**에서 **7 눌러 줘**를 선택하면 입력칸에 문장이 들어갑니다. **미리보기**를 누르고 대상과 동작을 확인하세요. 30초 안에 **한 번 실행**을 누른 뒤 계산기 표시값이 7로 바뀌었는지 확인하세요.
5. 음성으로 사용하려면 **Whisper 받기**를 누릅니다. [다국어 Whisper small Q5_1](https://huggingface.co/ggerganov/whisper.cpp/blob/5359861c739e955e79d9a303bcbc70fb988958b1/ggml-small-q5_1.bin) 파일 약 190 MB를 한 번 받고 SHA-256을 확인합니다.
6. **녹음 시작**을 누르고 한 문장으로 말한 뒤 **녹음 종료**를 누릅니다. 받아쓴 문장을 확인하고 4단계처럼 미리보기와 승인을 진행합니다.

**마이크가 없는 PC**에서도 Whisper를 받은 뒤 **WAV 열기**로 한국어 음성을 받아쓸 수 있습니다. 이 PC에 있는 16 kHz, 16비트 모노 PCM WAV 파일을 선택하세요. 최대 15초, 1 MiB까지 지원합니다. 파일을 열면 입력칸에 인식 결과만 표시됩니다. 문장을 확인한 뒤 대상 창과 명령 해석 모드를 고르고 **미리보기**를 누르세요.

| 조작 | 동작 |
| --- | --- |
| <kbd>Ctrl</kbd> + <kbd>Space</kbd> | wJavis 창에서 녹음 시작·종료. 최대 15초 후 자동 종료 |
| <kbd>Ctrl</kbd> + <kbd>Enter</kbd> | 현재 명령 미리보기. 실행 승인은 별도 버튼으로만 가능 |
| <kbd>Esc</kbd> | 열린 선택 목록 닫기 또는 녹음, 분석, 다운로드, 미리보기 취소 |
| **한 번 실행** | 현재 미리보기에 있는 동작 한 건만 요청 |

이미 전달한 동작은 Esc로 취소할 수 없습니다. 녹음 파일과 대화 기록은 저장하지 않습니다. 모델 파일은 `%LOCALAPPDATA%\WookJavis\Models\ggml-small-q5_1.bin`에 있습니다. 오프라인 PC에서는 위 링크에서 받은 동일한 파일을 이 경로에 복사해도 됩니다.

<a id="skills"></a>
## Codex · Claude · ChatGPT에서 사용하기

이미 쓰는 AI가 요청을 작성하고 wJavis가 Windows에서 대상과 동작을 보여 줍니다. **이 경로에는 wJavis용 API 키가 필요 없습니다.** 에이전트 자체의 이용 조건과 사용량은 그대로 적용됩니다. 스킬은 Windows 앱을 설치하거나 PC에 원격 접속할 권한을 부여하지 않습니다.

### Codex · Claude Code

스킬의 표시 이름은 **wJavis**입니다. 기존 호출과 호환되도록 설치 ID는 `wook-javis`를 유지합니다. 이전 스킬을 설치했다면 2단계의 명령으로 스킬도 갱신하세요.

1. [Windows 앱](#start) v0.3.0 이상을 준비합니다. 실행 도우미는 `%LOCALAPPDATA%\wJavis\wJavis.exe`를 먼저 찾습니다. 이전 폴더인 `%LOCALAPPDATA%\WookJavis`의 `wJavis.exe`와 `WookJavis.exe`도 지원합니다. GitHub CLI에 로그인했다면 PowerShell에서 다음 명령으로 최신 빌드를 받을 수 있습니다.

   ```powershell
   gh run download --repo parkhw328/wook-javis --name wJavis-win-x64 --dir "$env:LOCALAPPDATA\wJavis"
   ```

   다른 폴더에 설치했다면 **에이전트를 시작할 PowerShell**에서 아래처럼 실제 경로를 지정합니다.

   ```powershell
   $env:WOOK_JAVIS_EXE = 'C:\Apps\wJavis\wJavis.exe'
   ```

2. [Node.js](https://nodejs.org/)와 Git을 준비하고 작업할 프로젝트 폴더에서 [Skills CLI](https://github.com/vercel-labs/skills)로 설치합니다. 둘 중 하나만 쓰면 `-a` 뒤에 해당 이름만 남기세요. 여러 프로젝트에서 사용하려면 `-p`를 `-g`로 바꾸세요.

   ```powershell
   npx skills add parkhw328/wook-javis --skill wook-javis -a codex claude-code --copy -p
   ```

3. 새 세션을 열고 Windows 계산기를 띄운 다음 에이전트에 요청합니다. 현재 보이는 창 제목과 버튼 이름을 사용하세요.

   | 환경 | 입력할 문장 |
   | --- | --- |
   | [Codex](https://learn.chatgpt.com/docs/build-skills) | `$wook-javis 계산기 창의 7 버튼을 누르는 미리보기를 열어 줘.` |
   | [Claude Code](https://code.claude.com/docs/en/skills) | `/wook-javis 계산기 창에서 7을 한 번 누르도록 준비해 줘.` |

4. wJavis에서 창과 동작을 확인하고 **한 번 실행** 또는 **Esc**를 선택합니다. 실행 도우미의 `launched`는 앱을 열었다는 뜻입니다. 실행 여부와 결과는 Windows에서 확인하세요.

프로젝트에 두 에이전트를 설치했다면 아래 명령으로 직접 확인할 수도 있습니다. `doctor`의 `local-preview`는 실행 파일을 찾았다는 뜻입니다. `request-file`이면 아래 파일 전달 방식을 사용하세요. `demo`는 제목이 **계산기**인 창과 이름이 **7**인 버튼을 찾습니다.

```powershell
node .agents/skills/wook-javis/scripts/wook-javis.mjs doctor
node .agents/skills/wook-javis/scripts/wook-javis.mjs demo
```

### ChatGPT · Claude 웹 · 다른 로컬 AI

[Windows 빌드 목록](https://github.com/parkhw328/wook-javis/actions/workflows/windows.yml)에서 성공한 **main** 실행의 **wJavis-skill** ZIP을 받습니다. [스킬 내용](skills/wook-javis/SKILL.md)과 [실행 도우미](skills/wook-javis/scripts/wook-javis.mjs)를 검토한 뒤 사용하세요.

- [ChatGPT](https://help.openai.com/en/articles/20001066-skills-in-chatgpt)에서 **Skills → Add → Upload from your computer**가 제공되면 스킬을 업로드합니다. 계정, 앱과 워크스페이스 설정에 따라 메뉴가 다릅니다.
- [Claude](https://support.claude.com/en/articles/12512198-how-to-create-custom-skills)의 사용자 스킬 업로드 화면에서는 ZIP을 선택합니다.
- 업로드 기능이 없거나 터미널을 사용할 수 없으면 [SKILL.md](skills/wook-javis/SKILL.md)를 대화에 첨부하고 아래처럼 요청합니다. Agent Skills를 읽는 로컬 에이전트도 같은 파일을 사용할 수 있습니다.

> 계산기 창에서 7 버튼을 한 번 누르는 wJavis 요청을 만들어 줘. calculator.wook.json 파일로 내려받고 싶어.

Windows에서 계산기를 열고 wJavis의 **요청 열기**로 받은 파일을 선택합니다. 파일을 받을 수 없으면 아래 [예제](skills/wook-javis/examples/calculator.wook.json)를 UTF-8로 저장해서 열어도 됩니다. 영어판 Windows라면 실제 창 제목에 맞춰 `window`를 바꾸세요.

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

- **스킬이 보이지 않음** — 설치한 프로젝트에서 새 세션을 열어 보세요. 프로젝트 설치 기준으로 Codex는 `.agents/skills/wook-javis`, Claude Code는 `.claude/skills/wook-javis`를 확인합니다.
- **다른 창을 찾거나 미리보기가 만료됨** — 대상 창 하나만 보이도록 한 뒤 정확한 제목과 항목 이름을 확인합니다. 요청 파일은 **요청 열기**로 다시 여세요.
- **클라우드 연결이 되지 않음** — 키를 설정한 PowerShell에서 앱을 직접 시작하세요. 스킬 실행 도우미는 API 키 3종을 제외하고 앱을 엽니다.

- **창이 보이지 않음** — 최소화를 풀고 새로 고침을 누릅니다. 관리자 권한으로 실행한 앱과 보안 화면은 지원 대상에서 제외합니다.
- **버튼을 찾지 못함** — 먼저 `버튼 목록`을 요청하세요. 접근성 API에 이름이나 실행 기능이 없는 항목, 비밀번호 칸, 캔버스에 그린 버튼은 조작하지 않습니다. 큰 창에서는 최대 450개 요소를 순회해 100개 항목을 사용합니다.
- **녹음되지 않음** — 마이크를 연결하고 **새로 고침**을 누르세요. Windows 기본 녹음 장치를 사용합니다. 녹음이 계속 실패하면 설정 → 개인 정보 및 보안 → 마이크에서 데스크톱 앱의 마이크 액세스를 확인합니다.
- **인식 문장이 다름** — 실행 전에 입력칸에서 고치세요. 짧은 숫자는 “숫자 칠 버튼을 눌러 주세요”처럼 문장으로 말하면 구분에 도움이 됩니다.
- **서버 오류** — 모델 이름, 주소, 인증 및 JSON 응답 지원 여부를 확인합니다. 기본 명령 모드로 전환해 Windows 조작만 따로 점검할 수 있습니다.

<a id="build"></a>
## 소스 빌드 및 테스트

[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)와 Git이 필요합니다.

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
