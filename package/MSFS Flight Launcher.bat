@echo off
setlocal EnableExtensions DisableDelayedExpansion
title MSFS Flight Launcher

:: ================================================================
::  MSFS Flight Launcher  v1.3
::  Settings live in FlightLauncher.ini next to this file.
::  Edit them with "MSFS Flight Launcher Setup.exe".
::
::  Options:
::    /cleanup    only remove the last flight's airports (asks first)
::    /watch      used internally: wait for MSFS to close, then offer cleanup
::    /aftersim   used internally: the after-flight cleanup prompt
::
::  What this script does, and nothing else:
::    - reads FlightLauncher.ini (only the setting names listed in :KeyOK)
::    - copies airport folders from your storage folder into Community
::    - starts the programs and MSFS shortcut you chose in the setup tool
::    - on request, removes this flight's airports from Community after
::      checking that a full copy is in your storage folder
::  It needs no administrator rights and makes no network connections.
:: ================================================================

:: Windows tools are always called by full path
set "SYS=%SystemRoot%\System32"
set "PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"

set "CFG=%~dp0FlightLauncher.ini"
set "LAST=%~dp0LastFlight.txt"
set "SETUP=%~dp0MSFS Flight Launcher Setup.exe"

if /I "%~1"=="/watch" goto :WatchMode

if not exist "%CFG%" (
    echo No settings found. Opening the setup tool so you can fill them in...
    if exist "%SETUP%" start "" "%SETUP%"
    goto :Done
)

:: Clear anything inherited from the environment, set defaults, then load
set "DEP=" & set "ARR=" & set "AIRCRAFT="
set "COMMUNITY="
set "STORAGE="
set "AC_COUNT=0"
set "PROG_COUNT=0"
set "UTF8="
set "ENABLE_AIRPORTS=1"
set "ENABLE_AIRCRAFT=1"
set "ENABLE_PROGRAMS=1"
set "ENABLE_CLEANUP=1"
set "CLEANUP_ALL=0"
set "ENABLE_MSFS=1"
set "MSFS_SHORTCUT="
call :LoadConfig
:: UTF8=1 means a path has accented/non-English letters: read it again as UTF-8.
if "%UTF8%"=="1" call :ReadUtf8
call :CheckCount AC_COUNT
call :CheckCount PROG_COUNT
if not "%ENABLE_AIRPORTS%"=="1" set "ENABLE_CLEANUP=0"
call :NormalizeFolders

if /I "%~1"=="/cleanup" goto :CleanupOnly
if /I "%~1"=="/aftersim" goto :AfterSimMode

if "%ENABLE_AIRPORTS%"=="1" call :CheckFolders || goto :Done

echo.
if "%ENABLE_AIRCRAFT%"=="1" call :AskAircraft || goto :Done
if "%ENABLE_AIRPORTS%"=="1" call :AskAirports || goto :Done

if "%ENABLE_AIRPORTS%"=="1" call :SectionAirports
if "%ENABLE_AIRCRAFT%"=="1" call :SectionAircraft
if "%ENABLE_PROGRAMS%"=="1" call :SectionPrograms

echo.
if defined DEP (
    echo All done. Have a good flight, %DEP% to %ARR%!
) else (
    echo All done. Have a good flight!
)
if "%ENABLE_MSFS%"=="1" if defined MSFS_SHORTCUT call :LaunchSim && exit /b
if "%ENABLE_CLEANUP%"=="1" call :AfterFlight

:Done
echo.
pause
exit /b


:AfterSimMode
:: Opened by the /watch window once MSFS has closed.
call :CheckFolders || goto :Done
call :CountPending
if %PENDING%==0 exit /b
title MSFS Flight Launcher - after your flight
echo Welcome back! MSFS has closed.
echo.
echo These airports from your flight are still in Community:
call :ListPending
echo They will be removed from Community and kept in your storage folder.
echo.
"%SYS%\choice.exe" /C RK /N /M "Press R to remove them, or K to keep them: "
if errorlevel 2 exit /b
call :Cleanup
goto :Done


