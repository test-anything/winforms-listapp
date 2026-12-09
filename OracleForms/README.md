# نسخة Oracle Forms — نظام حجوزات العيادة

| المجلد / الملف | المحتوى |
|---|---|
| `sql/` | سكربتات قاعدة البيانات (الجداول، الـ Sequences، الـ View، حزمة `CLINIC_PKG`، بيانات تجريبية). **مُختبرة على Oracle Database 23ai.** |
| `forms/*_fmb.xml` | الشاشات الأربع جاهزة بصيغة Oracle Forms XML: `CLINIC_MAIN`, `PATIENTS`, `DOCTORS`, `APPOINTMENTS`. |
| `forms/convert_all.bat` / `.sh` | يحوّل ملفات XML إلى `.fmb` (بأداة Oracle `frmxml2f`) ثم يترجمها إلى `.fmx`. |
| `GUIDE.md` | دليل مفصّل لبناء الشاشات يدوياً خطوة بخطوة في Forms Builder (مع كود كل Trigger). |
| `tools/gen_forms_xml.py` | المولّد الذي أنشأ ملفات XML. |
| `tools/check_plsql.py` | يفحص كود PL/SQL داخل الشاشات بترجمته على Oracle حقيقي. |

## الطريقة السريعة (ملفات جاهزة)
1. ثبّت قاعدة البيانات:
   ```
   cd sql
   sqlplus clinic/clinic@//localhost:1521/FREEPDB1 @00_install.sql
   ```
2. انسخ مجلد `forms` إلى جهاز فيه Oracle Forms، عدّل المسار واسم الاتصال في `convert_all.bat`، وشغّله.
   سينتج `CLINIC_MAIN.fmb` و`PATIENTS.fmb` و`DOCTORS.fmb` و`APPOINTMENTS.fmb` (+ ملفات `.fmx`).
3. افتح أي `.fmb` في **Forms Builder** وأكمل العمل عليه عادي (تعديل التصميم، الألوان، إضافة Triggers…).
4. شغّل `CLINIC_MAIN` — منها تفتح باقي الشاشات.

يدوياً لملف واحد: `frmxml2f OVERWRITE=YES PATIENTS_fmb.xml`

## ما تم فحصه وما لم يُفحص
- ✅ سكربتات SQL وحزمة `CLINIC_PKG`: نُفذت واختُبرت على Oracle 23ai (التعارض، منع الحذف، الإحصائيات).
- ✅ كل كود PL/SQL داخل الشاشات (Triggers + Program Units) تُرجم بنجاح على Oracle مع محاكاة دوال Forms.
- ✅ ملفات XML سليمة البنية ومبنية على صيغة مخرجات Oracle الحقيقية (`frmf2xml`).
- ⚠️ **لم يتم تشغيل `frmxml2f` نفسه** (Oracle Forms غير متاح هنا). إذا ظهر خطأ أثناء التحويل
  (مثل `XML-24523` لقيمة خاصية)، أرسل لي رسالة الخطأ وأصلحه فوراً — أو ابنِ الشاشة يدوياً من `GUIDE.md`.

## بعد فتح الشاشات في Forms Builder (تحسينات يُنصح بها)
- **Direction = Right-To-Left** في خصائص الـ Form Module لاتجاه عربي كامل.
- ضبط `NLS_LANG=ARABIC_JORDAN.AL32UTF8` (أو `AMERICAN_AMERICA.AL32UTF8`) في `default.env` حتى يظهر العربي صحيحاً.
- إضافة Scrollbar للكتل الجدولية من **Property Palette** (Show Scroll Bar = Yes).

## مشاركة قاعدة البيانات مع تطبيق ClinicApp (WinForms)
نفس الجداول يستخدمها التطبيقان معاً: في ClinicApp → الإعدادات → اتصال Oracle بنفس المستخدم وقاعدة البيانات.
