# 빌드와 Jenkins

[← 홈](Home.md)

**파일**: [BuildCommands.cs](../../Test/Assets/Scripts/Editor/BuildCommands.cs), [Jenkinsfile](../../Jenkinsfile)

## 빌드 명령

메뉴와 Jenkins가 **같은 함수**를 써요. 결과는 프로젝트 폴더의 `Builds/`(git 제외)에 나오고, 빌드 전에 그 폴더를 비워요. 개발용은 Development 빌드예요 (막 바로 가기·기록·치트 버튼이 보여요).

| 메뉴 (Neokteo → 빌드 →) | 배치모드 `-executeMethod` | 결과 |
|---|---|---|
| Windows (개발용) | `Neokteo.EditorTools.BuildCommands.BuildWindowsCI` | `Builds/Windows/Neokteo.exe` (Mono) |
| Windows (1막 데모, 배포용) | `Neokteo.EditorTools.BuildCommands.BuildWindowsDemoCI` | `Builds/WindowsDemo/NeokteoDemo.exe` (일반 빌드, 제품 이름 `Neokteo Demo`) |
| Android APK (개발용) | `Neokteo.EditorTools.BuildCommands.BuildAndroidCI` | `Builds/Android/Neokteo.apk` (IL2CPP, ARM64) |
| Android 설정만 맞추기 | — | 패키지 `com.JoyfireGames.Neokteo`, 가로 화면 |

- **1막 데모**는 1막만 든 공개본 프로젝트에서만 빌드돼요 (`GameDatabaseSO.demo`가 꺼져 있으면 거부해요). 공개본은 `Tools/publish-portfolio.ps1`이 만들고, 뒷막은 그 안에서 `Tools/strip-acts.ps1`이 빼요.
- 배치모드 인자 `-buildNumber N`: Android `bundleVersionCode`가 돼요 (Jenkins 빌드 번호).
- 배치모드에서 실패하면 종료 코드 1로 끝나서 Jenkins가 실패로 표시해요. 대화 상자는 띄우지 않아요.

## Jenkins 흐름

```mermaid
flowchart LR
    GH["GitHub main<br/>(푸시한 커밋만)"] -->|checkout| WS["Jenkins 작업 폴더<br/>workspace/Test"]
    WS -->|"Unity -batchmode<br/>-executeMethod"| B["Test/Builds/..."]
    B -->|zip / apk 복사| A["artifacts/<br/>보관(archive)"]
    WS -->|-logFile| L["ci-logs/*.log"]
```

- 수동 실행이에요. 작업은 셋이고, 모두 같은 저장소·같은 Jenkinsfile이에요. 빌드 대상은 **작업 이름 끝**으로 정해요 (`targetPlatform()`).

  | 작업 | 빌드 대상 |
  |---|---|
  | `Neokteo-Windows` | Windows만 (`TARGET` 매개변수 무시) |
  | `Neokteo-Android` | Android만 (`TARGET` 매개변수 무시) |
  | `Neokteo` | **Build with Parameters**의 `TARGET` (Windows / Android / Both) |
- 작업 폴더는 **`D:\JenkinsWork\Neokteo`**(Jenkinsfile `customWorkspace`)예요. `D:\Jenkins`는 Jenkins 설치 폴더라 쓰지 않아요.
  세 작업이 **이 폴더 하나를 같이** 써요 (Library 하나). 보관된 결과물은 작업마다 `C:\ProgramData\Jenkins\.jenkins\jobs\<작업>\builds\<번호>\archive\`에 따로 있어요.
- 작업 폴더는 지우지 않아서 `Library`가 남아요. 첫 빌드만 오래 걸려요 (수십 분, 첫 Windows 빌드 약 12분).
- 빌드는 한 번에 하나만 돌아요. 같은 작업끼리는 `disableConcurrentBuilds`, 다른 작업끼리는 **Jenkins 실행기 1개**(Manage Jenkins → Nodes → Built-In Node → Number of executors = 1)로 막아요.
  실행기를 늘리면 Unity 둘이 같은 프로젝트를 열다 실패해요. 내 에디터와는 폴더가 달라서 에디터를 켜 둔 채로 돌려도 돼요.
- Windows와 Android를 번갈아 빌드하면 플랫폼 전환이 생겨요. 처음 한 번만 오래 걸리고, 그 뒤로는 Library에 플랫폼별 결과가 남아 빨라요.
- 결과물: `Neokteo-Windows-dev-<번호>.zip`(`*DoNotShip*` 폴더 제외), `Neokteo-Android-dev-<번호>.apk`. 최근 5개 빌드 것만 남겨요.
- Unity 로그는 성공·실패 모두 `ci-logs/`에 보관해요. 실패하면 로그 끝 120줄을 콘솔에 찍어요.

## 처음 설치 (이 PC)

1. **Java 21 설치**: Unity 안의 OpenJDK 17은 Unity 버전 폴더에 묶여 있어서 따로 깔아요.
   ```powershell
   winget install EclipseAdoptium.Temurin.21.JRE
   ```
2. **Jenkins 설치**: winget에는 없어요. `https://get.jenkins.io/windows-stable/<LTS 버전>/jenkins.msi`를 받아요 (버전은 `https://updates.jenkins.io/stable/latestCore.txt`).
   Java home은 `C:\Program Files\Eclipse Adoptium\jre-21…`. 설치 폴더는 `D:\Jenkins`.
   **포트는 8090**: 8080은 Unity MCP(`Test/.mcp.json`의 `http://localhost:8080/mcp`)가 써요. 설치 뒤 `D:\Jenkins\jenkins.xml`의 `--httpPort=`를 8090으로 바꾸고(관리자) 서비스를 다시 시작해요. Jenkins 관리 → System → Jenkins URL도 `http://localhost:8090/`.
   서비스 계정: Windows 10 Home에서는 설치 창의 계정 테스트가 "서비스로 로그온" 권한 때문에 실패해요. **LocalSystem으로 설치**한 뒤
   `services.msc` → Jenkins → 로그온 → 계정 지정 `.\user` + 비밀번호 → 다시 시작하면 Windows가 권한을 줘요.
   Unity 라이선스가 사용자 계정에 묶여 있어서, LocalSystem 그대로면 배치모드가 라이선스를 못 찾아요. 비밀번호가 빈 계정은 서비스로 못 돌아요.