:CleanupOnly
call :CheckFolders || goto :Done
call :CountPending
if %PENDING%==0 (
    echo No airports from your last flight are waiting to be removed.
    goto :Done
)
echo These airports from your last flight are still in Community:
call :ListPending
echo They will be removed from Community and kept in your storage folder.
"%SYS%\choice.exe" /C YN /N /M "Remove them now? Y/N: "
if errorlevel 2 goto :Done
call :Cleanup
goto :Done


:: ================================================================
::  START MSFS
:: ================================================================

:LaunchSim
:: Returns 1 (and keeps the window open) if the shortcut can't be used.
call :IsLiteralFile MSFS_SHORTCUT || (
    echo.
    echo [ERROR] The MSFS shortcut must be one full file path: "%MSFS_SHORTCUT%"
    exit /b 1
)
for %%S in ("%MSFS_SHORTCUT%") do (
    set "SIMNAME=%%~nS"
    set "SIMEXT=%%~xS"
)
set "SIMOK="
for %%E in (.lnk .url .exe) do if /I "%SIMEXT%"=="%%E" set "SIMOK=1"
if not defined SIMOK (
    echo.
    echo [ERROR] The MSFS shortcut must be a .lnk, .url or .exe file: "%MSFS_SHORTCUT%"
    exit /b 1
)
if not exist "%MSFS_SHORTCUT%" (
    echo.
    echo [ERROR] MSFS shortcut not found: "%MSFS_SHORTCUT%"
    echo         Fix it on the Settings tab of the setup tool.
    exit /b 1
)
echo.
echo Press any key to launch "%SIMNAME%" and close this window...
pause >nul
start "" "%MSFS_SHORTCUT%"
if "%ENABLE_CLEANUP%"=="1" call :StartWatcher
exit /b 0


:StartWatcher
:: This window closes once MSFS starts, so a small minimized window
:: ("waiting for MSFS to close") stays in the taskbar. When MSFS closes it
:: opens the after-flight prompt. Closing it skips that.
call :CountPending
if %PENDING%==0 exit /b
start "MSFS Flight Launcher - waiting for MSFS to close" /min "%SYS%\cmd.exe" /c ""%~f0" /watch"
exit /b


:WatchMode
title MSFS Flight Launcher - waiting for MSFS to close
echo This window was opened by MSFS Flight Launcher.
echo When MSFS closes, it will offer to take this flight's airports out of
echo Community. Close this window if you don't want that.
echo.
set "W=0"
:WatchForStart
call :SimRunning && goto :WatchWhileRunning
set /a W+=1
if %W% GEQ 240 (
    echo MSFS didn't start within 20 minutes. Stopping.
    exit /b
)
call :Sleep 5
goto :WatchForStart
:WatchWhileRunning
echo MSFS is running. Waiting for it to close...
:WatchLoop
call :Sleep 5
call :SimRunning && goto :WatchLoop
:: give MSFS a moment to release its files
call :Sleep 10
start "MSFS Flight Launcher" "%SYS%\cmd.exe" /c ""%~f0" /aftersim"
exit /b


:Sleep
:: %1 = seconds. timeout needs a console; fall back to PowerShell without one.
"%SYS%\timeout.exe" /t %~1 /nobreak >nul 2>&1 || "%PS%" -NoProfile -NonInteractive -Command "Start-Sleep -Seconds %~1"
exit /b


:SimRunning
:: errorlevel 0 if MSFS 2024 or 2020 is running
"%SYS%\tasklist.exe" /FI "IMAGENAME eq FlightSimulator2024.exe" /NH 2>nul | "%SYS%\find.exe" /I "FlightSimulator2024.exe" >nul && exit /b 0
"%SYS%\tasklist.exe" /FI "IMAGENAME eq FlightSimulator.exe" /NH 2>nul | "%SYS%\find.exe" /I "FlightSimulator.exe" >nul && exit /b 0
exit /b 1


