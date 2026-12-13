# Objective
1.프로젝트 루트의 `rules.md`와 `rules_uiux.md`를 준수하여, 아래 프롬프트를 수행하라 

# Rules_tikibprecord.md — 혈압·혈당 측정기록 앱 (바이브코딩 프롬프트)

> 이 문서는 프로젝트 루트에 두고, AI 코딩 에이전트가 **모든 작업 전에 먼저 읽고 준수**해야 하는 규칙이다.
> 규칙과 충돌하는 요청을 받으면 구현하지 말고 충돌 내용을 먼저 보고한다.

---

## 0. 프로젝트 개요

| 항목 | 내용 |
|---|---|
| 앱 이름(가칭) | tikibprecord (표시명: 혈압수첩) |
| 프로젝트 형식 | .NET MAUI Blazor Hybrid App |
| 대상 플랫폼 | **Android 전용** (`TargetFrameworks` = `net10.0-android`만 남김) |
| 운영 방식 | **StandAlone** — 서버·클라우드·로그인 없음 |
| DBMS | SQLite (앱 전용 저장소 `FileSystem.AppDataDirectory/tikibprecord.db3`) |
| 개발 환경 | Windows + Visual Studio 2026 |

### 앱 컨셉 (모든 설계 판단의 기준)
1. **종이 기록이 사라졌다** → 다시는 기록을 잃지 않는 것이 1순위. 백업(Export)·복원(Import)은 부가 기능이 아니라 핵심 기능이다.
2. **민감한 개인 의료정보** → 어떤 데이터도 네트워크로 나가지 않는다. 백업 파일도 사용자가 직접 선택한 위치에만 저장한다.
3. **입력이 간단해야 한다** → 앱을 켜서 저장까지 "숫자 입력 + 저장 1탭"으로 끝나야 한다.

---

## 1. 절대 규칙 (Privacy / Offline)

1. **INTERNET 권한 금지**: Release 빌드의 `AndroidManifest.xml`에 `android.permission.INTERNET`, `ACCESS_NETWORK_STATE`를 넣지 않는다. (Debug 빌드는 디버거 연결용으로 자동 추가되는 것만 허용)
2. `HttpClient`, WebSocket, 외부 API 호출 코드 작성 금지.
3. **CDN 금지**: CSS/JS/폰트/아이콘은 모두 `wwwroot`에 로컬 번들로 포함한다. (Google Fonts, jsDelivr 등 링크 금지)
4. 분석·광고·크래시 리포팅 SDK(Firebase, AppCenter, Sentry 등) 금지.
5. **Android 자동 클라우드 백업 차단**: `android:allowBackup="false"`, `android:fullBackupContent="false"` 설정, Android 12+ 대응 `dataExtractionRules`에서 cloud-backup·device-transfer 모두 exclude. (Google Drive로 DB가 자동 업로드되는 것 방지)
6. 측정값(혈압·혈당·메모)을 `Debug.WriteLine`, `ILogger`, logcat에 출력하지 않는다. 로그에는 건수·오류 종류만 남긴다.
7. 화면 캡처 차단은 하지 않되(진료 시 보여주기 용도), 설정에서 "최근 앱 화면 가리기(FLAG_SECURE)" 옵션을 제공한다. (권장 기능 참조)

---

## 2. 기술 스택 / 패키지

| 용도 | 패키지 | 비고 |
|---|---|---|
| SQLite | `sqlite-net-pcl` + `SQLitePCLRaw.bundle_green` | 가볍고 Android 시작 속도 유리. 테이블 생성은 ORM 자동생성(`CreateTable`) 대신 **DDL 스크립트 실행** |
| 파일 저장/열기 | `CommunityToolkit.Maui` (`FileSaver`, `FilePicker`) | Android SAF 사용 → 저장 권한 불필요 |
| 로컬 알림(권장 기능) | `Plugin.LocalNotification` | 네트워크 불필요, `POST_NOTIFICATIONS` 런타임 권한 |
| 차트 | **외부 라이브러리 없이 Blazor 컴포넌트로 SVG 직접 렌더링** | JS 차트 라이브러리 금지(번들 크기·CDN 위험) |
| UI | 템플릿 기본 Bootstrap(로컬) + 자체 CSS | |

