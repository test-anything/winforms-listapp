# دليل بناء نظام حجوزات العيادة باستخدام Oracle Forms Builder

> الإصدار المستهدف: Oracle Forms 12.2.1.4 أو 14.1.2 — قاعدة البيانات Oracle 19c أو أحدث (23ai Free / XE).
> الدليل موجّه لطالب على جهاز Mac يشغّل Windows داخل آلة افتراضية (Parallels / VMware) ويتبع شرح المعلّم.

---

## جدول المحتويات

0. [نظرة عامة وقائمة الوحدات](#0-نظرة-عامة-وقائمة-الوحدات)
1. [المتطلبات والتجهيز](#1-المتطلبات-والتجهيز)
2. [الوحدة DOCTORS.fmb (+ العناصر المشتركة)](#2-الوحدة-doctorsfmb)
3. [الوحدة PATIENTS.fmb](#3-الوحدة-patientsfmb)
4. [الوحدة APPOINTMENTS.fmb](#4-الوحدة-appointmentsfmb)
5. [الوحدة CLINIC_MAIN.fmb (لوحة التحكم)](#5-الوحدة-clinic_mainfmb)
6. [اختياري: المكتبة CLINIC.pll والقائمة CLINIC_MENU.mmb](#6-اختياري-المكتبة-clinicpll-والقائمة-clinic_menummb)
7. [الترجمة (Compile) والتشغيل](#7-الترجمة-compile-والتشغيل)
8. [نصائح التصميم والمظهر](#8-نصائح-التصميم-والمظهر)
9. [قائمة الاختبار](#9-قائمة-الاختبار)
10. [حل المشاكل الشائعة](#10-حل-المشاكل-الشائعة)

---

## 0. نظرة عامة وقائمة الوحدات

نعيد بناء نظام حجوزات العيادة (الذي بُني أصلاً بـ Windows Forms باسم **ClinicApp**) باستخدام **Oracle Forms Builder**.
كل منطق العمل المهم (منع تعارض المواعيد، منع حذف مريض/طبيب لديه مواعيد، الإحصائيات...) موجود داخل قاعدة البيانات في الحزمة `CLINIC_PKG`،
ونحن في Forms نكتفي بالواجهة واستدعاء هذه الحزمة.

### الوحدات التي سنبنيها

| الملف | الوصف |
|---|---|
| `CLINIC_MAIN.fmb` | الشاشة الرئيسية: لوحة التحكم (7 إحصائيات + مواعيد اليوم) وأزرار التنقل |
| `PATIENTS.fmb` | إدارة المرضى + بحث + زر "سجل المواعيد" |
| `DOCTORS.fmb` | إدارة الأطباء |
| `APPOINTMENTS.fmb` | الحجوزات: الأهم — LOV، فلترة، منع التعارض، تغيير الحالة |
| `CLINIC.pll` (اختياري) | مكتبة PL/SQL مشتركة (رسائل، معالجة أخطاء) |
| `CLINIC_MENU.mmb` (اختياري) | قائمة موحّدة للتطبيق |

### كائنات قاعدة البيانات (المصدر: مجلد `OracleForms/sql`)

| الكائن | الأعمدة / الدوال |
|---|---|
| جدول `PATIENTS` | `ID, FULLNAME, PHONE, GENDER, BIRTHDATE, NATIONALID, ADDRESS, NOTES, CREATEDAT` |
| جدول `DOCTORS` | `ID, FULLNAME, SPECIALTY, PHONE, CONSULTATIONFEE, ISACTIVE` |
| جدول `APPOINTMENTS` | `ID, PATIENTID, DOCTORID, STARTTIME, DURATIONMINUTES, STATUS, REASON, NOTES, FEE, CREATEDAT` |
| جداول مرجعية | `APPOINTMENT_STATUS_LK (CODE, NAME_AR)` و `GENDER_LK (CODE, NAME_AR)` |
| View | `V_APPOINTMENTS` (يضم أسماء المريض والطبيب والحالة و`APPT_DATE`) |
| Sequences | `PATIENTS_SEQ`, `DOCTORS_SEQ`, `APPOINTMENTS_SEQ` (تُستدعى من Triggers من نوع BEFORE INSERT) |
| حزمة `CLINIC_PKG` | `has_conflict`, `check_conflict`, `set_status`, `check_patient_delete`, `check_doctor_delete`, `status_name`, `gender_name`, `age_years`, `dashboard_stats` |

قيم الحالة (`STATUS`): `0` مجدول، `1` مؤكد، `2` مكتمل، `3` ملغي، `4` لم يحضر.
قيم الجنس (`GENDER`): `0` ذكر، `1` أنثى.

### يمكن تشغيل التطبيقين معاً

تطبيق **ClinicApp (WinForms)** وتطبيق **Oracle Forms** يستخدمان نفس المخطط (Schema) ونفس أسماء الجداول والأعمدة،
لذلك يمكن أن يعملا في الوقت نفسه على نفس البيانات: ما تحجزه من Forms يظهر في ClinicApp والعكس.
(في ClinicApp اختر نوع قاعدة البيانات Oracle واكتب Service Name مثل `FREEPDB1`.)
ثبّت سكربتات `OracleForms/sql` **قبل** تشغيل ClinicApp حتى لا ينشئ جداوله الخاصة.

---

## 1. المتطلبات والتجهيز

### 1.1 ما الذي تحتاجه؟

1. **قاعدة بيانات Oracle**: إما **Oracle Database 23ai Free** أو **Oracle Database Express Edition (XE)**،
   أو قاعدة جاهزة في مختبر المعلّم (الأسهل — اسأل المعلّم عن `host:port/service`).
2. **Oracle Forms and Reports** (يحتوي **Forms Builder** و**Forms Services**):
   - لإصدار 12.2.1.4: ثبّت أولاً **Oracle Fusion Middleware Infrastructure 12.2.1.4** (مع JDK 8 المدعوم) ثم **Oracle Forms and Reports 12.2.1.4**.
   - لإصدار 14.1.2: ثبّت **Oracle Forms and Reports 14.1.2** فوق Fusion Middleware Infrastructure 14.1.2 مع JDK 17 (حسب جدول الشهادات Certification Matrix).
   - التنزيل من صفحات **Oracle Forms** و**Oracle Fusion Middleware** في موقع `oracle.com` (قسم Downloads، أو **Oracle Software Delivery Cloud** للإصدار 12.2.1.4). يلزم حساب Oracle مجاني.
3. **Windows** (أو Linux): Forms Builder يعمل على Windows/Linux فقط، لا يعمل على macOS مباشرة. لذلك نستخدم آلة Windows افتراضية.
   - ملاحظة لمستخدمي Mac بمعالج Apple Silicon: Windows ARM يشغّل برامج x64 بالمحاكاة، وقد يكون بطيئاً؛ الأفضل استخدام خادم المختبر لقاعدة البيانات وتثبيت Forms Builder فقط محلياً (أو اتبع تعليمات المعلّم).
4. حجم موارد مقترح للآلة الافتراضية: 8 GB RAM، 4 أنوية، 80 GB قرص (إذا ثبّتَّ كل شيء محلياً).

> ملاحظة: تفاصيل المثبّت تختلف قليلاً بين النسخ. اتبع **Installation Guide** الخاص بنسختك. المهم لنا في هذا الدليل أن تعمل الأدوات التالية:
> `SQL*Plus` (أو SQL Developer) + **Forms Builder** (`frmbld.exe`) + طريقة لتشغيل النماذج (Forms Services أو **FSAL**).

### 1.2 إنشاء المستخدم (Schema) `clinic`

اتصل كمدير (SYSDBA) على الـ PDB (وليس CDB$ROOT):

```sql
-- sqlplus sys/كلمة_المرور@//localhost:1521/FREEPDB1 as sysdba
CREATE USER clinic IDENTIFIED BY clinic
  DEFAULT TABLESPACE users
  QUOTA UNLIMITED ON users;

GRANT CREATE SESSION, CREATE TABLE, CREATE SEQUENCE, CREATE VIEW,
      CREATE PROCEDURE, CREATE TRIGGER TO clinic;
```

> في Oracle XE (21c) اسم الخدمة الافتراضي `XEPDB1`؛ وفي 23ai Free هو `FREEPDB1`. وفي مختبر المعلّم سيعطيك اسماً آخر.

### 1.3 تثبيت جداول المشروع

افتح موجّه الأوامر (CMD)، وانتقل إلى مجلد `OracleForms\sql` ثم نفّذ:

```
cd C:\path\to\winforms-listapp\OracleForms\sql
sqlplus clinic/clinic@//localhost:1521/FREEPDB1 @00_install.sql
```

سيشغّل `00_install.sql` بالترتيب:

1. `01_schema.sql` — الجداول والـ Sequences والـ Triggers.
2. `02_lookups_views.sql` — الجداول المرجعية و`V_APPOINTMENTS`.
3. `03_clinic_pkg.sql` — الحزمة `CLINIC_PKG`.
4. `04_sample_data.sql` — بيانات تجريبية (3 أطباء، مريضان، موعدان).

تأكد من النجاح بالاستعلامات التالية:

```sql
SELECT object_name, object_type, status FROM user_objects ORDER BY object_type, object_name;
-- يجب ألا يظهر أي كائن بحالة INVALID
SELECT COUNT(*) FROM doctors;   -- 3
```

لإعادة التثبيت من الصفر: شغّل `99_uninstall.sql` (يحذف كل شيء بما فيه البيانات) ثم `00_install.sql`.

### 1.4 الاتصال من Forms Builder

1. شغّل **Forms Builder** من قائمة Start (مجلد Oracle Forms).
2. من القائمة اختر **File > Connect**.
3. اكتب:
   - **User Name**: `clinic`
   - **Password**: `clinic`
   - **Database**: `//localhost:1521/FREEPDB1` (صيغة Easy Connect)، أو اسم مستعار (Alias) من ملف `tnsnames.ora` إن استخدمته.
4. اضغط **Connect**. تظهر حالة الاتصال في شريط العنوان.

> الصيغة الكاملة مثل `clinic/clinic@//localhost:1521/FREEPDB1` تستخدم في سطر الأوامر (SQL*Plus و`frmcmp`).
> داخل مربع **Connect** اكتب كل حقل على حدة.

### 1.5 دعم اللغة العربية (مهم جداً قبل البدء)

أعمدة النصوص في الجداول من نوع `NVARCHAR2`. ليظهر النص العربي صحيحاً:

1. اضبط متغير **NLS_LANG** على ترميز UTF-8:
   - `ARABIC_JORDAN.AL32UTF8` (يفضَّل: يفعّل الاتجاه من اليمين لليسار وتنسيق التواريخ العربي)
   - أو `AMERICAN_AMERICA.AL32UTF8` (يعرض العربية بدون الاتجاه التلقائي RTL).
2. **في Forms Builder (Windows)**: أضف متغير بيئة نظام `NLS_LANG` (Control Panel > System > Advanced > Environment Variables)
   أو عدّل قيمته في مفتاح السجل الخاص بـ Oracle Home (`HKEY_LOCAL_MACHINE\SOFTWARE\ORACLE\KEY_<اسم_الـHome>`) ثم أعد تشغيل Forms Builder.
3. **في وقت التشغيل (Forms Runtime)**: عدّل ملف `default.env` الخاص بالخادم
   (المسار النموذجي: `DOMAIN_HOME\config\fmwconfig\components\FORMS\instances\forms1\default.env`) وأضف/عدّل السطر:
   ```
   NLS_LANG=ARABIC_JORDAN.AL32UTF8
   ```
   ثم أعد تشغيل خادم Forms (`WLS_FORMS`).
4. في Forms، عناصر الأعمدة من نوع `NVARCHAR2` يجب أن يكون **Data Type = Char** (هذا ما يقترحه المعالج تلقائياً).
5. أعمدة `TIMESTAMP` سنضبط لها **Data Type = DATETIME** (انظر قسم 4).

---

## 2. الوحدة DOCTORS.fmb

هذه أول وحدة نبنيها، وفيها نتعلم النمط الذي سنكرره في الباقي، وفي بدايتها نبني **العناصر المشتركة** (Alerts + Program Units)
التي ننسخها لاحقاً إلى كل وحدة (أو ننقلها للمكتبة `CLINIC.pll` في القسم 6).

### 2.1 إنشاء الوحدة وضبط الخصائص العامة

1. **File > New > Form** (ينشئ MODULE1).
2. في **Object Navigator** اضغط بزر الفأرة الأيمن على MODULE1 > **Property Palette**، واضبط:
   - **Name** = `DOCTORS`
   - **Title** = `الأطباء`
   - **Direction** = `Right-To-Left`
   - **First Navigation Block** = `DOCTORS` (بعد إنشاء الكتلة)
3. احفظ باسم `DOCTORS.fmb` في مجلد العمل (مثلاً `C:\ClinicForms`) — استخدم المجلد نفسه لكل الوحدات.

### 2.2 إنشاء الكتلة DOCTORS بمعالج Data Block Wizard

1. في **Object Navigator** اضغط على **Data Blocks** ثم زر **+** (Create)، أو من القائمة **Tools > Data Block Wizard**.
2. اختر **Table or View** ثم **Next**.
3. اضغط **Browse** > اختر **DOCTORS** (إذا لم يظهر اضغط **Connect** وسجّل الدخول) > حدد **كل الأعمدة**:
   `ID, FULLNAME, SPECIALTY, PHONE, CONSULTATIONFEE, ISACTIVE` > **Next**.
4. اترك الخيار **Create the data block, then call the Layout Wizard** مفعّلاً ثم **Finish**.
5. في **Layout Wizard**:
   - **Canvas**: `New Canvas` (النوع Content)، اسمها `CV_DOCTORS`.
   - **Items**: انقل كل العناصر إلى **Displayed Items**.
   - **Item Settings**: أعطِ كل عنصر **Prompt** بالعربية:

     | الاسم | Prompt | Width (تقريبي) |
     |---|---|---|
     | `ID` | `الرقم` | 40 |
     | `FULLNAME` | `الاسم الكامل` | 180 |
     | `SPECIALTY` | `التخصص` | 120 |
     | `PHONE` | `الهاتف` | 100 |
     | `CONSULTATIONFEE` | `رسوم الكشف` | 80 |
     | `ISACTIVE` | `فعّال` | 40 |

   - **Style**: `Tabular`.
   - **Frame Title**: `قائمة الأطباء`، **Records Displayed** = `10`، فعّل **Display Scrollbar**.
6. **Finish**.

> إن لم يظهر الكانفاس بشكل مناسب: **Tools > Layout Editor** لتحريك الأعمدة وتوسيعها.

### 2.3 خصائص عنصر ID

العنصر `DOCTORS.ID` يُملأ من قاعدة البيانات عبر الـ Trigger `doctors_bi` (يستدعي `doctors_seq.NEXTVAL`) إن كانت قيمته NULL.
لذلك لا نريد من Forms أن يُدخله ولا أن يطلبه من المستخدم. في **Property Palette** للعنصر `DOCTORS.ID`:

| الخاصية | القيمة | السبب |
|---|---|---|
| **Insert Allowed** | `No` | لا يُدرج في جملة INSERT، فيعمل الـ Trigger |
| **Update Allowed** | `No` | المفتاح لا يتغير |
| **Required** | `No` | قد يكون فارغاً قبل الحفظ |
| **Primary Key** | `Yes` | ليستطيع Forms إعادة القراءة/القفل بدقة |
| **DML Returning Value** | `Yes` | يعيد قيمة المعرّف المولَّدة إلى Forms بعد INSERT |
| **Enabled / Keyboard Navigable** | `No` (اختياري) | عرض فقط |

> خاصية **DML Returning Value** تظهر في الفئة **Database** لخصائص العنصر (وتُعتمد لكل كتلة عبر عناصرها).
> بدونها، قد يخطئ Forms في قفل/تحديث السجل الذي أُدرج للتو لأنه لا يعرف قيمة `ID` التي ولّدها الـ Trigger.

كذلك، لأن الأعمدة التالية `NOT NULL DEFAULT`، فإن Forms سيرسل NULL إذا ترك العنصر فارغاً (وهذا يتجاوز الـ DEFAULT ويسبب ORA-01400).
لذلك اضبط **Initial Value** و**Required**:

| العنصر | Initial Value | Required |
|---|---|---|
| `FULLNAME` | — | `Yes` |
| `CONSULTATIONFEE` | `0` | `Yes` |
| `ISACTIVE` | `1` | `Yes` |

### 2.4 تحويل ISACTIVE إلى Check Box

في **Property Palette** للعنصر `DOCTORS.ISACTIVE`:

- **Item Type** = `Check Box`
- **Value When Checked** = `1`
- **Value When Unchecked** = `0`
- **Check Box Mapping of Other Values** = `Not Allowed`
- **Data Type** = `Number`
- **Label** = (فارغ أو `فعّال`)

### 2.5 العناصر المشتركة: Alerts

في **Object Navigator** > **Alerts** > **+** أنشئ تنبيهين:

**`AL_MSG`** (رسالة معلومات):

| الخاصية | القيمة |
|---|---|
| **Title** | `نظام العيادة` |
| **Alert Style** | `Note` (أو `Stop` للأخطاء) |
| **Button 1 Label** | `موافق` |
| **Default Alert Button** | `Button 1` |

**`AL_CONFIRM`** (سؤال نعم/لا):

| الخاصية | القيمة |
|---|---|
| **Title** | `تأكيد` |
| **Alert Style** | `Caution` |
| **Button 1 Label** | `نعم` |
| **Button 2 Label** | `لا` |
| **Default Alert Button** | `Button 2` |

> نص الرسالة (Message) نحدده من الكود عبر `SET_ALERT_PROPERTY(..., ALERT_MESSAGE_TEXT, ...)`.

### 2.6 العناصر المشتركة: Program Units

في **Object Navigator** > **Program Units** > **+** أنشئ (نوع **Procedure** أو **Function**) الوحدات التالية.
ستنسخها في كل وحدة (DOCTORS, PATIENTS, APPOINTMENTS, CLINIC_MAIN) أو تنقلها لـ `CLINIC.pll` لاحقاً.

**`SHOW_MSG`**:

```sql
PROCEDURE show_msg (p_text IN VARCHAR2) IS
  v_btn NUMBER;
BEGIN
  SET_ALERT_PROPERTY('AL_MSG', ALERT_MESSAGE_TEXT, p_text);
  v_btn := SHOW_ALERT('AL_MSG');
END;
```

**`CONFIRM_YES`** (ترجع TRUE عند اختيار "نعم"):

```sql
FUNCTION confirm_yes (p_text IN VARCHAR2) RETURN BOOLEAN IS
  v_btn NUMBER;
BEGIN
  SET_ALERT_PROPERTY('AL_CONFIRM', ALERT_MESSAGE_TEXT, p_text);
  v_btn := SHOW_ALERT('AL_CONFIRM');
  RETURN (v_btn = ALERT_BUTTON1);
END;
```

**`SHOW_ORA_MSG`** (تستخرج الرسالة العربية من نص خطأ Oracle من نوع ORA-2000x):

```sql
PROCEDURE show_ora_msg (p_err_text IN VARCHAR2) IS
  v_pos NUMBER;
  v_end NUMBER;
BEGIN
  -- النص يأتي بالشكل:  ORA-20002: الرسالة...<سطر جديد>ORA-06512: at ...
  v_pos := INSTR(p_err_text, 'ORA-200');
  IF v_pos > 0 THEN
    v_pos := INSTR(p_err_text, ': ', v_pos);
    IF v_pos > 0 THEN
      v_pos := v_pos + 2;
      v_end := INSTR(p_err_text, CHR(10), v_pos);
      IF v_end = 0 THEN
        v_end := LENGTH(p_err_text) + 1;
      END IF;
      show_msg(SUBSTR(p_err_text, v_pos, v_end - v_pos));
      RETURN;
    END IF;
  END IF;
  show_msg(p_err_text);
END;
```

> سنستخدم `show_ora_msg(SQLERRM)` داخل أقسام `EXCEPTION`، و`show_ora_msg(DBMS_ERROR_TEXT)` داخل **ON-ERROR**.

### 2.7 الـ Triggers الخاصة بكتلة DOCTORS

**أ) `PRE-DELETE`** على مستوى الكتلة `DOCTORS` (يمنع حذف طبيب له مواعيد):

```sql
-- Block trigger: DOCTORS > PRE-DELETE
BEGIN
  clinic_pkg.check_doctor_delete(:doctors.id);
EXCEPTION
  WHEN OTHERS THEN
    show_ora_msg(SQLERRM);        -- ORA-20002: لا يمكن حذف الطبيب لوجود مواعيد مرتبطة به
    RAISE FORM_TRIGGER_FAILURE;   -- يلغي عملية الحذف
END;
```

**ب) `WHEN-NEW-FORM-INSTANCE`** على مستوى النموذج (Form-level):

```sql
-- Form trigger: WHEN-NEW-FORM-INSTANCE
BEGIN
  GO_BLOCK('DOCTORS');
  EXECUTE_QUERY;
END;
```

### 2.8 كتلة CONTROL وأزرار الأدوات (Toolbar)

نحتاج كتلة غير مرتبطة بجدول لتحوي الأزرار.

1. **Data Blocks > +** > اختر **Build a new data block manually** > **OK**.
2. **Property Palette** للكتلة: **Name** = `CONTROL`، **Database Data Block** = `No`.
3. افتح **Layout Editor** (Tools > Layout Editor) على الكانفاس `CV_DOCTORS`، واختر الأداة **Button** وارسم 5 أزرار في أعلى الشاشة،
   وللتأكد أنها تنتمي للكتلة `CONTROL` اختر الكتلة من مربع **Block** في شريط الأدوات قبل الرسم.
4. لكل زر اضبط في **Property Palette**:

   | Name | Label | **Mouse Navigate** | **Keyboard Navigable** |
   |---|---|---|---|
   | `BTN_SAVE` | `حفظ` | `No` | `No` |
   | `BTN_NEW` | `جديد` | `No` | `No` |
   | `BTN_DELETE` | `حذف` | `No` | `No` |
   | `BTN_SEARCH` | `بحث` | `No` | `No` |
   | `BTN_EXIT` | `خروج` | `No` | `No` |

   خاصية **Mouse Navigate = No** مهمة كي لا ينتقل المؤشر إلى كتلة CONTROL عند النقر فيفقد السجل الحالي تركيزه.

5. أنشئ **WHEN-BUTTON-PRESSED** لكل زر (بزر الفأرة الأيمن على الزر > **SmartTriggers** > **WHEN-BUTTON-PRESSED**):

```sql
-- CONTROL.BTN_SAVE
BEGIN
  GO_BLOCK('DOCTORS');
  COMMIT_FORM;
  IF FORM_SUCCESS THEN
    show_msg('تم الحفظ بنجاح');
  END IF;
END;
```

```sql
-- CONTROL.BTN_NEW
BEGIN
  GO_BLOCK('DOCTORS');
  CREATE_RECORD;
  GO_ITEM('DOCTORS.FULLNAME');
END;
```

```sql
-- CONTROL.BTN_DELETE
BEGIN
  GO_BLOCK('DOCTORS');
  IF :SYSTEM.RECORD_STATUS = 'NEW' THEN
    CLEAR_RECORD;                        -- سجل لم يُحفظ بعد: يكفي مسحه
  ELSIF confirm_yes('هل تريد حذف هذا الطبيب؟') THEN
    DELETE_RECORD;
    COMMIT_FORM;                         -- ينفّذ PRE-DELETE ثم DELETE في قاعدة البيانات
  END IF;
END;
```

```sql
-- CONTROL.BTN_SEARCH  (وضع الاستعلام: اكتب شرطاً في الحقول ثم نفّذ)
BEGIN
  GO_BLOCK('DOCTORS');
  IF :SYSTEM.MODE = 'ENTER-QUERY' THEN
    EXECUTE_QUERY;                       -- بعد كتابة معايير البحث (مثلاً %باطنية%)
  ELSE
    ENTER_QUERY;
  END IF;
END;
```

```sql
-- CONTROL.BTN_EXIT
BEGIN
  EXIT_FORM;                             -- يسأل عن حفظ التغييرات إن وُجدت
END;
```

> لاحظ أن زر الحذف يستدعي `COMMIT_FORM` بعد `DELETE_RECORD`؛ في تلك اللحظة يُنفَّذ `PRE-DELETE`.
> إذا فشل (لوجود مواعيد) فإن `RAISE FORM_TRIGGER_FAILURE` تلغي الحذف ويبقى السجل معلَّماً، فاضغط **Records > Clear** أو أعد الاستعلام.
> الأفضل أن تضيف في الفرع الفاشل الاستعلام من جديد: بعد `COMMIT_FORM` إذا كانت `NOT FORM_SUCCESS` نفّذ `CLEAR_BLOCK(NO_VALIDATE); EXECUTE_QUERY;`.

صيغة أكثر أماناً لزر الحذف:

```sql
-- CONTROL.BTN_DELETE (نسخة أكثر أماناً)
BEGIN
  GO_BLOCK('DOCTORS');
  IF :SYSTEM.RECORD_STATUS = 'NEW' THEN
    CLEAR_RECORD;
  ELSIF confirm_yes('هل تريد حذف هذا الطبيب؟') THEN
    DELETE_RECORD;
    COMMIT_FORM;
    IF NOT FORM_SUCCESS THEN
      CLEAR_BLOCK(NO_VALIDATE);          -- تجاهل التغييرات المعلقة
      EXECUTE_QUERY;                     -- أعد عرض الأطباء كما هم في القاعدة
    END IF;
  END IF;
END;
```

### 2.9 ON-ERROR على مستوى النموذج

لإظهار أخطاء `ORA-2000x` العربية بدل رسائل `FRM-40508`/`FRM-40735` المبهمة، أنشئ **Form-level trigger** باسم **ON-ERROR**:

```sql
-- Form trigger: ON-ERROR
DECLARE
  v_frm_code NUMBER       := ERROR_CODE;
  v_frm_type VARCHAR2(3)  := ERROR_TYPE;
  v_ora_code NUMBER       := ABS(NVL(DBMS_ERROR_CODE, 0));
BEGIN
  IF v_ora_code BETWEEN 20000 AND 20999 THEN
    -- أخطاء منطق العمل في CLINIC_PKG (ORA-20001 .. ORA-20004)
    show_ora_msg(DBMS_ERROR_TEXT);
  ELSIF v_ora_code = 1400 THEN
    show_msg('يوجد حقل إلزامي فارغ (ORA-01400)');
  ELSIF v_ora_code = 2292 THEN
    show_msg('لا يمكن الحذف لوجود سجلات مرتبطة');
  ELSIF v_ora_code = 2291 THEN
    show_msg('القيمة المختارة غير موجودة في الجدول المرتبط');
  ELSIF v_ora_code = 1 THEN
    show_msg('القيمة مكررة (انتهاك قيد فريد)');
  ELSE
    show_msg(v_frm_type || '-' || TO_CHAR(v_frm_code) || ': ' || ERROR_TEXT);
  END IF;
END;
```

> داخل **ON-ERROR** يتم اعتراض كل الأخطاء، وبالتالي فإن الرسائل الافتراضية لن تظهر. استعمل الفرع `ELSE` لعرض أي خطأ آخر كما هو.
> `DBMS_ERROR_CODE` و`DBMS_ERROR_TEXT` صالحتان داخل **ON-ERROR** فقط (أو مباشرة بعد خطأ ORA).

### 2.10 تشغيل أول اختبار

اضغط **Ctrl+R** (Run Form) أو راجع القسم 7. يجب أن تظهر الأطباء الثلاثة. جرّب: جديد > اكتب اسماً > حفظ ثم لاحظ ظهور الرقم (ID) تلقائياً.

---

## 3. الوحدة PATIENTS.fmb

### 3.1 الإنشاء

1. **File > New > Form** ثم **Property Palette**: **Name** = `PATIENTS`، **Title** = `المرضى`، **Direction** = `Right-To-Left`، احفظ `PATIENTS.fmb`.
2. انسخ من DOCTORS: الـ Alerts (`AL_MSG`, `AL_CONFIRM`) والـ Program Units (`SHOW_MSG`, `CONFIRM_YES`, `SHOW_ORA_MSG`) وكذلك **ON-ERROR** الخاص بالنموذج.
   (النسخ: في **Object Navigator** اسحب العنصر من نافذة DOCTORS إلى نافذة PATIENTS، أو انسخه والصقه.)

### 3.2 الكتلة PATIENTS بتخطيط جدولي (Tabular)

نختار قائمة جدولية مع حقل بحث في كتلة CONTROL.

1. **Data Block Wizard** > **Table or View** > **PATIENTS** > الأعمدة: `ID, FULLNAME, PHONE, GENDER, BIRTHDATE, NATIONALID, ADDRESS, NOTES`.
   (لا تختَر `CREATEDAT`: عندها يملؤه الـ Trigger `patients_bi` بـ `SYSTIMESTAMP`.)
2. **Layout Wizard**: **Style** = `Tabular`، **Records Displayed** = `10`، **Display Scrollbar**.
   Prompts بالعربية:

   | الاسم | Prompt |
   |---|---|
   | `ID` | `الرقم` |
   | `FULLNAME` | `الاسم الكامل` |
   | `PHONE` | `الهاتف` |
   | `GENDER` | `الجنس` |
   | `BIRTHDATE` | `تاريخ الميلاد` |
   | `NATIONALID` | `الرقم الوطني` |
   | `ADDRESS` | `العنوان` |
   | `NOTES` | `ملاحظات` |

3. عنصر `ID`: نفس إعدادات DOCTORS (**Insert Allowed = No**, **Update Allowed = No**, **Required = No**, **Primary Key = Yes**, **DML Returning Value = Yes**).
4. عناصر نصية طويلة (`ADDRESS`, `NOTES`): اجعل **Width** صغيراً (مثلاً 120) مع إبقاء **Maximum Length** (500/1000)؛ يمكن التمرير داخل الحقل. (يمكن لاحقاً إضافة Tab Canvas للتفاصيل.)
5. `BIRTHDATE`: **Format Mask** = `DD/MM/YYYY`.

### 3.3 عنصر GENDER كقائمة (Poplist)

الاسم `PATIENTS.GENDER` (رقم، 0 أو 1، `NOT NULL`). في **Property Palette**:

- **Item Type** = `List Item`
- **List Style** = `Poplist`
- **Data Type** = `Number`
- **Initial Value** = `0` و**Required** = `Yes`
- **Elements in List** (اضغط على `...`):

  | List Element | List Item Value |
  |---|---|
  | `ذكر` | `0` |
  | `أنثى` | `1` |

- **Mapping of Other Values** = (فارغ).

### 3.4 عنصر العمر AGE (غير مرتبط بقاعدة البيانات)

1. أضف عنصراً جديداً في كتلة `PATIENTS` (Object Navigator > Items > +):
   - **Name** = `AGE`، **Item Type** = `Display Item`، **Data Type** = `Number`
   - **Database Item** = `No`، **Prompt** = `العمر`، **Canvas** = `CV_PATIENTS`، ضعه بجانب `BIRTHDATE`.
2. **Block trigger `POST-QUERY`** على الكتلة `PATIENTS`:

```sql
-- Block trigger: PATIENTS > POST-QUERY
BEGIN
  :patients.age := clinic_pkg.age_years(:patients.birthdate);
END;
```

3. لتحديث العمر عند تعديل تاريخ الميلاد، **Item trigger `WHEN-VALIDATE-ITEM`** على `PATIENTS.BIRTHDATE`:

```sql
-- Item trigger: PATIENTS.BIRTHDATE > WHEN-VALIDATE-ITEM
BEGIN
  :patients.age := clinic_pkg.age_years(:patients.birthdate);
END;
```

> الدالة `clinic_pkg.age_years` ترجع `NUMBER` فيمكن استدعاؤها مباشرة من Forms.
> أما الدالتان `status_name` و`gender_name` فترجعان `NVARCHAR2`، وقد لا يتعامل معهما PL/SQL داخل Forms بسهولة؛
> لذلك نستعمل بدلهما `SELECT ... INTO` أو القوائم كما سنفعل في هذا الدليل.

### 3.5 كتلة CONTROL والبحث

1. أنشئ كتلة يدوية `CONTROL` (Database Data Block = No) على `CV_PATIENTS` وفيها:

   | الاسم | النوع | Data Type | Prompt |
   |---|---|---|---|
   | `SEARCH_TEXT` | Text Item | Char (Max 100) | `بحث (اسم / هاتف)` |
   | `BTN_SEARCH` | Button | — | `بحث` |
   | `BTN_CLEAR` | Button | — | `مسح البحث` |
   | `BTN_SAVE`, `BTN_NEW`, `BTN_DELETE`, `BTN_EXIT` | Buttons | — | `حفظ / جديد / حذف / خروج` |
   | `BTN_APPTS` | Button | — | `سجل المواعيد` |

   كل الأزرار: **Mouse Navigate = No**، **Keyboard Navigable = No**.

2. أنشئ **Program Unit** باسم `DO_SEARCH`:

```sql
PROCEDURE do_search IS
BEGIN
  GO_BLOCK('PATIENTS');
  CLEAR_BLOCK(ASK_COMMIT);               -- يسأل عن حفظ تغييرات معلّقة

  -- الإشارة إلى عناصر CONTROL مباشرة داخل الشرط مدعومة في DEFAULT_WHERE
  SET_BLOCK_PROPERTY('PATIENTS', DEFAULT_WHERE,
    '(:control.search_text IS NULL '
    || 'OR UPPER(fullname) LIKE ''%'' || UPPER(:control.search_text) || ''%'' '
    || 'OR phone LIKE ''%'' || :control.search_text || ''%'' '
    || 'OR nationalid LIKE ''%'' || :control.search_text || ''%'')');
  SET_BLOCK_PROPERTY('PATIENTS', ORDER_BY, 'fullname');

  EXECUTE_QUERY;
END;
```

> ملاحظة على علامات الاقتباس: داخل نص PL/SQL كل علامة `'` تُكتب مضاعفة `''`.
> وجود `:control.search_text` كمتغير ربط (Bind Variable) داخل الشرط يتيح لـ Forms استبدال قيمته وقت التنفيذ بدل لصقها في النص (آمن من SQL Injection).

```sql
-- CONTROL.BTN_SEARCH
BEGIN
  do_search;
END;
```

```sql
-- CONTROL.BTN_CLEAR
BEGIN
  :control.search_text := NULL;
  do_search;
END;
```

كما يمكنك إضافة **WHEN-VALIDATE-ITEM** على `CONTROL.SEARCH_TEXT` يستدعي `do_search`، أو **KEY-NEXT-ITEM** ليبحث عند ضغط Enter.

3. أزرار الأدوات (`حفظ / جديد / حذف / خروج`) كما في DOCTORS مع استبدال `'DOCTORS'` بـ `'PATIENTS'` (وعبارة الحذف "هل تريد حذف هذا المريض؟").

### 3.6 Triggers

```sql
-- Block trigger: PATIENTS > PRE-DELETE
BEGIN
  clinic_pkg.check_patient_delete(:patients.id);
EXCEPTION
  WHEN OTHERS THEN
    show_ora_msg(SQLERRM);        -- ORA-20002: لا يمكن حذف المريض لوجود مواعيد مرتبطة به
    RAISE FORM_TRIGGER_FAILURE;
END;
```

```sql
-- Form trigger: WHEN-NEW-FORM-INSTANCE
BEGIN
  do_search;                      -- بدون نص بحث = كل المرضى
END;
```

اضبط **First Navigation Block** للنموذج = `PATIENTS`، و**Direction** للنموذج = `Right-To-Left`.

### 3.7 زر "سجل المواعيد" وتمرير معرّف المريض

الفكرة: ننشئ **Parameter List** فيه `P_PATIENT_ID` ونستدعي `APPOINTMENTS` بـ `CALL_FORM` (نموذج مُستدعى فوق الحالي، وعند إغلاقه نعود إلى المرضى).

```sql
-- CONTROL.BTN_APPTS
DECLARE
  pl_id PARAMLIST;
BEGIN
  GO_BLOCK('PATIENTS');
  IF :patients.id IS NULL THEN
    show_msg('اختر مريضاً محفوظاً أولاً');
    RETURN;
  END IF;

  -- احفظ أي تغييرات معلّقة قبل الانتقال
  IF :SYSTEM.FORM_STATUS = 'CHANGED' THEN
    COMMIT_FORM;
    IF NOT FORM_SUCCESS THEN
      RETURN;
    END IF;
  END IF;

  -- أعد إنشاء قائمة المعاملات
  pl_id := GET_PARAMETER_LIST('PL_APPT');
  IF NOT ID_NULL(pl_id) THEN
    DESTROY_PARAMETER_LIST(pl_id);
  END IF;
  pl_id := CREATE_PARAMETER_LIST('PL_APPT');
  ADD_PARAMETER(pl_id, 'P_PATIENT_ID', TEXT_PARAMETER, TO_CHAR(:patients.id));

  CALL_FORM('APPOINTMENTS', NO_HIDE, NO_REPLACE, NO_QUERY_ONLY, pl_id);
END;
```

> يجب أن يكون في نموذج `APPOINTMENTS` معامل (Parameter) باسم `P_PATIENT_ID` (نفس الاسم تماماً)، وسننشئه في القسم 4.
> `CALL_FORM` ينتظر حتى يُغلق النموذج المستدعى ثم تُكمل الأسطر التي بعده.
> يوجد بديلان: `OPEN_FORM` (نماذج متعددة متزامنة) و`NEW_FORM` (يستبدل النموذج الحالي). في هذا المشروع نستخدم `CALL_FORM` لبساطته.

---

## 4. الوحدة APPOINTMENTS.fmb

أهم وحدة: كتلة الحجوزات + فلترة + LOV + منع التعارض + تغيير الحالة.

### 4.1 الإنشاء والمعاملات

1. **File > New > Form**: **Name** = `APPOINTMENTS`، **Title** = `الحجوزات`، **Direction** = `Right-To-Left`. احفظ `APPOINTMENTS.fmb`.
2. انسخ `AL_MSG` و`AL_CONFIRM` و`SHOW_MSG` و`CONFIRM_YES` و`SHOW_ORA_MSG` و`ON-ERROR` (من القسم 2).
3. أنشئ **Parameter** (Object Navigator > **Parameters** > **+**):
   - **Name** = `P_PATIENT_ID`، **Data Type** = `Number`، **Default Value** = (فارغ).

### 4.2 الكتلة APPOINTMENTS (على الجدول وليس الـ View)

1. **Data Block Wizard** > **Table or View** > **APPOINTMENTS** > اختر الأعمدة:
   `ID, PATIENTID, DOCTORID, STARTTIME, DURATIONMINUTES, STATUS, REASON, NOTES, FEE`
   (لا تختَر `CREATEDAT`؛ يملؤه الـ Trigger `appointments_bi`.)
2. **Layout Wizard**: **Style** = `Tabular`، **Records Displayed** = `8`، **Scrollbar** = نعم، كانفاس `CV_APPOINTMENTS`.
   Prompts:

   | الاسم | Prompt |
   |---|---|
   | `ID` | `الرقم` |
   | `PATIENTID` | `رقم المريض` |
   | `DOCTORID` | `رقم الطبيب` |
   | `STARTTIME` | `الموعد` |
   | `DURATIONMINUTES` | `المدة (دقيقة)` |
   | `STATUS` | `الحالة` |
   | `REASON` | `سبب الزيارة` |
   | `NOTES` | `ملاحظات` |
   | `FEE` | `الرسوم` |

3. عنصر `ID`: **Insert Allowed = No**, **Update Allowed = No**, **Required = No**, **Primary Key = Yes**, **DML Returning Value = Yes**.

### 4.3 عناصر العرض غير المرتبطة بقاعدة البيانات

أضف عنصرين `Display Item` (Character) بخاصية **Database Item = No** ورتّبهما بجانب `PATIENTID` و`DOCTORID`:

| الاسم | Prompt | Width |
|---|---|---|
| `PATIENT_NAME` | `المريض` | 150 |
| `DOCTOR_NAME` | `الطبيب` | 150 |

(يمكن إخفاء `PATIENTID` و`DOCTORID` برقم عرض صغير 40 أو جعل **Visible = No** بعد إتمام الـ LOV.)

وأضف عنصراً مخفياً للتحذير: `WARNED_PAST` (Text Item, Char 1, **Database Item = No**, **Visible = No**) سيُستخدم مرة واحدة لتحذير الموعد في الماضي.

**Block trigger `POST-QUERY`**:

```sql
-- Block trigger: APPOINTMENTS > POST-QUERY
BEGIN
  BEGIN
    SELECT TO_CHAR(fullname) INTO :appointments.patient_name
      FROM patients WHERE id = :appointments.patientid;
  EXCEPTION WHEN NO_DATA_FOUND THEN
    :appointments.patient_name := NULL;
  END;

  BEGIN
    SELECT TO_CHAR(fullname) INTO :appointments.doctor_name
      FROM doctors WHERE id = :appointments.doctorid;
  EXCEPTION WHEN NO_DATA_FOUND THEN
    :appointments.doctor_name := NULL;
  END;
END;
```

> استخدمنا `TO_CHAR(...)` لتحويل `NVARCHAR2` إلى `VARCHAR2` (مع قاعدة بيانات بترميز AL32UTF8 لا يضيع شيء)، وهذا يتجنب مشاكل Forms مع النوع `NVARCHAR2`.

### 4.4 أنواع بيانات التاريخ والأرقام

`APPOINTMENTS.STARTTIME`:

- **Data Type** = `DATETIME`
- **Format Mask** = `DD/MM/YYYY HH24:MI`
- **Maximum Length** = `16`
- **Required** = `Yes`

> العمود `TIMESTAMP` يظهر في Forms كنوع `DATETIME`؛ لا تتركه `DATE` فقط وإلا ضاعت الساعة.
> إذا ظهر Data Type خاطئ بعد المعالج غيّره يدوياً.

`APPOINTMENTS.DURATIONMINUTES`: **Data Type** = `Number`، **Initial Value** = `30`، **Required** = `Yes`.
`APPOINTMENTS.FEE`: **Data Type** = `Number`، **Format Mask** = `999G990D00` (أو `FM999990.00`)، **Initial Value** = `0`، **Required** = `Yes`.

### 4.5 القائمة STATUS (Poplist)

`APPOINTMENTS.STATUS` (`NOT NULL` ورقم من 0 إلى 4):

- **Item Type** = `List Item`، **List Style** = `Poplist`، **Data Type** = `Number`
- **Initial Value** = `0`، **Required** = `Yes`
- **Elements in List**:

  | List Element | List Item Value |
  |---|---|
  | `مجدول` | `0` |
  | `مؤكد` | `1` |
  | `مكتمل` | `2` |
  | `ملغي` | `3` |
  | `لم يحضر` | `4` |

**بديل ديناميكي (من جدول `APPOINTMENT_STATUS_LK`)**: أنشئ **Record Group** باسم `RG_STATUS` من نوع Query بالاستعلام
`SELECT TO_CHAR(name_ar), TO_CHAR(code) FROM appointment_status_lk ORDER BY code`
(العمود الأول هو النص المعروض والثاني هو القيمة)، ثم في **WHEN-NEW-FORM-INSTANCE**:

```sql
DECLARE
  v_rg  RECORDGROUP;
  v_err NUMBER;
BEGIN
  v_rg := FIND_GROUP('RG_STATUS');
  v_err := POPULATE_GROUP(v_rg);
  IF v_err = 0 THEN
    CLEAR_LIST('APPOINTMENTS.STATUS');
    POPULATE_LIST('APPOINTMENTS.STATUS', 'RG_STATUS');
  END IF;
END;
```

> في هذه الحالة اترك **Elements in List** فارغة أثناء التصميم أو أبقِ عنصراً واحداً مؤقتاً (Forms يشترط عنصراً واحداً على الأقل).
> الأبسط والأضمن للطالب: استخدم القائمة الثابتة أعلاه.

### 4.6 قائمتا LOV

**LOV_PATIENTS**: في **Object Navigator** > **LOVs** > **+** > **New** > اختر **Build a new record group based on a query** > **LOV Wizard**:

1. الاستعلام:
   ```sql
   SELECT id, TO_CHAR(fullname) fullname, TO_CHAR(phone) phone FROM patients ORDER BY fullname
   ```
2. **Column Mapping**: اضغط على كل عمود وحدد **Return Item**:
   - `ID` → `APPOINTMENTS.PATIENTID`
   - `FULLNAME` → `APPOINTMENTS.PATIENT_NAME`
   - `PHONE` → (لا شيء)
3. عناوين الأعمدة (**Column Title**): `الرقم`، `الاسم`، `الهاتف`.
4. **LOV Title**: `اختيار مريض`، **Width/Height** مناسبة (مثلاً 400×300).
5. **Advanced**: **Automatic Refresh**/**Automatic Select** افتراضيان.
6. اضبط **Name** = `LOV_PATIENTS`.

**LOV_DOCTORS** (الأطباء الفعّالين فقط):

1. الاستعلام:
   ```sql
   SELECT id, TO_CHAR(fullname) fullname, TO_CHAR(specialty) specialty, consultationfee
     FROM doctors
    WHERE isactive = 1
    ORDER BY fullname
   ```
2. **Column Mapping**:
   - `ID` → `APPOINTMENTS.DOCTORID`
   - `FULLNAME` → `APPOINTMENTS.DOCTOR_NAME`
   - `SPECIALTY` → (لا شيء)
   - `CONSULTATIONFEE` → `APPOINTMENTS.FEE`
3. **Name** = `LOV_DOCTORS`، العناوين: `الرقم`، `الطبيب`، `التخصص`، `الرسوم`.

**ربط القوائم بالعناصر** (Property Palette):

| العنصر | **List of Values** | **Validate from List** | ملاحظة |
|---|---|---|---|
| `APPOINTMENTS.PATIENTID` | `LOV_PATIENTS` | `Yes` | اضغط **F9** لفتح القائمة (أو زر List) |
| `APPOINTMENTS.DOCTORID` | `LOV_DOCTORS` | `Yes` | |

> بما أن الـ LOV تعيد `FEE` عند اختيار الطبيب، سيُكتب الرسم تلقائياً بسعر كشف الطبيب. يمكن تعديله يدوياً بعدها.
> لو غيّرتَ الطبيب في موعد قديم سيُستبدل الرسم بالسعر الجديد، وهذا مقبول للمشروع الدراسي.

لإظهار زر قائمة بجانب الحقل: **Item Type** يبقى Text Item، وأضف في **Layout** زراً صغيراً `...` يستدعي
`GO_ITEM('APPOINTMENTS.PATIENTID'); DO_KEY('LIST_VALUES');`. أو اكتفِ بـ F9.

**قيم افتراضية للسجل الجديد** — **Block trigger `WHEN-CREATE-RECORD`**:

```sql
-- Block trigger: APPOINTMENTS > WHEN-CREATE-RECORD
BEGIN
  :appointments.status := 0;
  :appointments.durationminutes := 30;
  :appointments.fee := NVL(:appointments.fee, 0);
  :appointments.warned_past := NULL;

  -- القادم من نموذج المرضى (زر "سجل المواعيد"): ثبّت المريض
  IF :parameter.p_patient_id IS NOT NULL THEN
    :appointments.patientid := :parameter.p_patient_id;
    BEGIN
      SELECT TO_CHAR(fullname) INTO :appointments.patient_name
        FROM patients WHERE id = :parameter.p_patient_id;
    EXCEPTION WHEN NO_DATA_FOUND THEN
      NULL;
    END;
  END IF;
END;
```

### 4.7 التحقق: WHEN-VALIDATE-RECORD

**Block trigger `WHEN-VALIDATE-RECORD`** على `APPOINTMENTS`:

```sql
-- Block trigger: APPOINTMENTS > WHEN-VALIDATE-RECORD
BEGIN
  -- 1) حقول إلزامية
  IF :appointments.patientid IS NULL THEN
    show_msg('اختر المريض');
    GO_ITEM('APPOINTMENTS.PATIENTID');
    RAISE FORM_TRIGGER_FAILURE;
  END IF;
  IF :appointments.doctorid IS NULL THEN
    show_msg('اختر الطبيب');
    GO_ITEM('APPOINTMENTS.DOCTORID');
    RAISE FORM_TRIGGER_FAILURE;
  END IF;
  IF :appointments.starttime IS NULL THEN
    show_msg('أدخل تاريخ ووقت الموعد');
    GO_ITEM('APPOINTMENTS.STARTTIME');
    RAISE FORM_TRIGGER_FAILURE;
  END IF;
  IF NVL(:appointments.durationminutes, 0) NOT BETWEEN 5 AND 480 THEN
    show_msg('المدة يجب أن تكون بين 5 و 480 دقيقة');
    GO_ITEM('APPOINTMENTS.DURATIONMINUTES');
    RAISE FORM_TRIGGER_FAILURE;
  END IF;

  -- 2) منع تعارض مواعيد الطبيب (إلا إذا كان الموعد ملغياً)
  IF NVL(:appointments.status, 0) <> 3 THEN
    IF clinic_pkg.has_conflict(:appointments.doctorid,
                               :appointments.starttime,
                               :appointments.durationminutes,
                               :appointments.id) = 'Y' THEN
      show_msg('يوجد موعد آخر للطبيب في نفس الوقت');
      GO_ITEM('APPOINTMENTS.STARTTIME');
      RAISE FORM_TRIGGER_FAILURE;
    END IF;
  END IF;

  -- 3) تحذير: موعد في الماضي (للسجل الجديد غير المحفوظ فقط، ومرة واحدة)
  --    ملاحظة: السجل الذي بدأ المستخدم بتعبئته تكون حالته 'INSERT' وليس 'NEW'
  IF :SYSTEM.RECORD_STATUS IN ('NEW', 'INSERT')
     AND :appointments.starttime < SYSDATE
     AND NVL(:appointments.warned_past, 'N') <> 'Y' THEN
    IF confirm_yes('الموعد في وقت سابق. هل تريد المتابعة؟') THEN
      :appointments.warned_past := 'Y';
    ELSE
      GO_ITEM('APPOINTMENTS.STARTTIME');
      RAISE FORM_TRIGGER_FAILURE;
    END IF;
  END IF;
END;
```

**شبكة أمان على مستوى الخادم**: تتبع Forms قد يسمح بسباق بين مستخدمين، لذا أضف أيضاً الفحص عند الحفظ نفسه.
**Block trigger `PRE-INSERT`** وكذلك **`PRE-UPDATE`**:

```sql
-- Block triggers: APPOINTMENTS > PRE-INSERT  و  PRE-UPDATE  (نفس الكود)
BEGIN
  IF NVL(:appointments.status, 0) <> 3 THEN
    clinic_pkg.check_conflict(:appointments.doctorid,
                              :appointments.starttime,
                              :appointments.durationminutes,
                              :appointments.id);
  END IF;
EXCEPTION
  WHEN OTHERS THEN
    show_ora_msg(SQLERRM);          -- ORA-20001: يوجد موعد آخر للطبيب في نفس الوقت
    RAISE FORM_TRIGGER_FAILURE;
END;
```

### 4.8 كتلة CONTROL: الفلترة والأزرار

أنشئ كتلة يدوية `CONTROL` (Database Data Block = No) على `CV_APPOINTMENTS`، وأضف:

| الاسم | النوع | Data Type | Prompt / Label | ملاحظات |
|---|---|---|---|---|
| `DATE_FROM` | Text Item | Date | `من تاريخ` | **Format Mask** = `DD/MM/YYYY` |
| `DATE_TO` | Text Item | Date | `إلى تاريخ` | `DD/MM/YYYY` |
| `DOCTOR_ID` | Text Item | Number | `الطبيب` | **List of Values** = `LOV_FILTER_DOCTORS` |
| `DOCTOR_NAME` | Display Item | Char | — | يعرض اسم الطبيب المختار |
| `STATUS_FILTER` | List Item (Poplist) | Number | `الحالة` | العناصر: `الكل`=`-1`, `مجدول`=`0`, `مؤكد`=`1`, `مكتمل`=`2`, `ملغي`=`3`, `لم يحضر`=`4`؛ **Initial Value** = `-1` |
| `SEARCH_TEXT` | Text Item | Char | `بحث` | بحث بالسبب أو اسم المريض |
| `BTN_SEARCH` | Button | — | `بحث` | |
| `BTN_TODAY` | Button | — | `اليوم` | |
| `BTN_WEEK` | Button | — | `هذا الأسبوع` | (7 أيام من اليوم) |
| `BTN_ALL` | Button | — | `الكل` | |
| `BTN_CONFIRM` | Button | — | `تأكيد` | |
| `BTN_COMPLETE` | Button | — | `إكمال` | |
| `BTN_CANCEL` | Button | — | `إلغاء` | |
| `BTN_NOSHOW` | Button | — | `لم يحضر` | |
| `BTN_SAVE`, `BTN_NEW`, `BTN_DELETE`, `BTN_EXIT` | Buttons | — | `حفظ / جديد / حذف / خروج` | |

كل الأزرار: **Mouse Navigate = No** و**Keyboard Navigable = No**.

**LOV_FILTER_DOCTORS**: LOV ثالثة تعيد `ID` إلى `CONTROL.DOCTOR_ID` و`FULLNAME` إلى `CONTROL.DOCTOR_NAME`:

```sql
SELECT id, TO_CHAR(fullname) fullname FROM doctors ORDER BY fullname
```

ولمسح فلتر الطبيب، اجعل `CONTROL.DOCTOR_ID` **Validate from List = No**، وأضف **WHEN-VALIDATE-ITEM** عليه:

```sql
-- CONTROL.DOCTOR_ID > WHEN-VALIDATE-ITEM
BEGIN
  IF :control.doctor_id IS NULL THEN
    :control.doctor_name := NULL;
  END IF;
END;
```

#### الإجراء DO_SEARCH

Program Unit في هذا النموذج:

```sql
PROCEDURE do_search IS
BEGIN
  GO_BLOCK('APPOINTMENTS');
  CLEAR_BLOCK(ASK_COMMIT);             -- يسأل عن حفظ التغييرات المعلقة

  -- Forms يقبل :control.xxx و :parameter.xxx داخل DEFAULT_WHERE ويستبدلها وقت التنفيذ
  SET_BLOCK_PROPERTY('APPOINTMENTS', DEFAULT_WHERE,
        '(:control.date_from IS NULL OR starttime >= :control.date_from) '
    || 'AND (:control.date_to IS NULL OR starttime < :control.date_to + 1) '
    || 'AND (:control.doctor_id IS NULL OR doctorid = :control.doctor_id) '
    || 'AND (NVL(:control.status_filter, -1) = -1 OR status = :control.status_filter) '
    || 'AND (:parameter.p_patient_id IS NULL OR patientid = :parameter.p_patient_id) '
    || 'AND (:control.search_text IS NULL '
    ||      'OR UPPER(reason) LIKE ''%'' || UPPER(:control.search_text) || ''%'' '
    ||      'OR patientid IN (SELECT id FROM patients '
    ||                        'WHERE UPPER(fullname) LIKE ''%'' || UPPER(:control.search_text) || ''%'' '
    ||                        'OR phone LIKE ''%'' || :control.search_text || ''%''))');
  SET_BLOCK_PROPERTY('APPOINTMENTS', ORDER_BY, 'starttime');

  EXECUTE_QUERY;
  IF :SYSTEM.LAST_RECORD = 'TRUE' AND :SYSTEM.CURSOR_RECORD = '1'
     AND :appointments.id IS NULL THEN
    show_msg('لا توجد مواعيد مطابقة');
  END IF;
END;
```

> `:control.date_to + 1` يعني "حتى نهاية اليوم المحدد". المقارنة `starttime >= :control.date_from` بين `TIMESTAMP` و`DATE` تعمل في Oracle.
> يبقى تصفية المريض (`:parameter.p_patient_id`) فعّالة مع كل بحث، فلا يرى المستخدم مواعيد مريض آخر عند فتح النموذج من نموذج المرضى.
> يعتمد الشرط على مرور قيمة المعامل `P_PATIENT_ID` من نموذج المرضى (القسم 3.7).

#### أزرار البحث السريع

```sql
-- CONTROL.BTN_SEARCH
BEGIN
  do_search;
END;
```

```sql
-- CONTROL.BTN_TODAY
BEGIN
  :control.date_from := TRUNC(SYSDATE);
  :control.date_to   := TRUNC(SYSDATE);
  do_search;
END;
```

```sql
-- CONTROL.BTN_WEEK   (من اليوم إلى بعد 6 أيام)
BEGIN
  :control.date_from := TRUNC(SYSDATE);
  :control.date_to   := TRUNC(SYSDATE) + 6;
  do_search;
END;
```

```sql
-- CONTROL.BTN_ALL    (مسح كل الفلاتر)
BEGIN
  :control.date_from     := NULL;
  :control.date_to       := NULL;
  :control.doctor_id     := NULL;
  :control.doctor_name   := NULL;
  :control.status_filter := -1;
  :control.search_text   := NULL;
  do_search;
END;
```

### 4.9 أزرار تغيير الحالة

ننشئ إجراءً مشتركاً `CHANGE_STATUS` ثم نستدعيه من أربعة أزرار:

```sql
PROCEDURE change_status (p_new_status IN NUMBER) IS
BEGIN
  GO_BLOCK('APPOINTMENTS');
  IF :appointments.id IS NULL THEN
    show_msg('اختر موعداً محفوظاً أولاً');
    RETURN;
  END IF;

  :appointments.status := p_new_status;   -- يجعل السجل CHANGED
  COMMIT_FORM;                            -- WHEN-VALIDATE-RECORD ثم UPDATE في القاعدة

  IF FORM_SUCCESS THEN
    show_msg('تم تغيير الحالة');
  ELSE
    -- فشل (مثلاً تعارض عند إعادة تفعيل موعد ملغي): أرجع القيمة من القاعدة
    CLEAR_BLOCK(NO_VALIDATE);
    EXECUTE_QUERY;
  END IF;
END;
```

```sql
-- CONTROL.BTN_CONFIRM
BEGIN change_status(1); END;
-- CONTROL.BTN_COMPLETE
BEGIN change_status(2); END;
-- CONTROL.BTN_CANCEL
BEGIN
  IF confirm_yes('هل تريد إلغاء هذا الموعد؟') THEN
    change_status(3);
  END IF;
END;
-- CONTROL.BTN_NOSHOW
BEGIN change_status(4); END;
```

> الميزة هنا أن تغيير الحالة يمرّ على `WHEN-VALIDATE-RECORD` فيُفحص التعارض لو أُعيد تفعيل موعد كان ملغياً.
> **بديل**: استدعاء الإجراء المخزن مباشرة ثم إعادة الاستعلام:
> ```sql
> -- بديل: تغيير مباشر في قاعدة البيانات
> BEGIN
>   clinic_pkg.set_status(:appointments.id, 2);
>   COMMIT;                  -- أو COMMIT_FORM بعد التأكد من عدم وجود تغييرات أخرى
>   do_search;               -- لإعادة عرض الحالة الجديدة
> EXCEPTION WHEN OTHERS THEN
>   show_ora_msg(SQLERRM);
> END;
> ```
> في هذا البديل لا يُفحص التعارض، والأفضل البقاء على الطريقة الأولى.

### 4.10 أزرار الأدوات وWHEN-NEW-FORM-INSTANCE

أزرار `حفظ / جديد / حذف / خروج` كما في القسم 2.8 مع استبدال اسم الكتلة بـ `APPOINTMENTS` ونص الحذف: "هل تريد حذف هذا الموعد؟".
(لا يوجد حذف مقيّد بحزمة لحجوزات؛ الحذف مسموح مباشرة.)

**Form trigger `WHEN-NEW-FORM-INSTANCE`**:

```sql
-- Form trigger: WHEN-NEW-FORM-INSTANCE
BEGIN
  :control.status_filter := -1;

  IF :parameter.p_patient_id IS NOT NULL THEN
    -- جاء من نموذج المرضى: اعرض كل مواعيد هذا المريض (بدون فلتر تاريخ)
    :control.date_from := NULL;
    :control.date_to   := NULL;
  ELSE
    -- الوضع العادي: مواعيد اليوم وما بعده بأسبوع
    :control.date_from := TRUNC(SYSDATE);
    :control.date_to   := TRUNC(SYSDATE) + 6;
  END IF;

  do_search;
END;
```

**Form trigger `ON-ERROR`**: نفس الذي في القسم 2.9 (هو من يعرض رسائل `ORA-20001` و`ORA-20002` بالعربية).

اضبط **First Navigation Block** = `APPOINTMENTS`.

---

## 5. الوحدة CLINIC_MAIN.fmb

### 5.1 الإنشاء

1. **File > New > Form**: **Name** = `CLINIC_MAIN`، **Title** = `نظام حجوزات العيادة`، **Direction** = `Right-To-Left`، احفظ `CLINIC_MAIN.fmb`.
2. انسخ `AL_MSG`, `AL_CONFIRM`, `SHOW_MSG`, `CONFIRM_YES`, `SHOW_ORA_MSG`, و`ON-ERROR`.

### 5.2 كتلة CONTROL: الإحصائيات والأزرار

أنشئ كتلة يدوية `CONTROL` (Database Data Block = No) على كانفاس جديد `CV_MAIN`، وأضف عناصر **Display Item** (Number) السبعة التالية،
وكل منها **Database Item = No** و**Enabled = No** (للعرض فقط):

| الاسم | Prompt | يقابل معامل OUT في `dashboard_stats` |
|---|---|---|
| `TODAY_TOTAL` | `مواعيد اليوم` | `o_today_total` |
| `TODAY_COMPLETED` | `المكتملة اليوم` | `o_today_completed` |
| `TODAY_CANCELLED` | `الملغاة اليوم` | `o_today_cancelled` |
| `UPCOMING_WEEK` | `القادمة خلال أسبوع` | `o_upcoming_week` |
| `TOTAL_PATIENTS` | `عدد المرضى` | `o_total_patients` |
| `ACTIVE_DOCTORS` | `الأطباء الفعّالون` | `o_active_doctors` |
| `TODAY_REVENUE` | `إيراد اليوم` | `o_today_revenue` (Format Mask `FM999G999G990D00`) |

وأزرار (**Mouse Navigate = No**):

| الاسم | Label |
|---|---|
| `BTN_REFRESH` | `تحديث` |
| `BTN_PATIENTS` | `المرضى` |
| `BTN_DOCTORS` | `الأطباء` |
| `BTN_APPTS` | `الحجوزات` |
| `BTN_EXIT` | `خروج` |

### 5.3 الإجراء REFRESH_DASHBOARD

Program Unit:

```sql
PROCEDURE refresh_dashboard IS
  v_total     NUMBER;
  v_completed NUMBER;
  v_cancelled NUMBER;
  v_upcoming  NUMBER;
  v_patients  NUMBER;
  v_doctors   NUMBER;
  v_revenue   NUMBER;
BEGIN
  clinic_pkg.dashboard_stats(TRUNC(SYSDATE),
                             v_total, v_completed, v_cancelled,
                             v_upcoming, v_patients, v_doctors, v_revenue);

  :control.today_total     := v_total;
  :control.today_completed := v_completed;
  :control.today_cancelled := v_cancelled;
  :control.upcoming_week   := v_upcoming;
  :control.total_patients  := v_patients;
  :control.active_doctors  := v_doctors;
  :control.today_revenue   := v_revenue;

  -- حدّث أيضاً جدول مواعيد اليوم
  GO_BLOCK('TODAY_APPTS');
  CLEAR_BLOCK(NO_VALIDATE);
  EXECUTE_QUERY;
EXCEPTION
  WHEN OTHERS THEN
    show_ora_msg(SQLERRM);
END;
```

### 5.4 كتلة مواعيد اليوم (على V_APPOINTMENTS)

1. **Data Block Wizard** > **Table or View** > فعّل **Views** في مربع الاختيار (Tables / Views) > اختر `V_APPOINTMENTS`.
2. الأعمدة: `ID, APPT_TIME, PATIENT_NAME, DOCTOR_NAME, STATUS_NAME, DURATIONMINUTES, FEE` (وأضف `STARTTIME` و`APPT_DATE` أيضاً حتى تعمل `ORDER BY` و`WHERE`، ثم اجعلهما غير ظاهرين).
3. أعطِ الكتلة الاسم `TODAY_APPTS`. **Layout Wizard**: **Tabular**، **Records Displayed** = `10`، كانفاس `CV_MAIN`، وعناوين عربية:
   `ID`=`الرقم`، `APPT_TIME`=`الوقت`، `PATIENT_NAME`=`المريض`، `DOCTOR_NAME`=`الطبيب`، `STATUS_NAME`=`الحالة`، `DURATIONMINUTES`=`المدة`، `FEE`=`الرسوم`.
4. في **Property Palette** للكتلة:

   | الخاصية | القيمة |
   |---|---|
   | **Query Data Source Name** | `V_APPOINTMENTS` |
   | **Insert Allowed** | `No` |
   | **Update Allowed** | `No` |
   | **Delete Allowed** | `No` |
   | **WHERE Clause** | `appt_date = TRUNC(SYSDATE)` |
   | **ORDER BY Clause** | `starttime` |

5. عنصر `ID`: **Primary Key = Yes** (لأن الـ View لا يملك مفتاحاً رئيسياً معرَّفاً فنحدده يدوياً).
6. لكل عناصر الكتلة: **Enabled = Yes**، **Update Allowed = No**، **Insert Allowed = No**.

> **WHERE Clause** و**ORDER BY Clause** خاصيتان للكتلة (من نافذة الخصائص)؛ يمكن تحقيق نفس النتيجة بـ `SET_BLOCK_PROPERTY(..., DEFAULT_WHERE, ...)` من الكود.

### 5.5 الأزرار والـ Triggers

```sql
-- Form trigger: WHEN-NEW-FORM-INSTANCE
BEGIN
  refresh_dashboard;
  GO_ITEM('CONTROL.BTN_REFRESH');
END;
```

```sql
-- CONTROL.BTN_REFRESH
BEGIN
  refresh_dashboard;
END;
```

```sql
-- CONTROL.BTN_PATIENTS
BEGIN
  CALL_FORM('PATIENTS');
  refresh_dashboard;               -- بعد العودة حدّث الأرقام
END;
```

```sql
-- CONTROL.BTN_DOCTORS
BEGIN
  CALL_FORM('DOCTORS');
  refresh_dashboard;
END;
```

```sql
-- CONTROL.BTN_APPTS
DECLARE
  pl_id PARAMLIST;
BEGIN
  -- نمرّر قائمة معاملات فارغة (بدون P_PATIENT_ID) لتفتح النافذة الكاملة
  pl_id := GET_PARAMETER_LIST('PL_EMPTY');
  IF ID_NULL(pl_id) THEN
    pl_id := CREATE_PARAMETER_LIST('PL_EMPTY');
  END IF;
  CALL_FORM('APPOINTMENTS', NO_HIDE, NO_REPLACE, NO_QUERY_ONLY, pl_id);
  refresh_dashboard;
END;
```

```sql
-- CONTROL.BTN_EXIT
BEGIN
  EXIT_FORM(NO_VALIDATE);
END;
```

> `CALL_FORM('PATIENTS')` يبحث عن الملف `PATIENTS.fmx` في المسارات المعرّفة بـ `FORMS_PATH` (ملف `default.env` أو `formsweb.cfg`)
> أو في نفس مجلد النموذج الحالي. **ضع جميع ملفات `.fmx` في مجلد واحد** وأضفه إلى `FORMS_PATH`.
> عند التشغيل من Forms Builder (Ctrl+R) يُستخدم مجلد العمل الحالي.
> الاستدعاء `CALL_FORM` ينتظر إغلاق النموذج المستدعى، ثم يُكمل السطر التالي `refresh_dashboard`.

اضبط **First Navigation Block** = `CONTROL`.

---

## 6. اختياري: المكتبة CLINIC.pll والقائمة CLINIC_MENU.mmb

### 6.1 المكتبة المشتركة CLINIC.pll

الهدف: عدم نسخ `SHOW_MSG` وأخواتها في كل نموذج.

1. **File > New > PL/SQL Library**.
2. في **Program Units** أنشئ `SHOW_MSG`, `CONFIRM_YES`, `SHOW_ORA_MSG` (نفس الأكواد في القسم 2.6).
   لأن `show_msg` تستخدم `SHOW_ALERT('AL_MSG')` فالتنبيه `AL_MSG` يجب أن يبقى موجوداً **في كل نموذج** (الـ Alerts لا تُخزَّن في المكتبة).
   أضف إلى المكتبة أيضاً بنسخة أمان:

```sql
PROCEDURE show_msg (p_text IN VARCHAR2) IS
  v_btn NUMBER;
  v_id  ALERT := FIND_ALERT('AL_MSG');
BEGIN
  IF ID_NULL(v_id) THEN
    MESSAGE(p_text);                 -- إن لم يوجد التنبيه في النموذج
  ELSE
    SET_ALERT_PROPERTY(v_id, ALERT_MESSAGE_TEXT, p_text);
    v_btn := SHOW_ALERT(v_id);
  END IF;
END;
```

3. احفظ باسم `CLINIC.pll` ثم **Program > Compile Module** لتوليد `CLINIC.plx`.
4. في كل نموذج: **Object Navigator > Attached Libraries > +** > **Attach** > **Browse** اختر `CLINIC.pll` (احذف الامتداد ليصبح `CLINIC`) واختر **Remove Path = Yes** عند السؤال.
5. احذف `SHOW_MSG` و`CONFIRM_YES` و`SHOW_ORA_MSG` من **Program Units** المحلية في كل نموذج (حتى لا تُخفي النسخة المحلية نسخة المكتبة).
6. ضع `CLINIC.plx` في مجلد `FORMS_PATH` عند التشغيل.

### 6.2 القائمة CLINIC_MENU.mmb

1. **File > New > Menu**، سمِّ الوحدة `CLINIC_MENU`.
2. أنشئ قائمة رئيسية **ملف**، وعناصرها (Items): `المرضى`، `الأطباء`، `الحجوزات`، `خروج`.
3. لكل عنصر **Menu Item Code** (PL/SQL):

```sql
-- عنصر "المرضى"
CALL_FORM('PATIENTS');
-- عنصر "الأطباء"
CALL_FORM('DOCTORS');
-- عنصر "الحجوزات"
CALL_FORM('APPOINTMENTS');
-- عنصر "خروج"
EXIT_FORM;
```

> داخل قائمة (Menu) يُفضَّل استخدام `OPEN_FORM`/`CALL_FORM` بدون قائمة جديدة `NO_REPLACE`.
> من القائمة الرئيسية `CLINIC_MAIN` يمكنك البقاء على أزرار التنقل ولا تستخدم القائمة أصلاً.

4. **Program > Compile Module** لتوليد `CLINIC_MENU.mmx`.
5. في كل نموذج: **Property Palette** للنموذج > **Menu Module** = `CLINIC_MENU` (بدون امتداد). اترك الخاصية الافتراضية `DEFAULT&SMARTBAR` إن لم ترد قائمة مخصصة.

---

## 7. الترجمة (Compile) والتشغيل

### 7.1 الترجمة من Forms Builder

1. افتح النموذج (مثلاً `APPOINTMENTS.fmb`).
2. **Program > Compile Module** أو **Ctrl+T**. يجب ألا تظهر أخطاء (عند وجود أخطاء تُعرض في نافذة **Compile**؛ انقر مرتين على الخطأ لتصل إلى مكانه).
3. ينتج الملف `APPOINTMENTS.fmx` في نفس مجلد `.fmb`.
4. كرر لكل الوحدات. بالترتيب: `CLINIC.pll` (إن وجدت)، `CLINIC_MENU.mmb`، ثم الأربعة نماذج.

> **ترتيب مهم**: ترجم `CLINIC.pll` أولاً، لأن النماذج تعتمد عليها.

### 7.2 التشغيل

- **Program > Run Form** (أو **Ctrl+R**): يشغّل النموذج الحالي في المتصفح عبر خادم Forms:
  - Forms 12.2.1.4 / 14.1.2 يتطلب إما تشغيل خادم **WebLogic (WLS_FORMS)** وتهيئة **Tools > Preferences > Runtime > Application Server URL**،
  - أو استخدام **Forms Standalone Launcher (FSAL)** المتاح في 12.2.1.4 وما بعده (لا يحتاج متصفحاً ولا WebLogic عند التطوير، ويستخدم JDK مثبتاً على الجهاز).
  - اسأل المعلّم أي الطريقتين مهيأة في المختبر.
- للتشغيل المباشر بدون Forms Builder: افتح الرابط الذي يعطيك إياه المعلّم، مثل
  `http://localhost:9001/forms/frmservlet?form=CLINIC_MAIN&userid=clinic/clinic@//localhost:1521/FREEPDB1`
  (المنفذ والمسار يختلفان حسب الإعداد).
- قبل التشغيل تأكد أن `FORMS_PATH` يحوي مجلد `.fmx` وأن `NLS_LANG` مضبوط (القسم 1.5).

### 7.3 الترجمة من سطر الأوامر

```
frmcmp_batch module=APPOINTMENTS.fmb userid=clinic/clinic@//localhost:1521/FREEPDB1 module_type=form compile_all=yes
```

> اسم الأداة يختلف بحسب النظام والنسخة: على Linux الاسم `frmcmp_batch.sh`، وعلى Windows الاسم `frmcmp.exe` (أو `frmcmp_batch`) مع الوسيط `batch=yes` أحياناً.
> شغّلها من نافذة CMD مهيأة ببيئة Oracle Home الخاصة بـ Forms. كرر الأمر لكل وحدة، واستبدل `module_type=form` بـ `library` لـ `.pll` و`menu` لـ `.mmb`.

---

## 8. نصائح التصميم والمظهر

1. **الاتجاه من اليمين لليسار (RTL)**:
   - خصائص النموذج: **Direction** = `Right-To-Left`.
   - للعناصر النصية العربية: **Reading Order** = `Right To Left`، و**Justification** = `Right`.
   - للتسميات والأزرار والكانفاسات: **Direction** = `Default` (تتبع النموذج).
   - لا يعمل الانعكاس التلقائي إلا مع إعداد `NLS_LANG=ARABIC_JORDAN.AL32UTF8` (أو أي لغة عربية) في وقت التشغيل.
2. **الخطوط**: اختر `Tahoma` أو `Arial` بحجم 10 أو 11 للنصوص العربية (**Font Name** / **Font Size** في **Visual Attribute**).
3. **Visual Attributes**: أنشئ سمات بصرية قابلة لإعادة الاستخدام:
   - `VA_HEADER`: خلفية زرقاء داكنة ونص أبيض للعناوين.
   - `VA_REQUIRED`: لون خلفية أصفر فاتح للحقول الإلزامية.
   - `VA_STAT`: خط عريض كبير الحجم (14) لأرقام لوحة التحكم.
   - **Current Record Visual Attribute Group** = `VA_CURRENT` (لون خلفية رمادي فاتح لتمييز السجل الحالي).
4. **الأزرار**: اجعل **Width** و**Height** موحّدة (مثلاً 70×22)، وضع أزرار الأدوات في صف واحد أعلى الكانفاس.
5. **الأرقام**: استخدم **Format Mask** واضحة؛ مثل `FM999G990D00` للمبالغ.
6. **المحاذاة**: ضبط **Justification** لكل عنصر: الأرقام والتواريخ **Center** أو **Right**.
7. **الألوان**: اجعل الحقول التي لا تُعدل (ID، PATIENT_NAME، DOCTOR_NAME، AGE) بلون خلفية رمادي وخاصية **Enabled = No** أو **Update Allowed = No**.
8. **النوافذ**: اضبط **Window > Title** و**Width/Height** و**Position** بحيث تظهر الكانفاس بالكامل (انظر **Window Style**: `Document`).
9. **رسائل الحالة**: **Console Window** يمكن إخفاؤه؛ ولاستخدام شريط الرسائل الافتراضي استعمل `MESSAGE('...')`.
10. أعطِ كل عنصر **Hint** و**Tooltip** بالعربية.

---

## 9. قائمة الاختبار

نفّذ هذه الخطوات بالترتيب بعد ترجمة كل الوحدات وتشغيل `CLINIC_MAIN`:

| # | الاختبار | النتيجة المتوقعة |
|---|---|---|
| 1 | فتح `CLINIC_MAIN` | ظهور 7 أرقام إحصائية وجدول مواعيد اليوم (من البيانات التجريبية: 2) |
| 2 | **الأطباء**: جديد > اسم `د. ليلى` + تخصص + رسوم 90 > حفظ | يظهر `ID` تلقائياً؛ يظهر الطبيب في القائمة؛ الخانة "فعّال" مفعلة |
| 3 | **الأطباء**: إلغاء تفعيل طبيب وحفظ | لا يظهر في `LOV_DOCTORS` عند الحجز |
| 4 | **المرضى**: جديد > الاسم والهاتف والجنس (أنثى) وتاريخ الميلاد > حفظ | يظهر `ID`، ويُحسب `العمر` (AGE) بعد الاستعلام |
| 5 | **المرضى**: بحث بجزء من الاسم أو الهاتف | تُصفّى القائمة؛ زر "مسح البحث" يعيد الكل |
| 6 | **الحجوزات**: جديد > اختيار مريض (F9) وطبيب (F9) | يظهر اسم المريض والطبيب، ويُملأ الرسم من الطبيب |
| 7 | حجز موعد بتاريخ ووقت > حفظ | يُحفظ ويظهر `ID` |
| 8 | **تعارض**: حجز موعد آخر لنفس الطبيب بوقت متداخل | رسالة "يوجد موعد آخر للطبيب في نفس الوقت" ولا يُحفظ |
| 9 | حجز لطبيب آخر في نفس الوقت | يُقبل (لا تعارض) |
| 10 | موعد في تاريخ ماضٍ | يظهر تحذير نعم/لا |
| 11 | **تغيير الحالة**: تأكيد، إكمال، إلغاء، لم يحضر | تتغير القائمة المنسدلة ويُحفظ |
| 12 | بعد **إلغاء** موعد: حجز موعد جديد بنفس وقته | يُقبل (الملغى لا يحجز الوقت) |
| 13 | إعادة تأكيد الموعد الملغى وهناك موعد آخر في وقته | تظهر رسالة التعارض |
| 14 | الفلاتر: من/إلى تاريخ، الطبيب، الحالة، نص البحث، أزرار اليوم/الأسبوع/الكل | تتغير النتائج بحسب الفلتر |
| 15 | **حذف طبيب** له مواعيد | رسالة "لا يمكن حذف الطبيب لوجود مواعيد مرتبطة به" |
| 16 | **حذف مريض** له مواعيد | رسالة "لا يمكن حذف المريض لوجود مواعيد مرتبطة به" |
| 17 | حذف طبيب أو مريض ليس له مواعيد | يُحذف |
| 18 | زر **سجل المواعيد** من المرضى | تفتح الحجوزات وتعرض مواعيد هذا المريض فقط؛ سجل جديد يأتي بالمريض مختاراً |
| 19 | العودة إلى `CLINIC_MAIN` بزر "خروج" ثم **تحديث** | تتغير الأرقام (مواعيد اليوم، المكتملة، الإيراد...) |
| 20 | افتح ClinicApp (WinForms) على نفس القاعدة | تظهر نفس البيانات التي أدخلتها من Forms |

تحقق من الأرقام مباشرة بـ SQL:

```sql
SELECT COUNT(*) FROM appointments WHERE TRUNC(CAST(starttime AS DATE)) = TRUNC(SYSDATE);
SELECT NVL(SUM(fee),0) FROM appointments
 WHERE status = 2 AND TRUNC(CAST(starttime AS DATE)) = TRUNC(SYSDATE);
```

---

## 10. حل المشاكل الشائعة

| العرض | السبب المحتمل | الحل |
|---|---|---|
| النص العربي يظهر `????` أو رموزاً غريبة | `NLS_LANG` غير مضبوط على UTF-8 | اضبط `NLS_LANG=ARABIC_JORDAN.AL32UTF8` (أو `AMERICAN_AMERICA.AL32UTF8`) في `default.env` وفي بيئة Forms Builder؛ تأكد أن قاعدة البيانات `AL32UTF8` (`SELECT value FROM nls_database_parameters WHERE parameter='NLS_CHARACTERSET'`)؛ وأن SQL*Plus نفسه استخدم UTF-8 عند تنفيذ سكربتات التثبيت؛ استخدم خطاً يدعم العربية |
| حروف عربية متقطعة / اتجاه معكوس | لا RTL | **Direction = Right-To-Left** للنموذج و**Reading Order** للعناصر، و`NLS_LANG` عربي |
| `FRM-40508: ORACLE error: unable to INSERT record` مع `ORA-01400: cannot insert NULL into ("CLINIC"."...")` | عمود `NOT NULL` ترك فارغاً (مثل `GENDER`, `STATUS`, `FEE`, `ISACTIVE`, `PATIENTID`) أو `ID` مرسل كـ NULL | اضبط **Initial Value** و**Required**؛ في `ID` اجعل **Insert Allowed = No** حتى يعمل الـ Trigger `*_bi`؛ تأكد من تثبيت الـ Triggers (`user_triggers`) |
| `FRM-40654: Record has been updated by another user. Re-query to see change.` أو `FRM-40508` بعد إدراج سجل جديد | لم يتمكن Forms من إعادة قراءة السجل لأن `ID` غير معروف له | فعّل **DML Returning Value = Yes** على `ID` وحدد **Primary Key = Yes** |
| `FRM-40735: WHEN-NEW-FORM-INSTANCE trigger raised unhandled exception ORA-06508` (أو `ORA-06508: PL/SQL: could not find program unit being called: "CLINIC.CLINIC_PKG"`) | الحزمة غير موجودة أو غير صالحة أو ينقصها صلاحية، أو الاتصال بمستخدم آخر | اتصل بالمستخدم `clinic` نفسه؛ شغّل `@03_clinic_pkg.sql`؛ تحقق: `SELECT status FROM user_objects WHERE object_name='CLINIC_PKG';` |
| `PLS-00201: identifier 'CLINIC_PKG' must be declared` عند الترجمة | Forms Builder متصل بمستخدم آخر أو غير متصل | **File > Connect** بالمستخدم `clinic` ثم أعد الترجمة |
| `ORA-04098: trigger 'CLINIC.APPOINTMENTS_BI' is invalid and failed re-validation` | الـ Trigger غير صالح (مثلاً لأن الـ Sequence غير موجودة) | `SELECT * FROM user_errors;` ثم أعد تشغيل `01_schema.sql` أو أنشئ الـ Sequences المفقودة وأعد ترجمة الـ Trigger: `ALTER TRIGGER appointments_bi COMPILE;` |
| `FRM-10102: Cannot attach library CLINIC` | لم يجد Forms ملف `CLINIC.pll/.plx` | ضع `CLINIC.plx` (وليس `.pll` فقط) في مجلد ضمن `FORMS_PATH`؛ أعد إرفاق المكتبة بدون مسار/امتداد؛ ترجم المكتبة قبل النماذج |
| `FRM-18108: Failed to load the following objects` / `FRM-40010: Cannot read form ...` | ملف `.fmx` غير موجود في المسار | ضع كل `.fmx` في مجلد واحد وأضفه إلى `FORMS_PATH` في `default.env`؛ أعد تشغيل `WLS_FORMS` |
| `FRM-40505: ORACLE error: unable to perform query` مع `ORA-00904` أو `ORA-00942` | اسم عمود أو جدول خاطئ في **WHERE Clause** أو `DEFAULT_WHERE` | راجع أسماء الأعمدة مع ملف `01_schema.sql` (بدون مسافات أو شرطات سفلية زائدة) |
| تظهر `STARTTIME` بدون الساعة أو `FRM-40202: Field must be entered in format DD/MM/YYYY HH24:MI` | نوع العنصر `Date` بدل `DATETIME`، أو القناع غير مطابق | **Data Type = DATETIME** و**Format Mask = DD/MM/YYYY HH24:MI** و**Maximum Length** = 16 على الأقل |
| `ORA-01830: date format picture ends before converting entire input string` | ثغرة في الأقنعة أو مقارنة `TIMESTAMP` بنص | استخدم عناصر DATE/DATETIME في المقارنة وليس سلاسل نصية، ولا تبنِ الشرط بتجميع نصوص التاريخ |
| `ORA-12704: character set mismatch` أو أعمدة نص فارغة في LOV | استعلام LOV يعيد `NVARCHAR2` | غلّف الأعمدة بـ `TO_CHAR(col)` كما في أمثلة هذا الدليل |
| `ORA-01403: no data found` في **POST-QUERY** | لا يوجد طبيب/مريض مطابق | أضف `EXCEPTION WHEN NO_DATA_FOUND` كما في 4.3 |
| `FRM-41830: List of Values contains no entries` | استعلام LOV لا يعيد صفوفاً (مثلاً لا أطباء فعّالين) | تحقق من البيانات `SELECT * FROM doctors WHERE isactive=1` |
| `FRM-40350: Query caused no records to be retrieved` | لا توجد نتائج مطابقة للفلتر | رسالة معلوماتية عادية؛ امسح الفلتر |
| `FRM-40401: No changes to save.` عند الضغط على "حفظ" | لا توجد تغييرات | رسالة معلوماتية عادية؛ تجاهلها أو افحص `:SYSTEM.FORM_STATUS` قبل الحفظ |
| الزر ينقل المؤشر إلى كتلة CONTROL ويضيع السجل الحالي | **Mouse Navigate = Yes** | اضبطها `No` لكل أزرار CONTROL |
| `ORA-20001`/`ORA-20002` تظهر بنص إنجليزي `FRM-40735` | لا يوجد `ON-ERROR` أو أُهمل | أضف **ON-ERROR** للنموذج (2.9)؛ وفي `PRE-DELETE` استعمل `EXCEPTION WHEN OTHERS` كما في الأمثلة |
| لا يعمل تشغيل النموذج من Forms Builder (متصفح لا يفتح / خطأ اتصال) | خادم WebLogic متوقف أو إعدادات Runtime غير مضبوطة | شغّل خادم Forms (`startWebLogic` ثم `WLS_FORMS`) أو استخدم **FSAL**؛ **Tools > Preferences > Runtime** |
| `frmcmp_batch` لا يعمل / `command not found` | البيئة غير مهيأة | شغّل الأمر من CMD الخاصة بـ Oracle Home، أو استعمل المسار الكامل `%ORACLE_HOME%\bin\frmcmp.exe` |
| ClinicApp و Forms يعرضان بيانات مختلفة | كل منهما متصل بقاعدة/مخطط مختلف | تأكد من نفس المستخدم `clinic` ونفس الخدمة `FREEPDB1`، وأن ClinicApp ضُبط على نوع Oracle |

### أدوات تشخيص مفيدة

```sql
-- كائنات غير صالحة
SELECT object_name, object_type FROM user_objects WHERE status <> 'VALID';

-- أخطاء الترجمة الأخيرة
SELECT name, type, line, text FROM user_errors ORDER BY name, sequence;

-- التأكد من وجود الـ Triggers والـ Sequences
SELECT trigger_name, status FROM user_triggers;
SELECT sequence_name, last_number FROM user_sequences;
```

في Forms Builder: فعّل **Debug Mode** عبر **Program > Run Form Debug** (**Ctrl+Shift+R**) للتتبع خطوة بخطوة، واستعمل `MESSAGE('قيمة: ' || :appointments.id); PAUSE;` مؤقتاً لعرض القيم أثناء التطوير.

---

بالتوفيق! بعد إكمال الوحدات الأربع يكون لديك نظام حجوزات عيادة كامل في Oracle Forms يعمل على نفس قاعدة بيانات ClinicApp.