:: ================================================================
::  QUESTIONS  (everything typed is checked before it is used)
:: ================================================================

:AskAircraft
set "TRIES=0"
:AskAircraftLoop
call :Guard || exit /b 1
set "AIRCRAFT="
set /p "AIRCRAFT=What aircraft are you flying? "
if not defined AIRCRAFT goto :AskAircraftLoop
:: Quotes are removed so the name is always safe inside "..."
set "AIRCRAFT=%AIRCRAFT:"=%"
if not defined AIRCRAFT goto :AskAircraftLoop
exit /b 0


:AskAirports
set "TRIES=0"
:AskDepLoop
call :Guard || exit /b 1
set "V="
set /p "V=Departure airport ICAO: "
call :CheckIcao || goto :AskDepLoop
set "DEP=%V%"
set "TRIES=0"
:AskArrLoop
call :Guard || exit /b 1
set "V="
set /p "V=Arrival airport ICAO:   "
call :CheckIcao || goto :AskArrLoop
set "ARR=%V%"
exit /b 0


:CheckIcao
:: V must be 2-8 letters/digits (spaces are ignored).
:: In these FOR /F checks eol is set to an allowed character, so a line can't be
:: skipped as a ';' comment and slip through unchecked.
if not defined V exit /b 1
set "V=%V:"=%"
if not defined V exit /b 1
set "V=%V: =%"
if not defined V exit /b 1
for /f "eol=A delims=ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" %%x in ("%V%") do (
    echo   Please type an airport code using only letters and digits, e.g. EGLL.
    exit /b 1
)
if "%V:~1%"=="" (
    echo   That's too short for an airport code.
    exit /b 1
)
if not "%V:~8%"=="" (
    echo   That's too long for an airport code.
    exit /b 1
)
exit /b 0


:Guard
:: Stops after 10 empty or invalid answers in a row instead of asking forever.
set /a TRIES+=1
if %TRIES% GTR 10 (
    echo.
    echo No valid answer given, stopping.
    exit /b 1
)
exit /b 0


:: ================================================================
::  SETTINGS
:: ================================================================

:LoadConfig
:: Only known setting names are accepted, so the file can't change other
:: variables such as PATH. Lines containing a double quote are ignored.
for /f "usebackq eol=; tokens=1,* delims==" %%A in ("%CFG%") do (
    set "K=%%A"
    set "V=%%B"
    set "OK="
    call :KeyOK
    if defined OK set "%%A=%%B"
)
set "K=" & set "V=" & set "OK="
exit /b


:KeyOK
:: Sets OK=1 if K is an allowed setting name and V contains no double quote.
setlocal EnableDelayedExpansion
set "R="
set "PF="
set "SF="
if not defined K goto :KeyOKEnd
if not defined V goto :KeyOKName
set "T=!V:"=!"
if not "!T!"=="!V!" goto :KeyOKEnd
:KeyOKName
for /f "eol=A delims=ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_" %%x in ("!K!") do goto :KeyOKEnd
for %%N in (COMMUNITY STORAGE UTF8 ENABLE_AIRPORTS ENABLE_AIRCRAFT ENABLE_PROGRAMS ENABLE_CLEANUP CLEANUP_ALL ENABLE_MSFS MSFS_SHORTCUT AC_COUNT PROG_COUNT) do (
    if /I "!K!"=="%%N" set "R=1"
)
if defined R goto :KeyOKEnd
:: Numbered settings: AC<n>_NAME/KEYWORD/EXE and PROG<n>_NAME/EXE/ON
for /f "tokens=1,2,3 delims=_" %%P in ("!K!") do (
    if not "%%R"=="" goto :KeyOKEnd
    if /I not "!K!"=="%%P_%%Q" goto :KeyOKEnd
    set "PF=%%P"
    set "SF=%%Q"
)
if not defined PF goto :KeyOKEnd
set "NUM="
if /I "!PF:~0,4!"=="PROG" (
    set "NUM=!PF:~4!"
    for %%S in (NAME EXE ON) do if /I "!SF!"=="%%S" set "R=1"
) else if /I "!PF:~0,2!"=="AC" (
    set "NUM=!PF:~2!"
    for %%S in (NAME KEYWORD EXE) do if /I "!SF!"=="%%S" set "R=1"
)
if not defined NUM set "R="
if defined NUM (
    for /f "eol=0 delims=0123456789" %%x in ("!NUM!") do set "R="
    if not "!NUM:~3!"=="" set "R="
)
:KeyOKEnd
endlocal & set "OK=%R%"
exit /b


