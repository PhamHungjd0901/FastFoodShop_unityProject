@echo off
rem Bấm đúp file này để bật backend AI (cổng 8011) trước khi Play trong Unity.
chcp 65001 >nul
cd /d "%~dp0"

if not exist ".venv\Scripts\uvicorn.exe" (
    echo [LOI] Chua cai thu vien. Chay 2 lenh:
    echo     py -m venv .venv
    echo     .venv\Scripts\pip install -r requirements.txt
    pause & exit /b 1
)

rem .env co dong AI_BASE_URL= khong phai Ollama (vd Groq) -> bo qua phan kiem tra Ollama
findstr /b /c:"AI_BASE_URL=" .env 2>nul | findstr /v ":11434" >nul
if not errorlevel 1 (
    echo AI chay tren dich vu ngoai ^(Groq^), can co internet.
    goto start
)

rem AI chay bang Ollama. Ollama trong WSL thi phai danh thuc WSL truoc.
curl -s -o nul http://localhost:11434/api/version
if errorlevel 1 (
    echo Chua thay Ollama, thu danh thuc WSL...
    wsl -e true >nul 2>&1
    curl -s -o nul --retry 10 --retry-delay 1 --retry-all-errors http://localhost:11434/api/version
)
curl -s -o nul http://localhost:11434/api/version
if errorlevel 1 (
    echo [LOI] Khong ket noi duoc Ollama o http://localhost:11434
    echo     Cai Ollama tu https://ollama.com roi mo len, sau do chay: ollama pull gemma2:9b
    pause & exit /b 1
)

echo Ollama da chay. Cho dong "da nap san vao GPU" (~30 giay lan dau) roi moi Play Unity.
:start
echo Backend AI: http://127.0.0.1:8011  ^(dong cua so nay = tat backend^)
".venv\Scripts\uvicorn.exe" server:app --host 127.0.0.1 --port 8011
pause
