# tiki_bprecord — 혈압·혈당 기록 앱 (개발자 가이드)

종이 수첩을 대신하는 **오프라인 전용 혈압·혈당 기록 Android 앱**입니다.
같은 요구사항을 서로 다른 AI 코딩 에이전트로 구현한 프로젝트 두 개가 들어 있습니다.

| 폴더 | 앱 이름 / 패키지 ID | 만든 도구 | 구조 | 상태 |
|---|---|---|---|---|
| [claudecode/opus55/](claudecode/opus55/) | 혈압수첩 / `com.bprecord.app` | Claude Code (Opus) | 3개 프로젝트 (App · Core · Tests) | Rules 1~9단계 완료, 에뮬레이터·실기기 설치 확인, 테스트 73건 |
| [gemini4/hydrogen/](gemini4/hydrogen/) | 내 손안의 혈압·혈당 / `com.tikibp.healthlog` | Gemini | 4계층 Clean Architecture + Tests | 기본 기능 구현, Android 빌드 성공, 테스트 16건 |

> **새로 작업을 시작한다면 `claudecode/opus55`를 기준으로 하세요.** 요구사항 규칙 문서([Rules_BpRecord.md](claudecode/opus55/doc/Rules_BpRecord.md))가 있고, 개인정보 보호 설정(클라우드 백업 차단 등)과 테스트가 더 완전합니다. 두 프로젝트의 차이는 [6. 두 구현 비교](#6-두-구현-비교)를 보세요.

---

## 목차
1. [공통 요구사항](#1-공통-요구사항)
2. [개발 환경](#2-개발-환경)
3. [빠른 시작](#3-빠른-시작)
4. [claudecode/opus55 (BpRecord)](#4-claudecodeopus55-bprecord)
5. [gemini4/hydrogen (TikiBp)](#5-gemini4hydrogen-tikibp)
6. [두 구현 비교](#6-두-구현-비교)
7. [저장소 규칙](#7-저장소-규칙)

---

## 1. 공통 요구사항

원본 요구사항: [1.요구사항분석.md](claudecode/opus55/doc/1.요구사항분석.md) (두 프로젝트에 같은 파일이 있음)

- **형식:** .NET MAUI Blazor Hybrid, Android 전용
- **관리 항목:** 수축기, 이완기, 심박수, 측정일시 (+ 혈당)
- **운영 방식:** StandAlone. 서버, 로그인, 클라우드 없음
- **DB:** SQLite (앱 전용 저장소 `FileSystem.AppDataDirectory`)
- **설계 원칙**
  1. **기록을 잃지 않는다.** 앱 재설치나 기기 교체에 대비해 Export(백업)와 Import(복원)를 핵심 기능으로 둔다.
  2. **네트워크로 데이터를 보내지 않는다.** 민감한 의료정보이기 때문이다.
  3. **입력이 간단해야 한다.**

---

## 2. 개발 환경

| 항목 | 버전 (현재 개발 PC 기준) |
|---|---|
| OS | Windows 11 |
| IDE | Visual Studio 2026 (v18) |
| .NET SDK | 11.0.100 (두 프로젝트 모두 `net10.0` / `net10.0-android` 대상으로 빌드됨) |
| 워크로드 | `maui`, `android` |
| Android | 최소 API 24 (Android 7.0). 확인 환경: Pixel 7 에뮬레이터 API 36, 실기기 API 28 |

워크로드 설치:

```powershell
dotnet workload install maui android
```

솔루션 파일은 새 XML 형식(`.slnx`)입니다. Visual Studio 2022 17.13 이상 또는 VS 2026에서 열립니다.

---

## 3. 빠른 시작

### 테스트 (Android 기기 없이 실행)

```powershell
# opus55 — 73건
dotnet test claudecode/opus55/BpRecord.Tests/BpRecord.Tests.csproj

# hydrogen — 16건
dotnet test gemini4/hydrogen/tests/TikiBp.Tests/TikiBp.Tests.csproj
```

두 테스트 프로젝트 모두 `net10.0`이라 Windows에서 바로 실행됩니다. (2026-12-11 기준 전부 통과)

### Android 빌드와 실행

```powershell
# 빌드
dotnet build claudecode/opus55/BpRecord/BpRecord.csproj -c Release

# 연결된 기기/에뮬레이터에 설치 후 실행
dotnet build claudecode/opus55/BpRecord/BpRecord.csproj -c Debug -t:Run

# APK만 다시 설치 (데이터 유지)
adb install -r claudecode/opus55/BpRecord/bin/Release/net10.0-android/com.bprecord.app-Signed.apk
```

Visual Studio에서는 [BpRecord.slnx](claudecode/opus55/BpRecord.slnx) 또는 [TikiBp.slnx](gemini4/hydrogen/TikiBp.slnx)를 열고, 시작 프로젝트를 앱 프로젝트로 지정한 뒤 Android 에뮬레이터를 선택해 실행합니다.

> 현재 APK는 **디버그 키로 서명**됩니다. 배포하려면 keystore 서명 설정을 추가해야 합니다.

---

## 4. claudecode/opus55 (BpRecord)

### 4.1 문서

AI 에이전트 작업 규칙과 작업 기록이 `doc/`에 있습니다. **코드를 고치기 전에 Rules 문서부터 읽으세요.**

| 파일 | 내용 |
|---|---|
| [doc/Rules_BpRecord.md](claudecode/opus55/doc/Rules_BpRecord.md) | **프로젝트 규칙 (필독).** 개인정보 규칙, 기술 스택, DB 규칙, 입력 UX, 판정 기준, 백업 형식, 작업 단계, 완료 기준 |
| [doc/ddl/001_init.sql](claudecode/opus55/doc/ddl/001_init.sql) | 스키마 v1 DDL (원본) |
| [doc/ddl/table_definition.md](claudecode/opus55/doc/ddl/table_definition.md) | 테이블 정의서 |
| [doc/result_261211_0655.md](claudecode/opus55/doc/result_261211_0655.md) | 2~9단계 구현 결과. **규칙과 다르게 결정한 내용과 남은 이슈** |
| `doc/prompt_*.md` / `doc/result_*.md` | 받은 프롬프트와 작업 결과 기록 (`yyMMdd_HHmm`) |
| [doc/make_icon.ps1](claudecode/opus55/doc/make_icon.ps1) | 원본 이미지로 아이콘 전경·스플래시 PNG를 만드는 스크립트 (빌드에 포함되지 않음) |

### 4.2 솔루션 구조

```
claudecode/opus55/
├─ BpRecord.slnx
├─ BpRecord/                  # MAUI Blazor 앱 (net10.0-android)
│  ├─ MauiProgram.cs          # DI 등록, ActivityResult 연결
│  ├─ Components/
│  │  ├─ Layout/MainLayout.razor   # 하단 탭 4개 + ErrorBoundary + Toast
│  │  ├─ Pages/               # Home(/) List Stats Settings Backup Report NotFound
│  │  └─ Shared/              # NumPad BpBadge SvgLineChart ConfirmDialog Toast BackupBanner Disclaimer
│  ├─ Services/               # IPlatformBridge, ToastService, UiState
│  ├─ Platforms/Android/      # AndroidPlatformBridge(SAF·FLAG_SECURE), ReminderScheduler(AlarmManager),
│  │                          # ActivityResultBridge, AndroidManifest.xml, data_extraction_rules.xml
│  ├─ Resources/              # AppIcon(svg 배경 + png 전경), Splash, Fonts
│  └─ wwwroot/                # index.html, app.css, 로컬 bootstrap
├─ BpRecord.Core/             # MAUI 비의존 비즈니스 로직 (net10.0)
│  ├─ Common/                 # Limits(유효범위), DbTime, UserFacingException
│  ├─ Data/                   # AppDatabase(연결·마이그레이션), Scripts/NNN_*.sql (EmbeddedResource)
│  ├─ Input/BpInputModel.cs   # NumPad 입력 상태·자동 칸 이동
│  ├─ Models/                 # BpReading, GlucoseReading, BackupDocument, SettingKeys
│  ├─ Repositories/           # Bp / Glucose / Settings Repository
│  └─ Services/               # BpClassifier, StatsService, BackupService, BackupCodec, BackupReminderPolicy
├─ BpRecord.Tests/            # xUnit (DB, 입력·판정, 백업 왕복)
└─ doc/
```

**계층 방향:** `Pages → Services → Repositories → AppDatabase`. 페이지에서 SQL을 직접 실행하지 않습니다.
판정, 통계, 백업 변환, DB 접근은 모두 `BpRecord.Core`에 있어 Android 없이 테스트할 수 있습니다.

### 4.3 화면 (라우트)

| 라우트 | 파일 | 내용 |
|---|---|---|
| `/` | Home.razor | **첫 화면 = 입력.** 자체 NumPad, 혈압/혈당 전환, 측정일시(지금·10분 전·30분 전), 선택 항목(팔·태그·메모), 백업 배너 |
| `/list` | List.razor | 날짜별 기록 목록, 기간 필터, 수정, 삭제 후 5초 실행취소 |
| `/stats` | Stats.razor | 평균·최고·최저, 아침/저녁 비교, SVG 라인차트, 단계별 분포 |
| `/settings` | Settings.razor | 글자 크기, 기본 팔, 백업 알림 주기, 측정 알림, 최근 앱 화면 가리기, 앱 정보 |
| `/backup` | Backup.razor | JSON / 암호화 `.bpbak` / CSV 내보내기, 가져오기(미리보기 → 병합·교체) |
| `/report` | Report.razor | 진료용 보기 (최근 14/30/90일 요약표, CSV 저장) |

하단 탭은 입력 · 기록 · 통계 · 설정 4개입니다. 백업과 진료용 보기는 설정에서 들어갑니다.

### 4.4 DI 등록 ([MauiProgram.cs](claudecode/opus55/BpRecord/MauiProgram.cs))

모두 Singleton입니다.

| 서비스 | 구현 |
|---|---|
| `AppDatabase` | `AppDataDirectory/bprecord.db3` |
| `IBpRepository`, `IGlucoseRepository`, `ISettingsRepository` | Core/Repositories |
| `BackupService` | Core/Services |
| `ToastService`, `UiState` | 앱/Services |
| `IPlatformBridge` | `Droid.AndroidPlatformBridge` (Android에서만 등록) |

Android 고유 기능(SAF 파일 저장·열기, 알림, FLAG_SECURE)은 모두 `IPlatformBridge` 뒤에 있습니다. 새 플랫폼 기능도 이 인터페이스에 추가하세요.

### 4.5 데이터베이스

- 라이브러리: `sqlite-net-pcl` 1.9.172 + `SQLitePCLRaw.bundle_green`. EF Core와 Dapper는 쓰지 않습니다.
- 테이블은 ORM의 `CreateTable`이 아니라 **SQL 스크립트**로 만듭니다.
- 스키마 버전은 `PRAGMA user_version`으로 관리합니다.

| 테이블 | 용도 | 주요 제약 |
|---|---|---|
| `BP_RECORD` | 혈압 | 수축기 50~260, 이완기 30~160, 심박 30~220(선택), 수축기 > 이완기, `ARM` L/R |
| `GLUCOSE_RECORD` | 혈당 | 20~600 mg/dL, `TIMING` = FASTING / BEFORE_MEAL / AFTER_MEAL_2H / BEDTIME / RANDOM |
| `APP_SETTING` | 설정 Key-Value | 키 목록은 [SettingKeys.cs](claudecode/opus55/BpRecord.Core/Models/SettingKeys.cs) |

- 일시는 `TEXT`, 로컬 시각 `yyyy-MM-dd HH:mm:ss`이며 형식 CHECK가 있습니다. 변환은 `DbTime`을 사용하세요.
- `UPDATED_AT`은 트리거 없이 Repository가 갱신합니다.
- 중복 방지 UNIQUE 제약은 없습니다. 병합 시 중복 판정은 앱 코드가 합니다.

#### 스키마를 바꿀 때 (마이그레이션)

1. `BpRecord.Core/Data/Scripts/002_설명.sql`을 추가합니다. 파일명은 `NNN_*.sql` 형식이어야 합니다.
2. 앱 시작 시 `AppDatabase`가 현재 `user_version`보다 큰 번호의 스크립트를 순서대로, 스크립트마다 한 트랜잭션으로 실행하고 버전을 올립니다.
3. 같은 내용을 `doc/ddl/`에도 반영합니다. **`doc/ddl/001_init.sql`과 내장 스크립트가 같은지 테스트가 확인합니다.**
4. 유효범위를 바꾸면 [Limits.cs](claudecode/opus55/BpRecord.Core/Common/Limits.cs)도 함께 고칩니다. DDL CHECK와 상수가 같은지도 테스트가 확인합니다.
5. 백업 JSON 형식이 바뀌면 `BackupDocument.CurrentSchemaVersion`을 올리고, 이전 버전 파일을 변환하는 코드를 추가합니다.

### 4.6 백업 / 복원

| 형식 | 파일명 | 용도 |
|---|---|---|
| JSON | `bprecord_backup_yyyyMMdd_HHmm.json` | 복원용 전체 데이터 |
| 암호화 | `*.bpbak` | AES-256-GCM, PBKDF2-SHA256 200,000회, 헤더(magic·버전·반복수·salt·nonce)를 AAD로 인증. 비밀번호를 잊으면 복구할 수 없음 |
| CSV | `bprecord_yyyyMMdd.csv` | 보기용 (UTF-8 BOM, 엑셀 수식 주입 방지). 복원용 아님 |

- 파일 저장과 열기는 Android SAF(`ACTION_CREATE_DOCUMENT` / `ACTION_OPEN_DOCUMENT`)를 직접 호출합니다. 저장소 권한이 필요 없고, 사용자가 위치를 고릅니다.
- **가져오기 순서:** 검증 → 미리보기 → 모드 선택
  - **병합 (기본):** `MEASURED_AT + 측정값`이 같으면 건너뜁니다.
  - **전체 교체:** 2단계 확인을 거치고, 교체 직전 DB를 `auto_backup/`에 자동 보관합니다(최근 3개).
- 단일 트랜잭션으로 처리하며, 한 건이라도 실패하면 전체 롤백하고 실패한 행 번호를 알려 줍니다.
- `LAST_BACKUP_AT`은 기기별 상태라 백업 파일에 넣지 않습니다.
- 백업 배너는 마지막 백업 후 14일(설정 가능)이 지났거나 새 기록이 50건 이상이면 표시됩니다.

### 4.7 반드시 지켜야 할 규칙

자세한 내용은 Rules §1, §9를 보세요.

- **INTERNET 권한 금지.** Release 빌드는 `AndroidNeedsInternetPermission=false`이고, `System.Net.Http` 암묵적 using을 제거했습니다. `HttpClient`, WebSocket, 외부 API를 쓰지 마세요.
- **CDN 금지.** CSS, JS, 폰트는 `wwwroot`에 로컬로 포함합니다. JS 차트 라이브러리 대신 `SvgLineChart.razor`로 직접 그립니다.
- **분석·광고·크래시 리포팅 SDK 금지.**
- **Android 자동 백업 차단:** `allowBackup=false`, `fullBackupContent=false`, `data_extraction_rules.xml`.
- **측정값을 로그에 남기지 않습니다.** 예외는 `UiState.Report()`로 처리합니다. 사용자에게는 한국어 한 줄 메시지를 보여 주고, 로그에는 예외 종류만 남깁니다.
- **NuGet 패키지를 추가할 때는** 이유를 기록하고 승인을 받습니다.
- `.Result`, `.Wait()` 금지. nullable enable.
- 유효범위, 판정 기준값, 백업 알림 주기는 상수로 둡니다. `Limits`, `ConfirmThresholds`, `BackupDefaults`, `BpStageThresholds`를 사용하세요.

### 4.8 패키지 버전 고정 (변경 주의)

| 패키지 | 버전 | 이유 |
|---|---|---|
| `SQLitePCLRaw.lib.e_sqlite3.android` (앱) | 2.1.14 | 2.1.11 취약점 GHSA-2m69-gcr7-jv3q |
| `SQLitePCLRaw.lib.e_sqlite3` (Core) | 2.1.14, **`PrivateAssets=all`** | 이 설정이 없으면 Linux용 `.so`가 APK에 들어가 **기기에서 SQLite가 열리지 않습니다** |
| `Microsoft.AspNetCore.Components.WebView` | 10.0.16 | Microsoft.Extensions.Validation 10.0.0 취약점 GHSA-rqwp-67g9-2w53 |
| `sqlite-net-pcl` | 1.9.172 | 1.11.x는 SQLitePCLRaw 3.x 기반이라 `bundle_green`을 쓰지 않음 |

### 4.9 테스트

| 파일 | 대상 |
|---|---|
| `DatabaseTests.cs` | 마이그레이션, DDL과 내장 스크립트 동일성, CHECK 제약, CRUD, 실행취소 |
| `InputAndClassifierTests.cs` | NumPad 자동 칸 이동 규칙, 혈압 단계 판정 경계값 |
| `BackupTests.cs` | Export → Import 왕복 동일성, 중복 병합, 암호화, 롤백 |
| `TestDb.cs` | 임시 SQLite DB 헬퍼 |

### 4.10 남은 작업

- R5 PIN·생체인증 잠금 (AndroidX.Biometric 패키지 승인 필요)
- R2 PDF 리포트
- R6~R9: 연속 측정 평균(`MEASURE_COUNT` 컬럼 필요), 일괄 입력, 위젯, 복약 체크
- 교체 복원으로 가져온 설정은 앱을 다시 시작해야 적용되고, 알림은 설정에서 다시 저장해야 예약됨
- 배포용 keystore 서명
- 아이콘 관련: Android 13+ 테마 아이콘(monochrome)이 사각형으로 보일 수 있음

---

## 5. gemini4/hydrogen (TikiBp)

### 5.1 문서

| 파일 | 내용 |
|---|---|
| [doc/2.설계.md](gemini4/hydrogen/doc/2.설계.md) | AI 에이전트용 개발 프롬프트와 추천 기능 |
| [doc/3.구현.md](gemini4/hydrogen/doc/3.구현.md) | 구현 로그와 결과 요약 (문서 안의 링크는 예전 경로 `archive_lab/...`를 가리킴) |

### 5.2 솔루션 구조 (4계층 Clean Architecture)

```
gemini4/hydrogen/
├─ TikiBp.slnx
├─ src/
│  ├─ TikiBp.Domain/          # 엔티티 HealthLog, enum(MeasureTiming, HealthStatusLevel), HealthStatusEvaluator
│  ├─ TikiBp.Application/     # 인터페이스(IHealthLogRepository, IBackupService, IFileTransferService), HealthLogService
│  ├─ TikiBp.Infrastructure/  # EF Core HealthDbContext, DatabaseInitializer(WAL), SqliteHealthLogRepository, BackupService, DI
│  └─ TikiBp.Presentation/    # MAUI Blazor 앱 (MudBlazor), MauiFileTransferService
└─ tests/TikiBp.Tests/        # xUnit (판정 로직, SQLite·백업)
```

**참조 방향:** `Presentation → Infrastructure → Application → Domain`

### 5.3 주요 사항

- **DB:** EF Core 10 (`Microsoft.EntityFrameworkCore.Sqlite`), `IDbContextFactory`, 조회 시 `AsNoTracking()`
  - 파일: `AppDataDirectory/tiki_bp.db3`
  - 테이블 하나 `TB_HEALTH_LOG`에 혈압·혈당을 함께 저장합니다. PK는 GUID이고 측정값은 모두 nullable입니다.
  - `EnsureCreatedAsync()`로 테이블을 만듭니다. **마이그레이션 체계가 없어** 스키마를 바꾸면 기존 DB에 반영되지 않습니다.
  - WAL 모드, `synchronous=NORMAL`. `MainLayout` 초기화 시 `DatabaseInitializer`를 실행합니다.
- **UI:** MudBlazor 9.15. 하단 탭 3개 — `/` 기록하기, `/trends` 추이 차트, `/backup` 백업·복원
- **입력:** 시스템 숫자 키패드(`inputmode="numeric"`)와 JS `tikiBp.focusById`로 자동 포커스 이동. 측정 시점 칩(기상후, 공복, 식후2h, 취침전)
- **판정:** `HealthStatusEvaluator` — 정상 / 주의 / 위험 3단계. 저혈압과 저혈당도 위험으로 표시. 혈당은 공복과 식후 기준이 다름
- **백업:** JSON(복원용)과 CSV. Android **Share API**로 내보내고 FilePicker로 가져옴. 가져오기 모드는 `MergeSkipDuplicates` / `Overwrite`

### 5.4 알려진 문제

이 프로젝트를 이어서 개발한다면 먼저 확인하세요.

| 문제 | 위치 | 영향 |
|---|---|---|
| `android:allowBackup="true"` | `Platforms/Android/AndroidManifest.xml` | Android 자동 백업으로 DB가 Google Drive에 올라갈 수 있음 (오프라인 원칙 위반) |
| 템플릿 샘플이 남아 있음 | `Pages/Counter.razor`, `Pages/Weather.razor`, `Layout/NavMenu.*`, `Platforms/iOS·MacCatalyst·Windows` | 대상은 Android뿐이라 쓰이지 않는 코드 |
| Share API로 내보내기 | `Services/MauiFileTransferService.cs` | 공유 시트에서 메신저나 클라우드 앱이 바로 선택될 수 있음 |
| 마이그레이션 없음 | `DatabaseInitializer.cs` | 스키마 변경을 기존 사용자 DB에 반영할 수 없음 |
| 버전 불일치·유동 버전 | `Microsoft.Extensions.Logging.Debug` 11.0.0, `EntityFrameworkCore.Sqlite` `10.0.*` | 빌드 재현성 저하 |
| Release 빌드 권한 점검 기록 없음 | — | Release APK에 INTERNET 권한이 없는지 확인되지 않음 |

---

## 6. 두 구현 비교

| 항목 | opus55 (BpRecord) | hydrogen (TikiBp) |
|---|---|---|
| 구조 | App + Core + Tests | Domain / Application / Infrastructure / Presentation + Tests |
| 데이터 접근 | sqlite-net-pcl + SQL 스크립트 | EF Core 10 |
| 스키마 관리 | `PRAGMA user_version` + 번호 붙은 스크립트 | `EnsureCreated` |
| 테이블 | 혈압, 혈당, 설정 3개 분리 | `TB_HEALTH_LOG` 1개 |
| 일시 저장 | TEXT `yyyy-MM-dd HH:mm:ss` | `DateTime` (EF 기본 변환) |
| UI | Bootstrap(로컬) + 자체 CSS | MudBlazor |
| 숫자 입력 | 자체 NumPad 컴포넌트 | 시스템 숫자 키패드 |
| 혈압 판정 | 5단계 (대한고혈압학회 기준) | 3단계 (정상/주의/위험) |
| 차트 | 자체 SVG | MudBlazor Chart |
| 백업 | JSON, 암호화 `.bpbak`, CSV, SAF 저장 | JSON, CSV, Share API |
| 교체 복원 전 자동 백업 | 있음 | 없음 |
| 자동 클라우드 백업 차단 | 있음 | 없음 (`allowBackup=true`) |
| 측정 알림 | 있음 (AlarmManager) | 없음 |
| 진료용 보기 | 있음 | 없음 |
| 테스트 | 73건 | 16건 |

---

## 7. 저장소 규칙

- **`.gitignore`** (루트): `bin/`, `obj/`, `.vs/`, `*.apk`, `*.aab`, `*.user` 같은 빌드 산출물과 IDE 파일은 커밋하지 않습니다. 서명 키(`*.keystore`, `*.jks`)는 현재 주석 처리되어 있으니, **keystore를 만들면 주석을 풀어 커밋되지 않게 하세요.**
- **AI 에이전트 작업 기록:** 프롬프트와 결과를 `doc/prompt_yyMMdd_HHmm.md`, `doc/result_yyMMdd_HHmm.md`로 남깁니다 (opus55 규칙).
- **문서 번호:** 각 프로젝트의 `doc/`는 `1.요구사항분석` → `2.설계` → `3.구현` 순서입니다.
- 모든 문구와 문서는 한국어, UTF-8입니다.
