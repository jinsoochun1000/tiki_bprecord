# 테이블 정의서 — BpRecord (스키마 버전 1)

- DDL: [001_init.sql](001_init.sql)
- DB 파일: `FileSystem.AppDataDirectory/bprecord.db3`
- 일시 형식: 로컬 시각 `yyyy-MM-dd HH:mm:ss` (TEXT, DB에서 형식 CHECK)
- 스키마 버전: `PRAGMA user_version = 1`

---

## 1. BP_RECORD — 혈압 기록

| # | 컬럼 | 타입 | NULL | 기본값 | 제약 | 설명 |
|---|---|---|---|---|---|---|
| 1 | ID | INTEGER | N | 자동 | PK, AUTOINCREMENT | 레코드 ID |
| 2 | MEASURED_AT | TEXT | N | — | 형식 `yyyy-MM-dd HH:mm:ss` | 측정일시 |
| 3 | SYSTOLIC | INTEGER | N | — | 50 ~ 260 | 수축기 (mmHg) |
| 4 | DIASTOLIC | INTEGER | N | — | 30 ~ 160 | 이완기 (mmHg) |
| 5 | PULSE | INTEGER | Y | — | 30 ~ 220 | 심박수 (bpm) |
| 6 | ARM | TEXT | Y | — | `L`, `R` | 측정 팔 |
| 7 | TIME_TAG | TEXT | Y | — | (없음) | 아침/저녁/복약 전·후 등 |
| 8 | MEMO | TEXT | Y | — | — | 메모 |
| 9 | CREATED_AT | TEXT | N | 현재 로컬 시각 | — | 생성일시 |
| 10 | UPDATED_AT | TEXT | N | 현재 로컬 시각 | — | 수정일시 (UPDATE 시 앱이 갱신) |

- 테이블 제약: `SYSTOLIC > DIASTOLIC`
- 인덱스: `IX_BP_RECORD_MEASURED_AT (MEASURED_AT DESC)` — 최신순 목록, 기간 필터, Import 병합 시 중복 검사

## 2. GLUCOSE_RECORD — 혈당 기록 (R1)

| # | 컬럼 | 타입 | NULL | 기본값 | 제약 | 설명 |
|---|---|---|---|---|---|---|
| 1 | ID | INTEGER | N | 자동 | PK, AUTOINCREMENT | 레코드 ID |
| 2 | MEASURED_AT | TEXT | N | — | 형식 `yyyy-MM-dd HH:mm:ss` | 측정일시 |
| 3 | GLUCOSE | INTEGER | N | — | 20 ~ 600 | 혈당 (mg/dL) |
| 4 | TIMING | TEXT | N | — | 아래 코드 | 측정 시점 |
| 5 | MEMO | TEXT | Y | — | — | 메모 |
| 6 | CREATED_AT | TEXT | N | 현재 로컬 시각 | — | 생성일시 |
| 7 | UPDATED_AT | TEXT | N | 현재 로컬 시각 | — | 수정일시 |

TIMING 코드:

| 코드 | 화면 표시 |
|---|---|
| FASTING | 공복 |
| BEFORE_MEAL | 식전 |
| AFTER_MEAL_2H | 식후 2시간 |
| BEDTIME | 취침 전 |
| RANDOM | 임의 |

- 인덱스: `IX_GLUCOSE_RECORD_MEASURED_AT (MEASURED_AT DESC)`

## 3. APP_SETTING — 앱 설정 (Key-Value)

| # | 컬럼 | 타입 | NULL | 제약 | 설명 |
|---|---|---|---|---|---|
| 1 | SETTING_KEY | TEXT | N | PK | 설정 키 |
| 2 | SETTING_VALUE | TEXT | Y | — | 설정 값 (문자열로 저장) |

예정 키:

| 키 | 값 예시 | 설명 |
|---|---|---|
| LAST_BACKUP_AT | `2026-12-11 05:30:00` | 마지막 Export 성공 일시 |
| BACKUP_REMIND_DAYS | `14` | 백업 알림 주기(일) |
| DEFAULT_ARM | `L` | 기본 측정 팔 |
| FONT_SCALE | `NORMAL` | 글자 크기 |
| ALERT_TIMES | `07:00,21:00` | 측정 알림 시각 |

---

## 4. 설계 메모

- **ID와 실행취소**: 삭제는 물리 삭제다. 실행취소하면 같은 ID로 다시 삽입한다. `AUTOINCREMENT`를 써서 그 사이에 ID가 재사용되지 않게 한다.
- **중복 판정(Import 병합)**: UNIQUE 제약은 두지 않는다. 같은 분에 같은 값을 두 번 재는 정상적인 경우를 막지 않기 위해서다. 중복 여부는 앱 로직에서 `MEASURED_AT + SYSTOLIC + DIASTOLIC + PULSE`(혈당은 `MEASURED_AT + GLUCOSE + TIMING`)로 판정한다.
- **UPDATED_AT**: 트리거를 쓰지 않는다. Repository의 UPDATE 문에서 직접 갱신한다. 이렇게 하면 스크립트를 `;` 단위로 나눠 실행해도 안전하다.
- **유효범위의 이중 관리**: DB CHECK의 범위는 최후 방어선이다. 화면 검증용 범위는 C# 상수 클래스에 따로 둔다. 둘은 반드시 같은 값이어야 한다(3단계 테스트로 확인).
