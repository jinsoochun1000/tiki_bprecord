# MAUI Blazor Hybrid 마스터 UI/UX 디자인 가이드 (유형 A 레이아웃 + Material Flat Icons 통합본)

신규 **.NET MAUI Blazor Hybrid** 앱을 구축할 때, **유형 A(`kms28`)의 쾌적한 모바일 UX/UI 규격(Fat-finger 방지 48px 입력/버튼, 독립 카드 셀 햄버거 메뉴, 컬러 바 섹션 헤더)**을 전체 화면에 일관되게 적용하고, 모든 아이콘은 이모지나 비트맵 이미지 대신 **플랫한 Material Icons(`@Icons.Material.Filled.*`)**로 통일하기 위한 마스터 설계 문서입니다.

---

## 1. 핵심 디자인 원칙 (Design Principles)

1. **모바일 Fat-Finger(터치 오작동) 원천 방지**
   - 모든 입력창(`MudTextField`)과 주요 액션 버튼(`MudButton`)은 **최소 높이 `48px`**, 메뉴/목록 셀 버튼은 **`46px ~ 54px`**를 보장합니다.
   - 입력창은 플로팅 라벨 대신 **상단 외부 고정 캡션(`12px`) + 와이드 입력 박스** 조합을 사용합니다.
2. **플랫 벡터 아이콘 통일 (`Icons.Material.Filled.*`)**
   - 텍스트 이모지(`🏠`, `›` 등)나 외부 이미지(`.png`)를 배제하고, 모든 시각적 아이콘과 우측 이동 화살표(`ChevronRight`)까지 **`<MudIcon Icon="@Icons.Material.Filled.*" />`**로 통일하여 선명도와 컬러 테마 일관성을 확보합니다.
3. **Zero-Elevation 아웃라인 카드 시스템**
   - 무거운 Material 그림자(`Elevation="4"`) 대신 **`Elevation="0" Outlined="true"`** + **`1px solid #E2E8F0` 보더** + **`12px` 라운드** + 미세 그림자(`0 2px 8px rgba(15, 23, 42, 0.04)`)로 모던하고 깔끔한 플랫 UI를 구현합니다.
4. **시각적 계층 구조 (컬러 바 섹션 헤더)**
   - 모든 화면의 섹션 타이틀 좌측에는 **`4×16px`(드로어는 `3×14px`) 수직 컬러 포인트 바**를 배치하여 복잡한 모바일 화면에서 영역 구분을 명확히 합니다.

---

## 2. 전역 디자인 토큰 및 공용 CSS (`wwwroot/css/variables.css` & `app.css`)

### 2.1 컬러, 타이포그래피, 라운드 토큰 (`wwwroot/css/variables.css`)
```css
:root {
    --font-family-base: 'Pretendard Variable', 'Pretendard', -apple-system, BlinkMacSystemFont, 'Noto Sans KR', sans-serif;

    /* Brand & Semantic Colors */
    --primary-color: #2563EB;
    --primary-hover-color: #1D4ED8;
    --primary-soft-bg: rgba(37, 99, 235, 0.08);

    --secondary-color: #0F172A;
    --accent-color: #0EA5E9;
    --success-color: #16A34A;
    --warning-color: #D97706;
    --danger-color: #DC2626;

    /* Surface & Border */
    --surface-bg: #F8FAFC;
    --card-bg: #FFFFFF;
    --border-color: #E2E8F0;

    /* Typography Colors (불투명 고대비) */
    --text-primary: #0F172A;
    --text-secondary: #475569;
    --text-muted: #94A3B8;

    /* Border Radius */
    --radius-sm: 8px;
    --radius-md: 12px;
    --radius-lg: 16px;
}
```