3. **http://localhost:8090** 접속 → 초기 비밀번호(`C:\ProgramData\Jenkins\.jenkins\secrets\initialAdminPassword`) → *Install suggested plugins* → 관리자 계정 만들기.
4. **GitHub 토큰**: GitHub → Settings → Developer settings → Fine-grained token, 저장소 `DeckBuilding`만, *Contents: Read-only*.
   Jenkins → Manage Jenkins → Credentials → (global) → *Username with password*: 사용자 이름 = GitHub 아이디, 비밀번호 = 토큰, ID = `github-deckbuilding`.
5. **작업 만들기**: New Item → 이름 `Neokteo-Windows` → *Pipeline* (`Neokteo-Android`, `Neokteo`도 같은 설정).
   - Pipeline → Definition: *Pipeline script from SCM* → Git
   - Repository URL: `https://github.com/JinJeon1003/DeckBuilding.git`, Credentials: `github-deckbuilding`
   - Branch: `*/main`, Script Path: `Jenkinsfile`
6. **실행기 1개**: Manage Jenkins → Nodes → Built-In Node → Configure → Number of executors = 1.
7. **첫 실행**: 매개변수는 첫 실행 뒤에 생겨요. 처음엔 *Build Now*로 한 번 돌려요 (`Neokteo`는 기본값 Windows). 그다음부터는 *Build with Parameters*.

## 소리 파일과 빌드

- 배경 음악은 `Test/Assets/Audio/Bgm`, 효과음은 `Test/Assets/Audio/Sfx`에 쓰임새 이름으로 넣어요 ([배경 음악](Bgm.md)). 연결은 메뉴 Neokteo → Create Sound Bank.
- 가져오기 설정은 **`.meta` 파일에 남아요**. [`AudioImportSettings`](../../Test/Assets/Scripts/Editor/AudioImportSettings.cs)는 처음 가져올 때만 설정을 정하고(배경 음악 Vorbis·CompressedInMemory·품질 0.6, 효과음 ADPCM·DecompressOnLoad), Jenkins 작업 폴더는 커밋된 `.meta`를 그대로 읽어요.
  그래서 소리 파일은 **`.meta`와 함께 커밋**해요. `.meta` 없이 올리면 Jenkins 쪽에서 새로 가져오면서 GUID가 달라지고 `SoundBank.asset`의 연결이 끊겨요.
- 빌드 크기는 원본 형식이 아니라 가져오기 설정(Vorbis 품질)으로 정해져요. 다만 저장소에는 원본이 그대로 올라가요.
  ACE-Step이 내는 wav는 3분 스테레오면 약 30MB라 **ogg로 바꿔서** 넣어요 (GitHub은 파일 하나 100MB 제한, 저장소가 금방 커져요).
- 플랫폼별 덮어쓰기는 없어요. Android에서 용량을 줄이려면 곡의 인스펙터에서 Android 탭 품질을 낮춰요 (그 값도 `.meta`에 남아요).

## 문제가 생기면

- **라이선스 오류**(`No valid Unity Editor license`): 서비스 계정이 내 계정인지, 그 계정으로 Unity Hub에 로그인돼 있는지 확인해요.
- **Unity 경로**: 버전을 올리면 `UNITY_PATH` 매개변수(또는 Jenkinsfile 기본값)를 바꿔요. `ProjectVersion.txt`와 다르면 업그레이드 확인 없이 실패할 수 있어요.
- **Android**: Unity Hub의 Android Build Support(OpenJDK·SDK·NDK 포함)를 써요. Jenkins 쪽 Java 21과는 상관없어요.
- 커밋하지 않은 변경은 빌드에 들어가지 않아요. 먼저 푸시해요.
