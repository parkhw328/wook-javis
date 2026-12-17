# wJavis 작업 안내

이 저장소는 한국어 음성이나 텍스트를 받아 Windows 창에서 한 번 실행할 동작을 제안한다. 사용자 설치 안내는 [README.md](README.md), 개발과 협업 원칙은 [RULES.md](RULES.md), 실행 조건과 통과 기준은 [REQUIREMENTS.md](REQUIREMENTS.md)에 둔다.

## 병행 작업 분담

| 작업 위치 | 현재 담당 | 확인할 경로 |
| --- | --- | --- |
| Windows PC | WPF 앱, 마이크·WAV와 Whisper, 실제 대상 창, UI Automation, 스킬에서 앱을 여는 동작 | `src/WookJavis.Windows`, `tests/WookJavis.Windows.Tests` |
| Linux 작업 환경 | Ollama와 vLLM 서버 준비, 실제 한국어 질의, 응답 판정과 회귀 검사 | `tests/WookJavis.ModelCheck`, `tests/WookJavis.Tests` |
| 공통 | 요청 형식, 명령 해석과 승인 조건, 스킬, 사용자 문서 | `src/WookJavis.Core`, `skills/wook-javis`, `README.md` |

Windows PC와 별도 Windows VM은 다른 작업자가 사용 중일 수 있다. Linux에서 모델을 시험할 때는 모의 창만 사용한다. Windows 세션이나 VM을 직접 사용해야 할 때는 현재 사용 가능 여부를 먼저 확인한다.

## 작업 시작과 인계

