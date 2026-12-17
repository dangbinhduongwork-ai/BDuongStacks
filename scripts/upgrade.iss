// The plan is compiled into Setup and never read from the installation directory.
type
  TPayloadFile = record
    Target, Staged, Digest, Previous, Backup: String;
    Change, Touched: Boolean;
  end;
var
  Plan: array of TPayloadFile;
  Ready, Committed, Extracted: Boolean;
  CreatedDirs: TArrayOfString;
  Progress: TOutputProgressWizardPage;

procedure InitializeWizard;
begin
  Progress := CreateOutputProgressPage('Cài đặt BDuongStacks',
    'Đang kiểm tra và cập nhật các tệp ứng dụng.');
end;

procedure Indicate(const Title, Path: String; Pos, Total: Integer);
begin
  if (Pos mod 8 = 0) or (Pos + 1 = Total) then begin
    Progress.SetText(Title, ExtractFileName(Path));
    Progress.SetProgress(Pos + 1, Total);
  end;
end;

function ProbeOpen(Name: String; Access, Share, Security, Mode, Flags, Template: LongWord): THandle;
  external 'CreateFileW@kernel32.dll stdcall';
function ProbeClose(Handle: THandle): Boolean;
  external 'CloseHandle@kernel32.dll stdcall';

function MoveFileEx(Source, Dest: String; Flags: LongWord): Boolean;
  external 'MoveFileExW@kernel32.dll stdcall';

function CanReplace(const Path: String): Boolean;
var
  Handle: THandle;
begin
  // GENERIC_WRITE | DELETE, share read/write/delete, OPEN_EXISTING, no truncation.
  Handle := ProbeOpen(Path, $40010000, 7, 0, 3, 0, 0);
  Result := Handle <> THandle(-1);
  if Result then ProbeClose(Handle);
end;

function Matches(const Path, Digest: String): Boolean;
begin
  Result := FileExists(Path) and (CompareText(GetSHA256OfFile(Path), Digest) = 0);
end;

function PrepareFiles: String;
var
  Lines: TArrayOfString;
  I, Attempts, Kept: Integer;
  Path, Root: String;
