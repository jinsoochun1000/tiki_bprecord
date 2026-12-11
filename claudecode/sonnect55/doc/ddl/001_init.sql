-- =====================================================================
-- tikibprecord (혈압수첩) - 스키마 v1 초기 DDL
-- 파일: doc/ddl/001_init.sql  (구현 시 Data/Scripts/001_init.sql 로 복사, EmbeddedResource)
-- DBMS: SQLite 3   /   인코딩: UTF-8
--
-- 실행 규칙
--   * AppDatabase 가 PRAGMA user_version < 1 일 때만 실행한다.
--   * 스크립트 전체를 하나의 트랜잭션(BEGIN ... COMMIT)으로 감싸서 실행한다.
--     (user_version 도 트랜잭션에 포함되므로 실패 시 함께 롤백된다)
--   * 일시는 모두 로컬 시각 TEXT 'yyyy-MM-dd HH:mm:ss' (19자) 로 저장한다.
--
-- 명명 규칙
--   * 테이블: rules.md §5 에 따라 대문자 스네이크 + TB_ 접두어
--   * 컬럼  : 대문자 스네이크
--   * 인덱스: IX_<테이블>_<컬럼>, 트리거: TR_<테이블>_<이벤트>
-- =====================================================================


-- ---------------------------------------------------------------------
-- 1. 혈압 기록
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS TB_BP_RECORD (
    ID           INTEGER PRIMARY KEY AUTOINCREMENT,
    MEASURED_AT  TEXT    NOT NULL                                           -- 측정일시
                 CHECK (length(MEASURED_AT) = 19 AND datetime(MEASURED_AT) = MEASURED_AT),
    SYSTOLIC     INTEGER NOT NULL CHECK (SYSTOLIC  BETWEEN 50 AND 260),     -- 수축기 (mmHg)
    DIASTOLIC    INTEGER NOT NULL CHECK (DIASTOLIC BETWEEN 30 AND 160),     -- 이완기 (mmHg)
    PULSE        INTEGER          CHECK (PULSE     BETWEEN 30 AND 220),     -- 심박수 bpm (선택)
    ARM          TEXT             CHECK (ARM IN ('L','R')),                 -- 측정 팔 (선택)
    TIME_TAG     TEXT,                                                      -- 아침/저녁/복약전/복약후 등 (선택)
    MEMO         TEXT,                                                      -- 메모 (선택)
    CREATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    UPDATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    CHECK (SYSTOLIC > DIASTOLIC)
);

-- 목록·통계·기간 필터·Import 중복 검사(MEASURED_AT 기준 조회)용
CREATE INDEX IF NOT EXISTS IX_TB_BP_RECORD_MEASURED_AT
    ON TB_BP_RECORD (MEASURED_AT DESC);

-- 수정 시 UPDATED_AT 자동 갱신 (앱이 직접 UPDATED_AT 을 넣은 경우는 그대로 둔다)
CREATE TRIGGER IF NOT EXISTS TR_TB_BP_RECORD_UPDATE
AFTER UPDATE ON TB_BP_RECORD
FOR EACH ROW
WHEN NEW.UPDATED_AT = OLD.UPDATED_AT
BEGIN
    UPDATE TB_BP_RECORD
       SET UPDATED_AT = strftime('%Y-%m-%d %H:%M:%S','now','localtime')
     WHERE ID = NEW.ID;
END;


-- ---------------------------------------------------------------------
-- 2. 혈당 기록 (권장 기능 R1 - 테이블은 미리 생성)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS TB_GLUCOSE_RECORD (
    ID           INTEGER PRIMARY KEY AUTOINCREMENT,
    MEASURED_AT  TEXT    NOT NULL                                           -- 측정일시
                 CHECK (length(MEASURED_AT) = 19 AND datetime(MEASURED_AT) = MEASURED_AT),
    GLUCOSE      INTEGER NOT NULL CHECK (GLUCOSE BETWEEN 20 AND 600),       -- 혈당 (mg/dL)
    TIMING       TEXT    NOT NULL                                           -- 측정 시점
                 CHECK (TIMING IN ('FASTING','BEFORE_MEAL','AFTER_MEAL_2H','BEDTIME','RANDOM')),
    MEMO         TEXT,                                                      -- 메모 (선택)
    CREATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime')),
    UPDATED_AT   TEXT    NOT NULL DEFAULT (strftime('%Y-%m-%d %H:%M:%S','now','localtime'))
);

CREATE INDEX IF NOT EXISTS IX_TB_GLUCOSE_RECORD_MEASURED_AT
    ON TB_GLUCOSE_RECORD (MEASURED_AT DESC);

CREATE TRIGGER IF NOT EXISTS TR_TB_GLUCOSE_RECORD_UPDATE
AFTER UPDATE ON TB_GLUCOSE_RECORD
FOR EACH ROW
WHEN NEW.UPDATED_AT = OLD.UPDATED_AT
BEGIN
    UPDATE TB_GLUCOSE_RECORD
       SET UPDATED_AT = strftime('%Y-%m-%d %H:%M:%S','now','localtime')
     WHERE ID = NEW.ID;
END;


-- ---------------------------------------------------------------------
-- 3. 앱 설정 (Key-Value)
-- ---------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS TB_APP_SETTING (
    SETTING_KEY   TEXT PRIMARY KEY,
    SETTING_VALUE TEXT
);

-- 기본값 (하드코딩 금지 대상: 백업 알림 주기 등 → 설정값으로 관리)
-- INSERT OR IGNORE: 이미 사용자가 바꾼 값은 덮어쓰지 않는다.
-- LAST_BACKUP_AT 은 넣지 않는다 (행 없음 = 한 번도 백업하지 않음).
INSERT OR IGNORE INTO TB_APP_SETTING (SETTING_KEY, SETTING_VALUE) VALUES
    ('BACKUP_REMIND_DAYS',  '14'),      -- 마지막 백업 후 N일 경과 시 배너
    ('BACKUP_REMIND_COUNT', '50'),      -- 마지막 백업 후 신규 N건 누적 시 배너
    ('DEFAULT_ARM',         NULL),      -- 기본 측정 팔 L/R (미지정)
    ('FONT_SCALE',          'NORMAL'),  -- NORMAL / LARGE / XLARGE
    ('ALERT_TIMES',         NULL),      -- 측정 알림 시각, 예: '07:00,21:00' (R3)
    ('SCREEN_SECURE',       'N');       -- 최근 앱 화면 가리기(FLAG_SECURE) Y/N


PRAGMA user_version = 1;
