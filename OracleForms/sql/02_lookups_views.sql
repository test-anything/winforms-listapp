-- =====================================================================
--  جداول مرجعية (للقوائم LOV / List Items) + View للمواعيد مع الأسماء
-- =====================================================================

CREATE TABLE appointment_status_lk (
    code     NUMBER(2) CONSTRAINT appt_status_lk_pk PRIMARY KEY,
    name_ar  NVARCHAR2(30) NOT NULL
);
INSERT INTO appointment_status_lk VALUES (0, N'مجدول');
INSERT INTO appointment_status_lk VALUES (1, N'مؤكد');
INSERT INTO appointment_status_lk VALUES (2, N'مكتمل');
INSERT INTO appointment_status_lk VALUES (3, N'ملغي');
INSERT INTO appointment_status_lk VALUES (4, N'لم يحضر');

CREATE TABLE gender_lk (
    code     NUMBER(2) CONSTRAINT gender_lk_pk PRIMARY KEY,
    name_ar  NVARCHAR2(10) NOT NULL
);
INSERT INTO gender_lk VALUES (0, N'ذكر');
INSERT INTO gender_lk VALUES (1, N'أنثى');
COMMIT;

CREATE OR REPLACE VIEW v_appointments AS
SELECT a.id,
       a.patientid,
       p.fullname                                   AS patient_name,
       p.phone                                      AS patient_phone,
       a.doctorid,
       d.fullname                                   AS doctor_name,
       d.specialty                                  AS doctor_specialty,
       a.starttime,
       a.starttime + NUMTODSINTERVAL(a.durationminutes, 'MINUTE') AS endtime,
       TRUNC(CAST(a.starttime AS DATE))             AS appt_date,
       TO_CHAR(a.starttime, 'HH24:MI')              AS appt_time,
       a.durationminutes,
       a.status,
       s.name_ar                                    AS status_name,
       a.fee,
       a.reason,
       a.notes,
       a.createdat
  FROM appointments a
  JOIN patients p ON p.id = a.patientid
  JOIN doctors  d ON d.id = a.doctorid
  JOIN appointment_status_lk s ON s.code = a.status;
