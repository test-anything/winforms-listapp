#!/usr/bin/env python3
"""
Generates Oracle Forms XML modules (*_fmb.xml) for the clinic system.
Convert to .fmb with Oracle's tool:   frmxml2f OVERWRITE=YES CLINIC_MAIN_fmb.xml
Format follows real frmf2xml output (Module version / FormModule / Block / Item / Trigger@TriggerText).
"""
import os
from xml.sax.saxutils import quoteattr

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "forms")
VERSION = "122010400"          # Forms 12.2.1.4 (also opens in 14.1.2, which upgrades it)

# ---------------------------------------------------------------- xml helpers
class E:
    def __init__(self, tag, **attrs):
        self.tag, self.attrs, self.children = tag, attrs, []
    def add(self, *kids):
        self.children.extend(kids); return self
    def render(self, ind=0):
        pad = "   " * ind
        a = "".join(f" {k}={quoteattr(str(v))}" for k, v in self.attrs.items() if v is not None)
        if not self.children:
            return f"{pad}<{self.tag}{a}/>\n"
        inner = "".join(c.render(ind + 1) for c in self.children)
        return f"{pad}<{self.tag}{a}>\n{inner}{pad}</{self.tag}>\n"

def b(v): return "true" if v else "false"

def trig(name, text): return E("Trigger", Name=name, TriggerText=text.strip("\n"))

ALL_TRIGGERS = []   # (module, owner, name, text) - used by the PL/SQL syntax checker
def T(module, owner, name, text):
    ALL_TRIGGERS.append((module, owner, name, text.strip("\n")))
    return trig(name, text)

H = 14  # item height (points)

def text_item(name, prompt, x, y, w, canvas, *, dtype="Char", maxlen=100, col=None, db=True,
              required=False, ins=True, upd=True, lov=None, fmt=None, init=None, display=False,
              hint=None, prompt_top=True):
    attrs = dict(Name=name, ItemType="Display Item" if display else "Text Item",
                 DataType=dtype, MaximumLength=maxlen, DatabaseItem=b(db),
                 ColumnName=(col or name) if db else None, CanvasName=canvas,
                 XPosition=x, YPosition=y, Width=w, Height=H, Prompt=prompt,
                 PromptAttachmentEdge="Top" if prompt_top else "Start",
                 PromptDisplayStyle="First Record" if prompt_top else None,
                 PromptAlign="Center" if prompt_top else None)
    if required: attrs["Required"] = "true"
    if not display:
        if not ins: attrs["InsertAllowed"] = "false"
        if not upd: attrs["UpdateAllowed"] = "false"
    if lov: attrs["LovName"] = lov
    if fmt: attrs["FormatMask"] = fmt
    if init is not None: attrs["InitializeValue"] = init
    if hint: attrs["Hint"] = hint
    return E("Item", **attrs)

def button(name, label, x, y, w, canvas, body, module):
    return E("Item", Name=name, ItemType="Push Button", DatabaseItem="false", CanvasName=canvas,
             XPosition=x, YPosition=y, Width=w, Height=18, Label=label).add(
        T(module, name, "WHEN-BUTTON-PRESSED", body))

def list_item(name, prompt, x, y, w, canvas, elements, *, col=None, db=True, init="0", dtype="Number",
              prompt_top=True):
    it = E("Item", Name=name, ItemType="List Item", DataType=dtype, MaximumLength=10,
           DatabaseItem=b(db), ColumnName=(col or name) if db else None, CanvasName=canvas,
           XPosition=x, YPosition=y, Width=w, Height=H, Prompt=prompt,
           PromptAttachmentEdge="Top" if prompt_top else "Start",
           PromptDisplayStyle="First Record" if prompt_top else None,
           InitializeValue=init)
    for i, (label, value) in enumerate(elements, start=1):   # Index is 1-based (verified)
        it.add(E("ListItemElement", Index=i, Name=label, Value=value))
    return it

def checkbox(name, label, x, y, w, canvas, *, col=None):
    return E("Item", Name=name, ItemType="Check Box", DataType="Number", MaximumLength=1,
             DatabaseItem="true", ColumnName=col or name, CanvasName=canvas,
             XPosition=x, YPosition=y, Width=w, Height=H, Label=label, Prompt="نشط",
             PromptAttachmentEdge="Top", PromptDisplayStyle="First Record",
             CheckedValue="1", UncheckedValue="0", InitializeValue="1")

def module(name, title, width, height, *children):
    fm = E("FormModule", Name=name, Title=title, ConsoleWindow="WINDOW1",
           MenuModule="DEFAULT&SMARTBAR")
    fm.add(E("Coordinate", CharacterCellWidth=5, RealUnit="Point", DefaultFontScaling="true",
             CharacterCellHeight=14, CoordinateSystem="Real"))
    fm.add(*children)
    fm.add(E("Window", Name="WINDOW1", Title=title, Width=width, Height=height,
             PrimaryCanvas="CANVAS1"))
    return E("Module", version=VERSION, xmlns="http://xmlns.oracle.com/Forms").add(fm)