### 2.2 전역 MudBlazor 오버라이드 및 공통 컴포넌트 클래스 (`wwwroot/css/app.css`)
```css
@import url('variables.css');

html, body {
    font-family: var(--font-family-base);
    background-color: var(--surface-bg);
    color: var(--text-primary);
    margin: 0;
    padding: 0;
    min-height: 100%;
    overscroll-behavior-y: none;
    user-select: none;
    -webkit-user-select: none;
    -webkit-font-smoothing: antialiased;
    -webkit-tap-highlight-color: transparent;
}

input, textarea {
    user-select: text;
    -webkit-user-select: text;
}

/* 1. 공통 카드 박스 규격 (12px 라운드, 1px 테두리, 미세 그림자) */
.mud-paper-outlined {
    border: 1px solid var(--border-color) !important;
    border-radius: var(--radius-md) !important;
    box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04) !important;
}

.native-card-box {
    padding: 18px !important;
    background-color: var(--card-bg) !important;
}

.native-card-box-lg {
    padding: 24px 20px !important;
    background-color: var(--card-bg) !important;
}

.native-sub-box {
    padding: 14px 16px !important;
    border-radius: 10px !important;
}

/* 2. 공통 버튼 규격 (대문자 변환 해제, 라운드 10px, SemiBold, ★2줄 줄바꿈 원천 차단) */
.mud-button {
    text-transform: none !important;
    font-family: var(--font-family-base) !important;
    font-weight: 600 !important;
    letter-spacing: -0.02em !important;
    border-radius: 10px !important;
    box-shadow: none !important;
    white-space: nowrap !important;   /* 버튼 텍스트 절대 2줄 줄바꿈 금지 */
    flex-shrink: 0 !important;        /* Flex 컨테이너 안에서 버튼이 찌그러지지 않게 고정 */
    line-height: 1.2 !important;
}

/* 버튼 내부 아이콘과 텍스트 사이 간격 축소 (좁은 폰 화면 공간 절약) */
.mud-button .mud-button-icon-start {
    margin-inline-end: 4px !important;
    margin-right: 4px !important;
}

.mud-button .mud-button-icon-end {
    margin-inline-start: 4px !important;
    margin-left: 4px !important;
}

.mud-button-filled.mud-button-size-large {
    min-height: 48px !important;
    font-size: 0.9375rem !important; /* 15px */
    padding: 10px 16px !important;
}

.mud-button-filled.mud-button-size-medium,
.mud-button-outlined.mud-button-size-medium {
    min-height: 44px !important;
    font-size: 0.875rem !important;  /* 14px */
    padding: 8px 14px !important;
}

/* Small 버튼 (필터 탭, 정렬 버튼, 인라인 보조 버튼): 좁은 화면에서 3~4개 나란히 배치 가능하도록 패딩/폰트 최적화 */
.mud-button-filled.mud-button-size-small,
.mud-button-outlined.mud-button-size-small,
.mud-button-text.mud-button-size-small {
    min-height: 34px !important;
    font-size: 0.8125rem !important; /* 13px */
    padding: 5px 10px !important;
    border-radius: 8px !important;
    letter-spacing: -0.03em !important;
}

/* 3. 공통 입력 필드 규격 (Fat-finger 방지: 상단 12px 캡션 + 48px 와이드 입력창 + Placeholder 축소) */
.native-field-group {
    display: flex;
    flex-direction: column;
    gap: 6px;
}

.native-field-caption {
    font-size: 12px;
    font-weight: 600;
    color: var(--text-secondary);
}

.native-mud-input .mud-input-control-input-container {
    margin-top: 0 !important;
}

.native-mud-input .mud-input.mud-input-outlined {
    background-color: var(--surface-bg) !important;
    border-radius: 10px !important;
    min-height: 48px !important;
}

.native-mud-input .mud-input.mud-input-outlined .mud-input-outlined-border {
    border-color: var(--border-color) !important;
    border-radius: 10px !important;
    border-width: 1px !important;
}

.native-mud-input .mud-input.mud-input-outlined.mud-input-focused .mud-input-outlined-border,
.native-mud-input .mud-input.mud-input-outlined:focus-within .mud-input-outlined-border {
    border-color: var(--primary-color) !important;
    border-width: 1.5px !important;
}

/* 실제 사용자가 입력하는 값: 15px (0.9375rem), 진한 색상 */
.native-mud-input .mud-input-slot,
.mud-input > input.mud-input-root {
    font-family: var(--font-family-base) !important;
    font-size: 0.9375rem !important;
    font-weight: 500 !important;
    color: var(--text-primary) !important;
    padding-top: 12px !important;
    padding-bottom: 12px !important;
    letter-spacing: -0.01em !important;
}

/* ★ 인풋 박스 안의 설명(Placeholder): 실제 입력 글자보다 작고(13px) 촘촘하게 조정하여 잘림/비대해 보임 방지 */
.native-mud-input input::placeholder,
.native-mud-input textarea::placeholder,
.mud-input > input.mud-input-root::placeholder {
    font-size: 0.8125rem !important; /* 13px (입력값 15px보다 2px 작게) */
    font-weight: 400 !important;
    letter-spacing: -0.03em !important;
    color: var(--text-muted) !important;
    opacity: 1 !important;
}

/* 인풋 좌/우 아이콘(Adornment) 여백 축소로 텍스트 표시 영역 극대화 */
.native-mud-input .mud-input-adornment-start {
    margin-right: 6px !important;
}
.native-mud-input .mud-input-adornment-end {
    margin-left: 4px !important;
}

/* 4. 모바일 독립 카드 셀 버튼 (햄버거 메뉴 및 목록 이동용, 높이 54px) */
.native-cell-button {
    width: 100% !important;
    min-height: 54px !important;
    padding: 14px 16px !important;
    border-radius: var(--radius-md) !important;
    background-color: var(--card-bg) !important;
    border: 1px solid var(--border-color) !important;
    box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04) !important;
    justify-content: space-between !important;
    text-align: left !important;
    color: var(--text-primary) !important;
}

.native-cell-button .mud-button-label {
    width: 100% !important;
    display: flex !important;
    align-items: center !important;
    justify-content: space-between !important;
}

.native-cell-button:active,
.native-cell-button:hover {
    background-color: var(--primary-soft-bg) !important;
    border-color: var(--primary-color) !important;
}

.native-cell-highlight {
    background-color: #EFF6FF !important;
    border-color: #BFDBFE !important;
}

/* 5. 공통 섹션 헤더 (좌측 4x16 수직 컬러 바 + 16px Bold 타이틀) */
.native-section {
    display: flex;
    flex-direction: column;
    gap: 10px;
}

.native-section-header-between {
    display: flex;
    align-items: center;
    justify-content: space-between;
}

.native-section-header {
    display: flex;
    align-items: center;
    gap: 8px;
    padding: 0 4px;
}

.native-section-bar {
    width: 4px;
    height: 16px;
    border-radius: 2px;
    background-color: var(--primary-color);
    display: inline-block;
}

.native-section-title {
    font-size: 16px;
    font-weight: 700;
    color: var(--text-primary);
}
```