1. `git status -sb`, `git fetch origin`, `git log --oneline --left-right HEAD...origin/main`으로 각 작업본의 상태를 확인한다. 아래 기록에서 진행 중인 작업과 겹치는 파일을 살핀다.
2. 담당 경로에서 작업한다. 공통 코드를 변경하면 영향받는 입력, 출력, 오류 처리와 테스트를 함께 확인한다.
3. [검증 명령](REQUIREMENTS.md#checks)에서 변경 범위에 맞는 검사를 실행한다. 로컬 모델을 다루면 실제 요청 횟수와 모델 이름을 함께 기록한다.
4. 아래 기록에 날짜, 환경, 변경 범위, 확인 결과와 남은 일을 남긴다. Windows와 Linux가 같은 날 작업하면 각각의 항목을 유지한다. 원격 변경을 다시 확인한 뒤 관련 파일만 커밋한다.

## 작업 기록

### 2026-12-17 · Windows · wJavis 0.3.0

- Linux 변경 `08bbb4e`를 먼저 반영했다. 로컬 모델의 프롬프트, `--suite`와 `--ask`를 유지했다. 이번 변경에서는 모델 서버를 호출하지 않았다.
- Windows 앱, 스킬 표시, 아이콘과 배포 파일명을 wJavis로 통일했다. 새 기본 설치 위치는 `%LOCALAPPDATA%\wJavis\wJavis.exe`다. 스킬 ID, 기존 실행 파일 탐색, `.wook.json`, 환경 변수와 이전 Whisper 모델 경로는 유지했다.
- .NET 71건과 Node.js 5건, Windows 테스트 창의 한글 입력 대조와 버튼 1회 호출을 확인했다. 스킬 요청 4종에서 승인 전 변경이 없었고 승인 속성을 추가한 요청은 거부됐다. 단일 실행 파일의 제품명, 제목과 승인 잔여 시간도 검사했다.
- 이 PC에서 합성 음성 5건을 검증했다. 단일 실행 파일로 `read.wav`를 열어 계산기 표시값 0을 읽었다. 예시로 7을 입력하고 Ctrl + Enter로 미리보기를 연 뒤 Esc로 취소했다. 설치한 스킬은 새 앱에서 이전 읽기 요청 파일을 열었다. README 예시 이미지는 모의 계산기 값 42로 WPF 화면을 렌더링했다.
- 이 PC에는 녹음 장치가 없다. 마이크가 있는 Windows 환경에서 녹음 시작·종료, 음량계와 15초 자동 종료를 확인해야 한다. 실제 로컬 모델 검증은 아래 Linux 기록을 참고한다.

### 2026-12-17 · Linux · 로컬 모델 질의 검증

- `tests/WookJavis.ModelCheck`에서 앱과 같은 `ChatPlanner.AskAsync`를 호출한다. Windows 쪽에서 추가한 기본 3건 점검을 유지하면서 로컬 전용 `--suite`와 `--ask`를 통합했다.
- 모의 창에는 7·8 버튼, 이름 입력칸과 결과 문구가 있다. 질문을 그대로 두고 표시값만 바꾸어 이전 답을 반복하는지 확인한다.
- 버튼 번호를 묻자 개수를 답한 사례와 없는 9번 버튼을 제안한 사례를 발견했다. 로컬 모델에 번호와 개수의 차이를 명시했다. Ollama에 없는 항목은 답변으로 알리도록 지시하고, 숫자 전용 질문에는 설명을 생략하도록 했다. 유효하지 않은 대상은 앱에서도 계속 거부한다.
- .NET 71건과 Node.js 3건을 통과했다. 별도 실패 검사에서 잘못된 설정, 리디렉션, 연결 실패, 응답 형식 오류와 오답을 확인했다.
- 이 작업에서 Windows PC나 VM을 사용하지 않았다. 실제 마이크와 사용자 PC의 프로그램별 접근성 확인은 Windows 쪽에서 진행한다.

| 로컬 모델 | 확장 검사 결과 | 실제 호출과 앱 자체 처리 |
| --- | --- | --- |
| vLLM · `Qwen/Qwen3.5-4B` · GPU | 11/11, 두 차례 확인 | 회당 모델 9건, 자체 처리 2건 |
| Ollama · `qwen3.5:4b` · CPU | 11/11, 기본 검사도 3/3 | 확장 검사에서 모델 9건, 자체 처리 2건 |

vLLM 실측은 도구 통합 전에 수행했다. 통합 후에는 GPU를 다른 작업이 사용 중이어서 확장 검사 9건의 HTTP 본문이 기존 요청과 바이트 단위로 동일한지 대조했다. 다음 GPU 사용 가능 시점에 vLLM 기본 3건과 `--suite`를 통합 명령으로 다시 확인한다.

이 Linux 환경에서 다음 검사에 재사용할 수 있는 선택적 캐시는 `~/.cache/wook-javis`의 `dotnet-10.0.405`, `ollama-0.40.22`, `ollama-models`다. 서버는 검사할 때만 실행한다. 다른 환경에서는 이미 설치된 SDK와 서버를 사용해도 된다.

### 2026-12-17 · Windows · 병행 작업 반영

- `6dbe3b8`에서 WAV 입력과 합성 음성 검사, OpenAI JSON 요청 수정, 모델별 기본 점검을 추가했다. 이 PC에서 ChatGPT 웹이 만든 요청 파일 2개를 설치된 스킬로 열어 계산기 표시값 0과 7 버튼 미리보기를 확인했다.
- 당시 설치본과 동일한 코어 DLL로 OpenAI의 `gpt-4.1-mini`, `gpt-6.1-terra` 각각 버튼 선택·텍스트 입력·결과 읽기 3건을 확인했다. Windows GUI에 키를 주입하는 실행은 자동 승인 검토에서 차단됐다.

### 2026-12-17 · 기존 버전

- `45f76f5`에서 로컬 Whisper, 기본 명령과 사용자 승인 후 단일 동작을 도입했다.
- `1db3525`에서 에이전트 스킬과 요청 파일, GPT·Claude API를 추가했다. `217ecb6`에서 Ollama가 짧은 JSON 응답을 완료하도록 설정했다.
- [Windows 자동 검증](https://github.com/parkhw328/wook-javis/actions/runs/49947025694)에서 입력값 대조, 버튼 호출 한 번과 스킬 실행 후 승인 전 상태 유지를 확인했다. 유료 API는 모의 응답으로 검사했다.