def alerts():
    return [
        E("Alert", Name="AL_MSG", Title="تنبيه", AlertStyle="Note", AlertMessage=" ",
          Button1Label="موافق", DefaultAlertButton="Button 1"),
        E("Alert", Name="AL_CONFIRM", Title="تأكيد", AlertStyle="Caution", AlertMessage=" ",
          Button1Label="نعم", Button2Label="لا", DefaultAlertButton="Button 2"),
    ]

# program units shared by all forms (no :GLOBAL / :SYSTEM inside)
PU_SHOW_MSG = """PROCEDURE show_msg (p_text IN VARCHAR2) IS
  v_btn NUMBER;
BEGIN
  SET_ALERT_PROPERTY('AL_MSG', ALERT_MESSAGE_TEXT, p_text);
  v_btn := SHOW_ALERT('AL_MSG');
END;"""

PU_CONFIRM = """FUNCTION confirm_yes (p_text IN VARCHAR2) RETURN BOOLEAN IS
  v_btn NUMBER;
BEGIN
  SET_ALERT_PROPERTY('AL_CONFIRM', ALERT_MESSAGE_TEXT, p_text);
  v_btn := SHOW_ALERT('AL_CONFIRM');
  RETURN v_btn = ALERT_BUTTON1;
END;"""

# strips "ORA-20001: " and anything after the first line break
PU_CLEAN_ERR = """FUNCTION clean_err (p_err IN VARCHAR2) RETURN VARCHAR2 IS
  v_txt VARCHAR2(2000) := p_err;
  v_pos NUMBER;
BEGIN
  IF SUBSTR(v_txt, 1, 4) = 'ORA-' THEN
    v_pos := INSTR(v_txt, ': ');
    IF v_pos > 0 THEN v_txt := SUBSTR(v_txt, v_pos + 2); END IF;
  END IF;
  v_pos := INSTR(v_txt, CHR(10));
  IF v_pos > 0 THEN v_txt := SUBSTR(v_txt, 1, v_pos - 1); END IF;
  RETURN v_txt;
END;"""

PROGRAM_UNITS = {}
def pu(module, name, ptype, text):
    PROGRAM_UNITS.setdefault(module, []).append((name, ptype, text))
    return E("ProgramUnit", Name=name.upper(), ProgramUnitType=ptype, ProgramUnitText=text)

def common_units(m):
    return [pu(m, "show_msg", "Procedure", PU_SHOW_MSG),
            pu(m, "confirm_yes", "Function", PU_CONFIRM),
            pu(m, "clean_err", "Function", PU_CLEAN_ERR)]

def on_error(m):
    # friendlier errors; ORA-2000x raised by CLINIC_PKG show only their Arabic text
    return T(m, "FORM", "ON-ERROR", """
DECLARE
  v_code NUMBER        := ERROR_CODE;
  v_type VARCHAR2(3)   := ERROR_TYPE;
  v_text VARCHAR2(2000):= ERROR_TEXT;
BEGIN
  IF v_code IN (40100, 40352) THEN          -- at first / last record
    NULL;
  ELSIF v_code = 40202 THEN                  -- field must be entered
    show_msg('هذا الحقل مطلوب');
  ELSIF DBMS_ERROR_CODE BETWEEN -20999 AND -20000 THEN
    show_msg(clean_err(DBMS_ERROR_TEXT));
  ELSE
    MESSAGE(v_type || '-' || TO_CHAR(v_code) || ': ' || v_text);
  END IF;
END;""")

def std_buttons(m, block, canvas, y, x_right, extra=()):
    """Toolbar of standard buttons laid out from the right edge (RTL)."""
    specs = [
        ("BTN_NEW",    "جديد",   f"GO_BLOCK('{block}');\nCREATE_RECORD;"),
        ("BTN_SAVE",   "حفظ",    f"GO_BLOCK('{block}');\nCOMMIT_FORM;\nIF FORM_SUCCESS THEN\n  show_msg('تم الحفظ بنجاح');\nEND IF;"),
        ("BTN_DELETE", "حذف",    f"GO_BLOCK('{block}');\nIF confirm_yes('هل تريد حذف السجل المحدد؟') THEN\n  DELETE_RECORD;\n  COMMIT_FORM;\nEND IF;"),
        ("BTN_REFRESH","تحديث",  f"GO_BLOCK('{block}');\nEXECUTE_QUERY;"),
    ] + list(extra) + [
        ("BTN_EXIT",   "خروج",   "EXIT_FORM;"),
    ]
    items, x = [], x_right
    for name, label, body in specs:
        w = max(54, 9 * len(label) + 16)
        x -= w
        items.append(button(name, label, x, y, w, canvas, body, m))
        x -= 6
    return items

