@echo off
REM ==================================================================
REM  تحويل ملفات XML إلى .fmb ثم ترجمتها إلى .fmx
REM  شغّله من داخل مجلد forms على جهاز فيه Oracle Forms 12c/14c
REM  عدّل المتغيرين التاليين حسب جهازك:
REM ==================================================================
set FORMS_BIN=C:\Oracle\Middleware\Oracle_Home\user_projects\domains\base_domain\config\fmwconfig\components\FORMS\instances\forms1\bin
set DB=clinic/clinic@CLINICDB

for %%M in (CLINIC_MAIN PATIENTS DOCTORS APPOINTMENTS) do (
  echo ===== %%M =====
  call "%FORMS_BIN%\frmxml2f.cmd" OVERWRITE=YES %%M_fmb.xml
  call "%FORMS_BIN%\frmcmp.cmd" module=%%M.fmb userid=%DB% module_type=form compile_all=yes batch=yes
)
echo.
echo تم. راجع ملفات .err إن ظهرت أخطاء.
pause