- Dapper, EF Core는 사용하지 않는다.
- 새 NuGet 패키지 추가 시 반드시 이유를 보고하고 승인 후 추가한다.

---

## 3. 폴더 구조 / 계층

```
tikibprecord/
├─ Rules_tikibprecord.md
├─ doc/
│  ├─ ddl/001_init.sql            ← 1단계 산출물
│  ├─ result_YYMMDD_HHMM.md       ← 작업 결과 기록
│  └─ prompt_YYMMDD_HHMM.md       ← 받은 프롬프트 기록
├─ Data/
│  ├─ AppDatabase.cs              ← 연결 생성, DDL 실행, 마이그레이션(user_version)
│  └─ Scripts/001_init.sql        ← EmbeddedResource 로 포함
├─ Models/                        ← tikibprecord, GlucoseRecord, AppSetting, BackupFile DTO
├─ Repositories/                  ← IBpRepository / BpRepository ...
├─ Services/
│  ├─ BpClassifier.cs             ← 혈압 단계 판정
│  ├─ BackupService.cs            ← Export / Import / 암호화
│  └─ StatsService.cs             ← 평균·최고·최저 계산
├─ Components/
│  ├─ Pages/   (Input, List, Stats, Settings, Backup)
│  └─ Shared/  (NumPad, BpBadge, SvgLineChart, ConfirmDialog, Toast)
└─ Platforms/Android/ (Manifest, data_extraction_rules.xml)
```

- 계층 방향: `Pages → Services → Repositories → AppDatabase`. Page에서 SQL 직접 실행 금지.
- DI: `AppDatabase` Singleton, Repository/Service Singleton. `MauiProgram.cs`에서 등록.
- 모든 DB 접근은 `SQLiteAsyncConnection` 비동기 API 사용.

---

## 4. DB 설계 규칙 (1단계 작업 대상)

### 4.1 공통 규칙
- 테이블·컬럼명: 대문자 스네이크(`BP_RECORD`, `MEASURED_AT`).
- 일시는 `TEXT`로 **로컬 시각 `yyyy-MM-dd HH:mm:ss`** 저장 (정렬·백업 호환성 목적).
- 스키마 버전은 `PRAGMA user_version`으로 관리. 앱 시작 시 현재 버전보다 높은 스크립트만 순서대로 실행.
- 삭제는 물리 삭제 + 직후 "실행취소" 토스트(5초)로 복구 가능하게 한다.

### 4.2 DDL 초안 (`doc/ddl/001_init.sql`)

```sql
-- 혈압 기록
CREATE TABLE IF NOT EXISTS BP_RECORD (
    ID           INTEGER PRIMARY KEY AUTOINCREMENT,
    MEASURED_AT  TEXT    NOT NULL,                         -- 측정일시
    SYSTOLIC     INTEGER NOT NULL CHECK (SYSTOLIC  BETWEEN 50 AND 260),  -- 수축기
    DIASTOLIC    INTEGER NOT NULL CHECK (DIASTOLIC BETWEEN 30 AND 160),  -- 이완기
    PULSE        INTEGER          CHECK (PULSE     BETWEEN 30 AND 220),  -- 심박수 (선택)
    ARM          TEXT             CHECK (ARM IN ('L','R')),              -- 측정 팔 (선택)
    TIME_TAG     TEXT,                                     -- 아침/저녁/복약전/복약후 등 (선택)
    MEMO         TEXT,
    CREATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    UPDATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    CHECK (SYSTOLIC > DIASTOLIC)
);
CREATE INDEX IF NOT EXISTS IX_BP_RECORD_MEASURED_AT ON BP_RECORD (MEASURED_AT DESC);

-- 혈당 기록 (권장 기능 R1, 테이블은 미리 생성)
CREATE TABLE IF NOT EXISTS GLUCOSE_RECORD (
    ID           INTEGER PRIMARY KEY AUTOINCREMENT,
    MEASURED_AT  TEXT    NOT NULL,
    GLUCOSE      INTEGER NOT NULL CHECK (GLUCOSE BETWEEN 20 AND 600),    -- mg/dL
    TIMING       TEXT    NOT NULL CHECK (TIMING IN ('FASTING','BEFORE_MEAL','AFTER_MEAL_2H','BEDTIME','RANDOM')),
    MEMO         TEXT,
    CREATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    UPDATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime'))
);
CREATE INDEX IF NOT EXISTS IX_GLUCOSE_RECORD_MEASURED_AT ON GLUCOSE_RECORD (MEASURED_AT DESC);

-- 앱 설정 (Key-Value)
CREATE TABLE IF NOT EXISTS APP_SETTING (
    SETTING_KEY   TEXT PRIMARY KEY,
    SETTING_VALUE TEXT
);
-- 예: LAST_BACKUP_AT, BACKUP_REMIND_DAYS, DEFAULT_ARM, FONT_SCALE, ALERT_TIMES

PRAGMA user_version = 1;
```