:CheckCount
:: %1 = variable name. Must be a number from 0 to 200, otherwise 0.
setlocal EnableDelayedExpansion
set "C=!%~1!"
set "R=!C!"
if not defined C set "R=0"
for /f "eol=0 delims=0123456789" %%x in ("!C!") do set "R=0"
if not "!C:~3!"=="" set "R=0"
if "!C:~0,1!"=="0" set "R=0"
if !R! GTR 200 set "R=200"
endlocal & set "%~1=%R%"
exit /b


:ReadUtf8
:: Switch to UTF-8 only while reading, then back to the normal code page.
for /f "tokens=*" %%c in ('"%SYS%\chcp.com" ^<nul') do for %%d in (%%c) do set "OLDCP=%%~d"
set "OLDCP=%OLDCP:.=%"
"%SYS%\chcp.com" 65001 <nul >nul
call :LoadConfig
"%SYS%\chcp.com" %OLDCP% <nul >nul
exit /b


:NormalizeFolders
:: Full paths without a trailing backslash. Drive roots and relative paths
:: are rejected (they would be resolved against the current folder).
set "V=%COMMUNITY%" & call :NormPath
set "COMMUNITY=%V%" & set "COMMUNITY_ERR=%VERR%"
set "V=%STORAGE%" & call :NormPath
set "STORAGE=%V%" & set "STORAGE_ERR=%VERR%"
exit /b


:NormPath
set "VERR="
if not defined V exit /b
if "%V:~-1%"=="\" set "V=%V:~0,-1%"
if not defined V set "V=\"
if "%V:~1%"==":" (
    set "VERR=a whole drive"
    set "V="
    exit /b
)
if "%V%"=="\" (
    set "VERR=a whole drive"
    set "V="
    exit /b
)
set "ABS="
if "%V:~1,2%"==":\" set "ABS=1"
if "%V:~0,2%"=="\\" set "ABS=1"
if not defined ABS (
    set "VERR=not a full folder path"
    set "V="
    exit /b
)
for %%I in ("%V%") do set "V=%%~fI"
exit /b


:CheckFolders
if defined COMMUNITY_ERR (
    echo [SETUP] The Community folder setting is %COMMUNITY_ERR%. Pick a folder in the setup tool.
    exit /b 1
)
if defined STORAGE_ERR (
    echo [SETUP] The airport storage setting is %STORAGE_ERR%. Pick a folder in the setup tool.
    exit /b 1
)
if not defined COMMUNITY (
    echo [SETUP] The Community folder is not set. Open "MSFS Flight Launcher Setup.exe" and fill it in.
    exit /b 1
)
if not exist "%COMMUNITY%\" (
    echo [SETUP] Community folder not found: "%COMMUNITY%"
    exit /b 1
)
if not defined STORAGE (
    echo [SETUP] The airport storage folder is not set. Open "MSFS Flight Launcher Setup.exe" and fill it in.
    exit /b 1
)
if not exist "%STORAGE%\" (
    echo [SETUP] Airport storage folder not found: "%STORAGE%"
    exit /b 1
)
:: Same folder, or one inside the other, would make "remove from Community"
:: delete the storage copy. Refuse to run like that.
set "A=%COMMUNITY%\" & set "B=%STORAGE%\"
call :StartsWith A B && goto :FoldersOverlap
call :StartsWith B A && goto :FoldersOverlap
exit /b 0
:FoldersOverlap
echo [SETUP] The Community and airport storage folders must be two separate folders,
echo         and neither may be inside the other. Fix this in the setup tool.
exit /b 1