---

## 3. 표준 플랫 아이콘 매핑 사전 (`@Icons.Material.Filled.*`)

이모지나 텍스트 기호 대신 모든 화면에서 아래 **MudBlazor Material Filled 아이콘**을 표준으로 사용합니다.

| UI 용도 | 표준 Material 아이콘 코드 | 적용 위치 예시 |
| :--- | :--- | :--- |
| **햄버거 메뉴 열기 / 닫기** | `Icons.Material.Filled.Menu` / `Close` | `MainLayout` 상단바 좌측 / `NavMenu` 우측 상단 |
| **홈(메인 포털) 이동** | `Icons.Material.Filled.Home` | 상단바 우측, 드로어 최상단 메인 포털 셀 |
| **카드 셀 우측 이동 화살표** | `Icons.Material.Filled.ChevronRight` | 모든 `.native-cell-button` 및 목록 카드 우측 끝 |
| **뒤로 가기 / 목록 복귀** | `Icons.Material.Filled.ArrowBack` | 서브 페이지 상단 좌측 `[뒤로]` 또는 `[포털 홈]` 버튼 |
| **새로고침 / 동기화** | `Icons.Material.Filled.Refresh` / `Sync` | 섹션 헤더 우측 새로고침, 프로필 카드 동기화 버튼 |
| **로그아웃 / 로그인** | `Icons.Material.Filled.Logout` / `Login` | 프로필/드로어 로그아웃 버튼, 비로그인 안내 카드 |
| **비밀번호 표시 / 숨김** | `Icons.Material.Filled.Visibility` / `VisibilityOff` | 로그인 화면 비밀번호 입력창 우측 토글 |
| **검색 / 초기화** | `Icons.Material.Filled.Search` / `RestartAlt` | 목록 상단 검색 입력창 및 초기화 버튼 |
| **공지사항 / 알림** | `Icons.Material.Filled.Campaign` | 공지사항 섹션 및 배지 아이콘 |
| **주문 / 발주 / 내역** | `EditNote`, `ReceiptLong`, `LocalShipping`, `Inventory2` | 햄버거 메뉴 각 업무 항목 좌측 아이콘 |

---

## 4. 화면별 표준 UI/UX 패턴 및 마크업

