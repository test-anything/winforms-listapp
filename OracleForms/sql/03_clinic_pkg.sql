-- =====================================================================
--  CLINIC_PKG — منطق العمل (يُستدعى من Oracle Forms أو من أي تطبيق)
-- =====================================================================
CREATE OR REPLACE PACKAGE clinic_pkg AS
  c_scheduled CONSTANT PLS_INTEGER := 0;
  c_confirmed CONSTANT PLS_INTEGER := 1;
  c_completed CONSTANT PLS_INTEGER := 2;
  c_cancelled CONSTANT PLS_INTEGER := 3;
  c_noshow    CONSTANT PLS_INTEGER := 4;

  -- 'Y' إذا كان للطبيب موعد آخر (غير ملغي) يتداخل مع الفترة المطلوبة
  FUNCTION has_conflict (p_doctor_id  IN NUMBER,
                         p_start      IN TIMESTAMP,
                         p_duration   IN NUMBER,
                         p_exclude_id IN NUMBER DEFAULT NULL) RETURN VARCHAR2;

  -- يرفع خطأ ORA-20001 برسالة عربية عند وجود تعارض
  PROCEDURE check_conflict (p_doctor_id  IN NUMBER,
                            p_start      IN TIMESTAMP,
                            p_duration   IN NUMBER,
                            p_exclude_id IN NUMBER DEFAULT NULL);

  -- تغيير حالة موعد
  PROCEDURE set_status (p_appt_id IN NUMBER, p_status IN NUMBER);

  -- يرفع ORA-20002 إذا كان للمريض/الطبيب مواعيد (قبل الحذف)
  PROCEDURE check_patient_delete (p_patient_id IN NUMBER);
  PROCEDURE check_doctor_delete  (p_doctor_id  IN NUMBER);

  FUNCTION status_name (p_status IN NUMBER) RETURN NVARCHAR2;
  FUNCTION gender_name (p_gender IN NUMBER) RETURN NVARCHAR2;
  FUNCTION age_years   (p_birthdate IN DATE) RETURN NUMBER;

  -- إحصائيات لوحة التحكم
  PROCEDURE dashboard_stats (p_day             IN  DATE,
                             o_today_total     OUT NUMBER,
                             o_today_completed OUT NUMBER,
                             o_today_cancelled OUT NUMBER,
                             o_upcoming_week   OUT NUMBER,
                             o_total_patients  OUT NUMBER,
                             o_active_doctors  OUT NUMBER,
                             o_today_revenue   OUT NUMBER);
END clinic_pkg;
/

