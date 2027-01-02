# Avalonia Cascadia Theme

[![CI](https://github.com/simonebortolin/CascadiaUI/actions/workflows/ci.yml/badge.svg)](https://github.com/simonebortolin/CascadiaUI/actions/workflows/ci.yml)
[![NuGet CascadiaUI](https://img.shields.io/nuget/v/CascadiaUI?label=CascadiaUI&logo=nuget)](https://www.nuget.org/packages/CascadiaUI)
[![NuGet downloads](https://img.shields.io/nuget/dt/CascadiaUI?label=downloads&logo=nuget)](https://www.nuget.org/packages/CascadiaUI)
[![GitHub release](https://img.shields.io/github/v/release/simonebortolin/CascadiaUI?logo=github)](https://github.com/simonebortolin/CascadiaUI/releases/latest)
[![Avalonia 12](https://img.shields.io/badge/Avalonia-12-7c4dff)](https://avaloniaui.net/)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/simonebortolin/CascadiaUI/blob/main/LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Platforms](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS%20%7C%20Android-lightgrey)](#getting-started)

**CascadiaUI** is a theme for [Avalonia 12](https://avaloniaui.net) that mixes Fluent and macOS
into one look that feels at home on Windows, macOS, Linux and Android:

- **Neutral light and dark palettes.** Light uses soft greys around white surfaces; dark uses deep greys, never pure black.
- **One customisable accent.** Every hover, pressed, selection, focus-ring and link shade is derived from it, and it can be changed at runtime. The default is a deep green.
- **Accessible accent fills.** Accent backgrounds that carry text (the `accent` button, checked toggle buttons) use the accent adjusted just enough to keep that text at WCAG AA (4.5:1). Text-free uses (focus ring, checkboxes, toggle switches, selection tints) keep the exact brand colour. So a bright accent such as `#0A84FF` still gives accessible buttons.
- **Windows Terminal / SourceGit-style tabs.** The tabs sit in the title bar. They can be closed (× or middle click), added (+) and reordered by dragging. A tab dragged off the strip raises an event, so the app can move it to another window.
- **macOS touches.** Segmented "pill" tabs, rounded inset list rows, a soft focus ring on text fields, flat cards.
- **Native caption buttons.** Windows keeps its own (snap layouts work), macOS keeps the traffic lights, and on Linux the theme draws flat Terminal-like ones.
- **Feedback controls.** `BusyArea`, `ProgressRing` and toast notifications (`ToastHost` + `ToastManager`).
- **Progress and values round a circle.** `ProgressRing` is a spinner, a percentage or a gauge; `SeekArc` is a circular slider. See [which one to use](#progress-and-values).

It is built on top of Avalonia's `FluentTheme`. Every stock control keeps Fluent's tested templates,
and Cascadia re-skins them through resources. Cascadia's own templates replace only the controls whose look
differs too much (tabs, window, busy overlay, toasts).

| Light | Dark |
| --- | --- |
| ![Buttons, light](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/01-buttons-inputs-light.png) | ![Buttons, dark](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/01-buttons-inputs-dark.png) |
| ![Lists, light](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/02-lists-trees-light.png) | ![Lists, dark](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/02-lists-trees-dark.png) |
| ![Tabs, light](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/03-tabs-light.png) | ![Tabs, dark](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/03-tabs-dark.png) |
| ![Feedback, light](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/04-feedback-light.png) | ![Feedback, dark](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/04-feedback-dark.png) |
| ![Text and surfaces, light](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/05-text-surfaces-light.png) | ![Text and surfaces, dark](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/05-text-surfaces-dark.png) |
| ![Seek arc, light](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/06-seek-arc-light.png) | ![Seek arc, dark](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/06-seek-arc-dark.png) |

### In use

| [SharpMediaInfo](https://github.com/simonebortolin/SharpMediaInfo) | [Label Studio 200B](https://github.com/simonebortolin/Letra200bSharp) |
| --- | --- |
| ![SharpMediaInfo](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/app-sharpmediainfo-light.png) | ![Label Studio 200B](https://raw.githubusercontent.com/simonebortolin/CascadiaUI/main/docs/screenshots/app-labelstudio-dark.png) |

## Getting started

```xml
<!-- App.axaml -->
<Application xmlns:cascadia="https://github.com/simonebortolin/CascadiaUI"
             RequestedThemeVariant="Default">
  <Application.Styles>
    <cascadia:CascadiaTheme Accent="#16834A" Density="Comfortable" />
  </Application.Styles>
</Application>
```

`CascadiaTheme` replaces `<FluentTheme />` (it includes it), so remove that line.
The font defaults to Inter: call `.WithInterFont()` on your `AppBuilder`, or
override `ContentControlThemeFontFamily`.

Change the accent, density or light/dark at runtime:

```csharp
CascadiaTheme.Current!.Accent = Color.Parse("#0A72D1");
CascadiaTheme.Current!.Density = CascadiaDensity.Compact;   // 13px text, SourceGit-dense
Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
```

## Tabs in the title bar

```xml
<cascadia:CascadiaWindow ExtendContentIntoTitleBar="True" Title="My app">
  <cascadia:CascadiaTabControl IsInTitleBar="True"
                               CanCloseTabs="True"
                               ShowAddButton="True"
                               ItemsSource="{Binding Tabs}"
                               SelectedItem="{Binding SelectedTab}"
                               AddTabCommand="{Binding NewTabCommand}"
                               CloseTabCommand="{Binding CloseTabCommand}">
    <cascadia:CascadiaTabControl.StripHeader>
      <Menu> … </Menu>              <!-- optional: lives left of the tabs -->
    </cascadia:CascadiaTabControl.StripHeader>
  </cascadia:CascadiaTabControl>
</cascadia:CascadiaWindow>
```

- **Reordering** moves the item in your `ItemsSource`. `ObservableCollection<T>.Move` is used, so tab
  views aren't recreated. `TabReordered` reports the move.
- **Closing**: `TabCloseRequested` is raised first (set `Handled` to veto), then `CloseTabCommand`
  runs with the item. With neither, the item is removed from the collection.
  `CascadiaTabControl.IsClosable="False"` on a `TabItem` pins it.
- **Tear-out**: dragging a tab well above or below the strip raises `TabDraggedOut` with the
  `PointerPressedEventArgs` that started the drag, ready for `DragDrop.DoDragDropAsync`.
- Without `ExtendContentIntoTitleBar`, `CascadiaWindow` draws its own title bar (title plus
  `TitleBarContent`). Anything in your own title-bar content that needs clicks should set
  `cascadia:CascadiaWindow.IsTitleBarInteractive="True"`. Mark extra drag areas with
  `IsTitleBarDragArea`.

A plain `TabControl` gets the same Terminal look. Use `Classes="pills"` for the macOS segmented
look used for in-page navigation.

## Feedback

```xml
<Panel>
  <cascadia:BusyArea IsBusy="{Binding IsScanning}" BusyText="Scanning…">
    <ListBox ItemsSource="{Binding Devices}" />
  </cascadia:BusyArea>

  <!-- last in the panel so it floats above everything -->
  <cascadia:ToastHost Manager="{Binding Toasts}" />
</Panel>
```

```csharp
public ToastManager Toasts { get; } = new();
Toasts.Show("Printed", "Label sent.", ToastSeverity.Success);    // auto-dismisses; click to dismiss
```

## Progress and values

Three controls show progress and one lets the user choose a value:

- something is going on, and it blocks a part of the window → `BusyArea`
- something is going on, or is at 62%, in a small space or round a circle → `ProgressRing`
- the same, on a line → `ProgressBar`
- the user chooses the value → `SeekArc` (or Avalonia's `Slider`, on a line)

| | `ProgressRing` | `BusyArea` | `ProgressBar` | `SeekArc` |
| --- | --- | --- | --- | --- |
| **Comes from** | CascadiaUI | CascadiaUI | Avalonia, re-skinned | CascadiaUI |
| **Shape** | circle or open arc | overlay with a spinner | line | circle or open arc |
| **Unknown progress** | ✅ default | ✅ always | ✅ `IsIndeterminate="True"` | ❌ |
| **Known value** | ✅ `IsIndeterminate="False"` | ❌ | ✅ default | ✅ always |
| **Gauge (open arc)** | ✅ `StartAngle`, `SweepAngle` | ❌ | ❌ | use `ProgressRing` |
| **The user can change it** | ❌ | ❌ | ❌ | ✅ pointer, touch, keyboard |
| **Steps** | ❌ | ❌ | ❌ | ✅ `TickFrequency`, `IsSnapToTickEnabled` |
| **Glides to a new value** | ✅ `AnimationDuration` | – | ❌ | ✅ `AnimationDuration`, not while dragging |
| **On and off** | `IsActive` (spinner only) | `IsBusy` | `IsVisible` | `IsEnabled` |
| **Text** | put a `TextBlock` over it | `BusyText` | `ShowProgressText="True"` | put a `TextBlock` over it |
| **Wraps and dims content** | ❌ | ✅ | ❌ | ❌ |
| **`Value` binds** | one-way | – | one-way | two-way |
| **Takes the focus** | ❌ | ❌ | ❌ | ✅ |
| **Screen readers** | progress bar, with the value when known | the spinner inside is a progress bar | progress bar | slider |
| **Default size** | 28 × 28 | its content | the available width | 160 × 160 |

`ProgressRing` and `SeekArc` share their look through the `ArcBase` class:

| Property | What it does | `ProgressRing` | `SeekArc` |
| --- | --- | --- | --- |
| `Minimum`, `Maximum`, `Value` | the range and the value | 0, 100, 0 | 0, 100, 0 |
| `StartAngle` | where the arc starts, degrees clockwise from the top | 0 | 210 |
| `SweepAngle` | how much it covers, up to 360 | 360 | 300 |
| `IsDirectionReversed` | grows counterclockwise | `False` | `False` |
| `StrokeThickness` | thickness of the ring | 3 | 6 |
| `Foreground`, `TrackBrush` | colours before and after the value | accent, track | accent, track |
| `AnimationDuration` | time to reach a new value, zero to disable; `Value` itself changes at once | 0.2 s | 0.2 s |

The spinner of `ProgressRing` always goes round the whole circle: the range, angles, direction and
animation apply when `IsIndeterminate` is off.

### ProgressRing

```xml
<!-- spinner -->
<cascadia:ProgressRing />

<!-- percentage: turn IsIndeterminate off once the progress is known -->
<cascadia:ProgressRing IsIndeterminate="{Binding !IsProgressKnown}" Value="{Binding Progress}" />

<!-- gauge -->
<cascadia:ProgressRing Width="120" Height="120" StrokeThickness="10" StartAngle="210" SweepAngle="300"
                       IsIndeterminate="False" Value="{Binding Temperature}" />
```

### SeekArc

```xml
<Panel>
  <cascadia:SeekArc Minimum="0" Maximum="100" Value="{Binding Volume}" />
  <TextBlock Classes="h1" HorizontalAlignment="Center" VerticalAlignment="Center"
             Text="{Binding Volume, StringFormat={}{0:0}}" />
</Panel>
```

- **Thumb**: `ThumbSize` and `ThumbBrush`.
- **Steps**: `TickFrequency` with `IsSnapToTickEnabled="True"`.
- **Keyboard**: arrows move by `SmallChange`, Page Up and Page Down by `LargeChange`, Home and End go to the ends.
- **Final value**: `IsDragging` turns false when the user releases the thumb.

It is the Avalonia counterpart of [MaterialSeekArc](https://github.com/simonebortolin/MaterialSeekArc) for Android.

## Style classes

| Class | On | Effect |
| --- | --- | --- |
| `accent`, `subtle`, `danger`, `icon` | `Button` (`subtle`/`icon` also `ToggleButton`) | primary, borderless, destructive, square |
| `h1` `h2` `h3` `caption` `secondary` `mono` `link` | `TextBlock` | type ramp, secondary text, monospace (Cascadia Mono → Consolas → SF Mono → DejaVu), link |
| `card`, `statusbar`, `overlay` | `Border` | grouping surface, bottom status bar, floating panel |
| `pills` | `TabControl` | macOS segmented tabs |
| `flat` | `ListBox` | no frame |

Every colour is a resource you can override in `Application.Resources`, e.g.
`CascadiaWindowBackgroundBrush`, `CascadiaSurfaceBrush`, `CascadiaTitleBarBackgroundBrush`,
`CascadiaCardBrush`, `CascadiaTextSecondaryBrush`, `CascadiaAccentSubtleBrush`. See
[`Tokens.axaml`](https://github.com/simonebortolin/CascadiaUI/blob/main/src/CascadiaUI/Themes/Tokens.axaml).

## Gallery

`samples/CascadiaUI.Gallery` shows every control
[SharpMediaInfo](https://github.com/simonebortolin/SharpMediaInfo) and
[Label Studio 200B](https://github.com/simonebortolin/Letra200bSharp) use:

```sh
dotnet run --project samples/CascadiaUI.Gallery
```

The test suite ([TUnit](https://tunit.dev); run it with `dotnet run --project tests/CascadiaUI.Tests`) renders every gallery page in light and dark through real Skia into
`artifacts/screenshots`. CI uploads those images on every run.

## Releases

The version lives in [`BuildVersion.props`](https://github.com/simonebortolin/CascadiaUI/blob/main/BuildVersion.props) (`<VersionPrefix>`). CI does the rest:

- **Pull request**: builds, tests, packs `X.Y.Z-pr.<PR>.<run>` and attaches the package plus the
  Windows/Linux/macOS gallery builds to a pre-release, which is replaced on every push and deleted
  when the PR closes. It warns if `vX.Y.Z` is already released.
- **Merge to `main`**: if `vX.Y.Z` doesn't exist yet, CI tags it, creates the GitHub Release (with the
  package, the gallery builds and checksums) and publishes `CascadiaUI X.Y.Z` to GitHub Packages and
  to nuget.org via [Trusted Publishing](https://www.nuget.org/account/trustedpublishing), which needs
  the `NUGET_USER` repository variable. A change that should not release, such as a docs or CI
  change, carries `[no-new-version]` in its commit message.

## License

MIT. Window-chrome ideas come from [SourceGit](https://github.com/sourcegit-scm/sourcegit) (MIT) and
Windows Terminal. "Cascadia" is the theme's name only; this project is not affiliated with Microsoft.
