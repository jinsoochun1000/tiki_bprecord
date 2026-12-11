# .NET MAUI Blazor Hybrid Core & Architecture Rules (rules.md)

## 1. 핵심 원칙 (Core Principles)
- **환경:** .NET 11 (`net11.0-android`, `net11.0-ios`, `net11.0-windows10.0.19041.0`), **UTF-8** 인코딩 필수.
- **Zero Legacy & Pure Hybrid:** `Xamarin.Forms` 레거시 사용 금지. `MainPage.xaml`(`BlazorWebView` 호스트) 외의 추가 XAML 페이지 및 `AppShell` 생성을 금지하며, 모든 화면은 **Razor 컴포넌트(`.razor`)**로 작성한다.
- **패키지 및 계층 통제:** 정의되지 않은 NuGet 패키지 임의 추가 및 아키텍처 계층 우회 금지.
- **UI/UX 규칙 참조:** Razor 마크업, CSS/UI 프레임워크(MudBlazor 등), 레이아웃, 네비게이션 규칙은 `rules_uiux.md`를 따른다.

## 2. 기술 스택 (Core Stack)
- **UI Framework:** `.NET MAUI Blazor Hybrid` (`Microsoft.AspNetCore.Components.WebView.Maui`)
- **State & ViewModel:** Blazor Component State 또는 C# ViewModel (필요시 `CommunityToolkit.Mvvm` 활용)
- **Database & ORM:** SQLite + `Microsoft.EntityFrameworkCore.Sqlite` (EF Core 11)
- **Network:** `Refit` 또는 `IHttpClientFactory` (`System.Text.Json`)
- **DI & Logging:** `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Logging`

## 3. 4-Layer Clean Architecture (단방향 의존성)
1. **Domain (`Core/Domain`):** Entities, Value Objects, Enums. (외부 의존성 없음)
2. **Application (`Core/Application`):** UseCases, DTOs, Interfaces (`IRepository`, `IDeviceService`). (`Domain`만 참조)
3. **Infrastructure (`Infrastructure`):** EF Core `AppDbContext`, `IEntityTypeConfiguration<T>`, Repository/API/센서 구현체. (`Domain`, `Application` 참조)
4. **Presentation (`UI / Components`):** Razor Pages, Shared Components, ViewModels. (`Application` 인터페이스만 주입, `AppDbContext` 직접 참조 금지)

## 4. Blazor 컴포넌트 및 C# 컨벤션
- **코드 분리 (Code-Behind):** 마크업(`.razor`)과 C# 로직(`.razor.cs` `partial class`)을 분리하거나, 복잡한 비즈니스 상태는 별도 `ViewModel` 클래스로 분리하여 `@inject` 받는다.
- **바인딩 및 이벤트:** XAML의 `ICommand` 대신 Blazor 표준인 `@bind`와 `@onclick="SaveDataAsync"` 등 비동기 메서드를 직접 연결한다.
- **비동기 및 UI 스레드 처리:** 모든 I/O는 `async/await` 및 메서드명 `Async` 접미사 필수. 외부 이벤트(센서, 타이머 등)에 의한 UI 갱신은 반드시 `await InvokeAsync(StateHasChanged)`를 사용한다.
- **DI 등록 (`MauiProgram.cs`):** `AddMauiBlazorWebView()`를 포함하며, 확장 메서드로 역할을 분리한다.
  - `ConfigureServices()`: UseCase, DeviceService 등 등록 (`AddScoped` 또는 `AddTransient`).
  - `ConfigureViewModels()`: 분리된 ViewModel 클래스 등록 (`AddTransient<TViewModel>()` 기본, Razor 컴포넌트 자체는 DI에 등록하지 않음).
  - 데이터 접근: Blazor 렌더링 동시성 충돌 방지를 위해 `AddDbContextFactory<AppDbContext>()` 사용을 원칙으로 한다.

## 5. 데이터베이스 규칙 (Database)
- **네이밍:** 테이블명은 대문자 스네이크 케이스 + **`TB_` 접두어** (`TB_USER`, `TB_ITEM_MST`). 컬럼명도 대문자 스네이크 케이스 (`USER_ID`, `USE_YN`). 매핑은 `IEntityTypeConfiguration<T>`로 분리한다.
- **경로 및 초기화:** `FileSystem.AppDataDirectory` 하위 저장. 기동 시 `IDbContextFactory`를 통해 `MigrateAsync()` 또는 `EnsureCreatedAsync()` 수행.

## 6. 작업 수행 및 로깅 (Execution & Logging)
- **신규 화면 추가 4단계 (누락 금지):** 
  1) UseCase/ViewModel 생성 및 `MauiProgram.cs` DI 등록 
  2) `Components/Pages/` 하위에 `.razor`(및 `.razor.cs`) 생성 및 상단 `@page "/경로"` 선언
  3) `@inject`를 통해 ViewModel 또는 UseCase 주입 및 바인딩
  4) 네비게이션 메뉴(`NavMenu.razor` 등)에 경로 연결
- **결과 보고:** 요청 시 작업 내역과 변경 파일을 `doc/result_YYMMDD_HHMM.md`로 기록한다.