# ================================================================== DOCTORS
def doctors():
    m, C, W = "DOCTORS", "CANVAS1", 640
    blk = E("Block", Name="DOCTORS", DatabaseBlock="true", QueryDataSourceName="DOCTORS",
            QueryDataSourceType="Table", DMLDataName="DOCTORS", RecordOrientation="Vertical",
            RecordsDisplayCount=12, QueryAllowed="true", InsertAllowed="true",
            UpdateAllowed="true", DeleteAllowed="true", OrderByClause="fullname",
            DMLReturnValue="true")
    y = 70
    # columns right -> left
    blk.add(
        text_item("ID", "رقم", W - 50, y, 40, C, dtype="Number", maxlen=10, ins=False, upd=False),
        text_item("FULLNAME", "اسم الطبيب", W - 230, y, 175, C, maxlen=200, required=True),
        text_item("SPECIALTY", "التخصص", W - 340, y, 105, C, maxlen=100),
        text_item("PHONE", "الهاتف", W - 440, y, 95, C, maxlen=50),
        text_item("CONSULTATIONFEE", "رسوم الكشف", W - 530, y, 85, C, dtype="Number", maxlen=12,
                  fmt="999,990.00", init="0"),
        checkbox("ISACTIVE", "", W - 575, y, 40, C),
        T(m, "DOCTORS", "PRE-DELETE", """
BEGIN
  clinic_pkg.check_doctor_delete(:DOCTORS.ID);
EXCEPTION
  WHEN OTHERS THEN
    show_msg(clean_err(SQLERRM));
    RAISE FORM_TRIGGER_FAILURE;
END;"""),
    )
    ctl = E("Block", Name="CONTROL", DatabaseBlock="false", RecordsDisplayCount=1)
    ctl.add(*std_buttons(m, "DOCTORS", C, 20, W - 10, extra=[
        ("BTN_TOGGLE", "تفعيل / إيقاف", """GO_BLOCK('DOCTORS');
IF :DOCTORS.ID IS NOT NULL THEN
  :DOCTORS.ISACTIVE := CASE WHEN :DOCTORS.ISACTIVE = 1 THEN 0 ELSE 1 END;
  COMMIT_FORM;
END IF;"""),
    ]))
    return module(m, "الأطباء", W, 330,
        E("Canvas", Name=C, CanvasType="Content", WindowName="WINDOW1", Width=W, Height=330,
          ViewportWidth=W, ViewportHeight=330),
        *alerts(), *common_units(m),
        T(m, "FORM", "WHEN-NEW-FORM-INSTANCE", "GO_BLOCK('DOCTORS');\nEXECUTE_QUERY;"),
        on_error(m),
        blk, ctl)