### 4.1 전체 레이아웃 & 카드 셀 햄버거 메뉴 (`MainLayout.razor` & `NavMenu.razor`)

- **상단 앱바(`MudAppBar`)**: `Elevation="0" Dense="true" Fixed="true"` 및 하단 `1px` 실선(`.native-appbar`)으로 깔끔하게 마감합니다.
- **드로어 메뉴(`NavMenu`)**: 답답한 `MudNavLink` 대신 **`16px` 그룹 간격 + `6px` 셀 간격 + 플랫 아이콘이 포함된 `.native-cell-button`**을 사용합니다.

```razor
<!-- NavMenu.razor 내 메뉴 셀 예시 (플랫 아이콘 + 타이틀 + ChevronRight 아이콘) -->
<div class="nav-group-section">
    <div class="nav-group-header">
        <span class="nav-group-bar"></span>
        <span class="nav-group-label">인터넷주문 (고객사)</span>
    </div>

    <div class="nav-group-items">
        <MudButton Href="/order-entry"
                   Variant="Variant.Outlined"
                   FullWidth="true"
                   Ripple="true"
                   Class="native-cell-button nav-flyout-cell"
                   OnClick="@OnCloseDrawer">
            <span class="nav-cell-left">
                <MudIcon Icon="@Icons.Material.Filled.EditNote" Size="Size.Small" Color="Color.Primary" />
                <span class="nav-cell-title">주문서입력</span>
            </span>
            <MudIcon Icon="@Icons.Material.Filled.ChevronRight" Size="Size.Small" Class="nav-cell-chevron" />
        </MudButton>

        <MudButton Href="/daily-order-list"
                   Variant="Variant.Outlined"
                   FullWidth="true"
                   Ripple="true"
                   Class="native-cell-button nav-flyout-cell"
                   OnClick="@OnCloseDrawer">
            <span class="nav-cell-left">
                <MudIcon Icon="@Icons.Material.Filled.ReceiptLong" Size="Size.Small" Color="Color.Primary" />
                <span class="nav-cell-title">일자별주문현황</span>
            </span>
            <MudIcon Icon="@Icons.Material.Filled.ChevronRight" Size="Size.Small" Class="nav-cell-chevron" />
        </MudButton>
    </div>
</div>
```

```css
/* NavMenu.razor.css 내 아이콘 정렬 추가 규칙 */
.nav-cell-left {
    display: flex;
    align-items: center;
    gap: 10px;
}

::deep .nav-cell-chevron {
    color: var(--text-muted) !important;
}
```

---

### 4.2 로그인 화면 (`Login.razor`)
- **구조**: 카드 외부 상단 **`80×80` 로고 배지** + **`max-width: 420px` 아웃라인 카드** + **상단 `12px` 캡션 & `48px` 높이 와이드 입력창** + **하단 `HELP DESK` 푸터**
- **아이콘**: 아이디 우측 `Clearable="true"`(X 아이콘), 비밀번호 우측 `Visibility` / `VisibilityOff` 플랫 아이콘 토글

---

### 4.3 홈 대시보드 (`Home.razor`)
1. **상단 활성 사용자 요약 카드 (`active-session-card`)**
   - 좌측에 `MudAvatar` (`border-radius: 10px`) + 사용자명(`15px Bold`) + 역할 `MudChip` + 하단 부가정보(`12px` 거래처코드/부서)
   - 우측에 동기화(`Icons.Material.Filled.Sync`) 및 로그아웃(`Icons.Material.Filled.Logout`) 아이콘 버튼 배치
2. **메인 공지사항 카드 리스트 (`notice-board-section`)**
   - 섹션 헤더: 좌측 컬러 바(`.native-section-bar`) + 타이틀 + 건수 배지(`.notice-count-pill`) + 우측 `Icons.Material.Filled.Refresh` 텍스트 버튼
   - 개별 공지 아이템(`.notice-item-card`):
     - 미열람 항목은 좌측에 **`4px solid var(--primary-color)`** 강조 보더 표시
     - 상단: 상태 배지(`NEW` / `읽음`) + 등록일(`yyyy-MM-dd`)
     - 중단: 제목(`15px Bold`) + 본문 2줄 말줄임 미리보기(`-webkit-line-clamp: 2`)
     - 하단: `1px dashed` 구분선 아래 발신자 정보 + 우측 `내용보기` 및 `ChevronRight` 아이콘