begin
  Result := '';
  Ready := False;
  SetArrayLength(Plan, 0);
  Root := AddBackslash(ExpandConstant('{app}'));
  Path := ExpandConstant('{tmp}\bd-files.txt');
  Kept := 0;
  try
    if not Extracted then begin
      ExtractTemporaryFile('bd-files.txt');
      ExtractTemporaryFiles('{tmp}\bd-payload\*');
      Extracted := True;
    end;
    if not LoadStringsFromFile(Path, Lines) or (GetArrayLength(Lines) = 0) then
      RaiseException('Không đọc được danh sách tệp.');
    SetArrayLength(Plan, GetArrayLength(Lines));
    for I := 0 to GetArrayLength(Plan) - 1 do begin
      Path := Root + Copy(Lines[I], 66, Length(Lines[I]));
      Indicate('Kiểm tra tệp và quyền thay thế…', Path, I, GetArrayLength(Plan));
      Plan[I].Target := Path;
      Plan[I].Staged := ExpandConstant('{tmp}\bd-payload\') + Copy(Lines[I], 66, Length(Lines[I]));
      Plan[I].Digest := Copy(Lines[I], 1, 64);
      if not Matches(Plan[I].Staged, Plan[I].Digest) then
        RaiseException('Tệp trong bộ cài không đúng mã SHA-256.');
      if DirExists(Path) then RaiseException('Đường dẫn đang là thư mục.');
      if FileExists(Path) then begin
        Plan[I].Previous := GetSHA256OfFile(Path);
        Plan[I].Change := CompareText(Plan[I].Previous, Plan[I].Digest) <> 0;
        if Plan[I].Change then begin
          // Allow the in-app updater time to leave the process.
          Attempts := 0;
          while not CanReplace(Path) do begin
            if Attempts >= 12 then RaiseException('Tệp đang được dùng hoặc thiếu quyền ghi.');
            Sleep(200);
            Attempts := Attempts + 1;
          end;
        end else Kept := Kept + 1;
      end else Plan[I].Change := True;
    end;

    Progress.SetText('Sao lưu các tệp cần thay thế…', '');
    Progress.SetProgress(0, 0);
    // No changes in {app} until every replacement can be backed up and verified.
    for I := 0 to GetArrayLength(Plan) - 1 do
      if Plan[I].Change and (Plan[I].Previous <> '') then begin
        Path := Plan[I].Target;
        Plan[I].Backup := ExpandConstant('{tmp}\bd-') + IntToStr(I) + '.bak';
        if not CopyFile(Path, Plan[I].Backup, False) or
           not Matches(Plan[I].Backup, Plan[I].Previous) then
          RaiseException('Không thể sao lưu tệp cũ.');
      end;
    Ready := True;
    Log(Format('BD preflight OK, unchanged=%d', [Kept]));
  except
    Result := 'Chưa thay đổi bản cài. Đóng BDuongStacks và kiểm tra tệp sau, rồi thử lại.' +
      (#13#10) + Path + #13#10 + GetExceptionMessage;
    Log('BD preflight stopped: ' + Result);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Progress.Show;
  try
    Progress.SetText('Đang giải nén gói cài đặt…', '');
    Progress.SetProgress(0, 0);
    Result := PrepareFiles;
  finally
    Progress.Hide;
  end;
end;

procedure EnsureFolder(const Folder: String);
var
  N: Integer;
begin
  if DirExists(Folder) then Exit;
  if (Folder = '') or (ExtractFileDir(Folder) = Folder) then
    RaiseException('Không tìm thấy ổ đĩa cài đặt.');
  EnsureFolder(ExtractFileDir(Folder));
  if not CreateDir(Folder) then RaiseException('Không tạo được thư mục ' + Folder);
  N := GetArrayLength(CreatedDirs);
  SetArrayLength(CreatedDirs, N + 1);
  CreatedDirs[N] := Folder;
end;

// Stage in the same directory so a single rename publishes only complete files.
// New files use no-replace semantics if another process created the target first.
procedure PutFile(const Source, Target, Digest: String; Replace: Boolean);
var
  Temp: String;
  Flags: LongWord;
begin
  EnsureFolder(ExtractFileDir(Target));
  Temp := AddBackslash(ExtractFileDir(Target)) + ExtractFileName(ExpandConstant('{tmp}')) + '.bd-new';
  if not CopyFile(Source, Temp, True) then
    RaiseException('Không thể tạo tệp tạm cho ' + Target);
  try
    if not Matches(Temp, Digest) then
      RaiseException('Không ghi được bản tạm của ' + Target);
    Flags := 8;
    if Replace then Flags := Flags or 1;
    if not MoveFileEx(Temp, Target, Flags) then
      RaiseException('Tệp đang được dùng hoặc thiếu quyền ghi. ' + Target);
  finally
    if FileExists(Temp) then DeleteFile(Temp);
  end;
end;

procedure VerifyPayload;
var
  I: Integer;
begin
  for I := 0 to GetArrayLength(Plan) - 1 do begin
    Indicate('Xác minh toàn bộ bản cài…', Plan[I].Target, I, GetArrayLength(Plan));
    if not Matches(Plan[I].Target, Plan[I].Digest) then
      RaiseException('Không xác minh được tệp đã cài. ' + Plan[I].Target);
  end;
  Log('BD payload verified');
#ifdef SandboxTest
  if ExpandConstant('{param:FailAfterVerify|0}') = '1' then
    RaiseException('BD simulated failure after writes');
#endif
end;

procedure InstallPayload;
var
  I: Integer;
begin
  if not Ready then RaiseException('Thiếu bước kiểm tra bộ cài.');
  for I := 0 to GetArrayLength(Plan) - 1 do begin
    Indicate('Cài các tệp đã thay đổi…', Plan[I].Target, I, GetArrayLength(Plan));
    if Plan[I].Change then begin
      if (Plan[I].Previous <> '') and not Matches(Plan[I].Target, Plan[I].Previous) then
        RaiseException('Tệp đã đổi trong khi cài. ' + Plan[I].Target);
      PutFile(Plan[I].Staged, Plan[I].Target, Plan[I].Digest, Plan[I].Previous <> '');
      Plan[I].Touched := True;
    end;
  end;
  VerifyPayload;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Detail: String;
begin
  if CurStep = ssInstall then begin
    Detail := '';
    Progress.Show;
    try
      try
        InstallPayload;
      finally
        Progress.Hide;
      end;
    except
      Detail := GetExceptionMessage;
      if Detail = '' then Detail := 'Không thể cài đặt.';
    end;
    if Detail <> '' then begin
      Log('BD installation aborted: ' + Detail);
      SuppressibleMsgBox('Đã dừng cài đặt. ' + Detail, mbError, MB_OK, IDOK);
      Abort;
    end;
  end;
  if CurStep = ssPostInstall then Committed := True;
end;

procedure DeinitializeSetup;
var
  I: Integer;
  Path: String;
  Failed: Boolean;
begin
  if not Ready or Committed then Exit;
  // Restore replacements in reverse order if Setup exits before ssPostInstall.
  Failed := False;
  for I := GetArrayLength(Plan) - 1 downto 0 do begin
    if Plan[I].Touched then begin
      Path := Plan[I].Target;
      try
        if Plan[I].Previous <> '' then begin
          if not Matches(Path, Plan[I].Previous) then begin
            PutFile(Plan[I].Backup, Path, Plan[I].Previous, FileExists(Path));
            if not Matches(Path, Plan[I].Previous) then
              RaiseException('Cannot restore');
            Log('BD restored ' + Path);
          end;
        end else if Matches(Path, Plan[I].Digest) and not DeleteFile(Path) then
          RaiseException('Cannot remove new file');
      except
        Failed := True;
        Log('BD restore failed for ' + Path + ' ' + GetExceptionMessage);
      end;
    end;
  end;
  for I := GetArrayLength(CreatedDirs) - 1 downto 0 do RemoveDir(CreatedDirs[I]);
  if Failed then
    SuppressibleMsgBox('Không thể khôi phục đủ các tệp. Đóng ứng dụng rồi chạy lại bộ cài.',
      mbError, MB_OK, IDOK)
  else Log('BD rollback complete');
end;