CREATE OR REPLACE PACKAGE BODY clinic_pkg AS

  FUNCTION has_conflict (p_doctor_id  IN NUMBER,
                         p_start      IN TIMESTAMP,
                         p_duration   IN NUMBER,
                         p_exclude_id IN NUMBER DEFAULT NULL) RETURN VARCHAR2 IS
    v_end   TIMESTAMP := p_start + NUMTODSINTERVAL(p_duration, 'MINUTE');
    v_count NUMBER;
  BEGIN
    SELECT COUNT(*)
      INTO v_count
      FROM appointments a
     WHERE a.doctorid = p_doctor_id
       AND a.status  <> c_cancelled
       AND (p_exclude_id IS NULL OR a.id <> p_exclude_id)
       AND a.starttime < v_end
       AND p_start < a.starttime + NUMTODSINTERVAL(a.durationminutes, 'MINUTE');
    RETURN CASE WHEN v_count > 0 THEN 'Y' ELSE 'N' END;
  END has_conflict;

  PROCEDURE check_conflict (p_doctor_id  IN NUMBER,
                            p_start      IN TIMESTAMP,
                            p_duration   IN NUMBER,
                            p_exclude_id IN NUMBER DEFAULT NULL) IS
  BEGIN
    IF has_conflict(p_doctor_id, p_start, p_duration, p_exclude_id) = 'Y' THEN
      RAISE_APPLICATION_ERROR(-20001, 'يوجد موعد آخر للطبيب في نفس الوقت');
    END IF;
  END check_conflict;

  PROCEDURE set_status (p_appt_id IN NUMBER, p_status IN NUMBER) IS
  BEGIN
    IF p_status NOT BETWEEN 0 AND 4 THEN
      RAISE_APPLICATION_ERROR(-20003, 'حالة غير صحيحة');
    END IF;
    UPDATE appointments SET status = p_status WHERE id = p_appt_id;
    IF SQL%ROWCOUNT = 0 THEN
      RAISE_APPLICATION_ERROR(-20004, 'الموعد غير موجود');
    END IF;
  END set_status;

  PROCEDURE check_patient_delete (p_patient_id IN NUMBER) IS
    v_count NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_count FROM appointments WHERE patientid = p_patient_id;
    IF v_count > 0 THEN
      RAISE_APPLICATION_ERROR(-20002, 'لا يمكن حذف المريض لوجود مواعيد مرتبطة به');
    END IF;
  END check_patient_delete;

  PROCEDURE check_doctor_delete (p_doctor_id IN NUMBER) IS
    v_count NUMBER;
  BEGIN
    SELECT COUNT(*) INTO v_count FROM appointments WHERE doctorid = p_doctor_id;
    IF v_count > 0 THEN
      RAISE_APPLICATION_ERROR(-20002, 'لا يمكن حذف الطبيب لوجود مواعيد مرتبطة به');
    END IF;
  END check_doctor_delete;

  FUNCTION status_name (p_status IN NUMBER) RETURN NVARCHAR2 IS
    v NVARCHAR2(30);
  BEGIN
    SELECT name_ar INTO v FROM appointment_status_lk WHERE code = p_status;
    RETURN v;
  EXCEPTION WHEN NO_DATA_FOUND THEN RETURN NULL;
  END status_name;

  FUNCTION gender_name (p_gender IN NUMBER) RETURN NVARCHAR2 IS
    v NVARCHAR2(10);
  BEGIN
    SELECT name_ar INTO v FROM gender_lk WHERE code = p_gender;
    RETURN v;
  EXCEPTION WHEN NO_DATA_FOUND THEN RETURN NULL;
  END gender_name;

  FUNCTION age_years (p_birthdate IN DATE) RETURN NUMBER IS
  BEGIN
    IF p_birthdate IS NULL THEN RETURN NULL; END IF;
    RETURN TRUNC(MONTHS_BETWEEN(TRUNC(SYSDATE), p_birthdate) / 12);
  END age_years;

  PROCEDURE dashboard_stats (p_day             IN  DATE,
                             o_today_total     OUT NUMBER,
                             o_today_completed OUT NUMBER,
                             o_today_cancelled OUT NUMBER,
                             o_upcoming_week   OUT NUMBER,
                             o_total_patients  OUT NUMBER,
                             o_active_doctors  OUT NUMBER,
                             o_today_revenue   OUT NUMBER) IS
    v_from TIMESTAMP := CAST(TRUNC(p_day) AS TIMESTAMP);
    v_to   TIMESTAMP := CAST(TRUNC(p_day) + 1 AS TIMESTAMP);
  BEGIN
    SELECT COUNT(*),
           COUNT(CASE WHEN status = c_completed THEN 1 END),
           COUNT(CASE WHEN status = c_cancelled THEN 1 END),
           NVL(SUM(CASE WHEN status = c_completed THEN fee END), 0)
      INTO o_today_total, o_today_completed, o_today_cancelled, o_today_revenue
      FROM appointments
     WHERE starttime >= v_from AND starttime < v_to;

    SELECT COUNT(*) INTO o_upcoming_week
      FROM appointments
     WHERE starttime >= SYSTIMESTAMP
       AND starttime <  SYSTIMESTAMP + INTERVAL '7' DAY
       AND status <> c_cancelled;

    SELECT COUNT(*) INTO o_total_patients FROM patients;
    SELECT COUNT(*) INTO o_active_doctors FROM doctors WHERE isactive = 1;
  END dashboard_stats;

END clinic_pkg;
/
