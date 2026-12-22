@echo off
rem Builds CgtSupport.exe with the compiler built into Windows. Nothing to install.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:CgtSupport.exe /r:System.Web.Extensions.dll src\*.cs
