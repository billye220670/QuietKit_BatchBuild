@echo off
echo ========================================
echo 测试批处理脚本
echo ========================================
echo.

echo [1/4] 显示当前目录
cd
echo.

echo [2/4] 显示Git版本
git --version
echo.

echo [3/4] 显示系统时间
echo 当前时间: %date% %time%
echo.

echo [4/4] 调用子命令
call :SubRoutine
echo.

echo ========================================
echo 脚本执行完成！
echo ========================================
exit /b 0

:SubRoutine
echo [子程序] 这是一个子程序输出
echo [子程序] 测试多级调用功能
exit /b 0
