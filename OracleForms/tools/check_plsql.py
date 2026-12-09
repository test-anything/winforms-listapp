#!/usr/bin/env python3
"""Compiles every trigger / program unit of the generated *_fmb.xml inside Oracle, using stubs
for Forms built-ins and record variables for :BLOCK.ITEM binds. Prints a SQL script to stdout."""
import re, sys, glob, xml.etree.ElementTree as ET
NS = "{http://xmlns.oracle.com/Forms}"
STUBS = """
  FORM_TRIGGER_FAILURE EXCEPTION;
  SUBTYPE PARAMLIST IS NUMBER;
  DEFAULT_WHERE CONSTANT NUMBER := 1; ALERT_MESSAGE_TEXT CONSTANT NUMBER := 2;
  ALERT_BUTTON1 CONSTANT NUMBER := 88; TEXT_PARAMETER CONSTANT NUMBER := 3;
  NO_HIDE CONSTANT NUMBER := 0; NO_REPLACE CONSTANT NUMBER := 0; NO_QUERY_ONLY CONSTANT NUMBER := 0;
  PROCEDURE GO_BLOCK(b VARCHAR2) IS BEGIN NULL; END;
  PROCEDURE GO_ITEM(b VARCHAR2) IS BEGIN NULL; END;
  PROCEDURE CREATE_RECORD IS BEGIN NULL; END;
  PROCEDURE DELETE_RECORD IS BEGIN NULL; END;
  PROCEDURE COMMIT_FORM IS BEGIN NULL; END;
  PROCEDURE EXECUTE_QUERY IS BEGIN NULL; END;
  PROCEDURE EXIT_FORM IS BEGIN NULL; END;
  FUNCTION FORM_SUCCESS RETURN BOOLEAN IS BEGIN RETURN TRUE; END;
  PROCEDURE SET_BLOCK_PROPERTY(b VARCHAR2, p NUMBER, v VARCHAR2) IS BEGIN NULL; END;
  PROCEDURE SET_ALERT_PROPERTY(a VARCHAR2, p NUMBER, v VARCHAR2) IS BEGIN NULL; END;
  FUNCTION SHOW_ALERT(a VARCHAR2) RETURN NUMBER IS BEGIN RETURN 0; END;
  PROCEDURE CALL_FORM(f VARCHAR2) IS BEGIN NULL; END;
  PROCEDURE CALL_FORM(f VARCHAR2, a NUMBER, b NUMBER, c NUMBER, p PARAMLIST) IS BEGIN NULL; END;
  FUNCTION GET_PARAMETER_LIST(n VARCHAR2) RETURN PARAMLIST IS BEGIN RETURN NULL; END;
  FUNCTION CREATE_PARAMETER_LIST(n VARCHAR2) RETURN PARAMLIST IS BEGIN RETURN NULL; END;
  FUNCTION ID_NULL(p PARAMLIST) RETURN BOOLEAN IS BEGIN RETURN TRUE; END;
  PROCEDURE DESTROY_PARAMETER_LIST(p PARAMLIST) IS BEGIN NULL; END;
  PROCEDURE ADD_PARAMETER(p PARAMLIST, n VARCHAR2, t NUMBER, v VARCHAR2) IS BEGIN NULL; END;
  FUNCTION ERROR_CODE RETURN NUMBER IS BEGIN RETURN 0; END;
  FUNCTION ERROR_TYPE RETURN VARCHAR2 IS BEGIN RETURN 'FRM'; END;
  FUNCTION ERROR_TEXT RETURN VARCHAR2 IS BEGIN RETURN NULL; END;
  FUNCTION DBMS_ERROR_CODE RETURN NUMBER IS BEGIN RETURN 0; END;
  FUNCTION DBMS_ERROR_TEXT RETURN VARCHAR2 IS BEGIN RETURN NULL; END;
  PROCEDURE MESSAGE(m VARCHAR2) IS BEGIN NULL; END;
"""
TYPES = {"Number": "NUMBER", "Date": "DATE", "Datetime": "DATE"}
out = []
for path in sorted(glob.glob(sys.argv[1] + "/*_fmb.xml")):
    root = ET.parse(path).getroot()
    fm = root.find(NS + "FormModule"); mod = fm.get("Name")
    decl = []
    # record per block, plus SYSTEM and PARAMETER
    for blk in fm.findall(NS + "Block"):
        fields = []
        for it in blk.findall(NS + "Item"):
            if it.get("ItemType") == "Push Button": continue
            fields.append(f"{it.get('Name')} {TYPES.get(it.get('DataType'), 'VARCHAR2(4000)')}")
        if fields:
            decl.append(f"  TYPE t_{blk.get('Name')} IS RECORD ({', '.join(fields)});\n  B_{blk.get('Name')} t_{blk.get('Name')};")
    decl.append("  TYPE t_SYSTEM IS RECORD (RECORD_STATUS VARCHAR2(20));\n  B_SYSTEM t_SYSTEM;")
    params = [p.get("Name") + " VARCHAR2(4000)" for p in fm.findall(NS + "ModuleParameter")]
    if params:
        decl.append(f"  TYPE t_PARAMETER IS RECORD ({', '.join(params)});\n  B_PARAMETER t_PARAMETER;")
    def fix(t):
        # binds inside quoted DEFAULT_WHERE strings stay text; real binds -> record fields
        res, inq = [], False
        for i, ch in enumerate(t):
            if ch == "'": inq = not inq
            res.append(ch)
        parts = re.split(r"('(?:[^']|'')*')", t)
        return "".join(p if p.startswith("'") else re.sub(r":([A-Z_]+)\.([A-Z_0-9]+)", r"B_\1.\2", p, flags=re.I) for p in parts)
    decl.append(STUBS)
    units = fm.findall(NS + "ProgramUnit")
    # forward declarations for program units
    for u in units:
        spec = u.get("ProgramUnitText").split(" IS")[0]
        decl.append("  " + spec + ";")
    for u in units:
        decl.append(fix(u.get("ProgramUnitText")))
    body = []
    for trg in fm.iter(NS + "Trigger"):
        txt = fix(trg.get("TriggerText"))
        body.append(f"  -- {trg.get('Name')}\n  " + (txt if txt.lstrip().upper().startswith(("DECLARE", "BEGIN")) else "BEGIN\n" + txt + "\nEND;"))
    out.append(f"CREATE OR REPLACE PROCEDURE chk_{mod} IS\n" + "\n".join(decl) +
               "\nBEGIN\n" + "\n".join(body) + "\nEND;\n/\nSHOW ERRORS PROCEDURE chk_" + mod + "\n")
print("SET DEFINE OFF\nSET SQLBLANKLINES ON\n" + "\n".join(out))