> 1단계에서는 **이 DDL 파일만 작성·검토**하고 멈춘다. 코드 작성은 승인 후 2단계부터.

---

## 5. 입력 UX 규칙 (가장 중요)

목표: **앱 실행 → 숫자 8자리 내외 입력 → 저장 1탭 = 5초 이내**

1. 앱의 **첫 화면 = 입력 화면**. 목록·통계는 하단 탭으로 이동.
2. **자체 숫자 키패드 컴포넌트(NumPad)** 사용. 시스템 키보드 띄우지 않음. 버튼은 최소 64dp, 글자 크게.
3. 입력 칸은 `수축기 → 이완기 → 심박수` 순서이며 **자동 다음 칸 이동**:
   - 첫 자리가 `1` 또는 `2`이면 3자리 입력 시 이동 (유효범위상 10~29는 없음)
   - 첫 자리가 `3`~`9`이면 2자리 입력 시 이동
   - 예: `1`,`3`,`2` → 132 → 이완기로 / `8`,`5` → 85 → 심박수로
4. **측정일시 기본값 = 현재 시각**. 수정이 필요할 때만 탭해서 변경. 빠른 버튼 `지금` `10분 전` `30분 전` 제공.
5. 심박수·팔·태그·메모는 **선택 항목**이고 기본 접힘. 미입력이어도 저장 가능.
6. 빈 칸에는 **직전 기록 값을 회색 placeholder**로 표시 (참고용, 자동 입력 아님).
7. 저장 즉시: 입력값 초기화 + 혈압 단계 배지 표시 + "저장됨 · 실행취소" 토스트.
8. 범위 밖 값, 수축기 ≤ 이완기는 저장 버튼 비활성 + 칸 아래 한 줄 안내. 범위 안이지만 비정상적으로 높은 값(수축기 ≥ 180 등)은 "값을 다시 확인해 주세요" 확인 1회.
9. ⌫(지우기), 칸 직접 탭 이동 지원. 화면 회전은 세로 고정.

---

## 6. 혈압 단계 판정 (BpClassifier)

대한고혈압학회 진료지침 기준 분류를 **기본값**으로 하고, 기준값은 상수 클래스 한 곳에 모아 변경 가능하게 한다.

| 단계 | 수축기 | | 이완기 | 색상 |
|---|---|---|---|---|
| 정상 | < 120 | 그리고 | < 80 | 초록 |
| 주의 | 120–129 | 그리고 | < 80 | 연두 |
| 고혈압 전단계 | 130–139 | 또는 | 80–89 | 노랑 |
| 고혈압 1기 | 140–159 | 또는 | 90–99 | 주황 |
| 고혈압 2기 | ≥ 160 | 또는 | ≥ 100 | 빨강 |

- 수축기·이완기가 다른 단계에 걸리면 **높은 쪽 단계**로 표시.
- 색상만으로 구분하지 않고 텍스트 라벨을 함께 표시(색약 고려).
- 화면 하단/설정에 고정 문구: *"이 앱은 기록용이며 진단을 대신하지 않습니다."*

---

