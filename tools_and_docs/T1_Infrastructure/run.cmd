@echo off
setlocal
cd /d "%~dp0"
if not defined JAVA_HOME (
  echo JAVA_HOME is not set. Need OpenJDK 21.
  exit /b 1
)
where mvn >nul 2>&1
if errorlevel 1 (
  echo Maven is not on PATH. Install Maven 3.9+ or add it to PATH.
  exit /b 1
)
if /I "%~1"=="reset" (
  if exist "data\t1infra.sqlite3" del /q "data\t1infra.sqlite3" "data\t1infra.sqlite3-wal" "data\t1infra.sqlite3-shm" 2>nul
  echo Database wiped. Start the app to reseed Steam personas and maps.
  exit /b 0
)
echo Starting T1 Infrastructure (Spring Boot + JavaFX) on http://0.0.0.0:5055
mvn -q javafx:run
endlocal
