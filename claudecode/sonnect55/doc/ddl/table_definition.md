# 테이블 정의서 — tikibprecord (혈압수첩) 스키마 v1

- DDL: [001_init.sql](001_init.sql)
- DBMS: SQLite 3, 파일 `FileSystem.AppDataDirectory/tikibprecord.db3`
- 스키마 버전: `PRAGMA user_version = 1`
- 일시 형식: 로컬 시각 `TEXT 'yyyy-MM-dd HH:mm:ss'` (19자, DB에서 CHECK로 강제)

| 테이블 | 설명 | 비고 |
|---|---|---|
| `TB_BP_RECORD` | 혈압 측정 기록 | 핵심 테이블 |
| `TB_GLUCOSE_RECORD` | 혈당 측정 기록 | 권장 기능 R1. 테이블은 미리 생성 |
| `TB_APP_SETTING` | 앱 설정 (Key-Value) | 기본값 6건 시드 |

---

## 1. TB_BP_RECORD — 혈압 기록

| # | 컬럼 | 타입 | NULL | 기본값 | 제약 | 설명 |
|---|---|---|---|---|---|---|
| 1 | `ID` | INTEGER | N | 자동 증가 | PK | 일련번호 (백업 JSON에는 넣지 않음) |
| 2 | `MEASURED_AT` | TEXT | N | | 19자, 올바른 날짜·시각 | 측정일시 |
| 3 | `SYSTOLIC` | INTEGER | N | | 50 ~ 260 | 수축기 혈압 (mmHg) |
| 4 | `DIASTOLIC` | INTEGER | N | | 30 ~ 160 | 이완기 혈압 (mmHg) |
| 5 | `PULSE` | INTEGER | Y | | 30 ~ 220 | 심박수 (bpm), 선택 |
| 6 | `ARM` | TEXT | Y | | `'L'`, `'R'` | 측정 팔, 선택 |
| 7 | `TIME_TAG` | TEXT | Y | | 자유 입력 | 아침 / 저녁 / 복약 전 / 복약 후 등, 선택 |
| 8 | `MEMO` | TEXT | Y | | | 메모, 선택 |
| 9 | `CREATED_AT` | TEXT | N | 현재 로컬 시각 | | 행 생성 시각 |
| 10 | `UPDATED_AT` | TEXT | N | 현재 로컬 시각 | | 수정 시각 (트리거로 자동 갱신) |

- 테이블 제약: `SYSTOLIC > DIASTOLIC`
- 인덱스: `IX_TB_BP_RECORD_MEASURED_AT (MEASURED_AT DESC)` — 목록, 기간 필터, 통계, Import 중복 검사
- 트리거: `TR_TB_BP_RECORD_UPDATE` — UPDATE 시 앱이 `UPDATED_AT`을 바꾸지 않았으면 현재 시각으로 갱신
- Import 중복 기준(병합 모드): `MEASURED_AT + SYSTOLIC + DIASTOLIC + PULSE` 가 모두 같으면 중복

## 2. TB_GLUCOSE_RECORD — 혈당 기록

| # | 컬럼 | 타입 | NULL | 기본값 | 제약 | 설명 |
|---|---|---|---|---|---|---|
| 1 | `ID` | INTEGER | N | 자동 증가 | PK | 일련번호 |
| 2 | `MEASURED_AT` | TEXT | N | | 19자, 올바른 날짜·시각 | 측정일시 |
| 3 | `GLUCOSE` | INTEGER | N | | 20 ~ 600 | 혈당 (mg/dL) |
| 4 | `TIMING` | TEXT | N | | 아래 코드값 | 측정 시점 |
| 5 | `MEMO` | TEXT | Y | | | 메모, 선택 |
| 6 | `CREATED_AT` | TEXT | N | 현재 로컬 시각 | | 행 생성 시각 |
| 7 | `UPDATED_AT` | TEXT | N | 현재 로컬 시각 | | 수정 시각 (트리거로 자동 갱신) |

`TIMING` 코드값

| 코드 | 화면 표시 |
|---|---|
| `FASTING` | 공복 |
| `BEFORE_MEAL` | 식전 |
| `AFTER_MEAL_2H` | 식후 2시간 |
| `BEDTIME` | 취침 전 |
| `RANDOM` | 임의 |

- 인덱스: `IX_TB_GLUCOSE_RECORD_MEASURED_AT (MEASURED_AT DESC)`
- 트리거: `TR_TB_GLUCOSE_RECORD_UPDATE`
- Import 중복 기준: `MEASURED_AT + GLUCOSE + TIMING`

## 3. TB_APP_SETTING — 앱 설정

| # | 컬럼 | 타입 | NULL | 제약 | 설명 |
|---|---|---|---|---|---|
| 1 | `SETTING_KEY` | TEXT | N | PK | 설정 키 |
| 2 | `SETTING_VALUE` | TEXT | Y | | 설정 값 (문자열로 저장) |

설정 키 목록

| 키 | 기본값 | 설명 |
|---|---|---|
| `LAST_BACKUP_AT` | (행 없음) | 마지막 Export 성공 시각. 행이 없으면 백업한 적 없음 |
| `BACKUP_REMIND_DAYS` | `14` | 마지막 백업 후 이 일수가 지나면 입력 화면에 배너 표시 |
| `BACKUP_REMIND_COUNT` | `50` | 마지막 백업 후 신규 기록이 이 건수 이상이면 배너 표시 |
| `DEFAULT_ARM` | NULL | 기본 측정 팔 `L` / `R` |
| `FONT_SCALE` | `NORMAL` | 글자 크기 `NORMAL` / `LARGE` / `XLARGE` |
| `ALERT_TIMES` | NULL | 측정 알림 시각, 쉼표 구분 `HH:mm` (예: `07:00,21:00`) |
| `SCREEN_SECURE` | `N` | 최근 앱 화면 가리기(FLAG_SECURE) `Y` / `N` |

- 시드는 `INSERT OR IGNORE` 이므로 사용자가 바꾼 값은 덮어쓰지 않는다.

---

## 4. 마이그레이션 규칙

1. 앱 시작 시 `PRAGMA user_version` 값을 읽는다.
2. 그보다 번호가 큰 `Data/Scripts/NNN_*.sql` 을 번호 순서대로, 스크립트마다 하나의 트랜잭션으로 실행한다.
3. 각 스크립트의 마지막 줄은 `PRAGMA user_version = NNN;` 이다. 실패하면 트랜잭션이 롤백되어 버전도 그대로 남는다.
4. 이미 배포된 스크립트는 수정하지 않는다. 변경은 항상 새 번호의 스크립트로 추가한다.