```razor
<!-- Home.razor 상단 사용자 프로필 요약 카드 -->
<MudPaper Elevation="0" Outlined="true" Class="native-card-box pa-4">
    <div class="session-header-row">
        <div class="session-user-block">
            <MudAvatar Color="Color.Primary" Size="Size.Medium" Variant="Variant.Filled" Class="session-avatar">
                <MudIcon Icon="@Icons.Material.Filled.Person" Size="Size.Small" />
            </MudAvatar>
            <div class="session-user-texts">
                <div class="session-name-line">
                    <span class="session-username">@(ViewModel.CurrentUser?.UserName ?? "사용자")</span>
                    <MudChip T="string" Color="Color.Primary" Size="Size.Small" Variant="Variant.Text" Class="session-userid-chip">
                        @(ViewModel.CurrentUser?.RoleBadge ?? "고객사")
                    </MudChip>
                </div>
                <span class="session-submeta">
                    거래처코드: @(ViewModel.CurrentUser?.CustomCode ?? "-")
                </span>
            </div>
        </div>

        <div class="session-header-actions">
            <MudIconButton Icon="@Icons.Material.Filled.Refresh"
                           Color="Color.Primary"
                           Size="Size.Small"
                           aria-label="새로고침"
                           OnClick="@RefreshMenuAsync" />
            <MudIconButton Icon="@Icons.Material.Filled.Logout"
                           Color="Color.Error"
                           Size="Size.Small"
                           aria-label="로그아웃"
                           OnClick="@LogoutAsync" />
        </div>
    </div>
</MudPaper>
```

---

### 4.4 업무/목록/검색 화면 (`DailyOrderList.razor`, `MenuWorkspace.razor` 등)

신규 업무 화면(주문현황, 발주확인, 납품집계 등)은 아래 **4단 수직 스택(`<MudStack Spacing="4">`)** 구조를 표준으로 삼습니다.

```mermaid
flowchart TD
    Page["업무 화면 컨테이너 (MudStack Spacing=4)"]
    Page --> Step1["1. 상단 네비게이션 & 타이틀 카드 (MudPaper Outlined pa-4)<br/>- 상단 브레드크럼 (메인 포털 › 그룹명 › 현재메뉴)<br/>- 좌측 페이지 타이틀 (18px Bold) + 우측 [포털 홈] 버튼 (ArrowBack 아이콘)"]
    Page --> Step2["2. 검색 및 필터 카드 (MudPaper Outlined pa-4)<br/>- 날짜/조건 필터 (MudGrid xs=6, 상단 12px 캡션 + 48px 입력창)<br/>- 검색어 입력 (MudTextField Search 아이콘) + [검색] / [초기화] 버튼"]
    Page --> Step3["3. 집계 요약 그리드 또는 바 (MudGrid Spacing=2)<br/>- 2열(xs=6) 또는 3열(xs=4) 서브 박스 (.native-sub-box)<br/>- 라벨(12px) + 강조 수치(15px Bold Primary)"]
    Page --> Step4["4. 데이터 카드 셀 리스트 (.native-section)<br/>- 좌측 4x16 컬러 바 섹션 헤더 + 건수 Pill<br/>- 각 행을 독립된 아웃라인 카드 셀로 렌더링 (우측 ChevronRight 아이콘)"]
```

