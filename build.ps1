$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

& "$fw\csc.exe" /nologo /target:winexe /optimize+ /utf8output `
  /out:"$root\桌面日历清单.exe" `
  /win32icon:"$root\src\app.ico" `
  /r:"$wpf\PresentationFramework.dll" `
  /r:"$wpf\PresentationCore.dll" `
  /r:"$wpf\WindowsBase.dll" `
  /r:"$fw\System.Xaml.dll" `
  /r:"$fw\System.Web.Extensions.dll" `
  /r:"$fw\System.Windows.Forms.dll" `
  /r:"$fw\System.Drawing.dll" `
  "$root\src\Program.cs" `
  "$root\src\ModelsAndStore.cs" `
  "$root\src\LunarAndWin32Helper.cs" `
  "$root\src\EditTaskDialog.cs" `
  "$root\src\MainWindow.cs"

if ($LASTEXITCODE -eq 0) {
    Write-Host "[OK] Built 桌面日历清单.exe successfully." -ForegroundColor Green
} else {
    Write-Host "[FAIL] Build failed with exit code $LASTEXITCODE." -ForegroundColor Red
    exit $LASTEXITCODE
}