:StartsWith
:: errorlevel 0 if the value of variable %1 starts with the value of variable %2 (case-insensitive)
setlocal EnableDelayedExpansion
set "S=!%~1!"
set "P=!%~2!"
set "T=!P!#"
set "LEN=0"
for %%N in (4096 2048 1024 512 256 128 64 32 16 8 4 2 1) do (
    if not "!T:~%%N,1!"=="" (
        set /a "LEN+=%%N"
        set "T=!T:~%%N!"
    )
)
for %%L in (!LEN!) do set "HEAD=!S:~0,%%L!"
if /I "!HEAD!"=="!P!" (
    endlocal
    exit /b 0
)
endlocal
exit /b 1


:IsLiteralFile
:: %1 = variable NAME. errorlevel 0 if its value is a full path
:: (X:\... or \\server\...) with no wildcards.
setlocal EnableDelayedExpansion
set "LITP=!%~1!"
if not defined LITP goto :LiteralNo
set "ABS="
if "!LITP:~1,2!"==":\" set "ABS=1"
if "!LITP:~0,2!"=="\\" set "ABS=1"
if not defined ABS goto :LiteralNo
:: No wildcard characters: "if exist" and "start" would accept them and
:: pick or open some other file.
set "HEAD="
for /f "eol=| delims=*?<>" %%F in ("!LITP!") do set "HEAD=%%F"
if not "!HEAD!"=="!LITP!" goto :LiteralNo
endlocal
exit /b 0
:LiteralNo
endlocal
exit /b 1


:NoQuote
:: errorlevel 0 if variable %1 contains no double quote
setlocal EnableDelayedExpansion
set "S=!%~1!"
if not defined S (
    endlocal
    exit /b 0
)
set "T=!S:"=!"
if "!T!"=="!S!" (
    endlocal
    exit /b 0
)
endlocal
exit /b 1


:: ================================================================
::  AIRPORTS
:: ================================================================

:SectionAirports
echo.
echo ===================== AIRPORTS =====================
call :HandleAirport "%DEP%"
if /I not "%DEP%"=="%ARR%" call :HandleAirport "%ARR%"
exit /b


:HandleAirport
:: %1 = ICAO (already checked: letters and digits only).
:: Matches any folder whose name contains the ICAO code.
set "ICAO=%~1"
set "FOUND="
:: Folder names are passed in variables (TK/TP, AM, CP), never as CALL
:: arguments, because CALL would expand %...% inside a name a second time.
for /D %%D in ("%COMMUNITY%\*%ICAO%*") do (
    echo   [OK]      %ICAO% is already in Community: "%%~nxD"
    set "FOUND=1"
    set "TK=FOUND"
    set "TP=%%~fD"
    call :Track
)
if defined FOUND exit /b 0

set "N=0"
for /D %%D in ("%STORAGE%\*%ICAO%*") do (
    set "AM=%%~fD"
    call :AddMatch
)

if %N%==0 (
    echo   [MISSING] %ICAO% is not in Community or storage. Default scenery will be used.
    exit /b 0
)
if %N%==1 (
    set "CP=%MATCH1%"
    call :CopyAirport
    exit /b 0
)

