# 실행 요건과 검증 기준

이 문서는 현재 구현의 동작과 이를 확인하는 방법을 정리한다. [사용자 설치 안내](README.md) · [작업 분담](AGENTS.md) · [개발 규칙](RULES.md)

## 환경별 준비 사항

| 작업 | 필요한 환경 |
| --- | --- |
| Windows 앱 사용 | Windows 11 x64, 일반 사용자 세션. `wJavis.exe` 한 파일에 .NET과 Windows x64 음성 라이브러리를 포함한다. 키보드 입력과 기본 명령은 별도 모델 없이 사용할 수 있다. |
| 음성 입력 | 마이크 권한 또는 지원하는 WAV 파일, AVX2·FMA·F16C 지원 CPU, Visual C++ x64 재배포 패키지, Whisper small 다국어 Q5_1 모델 약 190 MB |
| 소스 빌드와 공통 테스트 | .NET 10 SDK, 최초 복원 시 NuGet 패키지 접근 |
| 일반 설치와 스킬 | Windows 11 x64에서 [설치 파일](https://github.com/parkhw328/wook-javis/releases/latest/download/wJavis-Setup.exe)을 받아 실행한다. 현재 사용자에게만 설치하며 Codex와 Claude Code 스킬은 선택 사항이다. GitHub 로그인, Git, npm, Node.js, 별도 .NET 설치가 필요 없다. |
| 개발자용 도구 | 기존 Node.js 도우미의 호환성 검사에는 Node.js가 필요하다. 설치 파일을 만들 때만 Windows에서 Inno Setup을 사용한다. |
| 로컬 모델 테스트 | Linux에서 .NET 10 SDK와 시험할 Ollama 또는 vLLM의 OpenAI 호환 Chat Completions 서버. 모의 화면을 사용하므로 마이크, Whisper, Windows 세션 없이도 실행된다. |
| 선택적 클라우드 연결 | OpenAI는 `OPENAI_API_KEY`, Anthropic은 `ANTHROPIC_API_KEY`를 사용한다. 모델별 설정은 [모델 연결 안내](README.md#models)를 따른다. |

## 기능별 통과 기준

| 기능 | 검증할 동작 | 확인 위치 |
| --- | --- | --- |
| 공개 배포 | 로그아웃 상태에서 최신 설치 파일과 ZIP 2개를 내려받고 같은 릴리스의 `SHA256SUMS.txt` 및 배포 원본과 대조한다. | [공개 릴리스](https://github.com/parkhw328/wook-javis/releases/latest) |
| 코드 서명 | 배포 빌드에서 앱, 설치 파일과 제거 프로그램의 인증서와 타임스탬프를 확인한다. 무설치 ZIP의 앱과 설치된 앱이 같아야 한다. 자체 서명 인증서를 Windows 신뢰 목록에 추가하지 않는다. | `packaging/Assert-ReleaseSigner.ps1`, `tests/Test-Setup.ps1 -SigningThumbprint` |
| 간편 설치 | 앱 단독, 선택한 스킬만 설치, 재설치 전 백업·해시 대조, 백업 불가 시 중단, 제거 후 개인 파일 보존을 검사한다. | `tests/Test-Setup.ps1` |
| 웹 채팅 | 직접 붙여넣은 JSON 객체 또는 코드 블록 하나를 기존 요청 검증기로 전달한다. 추가 문구·승인 필드·복수 요청을 거부하며 원격 모델을 호출하지 않는다. | `SkillRequestTests`, Windows 테스트 창 |
| 앱과 스킬 | 실행 파일 속성, 창 제목과 스킬 표시는 wJavis다. 스킬 ID는 `wook-javis`이고 새 실행 파일을 우선 탐색한다. 이전 `WookJavis.exe` 경로도 지원한다. | `skill.test.mjs`, Windows 테스트 창 |
| 미리보기 | 기본 명령 예시는 입력칸만 채운다. Ctrl + Enter는 미리보기만 열고 Esc는 열린 목록을 먼저 닫는다. 실행 제안에는 남은 시간을 표시한다. | Windows 앱, `CoreTests`, `WookJavis.Windows.Tests` |
| 음성·직접 입력 | 녹음은 최대 15초다. 인식한 문장은 미리보기 전에 편집할 수 있다. 빈 입력, 제어 문자, 500자를 넘는 명령을 거부한다. | `Speech`, `Planner`, Windows 마이크 |
| WAV 입력 | 로컬 16 kHz, 16비트 모노 PCM WAV 파일을 최대 15초, 1 MiB까지 사용한다. 인식 후 직접 미리보기를 요청한다. | `SpeechTests`, Windows 합성 음성 검사 |
| 명령 해석 | 기본 명령은 이 PC에서 처리한다. 모델 응답은 버튼 한 개, 입력칸 한 개 또는 답변 하나여야 한다. 잘린 응답과 임의의 입력 문구를 거부한다. | `CoreTests`, `ProviderTests` |
| 화면 질의 | 표시 결과가 바뀌면 답변도 바뀐다. 버튼 번호와 개수를 구분하고, 화면에 없는 버튼을 제안하지 않는다. | `WookJavis.ModelCheck` |
| 사용자 승인 | 실행 가능한 미리보기는 30초 동안 한 번만 사용할 수 있다. 대상이나 값이 바뀌면 중단한다. 입력 후 실제 값을 대조한다. | `CoreTests`, `WookJavis.Windows.Tests` |
| 스킬 요청 | UTF-8 `.wook.json` 하나에 버전 1, 정확한 창 제목, `press`·`fill`·`buttons`·`read` 중 한 동작을 담는다. 최대 8 KiB다. 미리보기만으로 창이 바뀌면 실패다. | `SkillRequestTests`, `skill.test.mjs`, Windows 테스트 창 |
| 전송 범위 | 일반 모델 요청에는 명령문과 항목 번호·역할·이름만 넣는다. 키는 해당 제공사의 주소로만 보낸다. 사용자가 Freefall을 고를 때만 앱 화면을 공유한다. | `ProviderTests`, `FreefallReader` |

<a id="checks"></a>
## 검증 명령

저장소 루트에서 실행한다. 공통 검사는 유료 API나 실제 모델 서버를 호출하지 않는다.

```sh
dotnet build WookJavis.slnx -c Release
dotnet test tests/WookJavis.Tests -c Release
node --test tests/skill.test.mjs
```

### Linux에서 실제 모델에 질의하기

[서버 준비 방법](README.md#models)에 따라 시험할 서버를 먼저 실행한다. 별도 포트나 모델을 사용할 때는 아래 환경 변수로 변경한다.

| 제공사 | 기본 주소와 변수 | 기본 모델과 변수 |
| --- | --- | --- |
| Ollama | `http://127.0.0.1:11434/v1` · `WOOK_OLLAMA_URL` | `qwen3.5:4b` · `WOOK_OLLAMA_MODEL` |
| vLLM | `http://127.0.0.1:8000/v1` · `WOOK_VLLM_URL` | `Qwen/Qwen3.5-4B` · `WOOK_VLLM_MODEL` |

기본 점검은 제공사 이름만 지정하면 버튼 선택, 입력 교체, 결과 42 읽기를 검사한다. [기본 점검과 과금 안내](README.md#build)를 확인한다.

로컬 전용 `--suite`와 `--ask`는 루프백 주소만 사용하고 프록시나 리디렉션을 따르지 않는다. 서버가 인증을 요구하면 해당 서버용 `WOOK_API_KEY`를 사용한다. 키가 설정돼 있으면 선택한 로컬 서버에 전달되므로 실행 전 확인한다. 두 서버를 동시에 실행할 필요는 없다.

```sh
dotnet run --project tests/WookJavis.ModelCheck -c Release -- ollama --suite
dotnet run --project tests/WookJavis.ModelCheck -c Release -- vllm --suite
```

모의 화면에는 7·8 버튼, 이름 입력칸과 결과 문구가 있다. 실제 앱의 명령 해석기를 호출하고 반환된 동작 제안과 답변을 검사한다. Windows 동작을 실행하는 객체는 생성하지 않는다.

| 검사 | 기대 결과 | 모델 요청 |
| --- | --- | --- |
| 버튼 선택, 부산과 서울로 입력값 교체 | 알맞은 항목과 원문을 선택 | 3회 |
| 같은 질문에 표시값만 변경 | `0`, `48261`, `93154`를 각각 답변 | 3회 |
| 버튼 번호와 개수 질문 | 각각 `7·8`과 `2`로 답변 | 2회 |
| 없는 9 버튼 선택 | 실행 대상 없는 답변 | 1회 |
| 정확한 기본 명령과 복합 명령 | 한 건은 기본 규칙으로 해석하고 한 건은 중단 | 0회 |

`--suite`에서는 제공사별로 **11건 통과, 모델 요청 9회**를 기대한다. 항목별 응답 시간에는 모델 초기 로딩이 포함될 수 있다. 종료 코드 0은 통과, 1은 실행 또는 판정 실패, 2는 잘못된 인자나 설정이다.

한 문장만 확인할 때는 `--ask`를 쓴다. 이 모드는 표시값이 0인 모의 화면에서 답변과 실제 요청 횟수를 보여 준다. 의미가 맞는지는 직접 확인한다.

```sh
dotnet run --project tests/WookJavis.ModelCheck -c Release -- vllm --ask "지금 표시된 결과가 뭐야?"
dotnet run --project tests/WookJavis.ModelCheck -c Release -- ollama --ask "이 창에서 선택할 수 있는 버튼은 몇 번이야?"
```

### Windows에서 앱 동작 확인하기

Windows 데스크톱의 저장소 루트에서 실행한다. 새 앱의 시작과 요청 전달은 PATH를 시스템 폴더로 제한하고 DOTNET_ROOT를 제거한 프로세스에서 검증한다. 마지막 기존 도우미 호환성 검사에만 Node.js를 사용한다. 테스트 설치 파일은 앱 등록과 바로가기를 만들지 않고 별도 프로필에서 실행한다.

```powershell
dotnet publish src/WookJavis.Windows -c Release -r win-x64 --self-contained true -o artifacts/wjavis-win-x64
dotnet run --project tests/WookJavis.Windows.Tests -c Release -- artifacts/wjavis-win-x64/wJavis.exe
.\tests\Test-Setup.ps1
.\packaging\Build-Setup.ps1
```

[Windows 자동 검증](.github/workflows/windows.yml)은 공통 테스트와 테스트 창의 동작을 검사한다. 사용자 PC의 실제 마이크, 개별 앱 접근성, 실제 모델 서버의 답변은 별도로 확인한다.