#### 업무 화면 표준 마크업 템플릿
```razor
<MudStack Spacing="4" Class="pb-6">
    <!-- 1. 상단 브레드크럼 & 화면 타이틀 카드 -->
    <MudPaper Elevation="0" Outlined="true" Class="native-card-box pa-4">
        <MudStack Spacing="2">
            <div class="workspace-breadcrumb">
                <span class="crumb-root">메인 포털</span>
                <MudIcon Icon="@Icons.Material.Filled.ChevronRight" Size="Size.Small" Class="crumb-sep" />
                <span class="crumb-parent">인터넷주문</span>
                <MudIcon Icon="@Icons.Material.Filled.ChevronRight" Size="Size.Small" Class="crumb-sep" />
                <span class="crumb-current">일자별주문현황</span>
            </div>

            <div class="workspace-title-row">
                <div class="workspace-title-block">
                    <span class="workspace-title">일자별주문현황</span>
                    <span class="workspace-muted">기간별 주문 내역 및 금액을 조회합니다.</span>
                </div>
                <MudButton Variant="Variant.Outlined"
                           Color="Color.Primary"
                           Size="Size.Small"
                           StartIcon="@Icons.Material.Filled.ArrowBack"
                           OnClick="@GoBack">
                    포털 홈
                </MudButton>
            </div>
        </MudStack>
    </MudPaper>

    <!-- 2. 검색 필터 카드 (상단 12px 캡션 + 48px 높이 입력창) -->
    <MudPaper Elevation="0" Outlined="true" Class="native-card-box pa-4">
        <MudStack Spacing="3">
            <MudGrid Spacing="2">
                <MudItem xs="6">
                    <div class="native-field-group">
                        <span class="native-field-caption">시작일자</span>
                        <MudDatePicker Date="@DateFrom" DateChanged="@OnDateFromChanged"
                                       Variant="Variant.Outlined" Margin="Margin.Dense"
                                       DateFormat="yyyy-MM-dd" Class="native-mud-input" />
                    </div>
                </MudItem>
                <MudItem xs="6">
                    <div class="native-field-group">
                        <span class="native-field-caption">종료일자</span>
                        <MudDatePicker Date="@DateTo" DateChanged="@OnDateToChanged"
                                       Variant="Variant.Outlined" Margin="Margin.Dense"
                                       DateFormat="yyyy-MM-dd" Class="native-mud-input" />
                    </div>
                </MudItem>
            </MudGrid>

            <div class="native-field-group">
                <span class="native-field-caption">검색어</span>
                <MudTextField T="string"
                              @bind-Value="SearchKeyword"
                              Placeholder="상호 / 비고 / 품목명 검색"
                              Variant="Variant.Outlined"
                              Margin="Margin.Dense"
                              Clearable="true"
                              Adornment="Adornment.Start"
                              AdornmentIcon="@Icons.Material.Filled.Search"
                              Class="native-mud-input" />
            </div>

            <MudStack Row="true" Spacing="2">
                <MudButton Variant="Variant.Filled"
                           Color="Color.Primary"
                           Size="Size.Medium"
                           FullWidth="true"
                           StartIcon="@Icons.Material.Filled.Search"
                           OnClick="@SearchAsync">
                    검색
                </MudButton>
                <MudButton Variant="Variant.Outlined"
                           Color="Color.Secondary"
                           Size="Size.Medium"
                           StartIcon="@Icons.Material.Filled.RestartAlt"
                           OnClick="@ResetAsync">
                    초기화
                </MudButton>
            </MudStack>
        </MudStack>
    </MudPaper>

    <!-- 3. 집계 요약 섹션 (2열 또는 3열 서브 박스) -->
    <MudGrid Spacing="2">
        <MudItem xs="4">
            <MudPaper Elevation="0" Outlined="true" Class="native-sub-box pa-3 perm-granted">
                <div class="perm-content">
                    <span class="perm-label">조회일수</span>
                    <span class="perm-val">@TotalDays 일</span>
                </div>
            </MudPaper>
        </MudItem>
        <MudItem xs="4">
            <MudPaper Elevation="0" Outlined="true" Class="native-sub-box pa-3 perm-granted">
                <div class="perm-content">
                    <span class="perm-label">주문건수</span>
                    <span class="perm-val">@TotalItemCount 건</span>
                </div>
            </MudPaper>
        </MudItem>
        <MudItem xs="4">
            <MudPaper Elevation="0" Outlined="true" Class="native-sub-box pa-3 perm-granted">
                <div class="perm-content">
                    <span class="perm-label">총 주문금액</span>
                    <span class="perm-val">@TotalSumAmountText</span>
                </div>
            </MudPaper>
        </MudItem>
    </MudGrid>

    <!-- 4. 결과 목록 섹션 (컬러 바 헤더 + 터치 친화적 카드 셀 리스트) -->
    <div class="native-section">
        <div class="native-section-header-between">
            <div class="native-section-header">
                <span class="native-section-bar"></span>
                <span class="native-section-title">주문 내역 목록</span>
                <span class="notice-count-pill">@Items.Count</span>
            </div>
        </div>

        <MudStack Spacing="2">
            @foreach (var item in Items)
            {
                <MudButton @key="item.IoDate"
                           Variant="Variant.Outlined"
                           FullWidth="true"
                           Ripple="true"
                           Class="native-cell-button"
                           OnClick="@(() => NavigateToDetail(item.IoDate))">
                    <div class="d-flex flex-column gap-1 text-left">
                        <div class="d-flex align-center gap-2">
                            <MudIcon Icon="@Icons.Material.Filled.CalendarToday" Size="Size.Small" Color="Color.Primary" />
                            <span class="font-weight-bold">@item.FormattedDate</span>
                            <span class="text-secondary-tone">(@item.SangHo)</span>
                        </div>
                        <span class="text-secondary-tone">
                            품목 @item.ItemCount 건 · 합계 <strong class="mud-primary-text">@item.FormattedTotalSumAmount</strong>
                        </span>
                    </div>
                    <MudIcon Icon="@Icons.Material.Filled.ChevronRight" Size="Size.Small" Color="Color.Default" />
                </MudButton>
            }
        </MudStack>
    </div>
</MudStack>
```