# ================================================================== PATIENTS
def patients():
    m, C, W = "PATIENTS", "CANVAS1", 720
    blk = E("Block", Name="PATIENTS", DatabaseBlock="true", QueryDataSourceName="PATIENTS",
            QueryDataSourceType="Table", DMLDataName="PATIENTS", RecordOrientation="Vertical",
            RecordsDisplayCount=12, QueryAllowed="true", InsertAllowed="true",
            UpdateAllowed="true", DeleteAllowed="true", OrderByClause="fullname",
            DMLReturnValue="true")
    y = 100
    blk.add(
        text_item("ID", "رقم", W - 50, y, 40, C, dtype="Number", maxlen=10, ins=False, upd=False),
        text_item("FULLNAME", "اسم المريض", W - 220, y, 165, C, maxlen=200, required=True),
        text_item("PHONE", "الهاتف", W - 310, y, 85, C, maxlen=50),
        list_item("GENDER", "الجنس", W - 370, y, 55, C, [("ذكر", "0"), ("أنثى", "1")]),
        text_item("BIRTHDATE", "تاريخ الميلاد", W - 450, y, 75, C, dtype="Date", maxlen=10,
                  fmt="DD/MM/YYYY"),
        text_item("AGE", "العمر", W - 490, y, 35, C, dtype="Number", maxlen=3, db=False, display=True),
        text_item("NATIONALID", "رقم الهوية", W - 570, y, 75, C, maxlen=50),
        text_item("ADDRESS", "العنوان", W - 700, y, 125, C, maxlen=500),
        T(m, "PATIENTS", "POST-QUERY", ":PATIENTS.AGE := clinic_pkg.age_years(:PATIENTS.BIRTHDATE);"),
        T(m, "PATIENTS", "PRE-DELETE", """
BEGIN
  clinic_pkg.check_patient_delete(:PATIENTS.ID);
EXCEPTION
  WHEN OTHERS THEN
    show_msg(clean_err(SQLERRM));
    RAISE FORM_TRIGGER_FAILURE;
END;"""),
    )
    ctl = E("Block", Name="CONTROL", DatabaseBlock="false", RecordsDisplayCount=1)
    ctl.add(
        text_item("SEARCH", "بحث (الاسم / الهاتف / الهوية)", W - 260, 58, 250, C, maxlen=100,
                  db=False, prompt_top=False),
        button("BTN_SEARCH", "بحث", W - 320, 56, 54, C, """
IF :CONTROL.SEARCH IS NULL THEN
  SET_BLOCK_PROPERTY('PATIENTS', DEFAULT_WHERE, '');
ELSE
  SET_BLOCK_PROPERTY('PATIENTS', DEFAULT_WHERE,
    'UPPER(fullname) LIKE ''%''||UPPER(:CONTROL.SEARCH)||''%'' OR phone LIKE ''%''||:CONTROL.SEARCH||''%'' OR nationalid LIKE ''%''||:CONTROL.SEARCH||''%''');
END IF;
GO_BLOCK('PATIENTS');
EXECUTE_QUERY;""", m),
        *std_buttons(m, "PATIENTS", C, 20, W - 10, extra=[
            ("BTN_HISTORY", "سجل المواعيد", """
DECLARE
  pl PARAMLIST;
BEGIN
  IF :PATIENTS.ID IS NULL THEN
    show_msg('اختر مريضاً أولاً');
    RETURN;
  END IF;
  pl := GET_PARAMETER_LIST('P_APPT');
  IF NOT ID_NULL(pl) THEN
    DESTROY_PARAMETER_LIST(pl);
  END IF;
  pl := CREATE_PARAMETER_LIST('P_APPT');
  ADD_PARAMETER(pl, 'P_PATIENT_ID', TEXT_PARAMETER, TO_CHAR(:PATIENTS.ID));
  CALL_FORM('APPOINTMENTS', NO_HIDE, NO_REPLACE, NO_QUERY_ONLY, pl);
END;"""),
        ]))
    return module(m, "المرضى", W, 360,
        E("Canvas", Name=C, CanvasType="Content", WindowName="WINDOW1", Width=W, Height=360,
          ViewportWidth=W, ViewportHeight=360),
        *alerts(), *common_units(m),
        T(m, "FORM", "WHEN-NEW-FORM-INSTANCE", "GO_BLOCK('PATIENTS');\nEXECUTE_QUERY;"),
        on_error(m),
        blk, ctl)

# ================================================================== APPOINTMENTS
STATUSES = [("مجدول", "0"), ("مؤكد", "1"), ("مكتمل", "2"), ("ملغي", "3"), ("لم يحضر", "4")]