echo   %ICAO% has %N% matching folders in storage:
setlocal EnableDelayedExpansion
for /L %%i in (1,1,%N%) do echo     %%i. "!MATCH%%i!"
endlocal
set "TRIES=0"
:PickAirport
call :Guard || exit /b 0
set "PICK="
set "SRC="
set /p "PICK=  Copy which one? Number, A = all, S = skip: "
if not defined PICK goto :PickAirport
set "PICK=%PICK:"=%"
if not defined PICK goto :PickAirport
set "PICK=%PICK: =%"
if not defined PICK goto :PickAirport
if /I "%PICK%"=="S" exit /b 0
if /I "%PICK%"=="A" (
    for /L %%i in (1,1,%N%) do (
        call set "CP=%%MATCH%%i%%"
        call :CopyAirport
    )
    exit /b 0
)
:: Only a plain number from 1 to N is accepted. Each check runs only after
:: the previous one passed, so PICK is never expanded outside quotes unchecked.
set "PICKOK=1"
for /f "eol=0 delims=0123456789" %%x in ("%PICK%") do set "PICKOK="
if not defined PICKOK goto :BadPick
if not "%PICK:~3%"=="" goto :BadPick
if "%PICK:~0,1%"=="0" goto :BadPick
if %PICK% GTR %N% goto :BadPick
call set "CP=%%MATCH%PICK%%%"
call :CopyAirport
exit /b 0
:BadPick
echo   Not a valid choice.
goto :PickAirport


:AddMatch
:: AM = full path of a matching storage folder
set /a N+=1
set "MATCH%N%=%AM%"
exit /b


:CopyAirport
:: CP = full path of the airport folder in storage
if not defined CP exit /b
set "CPN="
for %%C in ("%CP%") do set "CPN=%%~nxC"
if not defined CPN exit /b
echo   [COPYING] "%CPN%" to Community, please wait...
"%SYS%\robocopy.exe" "%CP%" "%COMMUNITY%\%CPN%" /E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP >nul
if %ERRORLEVEL% GEQ 8 (
    echo   [ERROR]   Copy of "%CPN%" failed, robocopy code %ERRORLEVEL%.
    exit /b
)
echo   [OK]      Copied "%CPN%"
set "TK=COPIED"
set "TP=%COMMUNITY%\%CPN%"
call :Track
exit /b