---

### 4.5 상세 보기 화면 (`NoticeDetail.razor`, `DailyOrderDetail.razor`)
- **상단 메타데이터 카드**:
  - 브레드크럼 + 우측 `[목록으로]` 버튼(`StartIcon="@Icons.Material.Filled.ArrowBack"`)
  - 상태 배지 행 + 대제목(`18px Bold`) + 등록일시(`12px Muted`)
  - `<MudDivider />` 아래에 **`<MudGrid Spacing="2">` + `<MudItem xs="6">`** 2열 박스(`.detail-meta-box`, 배경 `#F8FAFC`, 라운드 `10px`, 패딩 `10px 12px`)로 주요 항목(발신자, 수신자, 거래처, 합계금액 등)을 정돈하여 배치합니다.
- **본문 / 상세 품목 리스트**:
  - 좌측 컬러 바 헤더(`.native-section-header`) 아래에 아웃라인 카드(`native-card-box-lg`)로 본문 또는 품목 카드를 배치합니다.
- **하단 이전/다음 및 목록 복귀 버튼**:
  - 이전/다음 항목 이동은 `.native-cell-button`을 사용하고, 최하단에는 `Size.Large`(높이 `48px`)의 `[목록으로 돌아가기]`(`StartIcon="@Icons.Material.Filled.ListAlt"`) 버튼을 둡니다.

---

## 5. 소형 스마트폰(좁은 폭) 대응: 버튼 2줄 깨짐 & 인풋 설명 비대화 방지 규칙

화면 폭이 좁은 스마트폰(`320px ~ 375px`, 갤럭시 S 기본형 / 아이폰 SE·미니 등)에서 **B형 UI처럼 버튼 글자가 세로 2줄로 꺾이거나 인풋창 안의 설명(Placeholder)이 커서 답답해 보이는 현상**을 막기 위한 필수 준수 규칙입니다.

### 5.1 폰트 크기 및 자간 위계표 (입력값 vs 설명 문구 vs 버튼)

인풋 박스의 설명(Placeholder)과 보조 버튼이 본문/입력값보다 커 보이지 않도록 아래 수치 위계를 엄격히 적용합니다.

| 요소 구분 | CSS 선택자 / 클래스 | 글자 크기 | 굵기 (`font-weight`) | 자간 (`letter-spacing`) | 핵심 역할 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **입력창 상단 라벨** | `.native-field-caption` | **`12px`** | `600` (SemiBold) | `-0.01em` | 입력창 외부 상단에 작고 또렷하게 위치 |
| **인풋 내부 설명 (Placeholder)** | `input::placeholder` | **`13px` (`0.8125rem`)** | `400` (Regular) | **`-0.03em`** (좁게) | **실제 입력값보다 2px 작고 연하게** 처리하여 긴 설명도 한 줄에 들어오게 함 |
| **인풋 실제 입력 텍스트** | `.native-mud-input .mud-input-slot` | **`15px` (`0.9375rem`)** | `500` (Medium) | `-0.01em` | 사용자가 타이핑한 실제 값은 크고 선명하게 표시 |
| **메인 액션 버튼 (`Large`)** | `.mud-button-size-large` | **`15px` (`0.9375rem`)** | `600` (SemiBold) | `-0.02em` | `[로그인]`, `[주문 완료]` 등 단독 전체폭 버튼 |
| **일반 액션 버튼 (`Medium`)** | `.mud-button-size-medium` | **`14px` (`0.875rem`)** | `600` (SemiBold) | `-0.02em` | `[검색]`, `[초기화]` 등 2열 분할 버튼 |
| **필터/정렬/인라인 버튼 (`Small`)** | `.mud-button-size-small` | **`13px` (`0.8125rem`)** | `600` (SemiBold) | **`-0.03em`** (좁게) | 패딩 `5px 10px`로 축소하여 한 줄에 3~4개 배치 시에도 절대 2줄이 되지 않게 함 |