def appointments():
    m, C, W = "APPOINTMENTS", "CANVAS1", 860
    rg = [
        E("RecordGroup", Name="RG_PATIENTS", RecordGroupType="Query",
          RecordGroupQuery="SELECT id, fullname, phone FROM patients ORDER BY fullname").add(
            E("RecordGroupColumn", Name="ID"), E("RecordGroupColumn", Name="FULLNAME"),
            E("RecordGroupColumn", Name="PHONE")),
        E("RecordGroup", Name="RG_DOCTORS", RecordGroupType="Query",
          RecordGroupQuery="SELECT id, fullname, specialty, consultationfee FROM doctors WHERE isactive = 1 ORDER BY fullname").add(
            E("RecordGroupColumn", Name="ID"), E("RecordGroupColumn", Name="FULLNAME"),
            E("RecordGroupColumn", Name="SPECIALTY"), E("RecordGroupColumn", Name="CONSULTATIONFEE")),
        E("RecordGroup", Name="RG_FDOCTORS", RecordGroupType="Query",
          RecordGroupQuery="SELECT id, fullname, specialty FROM doctors ORDER BY fullname").add(
            E("RecordGroupColumn", Name="ID"), E("RecordGroupColumn", Name="FULLNAME"),
            E("RecordGroupColumn", Name="SPECIALTY")),
    ]
    lovs = [
        E("LOV", Name="LOV_PATIENTS", RecordGroupName="RG_PATIENTS", Title="اختر المريض").add(
            E("LOVColumnMapping", Name="ID", ReturnItem="APPOINTMENTS.PATIENTID", Title="رقم", DisplayWidth=30),
            E("LOVColumnMapping", Name="FULLNAME", ReturnItem="APPOINTMENTS.PATIENT_NAME", Title="الاسم", DisplayWidth=150),
            E("LOVColumnMapping", Name="PHONE", Title="الهاتف", DisplayWidth=80)),
        E("LOV", Name="LOV_DOCTORS", RecordGroupName="RG_DOCTORS", Title="اختر الطبيب").add(
            E("LOVColumnMapping", Name="ID", ReturnItem="APPOINTMENTS.DOCTORID", Title="رقم", DisplayWidth=30),
            E("LOVColumnMapping", Name="FULLNAME", ReturnItem="APPOINTMENTS.DOCTOR_NAME", Title="الطبيب", DisplayWidth=150),
            E("LOVColumnMapping", Name="SPECIALTY", Title="التخصص", DisplayWidth=80),
            E("LOVColumnMapping", Name="CONSULTATIONFEE", ReturnItem="APPOINTMENTS.FEE", Title="الرسوم", DisplayWidth=50)),
        E("LOV", Name="LOV_FDOCTORS", RecordGroupName="RG_FDOCTORS", Title="فلترة حسب الطبيب").add(
            E("LOVColumnMapping", Name="ID", ReturnItem="CONTROL.F_DOCTOR_ID", Title="رقم", DisplayWidth=30),
            E("LOVColumnMapping", Name="FULLNAME", ReturnItem="CONTROL.F_DOCTOR_NAME", Title="الطبيب", DisplayWidth=150),
            E("LOVColumnMapping", Name="SPECIALTY", Title="التخصص", DisplayWidth=80)),
    ]

    apply_filter = """PROCEDURE apply_filter IS
  v_where VARCHAR2(2000);
  PROCEDURE add_cond (p_cond IN VARCHAR2) IS
  BEGIN
    IF v_where IS NULL THEN v_where := p_cond; ELSE v_where := v_where || ' AND ' || p_cond; END IF;
  END;
BEGIN
  IF :PARAMETER.P_PATIENT_ID IS NOT NULL THEN
    add_cond('patientid = TO_NUMBER(:PARAMETER.P_PATIENT_ID)');
  END IF;
  IF :CONTROL.F_DATE_FROM IS NOT NULL THEN
    add_cond('starttime >= :CONTROL.F_DATE_FROM');
  END IF;
  IF :CONTROL.F_DATE_TO IS NOT NULL THEN
    add_cond('starttime < :CONTROL.F_DATE_TO + 1');
  END IF;
  IF :CONTROL.F_DOCTOR_ID IS NOT NULL THEN
    add_cond('doctorid = :CONTROL.F_DOCTOR_ID');
  END IF;
  IF :CONTROL.F_STATUS <> -1 THEN
    add_cond('status = :CONTROL.F_STATUS');
  END IF;
  IF :CONTROL.F_SEARCH IS NOT NULL THEN
    add_cond('(reason LIKE ''%''||:CONTROL.F_SEARCH||''%'' OR patientid IN (SELECT p.id FROM patients p WHERE p.fullname LIKE ''%''||:CONTROL.F_SEARCH||''%'' OR p.phone LIKE ''%''||:CONTROL.F_SEARCH||''%''))');
  END IF;
  SET_BLOCK_PROPERTY('APPOINTMENTS', DEFAULT_WHERE, v_where);
  GO_BLOCK('APPOINTMENTS');
  EXECUTE_QUERY;
END;"""

    set_status = """PROCEDURE set_appt_status (p_status IN NUMBER) IS
BEGIN
  GO_BLOCK('APPOINTMENTS');
  IF :APPOINTMENTS.ID IS NULL THEN
    show_msg('اختر موعداً أولاً');
    RETURN;
  END IF;
  :APPOINTMENTS.STATUS := p_status;
  COMMIT_FORM;
END;"""

    blk = E("Block", Name="APPOINTMENTS", DatabaseBlock="true", QueryDataSourceName="APPOINTMENTS",
            QueryDataSourceType="Table", DMLDataName="APPOINTMENTS", RecordOrientation="Vertical",
            RecordsDisplayCount=12, QueryAllowed="true", InsertAllowed="true",
            UpdateAllowed="true", DeleteAllowed="true", OrderByClause="starttime",
            DMLReturnValue="true")
    y = 130
    blk.add(
        text_item("ID", "رقم", W - 45, y, 35, C, dtype="Number", maxlen=10, ins=False, upd=False),
        text_item("STARTTIME", "التاريخ والوقت", W - 150, y, 100, C, dtype="Datetime", maxlen=16,
                  fmt="DD/MM/YYYY HH24:MI", required=True),
        text_item("DURATIONMINUTES", "المدة (د)", W - 195, y, 40, C, dtype="Number", maxlen=3,
                  init="30", required=True),
        text_item("PATIENTID", "رقم المريض", W - 250, y, 50, C, dtype="Number", maxlen=10,
                  required=True, lov="LOV_PATIENTS"),
        text_item("PATIENT_NAME", "المريض", W - 395, y, 140, C, maxlen=200, db=False,
                  lov="LOV_PATIENTS", hint="اضغط F9 لاختيار المريض"),
        text_item("DOCTORID", "رقم الطبيب", W - 450, y, 50, C, dtype="Number", maxlen=10,
                  required=True, lov="LOV_DOCTORS"),
        text_item("DOCTOR_NAME", "الطبيب", W - 585, y, 130, C, maxlen=200, db=False,
                  lov="LOV_DOCTORS", hint="اضغط F9 لاختيار الطبيب"),
        list_item("STATUS", "الحالة", W - 655, y, 65, C, STATUSES),
        text_item("FEE", "الرسوم", W - 715, y, 55, C, dtype="Number", maxlen=12, fmt="999,990.00", init="0"),
        text_item("REASON", "سبب الزيارة", W - 850, y, 130, C, maxlen=500),
        T(m, "APPOINTMENTS", "POST-QUERY", """
BEGIN
  SELECT fullname INTO :APPOINTMENTS.PATIENT_NAME FROM patients WHERE id = :APPOINTMENTS.PATIENTID;
  SELECT fullname INTO :APPOINTMENTS.DOCTOR_NAME  FROM doctors  WHERE id = :APPOINTMENTS.DOCTORID;
EXCEPTION
  WHEN NO_DATA_FOUND THEN NULL;
END;"""),
        T(m, "APPOINTMENTS", "WHEN-CREATE-RECORD", """
:APPOINTMENTS.STARTTIME := TRUNC(SYSDATE, 'HH24') + 1/24;
:APPOINTMENTS.STATUS := 0;
IF :PARAMETER.P_PATIENT_ID IS NOT NULL THEN
  :APPOINTMENTS.PATIENTID := TO_NUMBER(:PARAMETER.P_PATIENT_ID);
  SELECT fullname INTO :APPOINTMENTS.PATIENT_NAME FROM patients WHERE id = :APPOINTMENTS.PATIENTID;
END IF;"""),
        T(m, "APPOINTMENTS", "WHEN-VALIDATE-RECORD", """
BEGIN
  IF :APPOINTMENTS.PATIENTID IS NULL OR :APPOINTMENTS.DOCTORID IS NULL OR :APPOINTMENTS.STARTTIME IS NULL THEN
    show_msg('المريض والطبيب والتاريخ مطلوبة');
    RAISE FORM_TRIGGER_FAILURE;
  END IF;
  IF :APPOINTMENTS.STATUS <> 3 AND
     clinic_pkg.has_conflict(:APPOINTMENTS.DOCTORID, :APPOINTMENTS.STARTTIME,
                             :APPOINTMENTS.DURATIONMINUTES, :APPOINTMENTS.ID) = 'Y' THEN
    show_msg('يوجد موعد آخر للطبيب في نفس الوقت');
    RAISE FORM_TRIGGER_FAILURE;
  END IF;
  IF :SYSTEM.RECORD_STATUS = 'NEW' OR :SYSTEM.RECORD_STATUS = 'INSERT' THEN
    IF :APPOINTMENTS.STARTTIME < SYSDATE THEN
      IF NOT confirm_yes('وقت الموعد في الماضي. هل تريد المتابعة؟') THEN
        RAISE FORM_TRIGGER_FAILURE;
      END IF;
    END IF;
  END IF;
END;"""),
    )
    # patient/doctor ids: validate typed values and fill names
    for it in blk.children:
        if isinstance(it, E) and it.attrs.get("Name") == "PATIENTID":
            it.add(T(m, "APPOINTMENTS.PATIENTID", "WHEN-VALIDATE-ITEM", """
BEGIN
  IF :APPOINTMENTS.PATIENTID IS NOT NULL THEN
    SELECT fullname INTO :APPOINTMENTS.PATIENT_NAME FROM patients WHERE id = :APPOINTMENTS.PATIENTID;
  END IF;
EXCEPTION
  WHEN NO_DATA_FOUND THEN
    show_msg('رقم المريض غير موجود');
    RAISE FORM_TRIGGER_FAILURE;
END;"""))
        if isinstance(it, E) and it.attrs.get("Name") == "DOCTORID":
            it.add(T(m, "APPOINTMENTS.DOCTORID", "WHEN-VALIDATE-ITEM", """
BEGIN
  IF :APPOINTMENTS.DOCTORID IS NOT NULL THEN
    SELECT fullname, consultationfee INTO :APPOINTMENTS.DOCTOR_NAME, :APPOINTMENTS.FEE
      FROM doctors WHERE id = :APPOINTMENTS.DOCTORID;
  END IF;
EXCEPTION
  WHEN NO_DATA_FOUND THEN
    show_msg('رقم الطبيب غير موجود');
    RAISE FORM_TRIGGER_FAILURE;
END;"""))

    ctl = E("Block", Name="CONTROL", DatabaseBlock="false", RecordsDisplayCount=1)
    fy = 64
    ctl.add(
        text_item("F_DATE_FROM", "من", W - 90, fy, 75, C, dtype="Date", maxlen=10, db=False,
                  fmt="DD/MM/YYYY"),
        text_item("F_DATE_TO", "إلى", W - 175, fy, 75, C, dtype="Date", maxlen=10, db=False,
                  fmt="DD/MM/YYYY"),
        text_item("F_DOCTOR_ID", "رقم الطبيب", W - 230, fy, 45, C, dtype="Number", maxlen=10,
                  db=False, lov="LOV_FDOCTORS"),
        text_item("F_DOCTOR_NAME", "الطبيب (F9)", W - 355, fy, 115, C, maxlen=200, db=False,
                  lov="LOV_FDOCTORS"),
        list_item("F_STATUS", "الحالة", W - 435, fy, 70, C, [("الكل", "-1")] + STATUSES, db=False,
                  init="-1"),
        text_item("F_SEARCH", "بحث (مريض / هاتف / سبب)", W - 585, fy, 140, C, maxlen=100, db=False),
        button("BTN_SEARCH", "بحث", W - 645, fy - 2, 50, C, "apply_filter;", m),
        button("BTN_TODAY", "اليوم", W - 700, fy - 2, 50, C,
               ":CONTROL.F_DATE_FROM := TRUNC(SYSDATE);\n:CONTROL.F_DATE_TO := TRUNC(SYSDATE);\napply_filter;", m),
        button("BTN_WEEK", "هذا الأسبوع", W - 775, fy - 2, 70, C,
               ":CONTROL.F_DATE_FROM := TRUNC(SYSDATE);\n:CONTROL.F_DATE_TO := TRUNC(SYSDATE) + 6;\napply_filter;", m),
        button("BTN_ALL", "الكل", W - 830, fy - 2, 50, C,
               ":CONTROL.F_DATE_FROM := NULL;\n:CONTROL.F_DATE_TO := NULL;\n:CONTROL.F_DOCTOR_ID := NULL;\n:CONTROL.F_DOCTOR_NAME := NULL;\n:CONTROL.F_STATUS := -1;\n:CONTROL.F_SEARCH := NULL;\napply_filter;", m),
        *std_buttons(m, "APPOINTMENTS", C, 20, W - 10, extra=[
            ("BTN_CONFIRM",  "تأكيد",    "set_appt_status(1);"),
            ("BTN_COMPLETE", "إكمال",    "set_appt_status(2);"),
            ("BTN_CANCEL",   "إلغاء",    "IF confirm_yes('هل تريد إلغاء الموعد؟') THEN\n  set_appt_status(3);\nEND IF;"),
            ("BTN_NOSHOW",   "لم يحضر",  "set_appt_status(4);"),
        ]),
    )
    for it in ctl.children:
        if it.attrs.get("Name") == "F_DOCTOR_ID":
            it.add(T(m, "CONTROL.F_DOCTOR_ID", "WHEN-VALIDATE-ITEM", """
BEGIN
  IF :CONTROL.F_DOCTOR_ID IS NULL THEN
    :CONTROL.F_DOCTOR_NAME := NULL;
  ELSE
    SELECT fullname INTO :CONTROL.F_DOCTOR_NAME FROM doctors WHERE id = :CONTROL.F_DOCTOR_ID;
  END IF;
EXCEPTION
  WHEN NO_DATA_FOUND THEN
    show_msg('رقم الطبيب غير موجود');
    RAISE FORM_TRIGGER_FAILURE;
END;"""))

    return module(m, "الحجوزات", W, 400,
        E("ModuleParameter", Name="P_PATIENT_ID", ParameterDataType="Char", MaximumLength=20),
        E("Canvas", Name=C, CanvasType="Content", WindowName="WINDOW1", Width=W, Height=400,
          ViewportWidth=W, ViewportHeight=400),
        *alerts(), *rg, *lovs, *common_units(m),
        pu(m, "apply_filter", "Procedure", apply_filter),
        pu(m, "set_appt_status", "Procedure", set_status),
        T(m, "FORM", "WHEN-NEW-FORM-INSTANCE", """
IF :PARAMETER.P_PATIENT_ID IS NULL THEN
  :CONTROL.F_DATE_FROM := TRUNC(SYSDATE);
  :CONTROL.F_DATE_TO := TRUNC(SYSDATE) + 6;
END IF;
apply_filter;"""),
        on_error(m),
        blk, ctl)

