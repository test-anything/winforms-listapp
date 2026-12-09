-- =====================================================================
--  نظام حجوزات العيادة — مخطط قاعدة البيانات لـ Oracle Forms
--  متوافق أيضاً مع تطبيق ClinicApp (WinForms): نفس الجداول والأعمدة.
--  المعرّفات تُولَّد عبر Sequence + Trigger (الأنسب لـ Oracle Forms).
-- =====================================================================

CREATE SEQUENCE patients_seq START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE doctors_seq START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE appointments_seq START WITH 1 INCREMENT BY 1 NOCACHE;

CREATE TABLE patients (
    id           NUMBER(10)      CONSTRAINT patients_pk PRIMARY KEY,
    fullname     NVARCHAR2(200)  NOT NULL,
    phone        NVARCHAR2(50),
    gender       NUMBER(2)       DEFAULT 0 NOT NULL CONSTRAINT patients_gender_ck CHECK (gender IN (0,1)),
    birthdate    DATE,
    nationalid   NVARCHAR2(50),
    address      NVARCHAR2(500),
    notes        NVARCHAR2(1000),
    createdat    TIMESTAMP       DEFAULT SYSTIMESTAMP NOT NULL
);

CREATE TABLE doctors (
    id               NUMBER(10)      CONSTRAINT doctors_pk PRIMARY KEY,
    fullname         NVARCHAR2(200)  NOT NULL,
    specialty        NVARCHAR2(100),
    phone            NVARCHAR2(50),
    consultationfee  NUMBER(10,2)    DEFAULT 0 NOT NULL,
    isactive         NUMBER(1)       DEFAULT 1 NOT NULL CONSTRAINT doctors_active_ck CHECK (isactive IN (0,1))
);

CREATE TABLE appointments (
    id               NUMBER(10)      CONSTRAINT appointments_pk PRIMARY KEY,
    patientid        NUMBER(10)      NOT NULL CONSTRAINT appt_patient_fk REFERENCES patients(id),
    doctorid         NUMBER(10)      NOT NULL CONSTRAINT appt_doctor_fk REFERENCES doctors(id),
    starttime        TIMESTAMP       NOT NULL,
    durationminutes  NUMBER(5)       DEFAULT 30 NOT NULL CONSTRAINT appt_duration_ck CHECK (durationminutes BETWEEN 5 AND 480),
    status           NUMBER(2)       DEFAULT 0 NOT NULL CONSTRAINT appt_status_ck CHECK (status BETWEEN 0 AND 4),
    reason           NVARCHAR2(500),
    notes            NVARCHAR2(1000),
    fee              NUMBER(10,2)    DEFAULT 0 NOT NULL,
    createdat        TIMESTAMP       DEFAULT SYSTIMESTAMP NOT NULL
);

-- نفس أسماء الفهارس التي يستخدمها ClinicApp حتى لا يحاول إنشاءها مجدداً
CREATE INDEX ix_appt_doctor_start ON appointments (doctorid, starttime);
CREATE INDEX ix_appt_start ON appointments (starttime);
CREATE INDEX ix_appt_patient ON appointments (patientid);

-- توليد المعرّف تلقائياً إن لم يُمرَّر
CREATE OR REPLACE TRIGGER patients_bi BEFORE INSERT ON patients FOR EACH ROW
BEGIN
  IF :NEW.id IS NULL THEN :NEW.id := patients_seq.NEXTVAL; END IF;
  IF :NEW.createdat IS NULL THEN :NEW.createdat := SYSTIMESTAMP; END IF;
END;
/

CREATE OR REPLACE TRIGGER doctors_bi BEFORE INSERT ON doctors FOR EACH ROW
BEGIN
  IF :NEW.id IS NULL THEN :NEW.id := doctors_seq.NEXTVAL; END IF;
END;
/

CREATE OR REPLACE TRIGGER appointments_bi BEFORE INSERT ON appointments FOR EACH ROW
BEGIN
  IF :NEW.id IS NULL THEN :NEW.id := appointments_seq.NEXTVAL; END IF;
  IF :NEW.createdat IS NULL THEN :NEW.createdat := SYSTIMESTAMP; END IF;
END;
/
