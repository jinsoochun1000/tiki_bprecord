-- =====================================================================
-- BpRecord (혈압수첩) — 001_init.sql
-- 스키마 버전 : 1
-- 대상 DBMS   : SQLite (SQLitePCLRaw.bundle_green / e_sqlite3)
-- 규칙        : Rules_BpRecord.md §4
--   * 테이블·컬럼명 대문자 스네이크
--   * 일시는 TEXT, 로컬 시각 'yyyy-MM-dd HH:mm:ss'
--   * 버전은 PRAGMA user_version 으로 관리
-- 주의
--   * 앱 사본: BpRecord.Core/Data/Scripts/001_init.sql (두 파일은 단위 테스트로 동일성 확인)
--   * 실행기(AppDatabase)는 스크립트 전체를 sqlite3_exec 로 한 트랜잭션에서 실행한다.
--   * UPDATED_AT 은 트리거 없이 Repository 의 UPDATE 문에서 명시적으로 갱신한다.
-- =====================================================================

-- ---------------------------------------------------------------------
-- 1. 혈압 기록
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS BP_RECORD (
    ID           INTEGER PRIMARY KEY AUTOINCREMENT,                       -- 실행취소 시 같은 ID 로 재삽입, ID 재사용 방지
    MEASURED_AT  TEXT    NOT NULL
                 CHECK (MEASURED_AT GLOB '[0-9][0-9][0-9][0-9]-[0-1][0-9]-[0-3][0-9] [0-2][0-9]:[0-5][0-9]:[0-5][0-9]'),  -- 측정일시
    SYSTOLIC     INTEGER NOT NULL CHECK (SYSTOLIC  BETWEEN 50 AND 260),  -- 수축기 (mmHg)
    DIASTOLIC    INTEGER NOT NULL CHECK (DIASTOLIC BETWEEN 30 AND 160),  -- 이완기 (mmHg)
    PULSE        INTEGER          CHECK (PULSE     BETWEEN 30 AND 220),  -- 심박수 (bpm, 선택)
    ARM          TEXT             CHECK (ARM IN ('L','R')),              -- 측정 팔 (선택)
    TIME_TAG     TEXT,                                                   -- 아침/저녁/복약전/복약후 등 (선택)
    MEMO         TEXT,                                                   -- 메모 (선택)
    CREATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    UPDATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    CHECK (SYSTOLIC > DIASTOLIC)
);

-- 목록(최신순)·기간 필터·병합 시 중복 검사(MEASURED_AT 일치) 용
CREATE INDEX IF NOT EXISTS IX_BP_RECORD_MEASURED_AT
    ON BP_RECORD (MEASURED_AT DESC);

-- ---------------------------------------------------------------------
-- 2. 혈당 기록 (권장 기능 R1 — 테이블은 미리 생성)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS GLUCOSE_RECORD (
    ID           INTEGER PRIMARY KEY AUTOINCREMENT,
    MEASURED_AT  TEXT    NOT NULL
                 CHECK (MEASURED_AT GLOB '[0-9][0-9][0-9][0-9]-[0-1][0-9]-[0-3][0-9] [0-2][0-9]:[0-5][0-9]:[0-5][0-9]'),
    GLUCOSE      INTEGER NOT NULL CHECK (GLUCOSE BETWEEN 20 AND 600),    -- 혈당 (mg/dL)
    TIMING       TEXT    NOT NULL
                 CHECK (TIMING IN ('FASTING','BEFORE_MEAL','AFTER_MEAL_2H','BEDTIME','RANDOM')),
    MEMO         TEXT,
    CREATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    UPDATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime'))
);

CREATE INDEX IF NOT EXISTS IX_GLUCOSE_RECORD_MEASURED_AT
    ON GLUCOSE_RECORD (MEASURED_AT DESC);

-- ---------------------------------------------------------------------
-- 3. 앱 설정 (Key-Value)
--   예: LAST_BACKUP_AT, BACKUP_REMIND_DAYS, DEFAULT_ARM, FONT_SCALE, ALERT_TIMES
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS APP_SETTING (
    SETTING_KEY   TEXT PRIMARY KEY,
    SETTING_VALUE TEXT
);

-- ---------------------------------------------------------------------
-- 스키마 버전 (실행기가 같은 트랜잭션 안에서 실행)
-- ---------------------------------------------------------------------
PRAGMA user_version = 1;