## 7. Export / Import (백업·복원) 규칙

### 7.1 Export
- 형식 2가지:
  1. **백업용 JSON** (`tikibprecord_backup_yyyyMMdd_HHmm.json`) — 복원 가능한 완전한 데이터
  2. **보기용 CSV** (`tikibprecord_yyyyMMdd.csv`, UTF-8 BOM) — 엑셀로 열거나 진료 시 활용. 복원용 아님
- JSON 구조:
  ```json
  {
    "app": "tikibprecord",
    "schemaVersion": 1,
    "exportedAt": "2026-12-11 05:30:00",
    "counts": { "bp": 120, "glucose": 30 },
    "tikibprecords": [ { "measuredAt": "...", "systolic": 132, "diastolic": 85, "pulse": 72, "arm": "L", "timeTag": "아침", "memo": null } ],
    "glucoseRecords": [ ],
    "settings": { }
  }
  ```
- 저장 위치는 `FileSaver`로 **사용자가 직접 선택** (다운로드 폴더, SD카드, USB 등). 앱이 임의 위치에 쓰지 않음.
- 선택 옵션: **비밀번호 암호화 백업** (AES-256-GCM, 키는 PBKDF2-SHA256 / 100,000회 이상, salt·nonce 파일 헤더 포함, 확장자 `.bpbak`). 비밀번호 분실 시 복구 불가 안내 필수.
- Export 성공 시 `APP_SETTING.LAST_BACKUP_AT` 갱신.

### 7.2 Import
1. `FilePicker`로 파일 선택 → 형식·`app`·`schemaVersion` 검증 (암호화 파일이면 비밀번호 입력)
2. **미리보기**: "혈압 120건, 혈당 30건 / 기간 2025-01-03 ~ 2026-12-10"
3. 모드 선택:
   - **병합(기본)**: `MEASURED_AT + 측정값`이 같은 레코드는 중복으로 보고 건너뜀
   - **전체 교체**: 기존 데이터 삭제 후 복원 — 2단계 확인 + **교체 직전 현재 DB를 앱 내부에 자동 임시 백업**
4. 단일 트랜잭션으로 처리. 한 건이라도 검증 실패 시 전체 롤백하고 실패 행 번호를 보고.
5. 완료 결과: "추가 n건 / 중복 건너뜀 m건".
- 구 버전 `schemaVersion` 파일은 변환기를 거쳐 받아들이고, 신 버전 파일은 "앱을 업데이트하세요" 안내.

### 7.3 백업 잊지 않기 (컨셉 1 대응)
- 마지막 백업 후 **N일(기본 14일)** 경과 또는 **신규 기록 50건 이상** 누적 시 입력 화면 상단에 배너 "마지막 백업: 23일 전 · 지금 백업".
- 설정 화면에 마지막 백업 일시 항상 표시.

---

## 8. 화면 구성

하단 탭 4개: **입력 / 기록 / 통계 / 설정**

| 화면 | 내용 |
|---|---|
| 입력 | NumPad, 측정일시, 선택항목(접힘), 백업 배너, 혈압/혈당 전환 토글 |
| 기록 | 날짜별 그룹 목록, 각 행에 단계 배지, 탭 → 수정/삭제, 기간 필터(7일/30일/90일/전체/직접) |
| 통계 | 기간 평균·최고·최저, 아침/저녁 평균 비교, 수축기·이완기 SVG 라인차트, 단계별 분포 |
| 설정 | 백업/복원, 백업 알림 주기, 측정 알림 시각, 글자 크기, 앱 잠금, 기준값 안내, 앱 정보 |

UI 공통:
- 고령 사용자 고려: 기본 글자 18px 이상, 설정에서 크게/아주 크게.
- 한 화면 한 목적, 스크롤 최소화. 다크모드는 시스템 설정 따름(선택).
- 모든 문구 한국어.

---

## 9. 코딩 규칙

