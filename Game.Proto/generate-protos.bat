@echo off
setlocal enabledelayedexpansion

rem Regenerates the C# message classes from Messages\*.proto into Generated\.
rem
rem protoc is NOT used here: its C# backend only accepts proto3, and these
rem definitions are proto2 (required fields, non-packed repeated scalars).
rem protobuf-net.Protogen compiles proto2 directly and emits ShouldSerializeXxx
rem presence tracking, which the client relies on to tell "not sent" from "zero".

set "PROJECT=%~dp0"
set "MESSAGES=%PROJECT%Messages"
set "OUTPUT=%PROJECT%Generated"

rem The SDK is not always on PATH on a dev box, so fall back to the per-user install.
set "DOTNET=dotnet"
where dotnet >nul 2>&1 || set "DOTNET=%USERPROFILE%\.dotnet\dotnet.exe"

"%DOTNET%" --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: dotnet was not found on PATH nor in "%USERPROFILE%\.dotnet".
    exit /b 1
)

if not exist "%MESSAGES%" (
    echo ERROR: "%MESSAGES%" does not exist.
    exit /b 1
)

rem protogen is a local tool; the manifest lives at the solution root.
echo Restoring the protogen local tool...
"%DOTNET%" tool restore
if errorlevel 1 (
    echo ERROR: could not restore the local tools.
    exit /b 1
)

rem Wiped rather than overwritten so a .proto deleted upstream does not leave a
rem stale .cs behind that would still compile into the assembly.
if exist "%OUTPUT%" rd /s /q "%OUTPUT%"
mkdir "%OUTPUT%"

rem protogen expects paths relative to --proto_path, so only the file names go in.
set "FILES="
set /a COUNT=0
for %%f in ("%MESSAGES%\*.proto") do (
    set "FILES=!FILES! %%~nxf"
    set /a COUNT+=1
)

if %COUNT%==0 (
    echo ERROR: no .proto files found in "%MESSAGES%".
    exit /b 1
)

echo Generating %COUNT% files...
pushd "%PROJECT%"
"%DOTNET%" protogen --csharp_out=Generated --proto_path=Messages !FILES!
set "RESULT=%errorlevel%"
popd

if not "%RESULT%"=="0" (
    echo ERROR: protogen failed with exit code %RESULT%.
    exit /b %RESULT%
)

echo Done. Output in "%OUTPUT%".
endlocal