### 5.2 버튼 2줄 줄바꿈(Wrapping) 방지 3대 레이아웃 원칙

#### 원칙 1: 검색 입력창(`MudTextField`)과 `[검색]`/`[초기화]` 버튼을 가로 한 줄(`Row="true"`)에 함께 두지 않는다.
- **문제 (B형 방식)**: `[검색창] [검색] [초기화]`를 한 줄에 배치하면 좁은 폰에서 버튼 폭이 모자라 `검 / 색`, `초기 / 화`로 두 줄이 됩니다.
- **해결 (A형 표준)**: 검색 입력창은 위 줄에 `100%` 전체 폭으로 시원하게 두고, **`[검색]`과 `[초기화]` 버튼은 바로 아래 줄에 배치**합니다.

```razor
<!-- ❌ 금지 (B형: 좁은 화면에서 버튼이 2줄로 깨짐) -->
<MudStack Row="true" Spacing="2">
    <MudTextField @bind-Value="SearchKeyword" Placeholder="상호 / 비고 / 날짜 검색..." />
    <MudButton>검색</MudButton>
    <MudButton>초기화</MudButton>
</MudStack>

<!-- ✅ 권장 (A형: 인풋은 100% 와이드, 버튼은 아래 줄에 안정적으로 배치) -->
<div class="native-field-group">
    <span class="native-field-caption">검색어</span>
    <MudTextField T="string" @bind-Value="SearchKeyword"
                  Placeholder="상호 / 비고 검색"
                  Variant="Variant.Outlined" Margin="Margin.Dense"
                  Clearable="true" Class="native-mud-input" />
</div>
<MudStack Row="true" Spacing="2">
    <MudButton Variant="Variant.Filled" Color="Color.Primary" Size="Size.Medium" FullWidth="true"
               StartIcon="@Icons.Material.Filled.Search">검색</MudButton>
    <MudButton Variant="Variant.Outlined" Color="Color.Secondary" Size="Size.Medium"
               StartIcon="@Icons.Material.Filled.RestartAlt">초기화</MudButton>
</MudStack>
```

#### 원칙 2: 한 줄에 3개 이상 들어가는 필터/정렬 버튼 바는 `equal-btn-row` 또는 가로 스크롤을 적용한다.
`전체 (12)` / `미마감 (5)` / `마감 (7)`처럼 한 줄에 여러 버튼을 놓을 때는 아래 유틸리티 클래스를 사용합니다.

```css
/* 한 줄에 N개의 버튼을 균등 분할 + 한 줄 고정 (app.css 추가) */
.compact-btn-row {
    display: flex;
    align-items: center;
    gap: 6px;
    width: 100%;
    overflow-x: auto;
    scrollbar-width: none; /* 모바일에서 넘칠 경우 줄바꿈 대신 부드러운 가로 스크롤 */
}
.compact-btn-row::-webkit-scrollbar {
    display: none;
}
.compact-btn-row > .mud-button-root {
    flex: 1 1 0;
    min-width: max-content;
}
```

```razor
<!-- 필터 버튼 3개 균등 1줄 배치 예시 -->
<div class="compact-btn-row">
    <MudButton Size="Size.Small" Variant="Variant.Filled" Color="Color.Primary">전체 (12)</MudButton>
    <MudButton Size="Size.Small" Variant="Variant.Outlined" Color="Color.Primary">미마감 (5)</MudButton>
    <MudButton Size="Size.Small" Variant="Variant.Outlined" Color="Color.Primary">마감 (7)</MudButton>
</div>
```

#### 원칙 3: Placeholder 문구는 핵심 단어 위주로 간결화한다 (15자 이내 권장).
- 상단에 이미 `.native-field-caption`(`아이디`, `검색어`, `비고`)이 존재하므로, 인풋 박스 안의 `Placeholder`에 장황한 문장(`"조회할 거래처 상호나 비고 또는 날짜를 입력하세요..."`)을 넣지 않고 **`"상호 / 품목명 검색"`, `"비고 입력 (선택)"`**처럼 15자 이내로 간결하게 작성합니다.