:Track
:: Remembers this flight's airports in LastFlight.txt for the cleanup step.
:: TK = COPIED (launcher copied it in) or FOUND (was already there), TP = path
set "DUP="
if exist "%LAST%" for /f "usebackq tokens=1,* delims=*" %%A in ("%LAST%") do if /I "%%B"=="%TP%" set "DUP=1"
if defined DUP exit /b
setlocal EnableDelayedExpansion
>>"!LAST!" echo(!TK!*!TP!
endlocal
exit /b


:: ================================================================
::  AFTER THE FLIGHT: remove airports from Community
:: ================================================================

:AfterFlight
call :CountPending
if %PENDING%==0 exit /b
echo.
echo ================== AFTER YOUR FLIGHT ==================
echo   Leave this window open. When you're done flying and have closed MSFS,
echo   come back here to take these airports out of Community:
call :ListPending
echo   They stay in your storage folder.
echo.
"%SYS%\choice.exe" /C RQ /N /M "  Press R to remove them, or Q to quit and keep them: "
if errorlevel 2 exit /b
call :Cleanup
exit /b


:: LastFlight.txt lines are read into LK/LP and checked by :PendingEntry
:: before anything uses them.

:CountPending
set "PENDING=0"
if not exist "%LAST%" exit /b
for /f "usebackq tokens=1,* delims=*" %%A in ("%LAST%") do (
    set "LK=%%A"
    set "LP=%%B"
    call :PendingEntry && set /a PENDING+=1
)
exit /b


:ListPending
if not exist "%LAST%" exit /b
for /f "usebackq tokens=1,* delims=*" %%A in ("%LAST%") do (
    set "LK=%%A"
    set "LP=%%B"
    call :PendingEntry && call :ListOne
)
exit /b

:ListOne
for %%P in ("%LP%") do echo     - "%%~nxP"
exit /b


:PendingEntry
:: errorlevel 0 if LK/LP describe a folder that the cleanup should remove:
:: COPIED (or FOUND when "also remove" is on), no quotes, directly inside
:: Community, and it still exists.
if not defined LP exit /b 1
if not defined LK exit /b 1
call :NoQuote LK || exit /b 1
call :NoQuote LP || exit /b 1
if /I "%LK%"=="COPIED" goto :PendingKindOK
if /I "%LK%"=="FOUND" if "%CLEANUP_ALL%"=="1" goto :PendingKindOK
exit /b 1
:PendingKindOK
for %%P in ("%LP%") do (
    set "LP=%%~fP"
    set "LPARENT=%%~dpP"
)
if /I not "%LPARENT%"=="%COMMUNITY%\" exit /b 1
if not exist "%LP%\" exit /b 1
exit /b 0


:Cleanup
call :SimCheck || exit /b
echo.
echo ================== REMOVING AIRPORTS ==================
set "KEEP=%LAST%.tmp"
if exist "%KEEP%" del "%KEEP%"
set "REMOVED=0"
for /f "usebackq tokens=1,* delims=*" %%A in ("%LAST%") do (
    set "LK=%%A"
    set "LP=%%B"
    call :PendingEntry && call :RemoveOne
)
del "%LAST%" >nul 2>&1
if exist "%KEEP%" move /y "%KEEP%" "%LAST%" >nul
echo   Removed %REMOVED% airport folder(s) from Community.
exit /b


:SimCheck
:: Files in Community are locked while MSFS is running.
call :SimRunning || exit /b 0
echo.
echo   MSFS is still running. Close it first, it keeps the airport files locked.
"%SYS%\choice.exe" /C RS /N /M "  Press R to try again once it's closed, or S to skip removing: "
if errorlevel 2 exit /b 1
goto :SimCheck


:RemoveOne
:: LK/LP were checked by :PendingEntry. LP is a folder directly inside Community.
for %%P in ("%LP%") do (
    set "RN=%%~nxP"
    set "RATTR=%%~aP"
)
if not defined RN exit /b
:: A linked folder (made by an addon linker) only has its link removed,
:: never the files it points to, so no backup is needed.
if not "%RATTR:l=%"=="%RATTR%" goto :RemoveLink

:: Make sure storage has a full copy first. Files that are newer in storage
:: are left alone. Then check with a list-only pass that nothing is missing.
echo   [CHECK]   Making sure "%RN%" is fully in your storage folder...
"%SYS%\robocopy.exe" "%LP%" "%STORAGE%\%RN%" /E /XO /XJ /COPY:DAT /DCOPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 goto :RemoveKeep
"%SYS%\robocopy.exe" "%LP%" "%STORAGE%\%RN%" /E /XO /XJ /L /R:0 /W:0 /NFL /NDL /NJH /NJS /NP >nul
set "RC=%ERRORLEVEL%"
if %RC% GEQ 8 goto :RemoveKeep
:: bit 1 = files still to copy, bit 4 = mismatches
set /a "RBAD=RC & 5"
if not "%RBAD%"=="0" goto :RemoveKeep
rd /s /q "%LP%" 2>nul
goto :RemoveCheck

:RemoveLink
rd "%LP%" 2>nul

:RemoveCheck
if exist "%LP%\" (
    echo   [ERROR]   Couldn't fully remove "%RN%", some files are in use. A full copy is in storage.
    call :KeepLine
    exit /b
)
echo   [REMOVED] "%RN%" - still in your storage folder
set /a REMOVED+=1
exit /b

:RemoveKeep
echo   [ERROR]   "%RN%" couldn't be fully copied to your storage folder, so it was left in Community.
call :KeepLine
exit /b