- C# 최신 문법, nullable enable, `async/await` 일관 사용, `.Result`/`.Wait()` 금지.
- 비즈니스 로직(판정·통계·백업 변환)은 MAUI 의존 없이 작성해 단위 테스트 가능하게 한다. (`tikibprecord.Core` 분리 또는 xUnit 테스트 프로젝트)
- 필수 테스트: NumPad 자동 이동 규칙, BpClassifier 경계값, Export→Import 왕복 시 데이터 동일성, 중복 병합.
- 예외는 사용자에게 한국어 한 줄 메시지, 상세는 측정값 없이 내부 로그.
- 하드코딩 금지 대상: 유효범위, 단계 기준값, 백업 알림 주기 → 상수/설정으로.

---

## 10. 작업 단계 (반드시 순서대로, 단계마다 멈추고 보고)

| 단계 | 작업 | 산출물 |
|---|---|---|
| 1 | **테이블 설계 DDL 작성** | `doc/ddl/001_init.sql`, 테이블 정의서 |
| 2 | 프로젝트 생성·정리 (Android 전용, Manifest 권한·백업 차단, 템플릿 샘플 페이지 제거) | 빌드 가능한 빈 앱 |
| 3 | AppDatabase + Repository + 마이그레이션 | CRUD 테스트 통과 |
| 4 | 입력 화면 + NumPad + BpClassifier | 혈압 입력·저장 동작 |
| 5 | 기록 목록 (수정/삭제/실행취소/필터) | |
| 6 | **Export / Import** (JSON, CSV, 병합/교체, 백업 배너) | 왕복 테스트 통과 |
| 7 | 통계 + SVG 차트 | |
| 8 | 권장 기능 (아래 R 목록 중 승인된 것) | |
| 9 | Release 빌드 점검: INTERNET 권한 없음, allowBackup=false, 외부 URL 0건 확인 | 점검 결과 보고 |

- 각 단계 완료 시 `doc/result_YYMMDD_HHMM.md`에 변경 파일·결정 사항·남은 이슈를 기록.
- 받은 프롬프트는 `doc/prompt_YYMMDD_HHMM.md`에 저장.

---

## 11. 권장 추가 기능 (R 목록)

| 번호 | 기능 | 이유 | 우선순위 |
|---|---|---|---|
| R1 | **혈당 기록** (공복/식전/식후2시간/취침전/임의) | 앱 이름에 혈당 포함, DDL 미리 준비됨. 입력 화면에서 토글 전환 | 높음 |
| R2 | **진료용 보기 / PDF·CSV 리포트** | 병원에서 의사에게 최근 30일 표·평균을 바로 보여주기 | 높음 |
| R3 | **측정 알림** (아침·저녁 시각 지정, 로컬 알림) | 꾸준한 기록 습관. 네트워크 불필요 | 높음 |
| R4 | 측정 태그 (아침/저녁/복약 전·후/운동 후) + 측정 팔 | 아침·저녁 혈압 비교는 진료 시 자주 쓰임 | 중간 |
| R5 | **앱 잠금** (PIN 또는 생체인증) + 최근 앱 화면 가리기 | 민감정보 보호, 폰을 남에게 보여줄 때 | 중간 |
| R6 | 연속 측정 평균 입력 (1~3회 측정 → 평균값 저장 옵션) | 가정혈압 측정은 여러 번 재서 평균 내는 경우가 많음 | 중간 |
| R7 | 종이 기록 일괄 입력 모드 (날짜 먼저 고르고 값만 연속 입력) | 남아 있는 메모·사진 속 과거 기록을 빠르게 옮기기 | 중간 |
| R8 | 홈 화면 위젯 / 바로가기 "혈압 입력" | 앱 실행 단계 단축 | 낮음 |
| R9 | 복약 체크 (오늘 약 먹었음 ✓) | 혈압 변화와 복약 연관 확인 | 낮음 |

---

## 12. 완료 기준 (Definition of Done)

- [ ] 비행기 모드에서 모든 기능 정상 동작
- [ ] Release APK Manifest에 INTERNET 권한 없음
- [ ] 앱 삭제 → 재설치 → Import 후 기록 건수·값 100% 일치
- [ ] 혈압 1건 입력이 앱 실행부터 5초 이내
- [ ] 측정값이 logcat에 출력되지 않음

