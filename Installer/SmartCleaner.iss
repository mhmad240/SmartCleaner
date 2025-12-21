; Inno Setup Script - Smart Cleaner Installer
; يدعم اللغة العربية والتثبيت على Windows

#define MyAppName "Smart Cleaner"
#define MyAppNameAr "سمارت كلينر"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "محمد العمر"
#define MyAppURL "https://github.com/mhmad240/SmartCleaner"
#define MyAppExeName "SmartCleaner.exe"
#define MyAppAssocName "Smart Cleaner Application"
#define MyAppAssocExt ".scproj"
#define MyAppAssocKey StringChange(MyAppAssocName, " ", "") + MyAppAssocExt

[Setup]
; ملاحظة: قيمة AppId تستخدم بشكل فريد لتحديد التطبيق
; لا تغير AppId عند إصدار تحديثات للتطبيق
AppId={{8A8B1C2D-3E4F-5A6B-7C8D-9E0F1A2B3C4D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
;AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
ChangesAssociations=yes
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE.txt
InfoBeforeFile=INFO_ARABIC.txt
; صلاحيات مسؤول مطلوبة لبعض عمليات التنظيف
PrivilegesRequired=admin
OutputDir=Output
OutputBaseFilename=SmartCleaner_v1.0_Setup
SetupIconFile=..\favicon0.ico
Compression=lzma
SolidCompression=yes
WizardStyle=modern
SetupLogging=yes

; إعدادات اللغة
ShowLanguageDialog=yes
; دعم اللغة العربية
[Languages]
Name: "arabic"; MessagesFile: "compiler:Languages\Arabic.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
arabic.CreateDesktopIcon=إنشاء اختصار على سطح المكتب
arabic.CreateQuickLaunchIcon=إنشاء اختصار في شريط المهام السريع
arabic.AutoStartup=تشغيل التطبيق تلقائياً عند بدء النظام

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "quicklaunchicon"; Description: "{cm:CreateQuickLaunchIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked; OnlyBelowVersion: 6.1; Check: not IsAdminInstallMode
Name: "startup"; Description: "{cm:AutoStartup}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\bin\Release\net8.0-windows\win-x64\publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\favicon0.ico"; DestDir: "{app}"; DestName: "icon.ico"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\icon.ico"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\icon.ico"; Tasks: desktopicon
Name: "{userappdata}\Microsoft\Internet Explorer\Quick Launch\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\icon.ico"; Tasks: quicklaunchicon
Name: "{commonstartup}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\icon.ico"; Tasks: startup

[Registry]
; تسجيل ارتباط الملفات
Root: HKA; Subkey: "Software\Classes\{#MyAppAssocExt}"; ValueType: string; ValueName: ""; ValueData: "{#MyAppAssocName}"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\{#MyAppAssocName}"; ValueType: string; ValueName: ""; ValueData: "{#MyAppName}"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\{#MyAppAssocName}\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\{#MyAppExeName},0"
Root: HKA; Subkey: "Software\Classes\{#MyAppAssocName}\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""
Root: HKA; Subkey: "Software\Classes\Applications\{#MyAppExeName}\SupportedTypes"; ValueType: string; ValueName: ".scproj"; ValueData: ""

; إعدادات التطبيق
Root: HKCU; Subkey: "Software\{#MyAppPublisher}\{#MyAppName}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\{#MyAppPublisher}\{#MyAppName}\Settings"; ValueType: string; ValueName: "InstallPath"; ValueData: "{app}"; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\{#MyAppPublisher}\{#MyAppName}\Settings"; ValueType: string; ValueName: "Version"; ValueData: "{#MyAppVersion}"; Flags: uninsdeletevalue

; إضافة إلى قائمة 'إرسال إلى'
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Explorer\CommandStore\shell\SmartCleaner.Open"; ValueType: string; ValueName: ""; ValueData: "فتح بـ {#MyAppName}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Explorer\CommandStore\shell\SmartCleaner.Open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""; Flags: uninsdeletekey

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent runascurrentuser

[UninstallRun]
Filename: "{cmd}"; Parameters: "/C ""taskkill /im {#MyAppExeName} /f /t"; Flags: runhidden

[UninstallDelete]
Type: filesandordirs; Name: "{app}\Logs"
Type: filesandordirs; Name: "{app}\Backups"
Type: filesandordirs; Name: "{app}\Temp"
Type: dirifempty; Name: "{app}"

[Code]
// كود باسكال مخصص للتعامل مع التثبيت
function CheckIsDotNetInstalled(const FrameworkName, Version: string): Boolean;
var
  InstallKey: string;
begin
  InstallKey := 'SOFTWARE\dotnet\Setup\InstalledVersions\' + FrameworkName;
  Result := RegKeyExists(HKLM, InstallKey) or RegKeyExists(HKCU, InstallKey);
end;

function InitializeSetup(): Boolean;
begin
  // التحقق من إصدار .NET
  if not CheckIsDotNetInstalled('Microsoft.NETCore.App', '8.0.0') then
  begin
    MsgBox('يتطلب التطبيق .NET 8.0 Runtime.' + #13#10 +
           'الرجاء تنزيله من موقع Microsoft الرسمي ثم إعادة تشغيل التثبيت.',
           mbError, MB_OK);
    Result := False;
  end
  else
  begin
    Result := True;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    // إنشاء المجلدات الافتراضية بعد التثبيت
    ForceDirectories(ExpandConstant('{userappdata}\SmartCleaner\Logs'));
    ForceDirectories(ExpandConstant('{userappdata}\SmartCleaner\Backups'));
    ForceDirectories(ExpandConstant('{userappdata}\SmartCleaner\Config'));
    
    // نسخ ملفات التكوين الافتراضية (تم تعطيله لأن التطبيق يقوم بإنشائها تلقائياً)
    // FileCopy(ExpandConstant('{app}\config.default.json'), 
    //          ExpandConstant('{userappdata}\SmartCleaner\Config\config.json'), False);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
  begin
    // حذف المجلدات التابعة للتطبيق
    DelTree(ExpandConstant('{userappdata}\SmartCleaner'), True, True, True);
    
    // حذف السجلات من التسجيل
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\SmartCleaner');
  end;
end;