:KeepLine
:: Writes the current LK/LP back so the next cleanup tries again.
setlocal EnableDelayedExpansion
>>"!KEEP!" echo(!LK!*!LP!
endlocal
exit /b


:: ================================================================
::  AIRCRAFT APPS
:: ================================================================

:SectionAircraft
echo.
echo ===================== AIRCRAFT =====================
set "ACMATCH="
for /L %%i in (1,1,%AC_COUNT%) do call :CheckAircraft %%i
if not defined ACMATCH echo   No external app needed for "%AIRCRAFT%".
exit /b


:CheckAircraft
:: %1 = slot number. Keywords are separated by spaces; any one matching counts.
call set "KW=%%AC%1_KEYWORD%%"
call set "ACEXE=%%AC%1_EXE%%"
call set "ACNAME=%%AC%1_NAME%%"
if not defined KW exit /b
:: Keywords may only contain letters, digits, spaces, dots, dashes and underscores
for /f "eol=A delims=ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789._- " %%x in ("%KW%") do (
    echo   [SETUP]   Keywords for "%ACNAME%" contain unsupported characters. Fix them in the setup tool.
    exit /b
)
:: Case-insensitive "does the aircraft name contain this keyword" test,
:: done with delayed expansion so the typed name is never run as code.
set "HIT="
setlocal EnableDelayedExpansion
for %%k in (!KW!) do if /I not "!AIRCRAFT:%%k=!"=="!AIRCRAFT!" set "HIT=1"
endlocal & set "HIT=%HIT%"
if not defined HIT exit /b
set "ACMATCH=1"
echo   "%AIRCRAFT%" needs an external app, matched "%KW%".
if not defined ACEXE (
    echo   [SETUP]   No app path set for "%KW%" in the setup tool.
    exit /b
)
set "SP_EXE=%ACEXE%"
set "SP_NAME=%ACNAME%"
call :StartProgram
exit /b


:: ================================================================
::  PROGRAMS
:: ================================================================

:SectionPrograms
echo.
echo ===================== PROGRAMS =====================
set "ANYPROG="
for /L %%i in (1,1,%PROG_COUNT%) do call :ProgramSlot %%i
if not defined ANYPROG echo   No programs turned on in the setup tool.
exit /b


:ProgramSlot
:: %1 = slot number
call set "P=%%PROG%1_EXE%%"
call set "PN=%%PROG%1_NAME%%"
call set "PON=%%PROG%1_ON%%"
if not defined P exit /b
if "%PON%"=="0" exit /b
set "ANYPROG=1"
set "SP_EXE=%P%"
set "SP_NAME=%PN%"
call :StartProgram
exit /b


:StartProgram
:: SP_EXE = full path to an .exe, SP_NAME = display name (optional)
:: Running with no visible window = system tray / background.
set "SP_BASE=" & set "SP_EXT=" & set "SP_DIR="
for /f "delims=" %%F in ("%SP_EXE%") do (
    set "SP_BASE=%%~nF"
    set "SP_EXT=%%~xF"
    set "SP_DIR=%%~dpF"
)
set "DN=%SP_NAME%"
if not defined DN set "DN=%SP_BASE%"
if /I not "%SP_EXT%"==".exe" (
    echo   [ERROR]    "%DN%" is not an .exe file: "%SP_EXE%"
    exit /b
)
call :IsLiteralFile SP_EXE || (
    echo   [ERROR]    "%DN%" must be one full file path: "%SP_EXE%"
    exit /b
)
if not exist "%SP_EXE%" (
    echo   [ERROR]    "%DN%" not found at "%SP_EXE%"
    exit /b
)
:: The process name is passed to PowerShell as an environment variable and
:: compared as plain text, so it can never be run as code.
set "FL_PNAME=%SP_BASE%"
"%PS%" -NoProfile -NonInteractive -Command "$p = @(Get-Process | Where-Object { $_.ProcessName -eq $env:FL_PNAME }); if ($p.Count -eq 0) { exit 2 }; if (@($p | Where-Object { $_.MainWindowHandle -ne 0 }).Count -gt 0) { exit 0 } else { exit 1 }"
set "RC=%ERRORLEVEL%"
set "FL_PNAME="
if "%RC%"=="0" (
    echo   [RUNNING]  "%DN%" is already running, window open.
    exit /b
)
if "%RC%"=="1" (
    echo   [RUNNING]  "%DN%" is already running in the SYSTEM TRAY / background, no window.
    exit /b
)
echo   [STARTING] "%DN%" was not running, launching it now.
start "" /D "%SP_DIR%" "%SP_EXE%"
exit /b