# ================================================================== CLINIC_MAIN
def main_form():
    m, C, W = "CLINIC_MAIN", "CANVAS1", 760
    refresh = """PROCEDURE refresh_dashboard IS
  v_total NUMBER; v_done NUMBER; v_canc NUMBER; v_up NUMBER;
  v_pat NUMBER; v_doc NUMBER; v_rev NUMBER;
BEGIN
  clinic_pkg.dashboard_stats(TRUNC(SYSDATE), v_total, v_done, v_canc, v_up, v_pat, v_doc, v_rev);
  :CONTROL.S_TODAY     := v_total;
  :CONTROL.S_COMPLETED := v_done;
  :CONTROL.S_CANCELLED := v_canc;
  :CONTROL.S_UPCOMING  := v_up;
  :CONTROL.S_PATIENTS  := v_pat;
  :CONTROL.S_DOCTORS   := v_doc;
  :CONTROL.S_REVENUE   := v_rev;
  :CONTROL.TODAY_LABEL := TO_CHAR(SYSDATE, 'DD/MM/YYYY');
  GO_BLOCK('TODAY');
  EXECUTE_QUERY;
END;"""

    def nav(form):
        return f"CALL_FORM('{form}');\nrefresh_dashboard;"

    ctl = E("Block", Name="CONTROL", DatabaseBlock="false", RecordsDisplayCount=1)
    # navigation row
    x = W - 10
    navs = [("BTN_APPTS", "الحجوزات", nav("APPOINTMENTS")),
            ("BTN_PATIENTS", "المرضى", nav("PATIENTS")),
            ("BTN_DOCTORS", "الأطباء", nav("DOCTORS")),
            ("BTN_REFRESH", "تحديث", "refresh_dashboard;"),
            ("BTN_EXIT", "خروج", "EXIT_FORM;")]
    for name, label, body in navs:
        x -= 90
        ctl.add(button(name, label, x, 20, 84, C, body, m))
    # stat cards (display items with prompts on top)
    stats = [("S_TODAY", "مواعيد اليوم"), ("S_COMPLETED", "المكتملة"), ("S_CANCELLED", "الملغاة"),
             ("S_UPCOMING", "القادمة خلال أسبوع"), ("S_PATIENTS", "عدد المرضى"),
             ("S_DOCTORS", "الأطباء النشطون"), ("S_REVENUE", "إيراد اليوم")]
    x = W - 10
    for name, label in stats:
        x -= 100
        ctl.add(text_item(name, label, x, 75, 92, C, dtype="Number", maxlen=12, db=False,
                          display=True, fmt="999,990.00" if name == "S_REVENUE" else None))
    ctl.add(text_item("TODAY_LABEL", "مواعيد اليوم:", W - 200, 108, 90, C, maxlen=10, db=False,
                      display=True, prompt_top=False))

    today = E("Block", Name="TODAY", DatabaseBlock="true", QueryDataSourceName="V_APPOINTMENTS",
              QueryDataSourceType="Table", RecordOrientation="Vertical", RecordsDisplayCount=10,
              QueryAllowed="true", InsertAllowed="false", UpdateAllowed="false", DeleteAllowed="false",
              WhereClause="appt_date = TRUNC(SYSDATE)", OrderByClause="starttime")
    y = 145
    today.add(
        text_item("APPT_TIME", "الوقت", W - 70, y, 55, C, maxlen=5, ins=False, upd=False),
        text_item("PATIENT_NAME", "المريض", W - 245, y, 170, C, maxlen=200, ins=False, upd=False),
        text_item("PATIENT_PHONE", "الهاتف", W - 345, y, 95, C, maxlen=50, ins=False, upd=False),
        text_item("DOCTOR_NAME", "الطبيب", W - 520, y, 170, C, maxlen=200, ins=False, upd=False),
        text_item("STATUS_NAME", "الحالة", W - 600, y, 75, C, maxlen=30, ins=False, upd=False),
    )
    return module(m, "نظام حجوزات العيادة", W, 360,
        E("Canvas", Name=C, CanvasType="Content", WindowName="WINDOW1", Width=W, Height=360,
          ViewportWidth=W, ViewportHeight=360),
        *alerts(), *common_units(m),
        pu(m, "refresh_dashboard", "Procedure", refresh),
        T(m, "FORM", "WHEN-NEW-FORM-INSTANCE", "refresh_dashboard;"),
        on_error(m),
        ctl, today)

if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for name, fn in [("CLINIC_MAIN", main_form), ("PATIENTS", patients),
                     ("DOCTORS", doctors), ("APPOINTMENTS", appointments)]:
        path = os.path.join(OUT, f"{name}_fmb.xml")
        with open(path, "w", encoding="utf-8") as f:
            f.write("<?xml version = '1.0' encoding = 'UTF-8'?>\n")
            f.write(fn().render())
        print("wrote", path)
