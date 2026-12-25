@echo off
rem Compile MyEasyAwtrixNG.exe avec le compilateur fourni avec Windows
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%FW%\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /main:MonHorloge.Program /out:MyEasyAwtrixNG.exe %* /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\WindowsBase.dll" /r:"%FW%\System.Xaml.dll" /r:"%FW%\WPF\UIAutomationTypes.dll" /resource:base\AwtrixNG-Amaury.json,base.AwtrixNG-Amaury.json /resource:base\AwtrixNG-Camille.json,base.AwtrixNG-Camille.json /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:System.Drawing.dll /r:System.Security.dll Core.cs Ui.cs Plus.cs Style.cs Video.cs Lien.cs Recherche.cs Ecran.cs Programme.cs Dessin.cs Pendule.cs Message.cs Sauvegarde.cs Effets.cs Resultats.cs Maj.cs
