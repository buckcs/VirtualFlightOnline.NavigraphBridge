rem
rem Make sure I'm running in the same directory as the batch file
rem
if /i "%~d0" EQU "\\" (
  pushd "%~d0%~p0"
) else (
 if /i "%cd%\" NEQ "%~d0%~p0" cd /D "%~d0%~p0"
)

rem
rem Publish the project
rem
powershell.exe -ExecutionPolicy Bypass -File ".\Publish-x64.ps1"
pause