@echo off
setlocal
cd /d "%~dp0"
if not "%~1"=="" goto %~1
:menu
cls
echo ===============================================================
echo  BAI 6 - RABBITMQ ^& WORKER SERVICE
echo  Nguyen Xuan Hai - DTC245200551 - CNTT K23D
echo ===============================================================
echo  1. Kiem tra va build 2 solution + Notification.Worker
echo  2. Bat RabbitMQ (Docker Desktop phai dang chay)
echo  3. Gui 5 viec TaskQueueDemo
echo  4. TaskProcessor W1
echo  5. TaskProcessor W2
echo  6. Gui loi tam, thong diep hong, va 3 viec priority 3
echo  7. Submission.Api (port 5000)
echo  8. Gui 4 bai (POST 202)
echo  9. Grading.Worker W1
echo 10. Kiem tra GET, 404, JSON hong, thieu answerText, priority 9
echo 11. BT1: priority 3 va 9
echo 12. Gui 3 bai (thi nghiem tat worker)
echo 13. Grading.Worker W2
echo 14. Grading.Worker W3
echo 15. Gui 10 bai (BT2)
echo 16. Grading.Worker SLOW - 30 giay (BT3)
echo 17. Gui 1 bai (BT3)
echo 18. Notification.Worker (BT4)
echo 19. Xem trang quan tri RabbitMQ
echo 20. Xem Ready / Unacked / Consumers bang dong lenh
echo 21. Gui POST khi RabbitMQ tat (pha thu)
echo  0. Thoat menu
echo ===============================================================
set "pick="
set /p "pick=Nhap so va Enter: "
if "%pick%"=="0" exit /b
if "%pick%"=="1" start "Bai6 - Build" cmd /k call "%~f0" build
if "%pick%"=="2" start "RabbitMQ" cmd /k call "%~f0" rabbit
if "%pick%"=="3" start "Demo - Sender" cmd /k call "%~f0" send5
if "%pick%"=="4" start "TaskProcessor W1" cmd /k call "%~f0" task1
if "%pick%"=="5" start "TaskProcessor W2" cmd /k call "%~f0" task2
if "%pick%"=="6" start "Demo - ACK NACK" cmd /k call "%~f0" errors
if "%pick%"=="7" start "Submission.Api" cmd /k call "%~f0" api
if "%pick%"=="8" start "POST 4" cmd /k call "%~f0" post4
if "%pick%"=="9" start "Grading W1" cmd /k call "%~f0" grade1
if "%pick%"=="10" start "API Tests" cmd /k call "%~f0" checks
if "%pick%"=="11" start "Priority Tests" cmd /k call "%~f0" priority
if "%pick%"=="12" start "POST 3" cmd /k call "%~f0" post3
if "%pick%"=="13" start "Grading W2" cmd /k call "%~f0" grade2
if "%pick%"=="14" start "Grading W3" cmd /k call "%~f0" grade3
if "%pick%"=="15" start "POST 10" cmd /k call "%~f0" post10
if "%pick%"=="16" start "Grading SLOW" cmd /k call "%~f0" slow
if "%pick%"=="17" start "POST 1" cmd /k call "%~f0" post1
if "%pick%"=="18" start "Notification Worker" cmd /k call "%~f0" notify
if "%pick%"=="19" start "" "http://localhost:15672"
if "%pick%"=="20" start "Queue status" cmd /k call "%~f0" queues
if "%pick%"=="21" start "Broker failure test" cmd /k call "%~f0" brokerfail
goto menu
:build
dotnet --version
docker --version
dotnet build "TaskQueueDemo/TaskQueueDemo.slnx" --ignore-failed-sources
if errorlevel 1 exit /b 1
dotnet build "AsyncQueueSubmissionSystem/AsyncQueueSubmissionSystem.slnx" --ignore-failed-sources
if errorlevel 1 exit /b 1
dotnet build "AsyncQueueSubmissionSystem/LoiGiai/Notification.Worker" --ignore-failed-sources
exit /b %errorlevel%
:rabbit
docker inspect edusubmit-rabbitmq >nul 2>&1
if errorlevel 1 (
  docker run -d --name edusubmit-rabbitmq -p 127.0.0.1:5672:5672 -p 127.0.0.1:15672:15672 rabbitmq:3-management
) else (
  docker start edusubmit-rabbitmq
)
docker ps --filter name=edusubmit-rabbitmq
echo Doi khoang 20-60 giay, roi mo http://localhost:15672
echo Login: guest / guest
exit /b
:send5
dotnet run --no-build --project "TaskQueueDemo/src/MessageSender" -- 5
exit /b
:task1
cd /d "%~dp0TaskQueueDemo\src\TaskProcessor"
dotnet run --no-build -- --Worker:Name=W1
exit /b
:task2
cd /d "%~dp0TaskQueueDemo\src\TaskProcessor"
dotnet run --no-build -- --Worker:Name=W2
exit /b
:errors
dotnet run --no-build --project "TaskQueueDemo/src/MessageSender" -- 1 tam-thoi
dotnet run --no-build --project "TaskQueueDemo/src/MessageSender" -- hong
dotnet run --no-build --project "TaskQueueDemo/src/MessageSender" -- 3 gap 3
exit /b
:api
cd /d "%~dp0AsyncQueueSubmissionSystem\src\Submission.Api"
dotnet run --no-build -- --urls http://localhost:5000
exit /b
:grade1
set "WORKER_NAME=W1"
set "GRADING_DELAY_SECONDS=2"
goto grading
:grade2
set "WORKER_NAME=W2"
set "GRADING_DELAY_SECONDS=2"
goto grading
:grade3
set "WORKER_NAME=W3"
set "GRADING_DELAY_SECONDS=2"
goto grading
:slow
set "WORKER_NAME=SLOW"
set "GRADING_DELAY_SECONDS=30"
:grading
dotnet run --no-build --project "AsyncQueueSubmissionSystem/src/Grading.Worker"
exit /b
:post4
powershell -NoProfile -ExecutionPolicy Bypass -File "scripts/Test-Api.ps1" -Count 4
exit /b
:post3
powershell -NoProfile -ExecutionPolicy Bypass -File "scripts/Test-Api.ps1" -Count 3
exit /b
:post10
powershell -NoProfile -ExecutionPolicy Bypass -File "scripts/Test-Api.ps1" -Count 10
exit /b
:post1
powershell -NoProfile -ExecutionPolicy Bypass -File "scripts/Test-Api.ps1" -Count 1
exit /b
:checks
set "sid=1001"
set /p "sid=Nhap submissionId da nop (mac dinh 1001): "
powershell -NoProfile -ExecutionPolicy Bypass -File "scripts/Test-Api.ps1" -Mode Check -StatusId "%sid%"
exit /b
:priority
powershell -NoProfile -ExecutionPolicy Bypass -File "scripts/Test-Api.ps1" -Mode Priority
exit /b
:notify
dotnet run --no-build --project "AsyncQueueSubmissionSystem/LoiGiai/Notification.Worker"
exit /b
:queues
docker exec edusubmit-rabbitmq rabbitmqctl list_queues name messages_ready messages_unacknowledged consumers durable
exit /b
:brokerfail
powershell -NoProfile -ExecutionPolicy Bypass -File "scripts/Test-Api.ps1" -Mode Broker
exit /b
