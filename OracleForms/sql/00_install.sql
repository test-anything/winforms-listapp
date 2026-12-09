-- تشغيل كل السكربتات بالترتيب:
--   sqlplus clinic/كلمة_المرور@//localhost:1521/FREEPDB1 @00_install.sql
SET DEFINE OFF
SET SERVEROUTPUT ON
WHENEVER SQLERROR EXIT FAILURE
@@01_schema.sql
@@02_lookups_views.sql
@@03_clinic_pkg.sql
@@04_sample_data.sql
PROMPT ===== تم التثبيت بنجاح =====
