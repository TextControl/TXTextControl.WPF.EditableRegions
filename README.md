# Protected Editable Regions in WPF

Only the highlighted Report and Opinion regions are intended for author editing. The Report tab inserts a multi-page rich example, saves/restores independent text/RTF records, and saves/recovers a native draft. Changes debounce through a DispatcherTimer for 1.2 seconds. Export PDF creates a separate distribution file.

## Requirements

- Windows x64, .NET 10 SDK (developed with SDK 10.0.303).
- Official TXTextControl.TextControl.WPF.SDK **34.0.5** from the Text Control NuGet feed. Native assembly **34.0.1900.500**.
- A valid installed development or trial license. The demonstrated Word-compatible editing features require Professional or Enterprise-capable licensing; the integration checks used Enterprise.
- Authorized NuGet source configuration. Included NuGet.Config contains only a non-secret official source address and package mapping. No credentials, licenses or proprietary binaries are included.

## Restore and run

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet run -c Release --no-build
```

This is a native WPF application with App.xaml startup, XAML ribbon connections, bound application state and commands. It uses TXTextControl.WPF.TextControl, not a WinForms editor or WindowsFormsHost. All sample documents and records are fictional. Assets are relative to AppContext.BaseDirectory; generated output defaults to LocalApplicationData/TextControlWpfSamples and may be overridden with --work.

## Repeatable workflow check

```powershell
dotnet run -c Release -- --self-test --work .\WorkflowOutput
```

Run on an interactive Windows desktop with the licensed runtime. The check drives the actual WPF window and document engine, verifies the workflow and binding diagnostics, writes output documents and test-result.txt, then closes its own window. Exit code 0 and PASS indicate success. A build alone is not a document workflow check. Physical printing is not invoked.

## Source and capture

MainWindow.xaml contains the native TX ribbon, editor, rulers and sidebars. MainWindow.xaml.cs bridges commands to the visual editor. Common/ViewModel.cs contains observable application state and commands; Common/CampaignWindow.cs contains lifecycle and file helpers. Nonvisual generation uses an STA worker with its own ServerTextControl.

The optional BlogScreenshotsRoot MSBuild property imports the local shared capture adapter and enables --screenshots --output <new-directory>. A normal build has no dependency on that external tool. Capture source is conditional and no capture DLL is distributed here.

## Scope

Editor restrictions are not encryption or application authorization. Region IDs and RTF records are application data; full native recovery is preferred for preserving the complete editing state. No clinical product or medical claim is made.
