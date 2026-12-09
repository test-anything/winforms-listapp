-- بيانات تجريبية (اختياري)
INSERT INTO doctors (fullname, specialty, phone, consultationfee, isactive) VALUES (N'د. أحمد الحسن',   N'باطنية', '0790000001', 150, 1);
INSERT INTO doctors (fullname, specialty, phone, consultationfee, isactive) VALUES (N'د. سارة المنصور', N'أطفال',  '0790000002', 120, 1);
INSERT INTO doctors (fullname, specialty, phone, consultationfee, isactive) VALUES (N'د. خالد العمر',   N'أسنان',  '0790000003', 100, 1);

INSERT INTO patients (fullname, phone, gender, birthdate, nationalid, address)
VALUES (N'محمد علي', '0777000001', 0, DATE '1990-05-12', '1001', N'عمّان');
INSERT INTO patients (fullname, phone, gender, birthdate, nationalid, address)
VALUES (N'ليلى حسن', '0777000002', 1, DATE '1985-11-03', '1002', N'إربد');

INSERT INTO appointments (patientid, doctorid, starttime, durationminutes, status, reason, fee)
SELECT p.id, d.id, CAST(TRUNC(SYSDATE) AS TIMESTAMP) + INTERVAL '10' HOUR, 30, 0, N'فحص عام', d.consultationfee
  FROM patients p, doctors d WHERE p.nationalid = '1001' AND d.specialty = N'باطنية';
INSERT INTO appointments (patientid, doctorid, starttime, durationminutes, status, reason, fee)
SELECT p.id, d.id, CAST(TRUNC(SYSDATE) AS TIMESTAMP) + INTERVAL '11' HOUR, 30, 1, N'متابعة', d.consultationfee
  FROM patients p, doctors d WHERE p.nationalid = '1002' AND d.specialty = N'أطفال';
COMMIT;
